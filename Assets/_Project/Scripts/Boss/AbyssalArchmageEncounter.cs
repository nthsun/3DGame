using ShadowArena.Audio;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.Presentation;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowArena.Boss
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LevelMission), typeof(AbyssalArchmagePresentation))]
    public sealed class AbyssalArchmageEncounter : MonoBehaviour
    {
        private enum FinaleState { Idle, Intro, Fight, Victory, Completed }
        private enum Spell { Bolt, Circle, Judgment }

        private const string RewardId = "/finale/abyssal-archmage";
        private const float CircleRadius = 2f;
        private const float AnimationContact = .58f;

        [SerializeField] private AmbushBoss bossPrefab;
        [SerializeField] private BossAttackDefinition abyssalCircle;
        [SerializeField] private BossAttackDefinition finalJudgment;
        [SerializeField] private HealingCrystalPickup crystalPrefab;

        private LevelMission mission;
        private WorldTravelState travel;
        private AbyssalArchmagePresentation presentation;
        private PlayerCombatController player;
        private HealthSystem playerHealth;
        private WebcamCombatControl webcam;
        private AmbushBoss boss;
        private HealthSystem bossHealth;
        private Camera view;
        private NavMeshPath route;
        private NavMeshQueryFilter filter;
        private AmbushClearance placement;
        private NavMeshAgent prefabAgent;
        private readonly NavMeshSpawnSearch spawnSearch = new();
        private float spawnDelay, eligibleElapsed, nextSpawnProbe;
        private int recoveryHealth;
        private bool recoveryPhaseTwo;
        private HealingCrystalPickup crystal;
        private string rewardKey;
        private FinaleState state;
        private bool phaseTwo;
        private float nextCrystalProbe;
        private float boltReady, circleReady, judgmentReady;
        private Spell spell;
        private Vector3 lockedPoint;
        private Vector3 lockedHeading;
        private float releaseAt, animationAt, recoverAt;
        private bool animated, released;

        internal bool GatesLocked => state is FinaleState.Intro or FinaleState.Fight or FinaleState.Victory;
        internal bool SuppressChapterResult => GatesLocked || state == FinaleState.Completed;
        internal bool Presenting => state is FinaleState.Intro or FinaleState.Victory;
        internal bool Fighting => state == FinaleState.Fight;
        private bool CanStart => state == FinaleState.Idle && isActiveAndEnabled && boss == null &&
            travel != null && travel.FinaleUnlocked && !travel.FinaleCompleted && !mission.HasLivingAmbush &&
            mission.GameplayAvailable;

        private void Start()
        {
            if (gameObject.scene.path != FoundationScenes.WhisperingForest ||
                bossPrefab == null || abyssalCircle == null || finalJudgment == null || crystalPrefab == null)
            {
                enabled = false;
                return;
            }

            mission = GetComponent<LevelMission>();
            presentation = GetComponent<AbyssalArchmagePresentation>();
            travel = GameBootstrap.SceneNavigator.WorldTravel;
            player = mission.Player;
            playerHealth = player.GetComponent<HealthSystem>();
            webcam = player.GetComponent<WebcamCombatControl>();
            view = Camera.main;
            var agent = prefabAgent = bossPrefab.GetComponent<NavMeshAgent>();
            filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            placement = new AmbushClearance(agent.radius, agent.height);
            route = new NavMeshPath();
            rewardKey = gameObject.scene.path + RewardId;
            playerHealth.Changed += CheckKael;
        }

        private void Update()
        {
            if (travel == null || GameBootstrap.SceneNavigator.IsLoading) return;
            if (state == FinaleState.Idle && travel.FinaleCompleted && player.isActiveAndEnabled &&
                !LegendaryArtifactCinematic.Locks(gameObject.scene))
            {
                state = FinaleState.Completed;
                ShowVictory();
            }
            if (state == FinaleState.Completed) RestoreCrystal();
            if (Fighting && boss == null) AbortFight();
            if (!CanStart) return;
            spawnSearch.Track(player.transform);
            if (spawnDelay <= 0f) spawnDelay = Random.Range(2f, 4f);
            eligibleElapsed += Time.deltaTime;
            if (eligibleElapsed < spawnDelay || Time.time < nextSpawnProbe ||
                player.State != CombatState.Ready) return;
            nextSpawnProbe = Time.time + .65f;
            TryStart();
        }

        private bool TryStart()
        {
            if (!CanStart || !spawnSearch.TryFind(player.transform, view, bossPrefab.VisibilitySize, prefabAgent,
                placement, travel, gameObject.scene.path, 8f, null, out Vector3 point))
                return false;

            state = FinaleState.Intro;
            phaseTwo = recoveryPhaseTwo;
            Vector3 forward = Vector3.ProjectOnPlane(player.transform.position - point, Vector3.up);
            boss = Instantiate(bossPrefab, point, Quaternion.LookRotation(forward), transform);
            boss.name = "The Abyssal Archmage";
            boss.BindFinale(this);
            bossHealth = boss.GetComponent<HealthSystem>();
            if (recoveryHealth > 0)
                bossHealth.ApplyDamage(bossHealth.Maximum - Mathf.Clamp(recoveryHealth, 1, bossHealth.Maximum));
            bossHealth.Changed += CheckBoss;
            try
            {
                presentation.Begin(player, view, boss.PresentationAnimator, true, IntroFinished);
                return true;
            }
            catch (System.Exception error)
            {
                Debug.LogException(error, this);
                AbortFight();
                return false;
            }
        }

        private void IntroFinished(bool completed)
        {
            if (state != FinaleState.Intro) return;
            if (!completed || !playerHealth.IsAlive || GameBootstrap.SceneNavigator.IsLoading)
            {
                AbortFight();
                return;
            }
            state = FinaleState.Fight;
            boltReady = Time.time;
            circleReady = Time.time + .8f;
            judgmentReady = Time.time;
            presentation.ShowBoss(bossHealth, boss.transform);
            recoveryHealth = 0;
            recoveryPhaseTwo = false;
            if (phaseTwo) presentation.EnterPhaseTwo(boss.transform.position);
        }

        internal bool TryChooseCast(Transform target, float distance, bool visible)
        {
            if (!Fighting || !visible) return false;
            float now = Time.time;
            if (phaseTwo && now >= judgmentReady && distance <= finalJudgment.Range)
            {
                spell = Spell.Judgment;
                lockedPoint = target.position;
                return true;
            }
            if (now >= circleReady && distance <= abyssalCircle.Range &&
                NavMesh.SamplePosition(target.position, out NavMeshHit floor, .6f, filter) &&
                AmbushClearance.HasSpawnGround(floor.position))
            {
                spell = Spell.Circle;
                lockedPoint = floor.position;
                return true;
            }
            if (now < boltReady || distance > boss.DefaultAttack.Range) return false;
            spell = Spell.Bolt;
            lockedPoint = target.position;
            return true;
        }

        internal void BeginCast(BossStrike strike, Animator animator)
        {
            float now = Time.time;
            var attack = spell switch
            {
                Spell.Circle => abyssalCircle,
                Spell.Judgment => finalJudgment,
                _ => boss.DefaultAttack
            };
            float windup = spell == Spell.Bolt ? AnimationContact : attack.Windup;
            if (spell == Spell.Circle) circleReady = now + 5.5f;
            else if (spell == Spell.Judgment) judgmentReady = now + 8f;
            else boltReady = now + 2.3f;
            releaseAt = now + windup;
            animationAt = releaseAt - AnimationContact;
            recoverAt = releaseAt + attack.Recovery;
            animated = released = false;
            lockedHeading = boss.transform.forward;
            strike.StartAttack(attack);
            presentation.BeginSpell(spell == Spell.Bolt ? "Dark Bolt" : attack.DisplayName,
                boss.transform, lockedPoint, spell == Spell.Circle, spell == Spell.Judgment);
            SceneAudio.At(this, AudioCue.MagicCast, boss.transform.position, .7f);
        }

        internal bool UpdateCast(BossStrike strike, Animator animator, out bool parried)
        {
            parried = false;
            float now = Time.time;
            if (!animated && now >= animationAt)
            {
                animated = true;
                animator.speed = .84f;
                animator.CrossFadeInFixedTime(boss.DefaultAttack.AnimationState, .06f, 0,
                    Mathf.Max(0f, now - animationAt) * .84f);
            }
            if (!released && now >= releaseAt)
            {
                released = true;
                boss.transform.rotation = Quaternion.LookRotation(lockedHeading);
                var outcome = strike.ResolveFinale(spell == Spell.Circle ? lockedPoint : null, CircleRadius);
                if (!Fighting || boss == null) return false;
                bool hit = outcome is DamageOutcome.Hit or DamageOutcome.Killed or DamageOutcome.Blocked or DamageOutcome.Parried;
                presentation.ReleaseSpell(boss.transform, spell == Spell.Circle ? lockedPoint : player.transform.position,
                    spell == Spell.Circle, spell == Spell.Judgment, hit);
                if (hit) SceneAudio.At(this, AudioCue.LightningHit, player.transform.position, .72f);
                parried = outcome == DamageOutcome.Parried;
                if (parried) recoverAt = Mathf.Max(recoverAt, now + .8f);
            }
            if (now < recoverAt) return false;
            strike.Cancel();
            presentation.EndSpell();
            return true;
        }

        internal void CancelCast() => presentation?.EndSpell();

        private void CheckBoss()
        {
            if (bossHealth == null || state != FinaleState.Fight) return;
            if (!bossHealth.IsAlive)
            {
                if (!travel.CompleteFinale())
                {
                    AbortFight();
                    return;
                }
                travel.RememberCrystal(rewardKey, boss.transform.position);
                state = FinaleState.Victory;
                Vector3 deathPoint = boss.transform.position;
                SceneAudio.At(this, AudioCue.SkeletonDeath, deathPoint);
                presentation.HideBoss();
                try
                {
                    presentation.Begin(player, view, boss.PresentationAnimator, false, _ => FinishVictory());
                }
                catch (System.Exception error)
                {
                    Debug.LogException(error, this);
                    FinishVictory();
                }
            }
            else if (!phaseTwo && bossHealth.Current <= 900)
            {
                phaseTwo = true;
                presentation.EnterPhaseTwo(boss.transform.position);
            }
        }

        private void FinishVictory()
        {
            if (state != FinaleState.Victory) return;
            state = FinaleState.Completed;
            if (gameObject.scene.isLoaded && !GameBootstrap.SceneNavigator.IsLoading && isActiveAndEnabled)
                ShowVictory();
        }

        private void ShowVictory()
        {
            const int finalOpponent = 1;
            var village = travel.TreasureProgress(FoundationScenes.FallenVillage);
            var forest = travel.TreasureProgress(FoundationScenes.WhisperingForest);
            int chapters = (village.Total > 0 && village.Defeated == village.Total ? 1 : 0) +
                (forest.Total > 0 && forest.Defeated == forest.Total ? 1 : 0);
            presentation.ShowVictory(travel.FinaleArtifacts, village.Defeated + forest.Defeated + finalOpponent,
                village.Total + forest.Total + finalOpponent, chapters);
        }

        private void RestoreCrystal()
        {
            if (crystal != null || Time.timeScale <= 0f || Time.time < nextCrystalProbe ||
                !travel.TryGetCrystal(rewardKey, out var reward) || reward.Collected) return;
            if (!reward.Placed)
            {
                nextCrystalProbe = Time.time + 1f;
                if (!BossAmbush.TryPlaceCrystal(reward.Position, playerHealth, player.transform.position, route,
                    gameObject.scene.path, out var point)) return;
                reward.Position = point;
                reward.Placed = true;
            }
            crystal = Instantiate(crystalPrefab, reward.Position, Quaternion.identity, transform);
            crystal.Initialize(player, playerHealth, webcam, reward);
        }

        private void CheckKael()
        {
            if (!playerHealth.IsAlive && state is FinaleState.Intro or FinaleState.Fight) AbortFight();
        }

        internal void RecoverLiving()
        {
            if (!Fighting || bossHealth == null || !bossHealth.IsAlive) return;
            recoveryHealth = bossHealth.Current;
            recoveryPhaseTwo = phaseTwo;
            StopFight();
        }

        internal void AbortFight()
        {
            recoveryHealth = 0;
            recoveryPhaseTwo = false;
            StopFight();
        }

        private void StopFight()
        {
            if (state is not (FinaleState.Intro or FinaleState.Fight)) return;
            state = FinaleState.Idle;
            eligibleElapsed = spawnDelay = nextSpawnProbe = 0f;
            presentation.Cancel();
            presentation.HideBoss();
            presentation.EndSpell();
            RemoveBoss();
        }

        private void RemoveBoss()
        {
            if (bossHealth != null) bossHealth.Changed -= CheckBoss;
            if (boss != null)
            {
                boss.gameObject.SetActive(false);
                Destroy(boss.gameObject);
            }
            boss = null;
            bossHealth = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && GatesLocked)
            {
                if (state == FinaleState.Victory) presentation?.Cancel();
                else AbortFight();
            }
        }

        private void OnDisable()
        {
            if (presentation == null) return;
            AbortFight();
            presentation.Cancel();
            presentation.HideBoss();
            RemoveBoss();
        }

        private void OnDestroy()
        {
            if (playerHealth != null) playerHealth.Changed -= CheckKael;
        }
    }
}
