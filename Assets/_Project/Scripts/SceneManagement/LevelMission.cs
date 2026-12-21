using System;
using System.Collections.Generic;
using ShadowArena.Boss;
using ShadowArena.Character;
using ShadowArena.Enemy;
using ShadowArena.Input;
using ShadowArena.Settings;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Presentation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ShadowArena.SceneManagement
{
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class LevelMission : MonoBehaviour
    {
        [Serializable]
        public sealed class Objective
        {
            [SerializeField] internal string description;
            [SerializeField] internal Transform marker;
            [SerializeField] internal bool requiresInteraction;
            [SerializeField] internal GameObject encounter;
            [SerializeField] internal HealthSystem[] enemies;
            [SerializeField] internal bool frostfirePursuit;
            [SerializeField] internal bool forestHunt;
        }

        [Serializable]
        private sealed class RequiredOpponent
        {
            [SerializeField] internal string id;
            [SerializeField] internal HealthSystem health;
        }

        internal const string TreasureLockedMessage =
            "Kho báu đang bị phong ấn. Hãy tiêu diệt toàn bộ đối thủ bắt buộc trong khu vực.";

        [SerializeField] private BossAmbush[] requiredAmbushes;
        [SerializeField] private RequiredOpponent[] requiredOpponents;
        private readonly Dictionary<HealthSystem, string> missionOpponentKeys = new();
        private readonly Dictionary<HealthSystem, Action> opponentListeners = new();

        [SerializeField] private string missionTitle;
        [SerializeField] private string returnLabel;
        [SerializeField] private string victoryText;
        [SerializeField] private string destination;
        [SerializeField] private PlayerCombatController player;
        [SerializeField] private Transform entry;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform checkpointArrival;
        [SerializeField] private Transform victoryGate;
        [SerializeField] private Transform legacyGate;
        [SerializeField] private string legacyDestination;
        [SerializeField] private Transform optionalDiscovery;
        [SerializeField] private string discoveryText;
        [SerializeField] private Objective[] objectives;

        [SerializeField] private AbyssalArchmageEncounter finale;

        private string scenePath;
        private SceneNavigator navigator;
        private WorldTravelState session;
        private HealthSystem hp;
        private KaelShadowSkills skills;
        private Label objectiveLabel;
        private Label interactionLabel;
        private Label encounterLabel;
        private Label skillsLabel;
        private Label treasureLabel;
        private float treasureUnlockUntil;
        private VisualElement resultPanel;
        private Label resultTitle;
        private Label resultBody;
        private int current;
        private string travelProblem;
        private float wardMessageUntil;
        private float discoveryUntil;
        private KaelMotor motor;
        private WebcamCombatControl webcam;
        private float departureElapsed, nextDepartureAttempt, nextWolfProbe;
        private readonly NavMeshSpawnSearch wolfSpawn = new();
        private AmbushClearance wolfClearance;
        private int forestWaveObjective;
        private float nextForestSpawnProbe;
        private readonly Dictionary<HealthSystem, AmbushClearance> forestClearance = new();
        private Camera gameplayCamera;

        internal PlayerCombatController Player => player;
        internal string MissionTitle => missionTitle;
        internal string BriefingObjective
        {
            get
            {
                int stage = GameBootstrap.SceneNavigator.WorldTravel.MissionStage(gameObject.scene.path);
                return stage >= 0 && stage < objectives.Length ? objectives[stage].description : victoryText;
            }
        }

        public int CompletedObjectives => current;
        public bool Complete => current == objectives.Length;
        internal bool HasLivingAmbush => Array.Exists(requiredAmbushes,
            boss => boss != null && boss.HasLivingAmbush);


        internal bool GameplayAvailable => navigator != null && !navigator.IsLoading &&
            Application.isFocused && Time.timeScale > 0f && hp.IsAlive && player.isActiveAndEnabled &&
            motor != null && motor.isActiveAndEnabled && (webcam == null || !webcam.SettingsOpen) &&
            !LegendaryArtifactCinematic.Locks(gameObject.scene);

        private bool IsForestWave(Objective objective) =>
            scenePath == FoundationScenes.WhisperingForest && objective.forestHunt;

        private void Start()
        {
            scenePath = gameObject.scene.path;
            navigator = GameBootstrap.SceneNavigator;
            session = navigator.WorldTravel;
            hp = player.GetComponent<HealthSystem>();
            motor = player.GetComponent<KaelMotor>();
            webcam = player.GetComponent<WebcamCombatControl>();
            gameplayCamera = Camera.main;
            skills = player.GetComponent<KaelShadowSkills>();
            if (session.TryTakeArrival(scenePath, out int health, out _))
            {
                PlacePlayer(entry);
                hp.ApplyDamage(hp.Maximum - health);
            }

            current = Mathf.Clamp(session.MissionStage(scenePath), 0, objectives.Length);
            foreach (Objective objective in objectives)
            {
                if (objective.encounter != null) objective.encounter.SetActive(false);
                if (!IsForestWave(objective)) continue;
                foreach (HealthSystem enemy in objective.enemies) enemy.gameObject.SetActive(false);
            }
            if (scenePath == FoundationScenes.FallenVillage || scenePath == FoundationScenes.WhisperingForest)
                ConfigureTreasureSeal();
            BuildHud();
        }

        private void ConfigureTreasureSeal()
        {
            if (!TryBuildTreasureRoster(out var roster))
            {
                missionOpponentKeys.Clear();
                session.RegisterTreasureSeal(scenePath, null);
                Debug.LogError($"Invalid Legendary Treasure roster in {scenePath}. The seal remains locked.", this);
                return;
            }

            session.RegisterTreasureSeal(scenePath, roster);
            foreach (var pair in missionOpponentKeys)
            {
                HealthSystem enemy = pair.Key;
                string key = pair.Value;
                if (session.IsMissionOpponentDefeated(key))
                {
                    // Restore the absence of this opponent before its encounter activates.
                    enemy.gameObject.SetActive(false);
                    continue;
                }

                bool wasAlive = enemy.IsAlive;
                void ObserveHealth()
                {
                    if (navigator.IsLoading || !gameObject.scene.isLoaded || !enemy.gameObject.activeInHierarchy) return;
                    if (wasAlive && !enemy.IsAlive) session.RecordMissionDefeat(scenePath, key);
                    if (scenePath == FoundationScenes.WhisperingForest)
                    {
                        if (enemy.IsAlive && enemy.Current < enemy.Maximum)
                            session.RememberRecoveryHealth(key, enemy.Current);
                        else
                            session.TryTakeRecoveryHealth(key, out _);
                    }
                    wasAlive = enemy.IsAlive;
                }

                opponentListeners.Add(enemy, ObserveHealth);
                enemy.Changed += ObserveHealth;
            }
        }

        private bool TryBuildTreasureRoster(out HashSet<string> roster)
        {
            roster = new HashSet<string>(StringComparer.Ordinal);
            if (requiredAmbushes == null || requiredAmbushes.Length == 0 ||
                requiredOpponents == null || requiredOpponents.Length == 0) return false;

            var scene = gameObject.scene;
            var sceneAmbushes = new HashSet<BossAmbush>();
            foreach (var root in scene.GetRootGameObjects())
                sceneAmbushes.UnionWith(root.GetComponentsInChildren<BossAmbush>(true));
            foreach (BossAmbush ambush in requiredAmbushes)
                if (ambush == null || !sceneAmbushes.Remove(ambush) || ambush.EncounterCenter == null ||
                    string.IsNullOrWhiteSpace(ambush.EncounterKey) || !roster.Add(ambush.EncounterKey)) return false;
            if (sceneAmbushes.Count != 0) return false;

            var objectiveEnemies = new HashSet<HealthSystem>();
            foreach (Objective objective in objectives)
            {
                foreach (HealthSystem enemy in objective.enemies)
                    if (enemy == null || enemy.gameObject.scene != scene || objective.encounter == null ||
                        !enemy.transform.IsChildOf(objective.encounter.transform) ||
                        !objectiveEnemies.Add(enemy)) return false;
            }
            foreach (RequiredOpponent opponent in requiredOpponents)
            {
                if (opponent == null || opponent.health == null || !objectiveEnemies.Remove(opponent.health) ||
                    string.IsNullOrWhiteSpace(opponent.id)) return false;

                string key = scenePath + "/mission/" + opponent.id;
                if (!roster.Add(key)) return false;
                missionOpponentKeys.Add(opponent.health, key);
            }
            return objectiveEnemies.Count == 0;
        }

        private void OnDestroy()
        {
            foreach (var pair in opponentListeners)
                if (pair.Key != null) pair.Key.Changed -= pair.Value;
        }

        private void UpdateTreasureProgress()
        {
            if (treasureLabel == null) return;
            string artifact = scenePath == FoundationScenes.WhisperingForest ? "shardpiercer" :
                session.OwnsArtifact("frostfire-excalibur") ? "emerald-vow" : "frostfire-excalibur";
            if (!session.OwnsArtifact(artifact) && session.TryAnnounceTreasureUnlock(scenePath, artifact))
                treasureUnlockUntil = Time.unscaledTime + 6f;
            var (defeated, total) = session.TreasureProgress(scenePath);
            if (total == 0)
            {
                treasureLabel.text = "Phong ấn kho báu · lỗi cấu hình";
                return;
            }

            treasureLabel.text = $"Phong ấn khu vực · {defeated}/{total}";
            var (stageDefeated, stageTotal) = session.ArtifactProgress(scenePath, artifact);
            if (!session.OwnsArtifact(artifact) && stageTotal > 0)
            {
                string treasureName = artifact == "shardpiercer" ? "Shardpiercer" :
                    artifact == "emerald-vow" ? "Emerald Vow" : "Frostfire Excalibur";
                treasureLabel.text += $"\n{treasureName} · {stageDefeated}/{stageTotal}";
            }
            if (Time.unscaledTime < treasureUnlockUntil)
            {
                treasureLabel.text += "\nPhong ấn đã được phá vỡ. Kho báu Legendary đã được mở khóa.";
                return;
            }

            foreach (BossAmbush ambush in requiredAmbushes)
            {
                if (ambush == null || !ambush.ArtifactGateOpen(session) || session.DefeatedAmbushes.Contains(ambush.EncounterKey)) continue;
                treasureLabel.text += "\nPhục kích chưa hoàn thành";
                break;
            }
        }

        private void Update()
        {
            if (navigator.IsLoading)
            {
                interactionLabel.text = "Đang chuyển khu vực…";
                return;
            }

            UpdateTreasureProgress();

            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true ||
                           Gamepad.current?.buttonWest.wasPressedThisFrame == true;
            bool dead = !hp.IsAlive;
            skillsLabel.text = $"Q  Chém bóng {Cooldown(ShadowSkill.Slash)}  ·  E  Lướt bóng {Cooldown(ShadowSkill.Step)}\n" +
                $"R  Bùng nổ {Cooldown(ShadowSkill.Burst)}  ·  Nhát kiếm trúng {skills.ChargeCount}/{skills.RequiredHits}";

            resultPanel.style.display = dead || Complete && (finale == null || !finale.SuppressChapterResult)
                ? DisplayStyle.Flex : DisplayStyle.None;
            resultTitle.text = dead ? "KAEL ĐÃ GỤC NGÃ" : "HOÀN THÀNH CHƯƠNG";
            resultBody.text = dead
                ? (session.HasCheckpoint(scenePath) ? "[F / X] Trở về điểm hồi sinh" : "[F / X] Trở về lối vào")
                : victoryText;

            if (dead)
            {
                if (pressed)
                {
                    PlacePlayer(session.HasCheckpoint(scenePath) ? checkpointArrival : entry);
                    player.ResetPractice();
                    GetComponent<CombatHud>()?.ClearFeedback();
                }
                return;
            }

            if (finale != null && finale.Presenting) return;
            if (TryAutoDeparture()) return;
            if (scenePath == FoundationScenes.FallenVillage && GameplayAvailable)
                wolfSpawn.Track(player.transform);
            if (scenePath == FoundationScenes.WhisperingForest && GameplayAvailable)
                UpdateForestHunt();
            bool gatesLocked = finale != null && finale.GatesLocked;
            bool gate = !gatesLocked && Complete && Near(victoryGate, 3.1f);
            bool oldGate = !gatesLocked && legacyGate != null && Near(legacyGate, 2.5f);
            bool ward = Near(checkpoint, 2.4f);
            bool nearDiscovery = optionalDiscovery != null && Near(optionalDiscovery, 2.6f);
            Objective active = Complete ? null : objectives[current];
            Vector3 targetPosition = (Complete ? victoryGate : active.marker).position;
            Vector3 heading = targetPosition - player.transform.position;
            objectiveLabel.text = Complete ? $"{objectives.Length}/{objectives.Length} · Đã hoàn thành mọi mục tiêu\n{(heading.sqrMagnitude < 9f ? "Đã đến lối ra" : DistanceLabel(heading) + " đến lối ra")}" :
                $"{current + 1}/{objectives.Length} · {active.description}\n{DistanceLabel(heading)}";
            encounterLabel.text = scenePath == FoundationScenes.WhisperingForest
                ? ForestHuntReadout() : EnemyReadout(active);
            string interact = travelProblem;
            if (gatesLocked) interact = "The Abyssal Archmage · Đang giao chiến";
            else if (gate) interact ??= $"[F / X] {returnLabel}";
            else if (oldGate) interact ??= "[F / X] Về trung tâm Ashen Village";
            else if (ward) interact = Time.unscaledTime < wardMessageUntil ? "Đã thắp cột hộ mệnh và lưu điểm hồi sinh" : "[F / X] Nghỉ tại cột hộ mệnh";
            else if (nearDiscovery) interact = Time.unscaledTime < discoveryUntil ? discoveryText : "[F / X] Đọc dấu khắc trên ụ đá";
            else if (active != null && active.requiresInteraction && Near(active.marker, 2.7f)) interact = "[F / X] Xem xét dấu hiệu";
            else travelProblem = null;
            interactionLabel.text = interact ?? "Dấu vàng chỉ đường · dấu xanh chỉ cột hộ mệnh";

            if (pressed && (gate || oldGate))
            {
                string path = gate ? destination : legacyDestination;
                if (navigator.Load(path) == SceneLoadResult.Started) session.SetArrival(path, hp.Current);
                else travelProblem = "Lối này chưa mở.";
                return;
            }
            if (pressed && ward)
            {
                session.ActivateCheckpoint(scenePath);
                hp.ResetHealth();
                wardMessageUntil = Time.unscaledTime + 2.5f;
                return;
            }

            if (pressed && nearDiscovery)
            {
                discoveryUntil = Time.unscaledTime + 5f;
                return;
            }

            if (active == null) return;
            if (active.frostfirePursuit && !WasDefeated(active.enemies[0]))
            {
                if (!session.OwnsArtifact("frostfire-excalibur"))
                {
                    interactionLabel.text = "Hãy nhận Frostfire Excalibur trước.";
                    return;
                }
                if (!active.encounter.activeSelf && !TryReleaseWolf(active)) return;
            }
            if (!IsForestWave(active) && !active.frostfirePursuit && active.encounter != null &&
                !active.encounter.activeSelf)
            {
                foreach (HealthSystem enemy in active.enemies)
                {
                    if (WasDefeated(enemy)) continue;
                    if (!Near(enemy.transform, 3.3f)) continue;
                    interactionLabel.text = "Lùi khỏi dấu giao chiến.";
                    return;
                }
                active.encounter.SetActive(true);
            }
            bool satisfied = IsForestWave(active) ? ForestWaveDefeated(active) :
                active.enemies.Length > 0 ? EnemiesCleared(active) :
                Near(active.marker, active.requiresInteraction ? 2.7f : 4.5f) && (!active.requiresInteraction || pressed);
            if (!satisfied) return;
            current++;
            session.StoreMissionStage(scenePath, current);

        }

        private bool ForestWaveDefeated(Objective wave) => Array.TrueForAll(wave.enemies, WasDefeated);

        private void UpdateForestHunt()
        {
            if (missionOpponentKeys.Count == 0) return;
            wolfSpawn.Track(player.transform);
            while (forestWaveObjective < objectives.Length)
            {
                Objective wave = objectives[forestWaveObjective];
                if (IsForestWave(wave) && !ForestWaveDefeated(wave))
                {
                    if (Time.time >= nextForestSpawnProbe) TryReleaseForestEnemy(wave);
                    return;
                }

                forestWaveObjective++;
            }
        }

        private void TryReleaseForestEnemy(Objective wave)
        {
            foreach (HealthSystem enemy in wave.enemies)
            {
                if (enemy.gameObject.activeSelf || WasDefeated(enemy)) continue;
                nextForestSpawnProbe = Time.time + .6f;
                var agent = enemy.GetComponent<NavMeshAgent>();
                var body = enemy.GetComponent<CapsuleCollider>();
                float radius = Mathf.Max(agent.radius, body.radius);
                float height = Mathf.Max(agent.height, body.center.y + (body.direction == 1 ? body.height * .5f : body.radius));
                if (!forestClearance.TryGetValue(enemy, out var clearance))
                {
                    clearance = new AmbushClearance(radius, height);
                    forestClearance.Add(enemy, clearance);
                }

                if (!wolfSpawn.TryFind(player.transform, gameplayCamera, new Vector3(radius * 2f, height, radius * 2f),
                    agent, clearance, session, scenePath, 8f, point => ForestHuntOccupied(point, radius, height),
                    out Vector3 position)) return;

                bool recovering = session.TryTakeRecoveryHealth(missionOpponentKeys[enemy], out int previousHealth);
                Vector3 forward = Vector3.ProjectOnPlane(player.transform.position - position, Vector3.up);
                enemy.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
                wave.encounter.SetActive(true);
                enemy.gameObject.SetActive(true);
                if (recovering) enemy.ApplyDamage(enemy.Maximum - Mathf.Clamp(previousHealth, 1, enemy.Maximum));
                enemy.GetComponent<EnemyController>().BeginArtifactPursuit();
                return;
            }
        }

        private bool ForestHuntOccupied(Vector3 point, float radius, float height)
        {
            foreach (HealthSystem enemy in forestClearance.Keys)
            {
                if (!enemy.gameObject.activeInHierarchy || !enemy.IsAlive) continue;
                var agent = enemy.GetComponent<NavMeshAgent>();
                Vector3 offset = enemy.transform.position - point;
                if (offset.y >= height || offset.y <= -agent.height) continue;
                float separation = radius + agent.radius + .3f;
                if (Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude < separation * separation) return true;
            }
            return false;
        }

        private string ForestHuntReadout()
        {
            if (forestWaveObjective >= objectives.Length) return "";
            Objective wave = objectives[forestWaveObjective];
            if (!IsForestWave(wave)) return "";
            int remaining = 0;
            int active = 0;
            foreach (HealthSystem enemy in wave.enemies)
            {
                if (WasDefeated(enemy)) continue;
                remaining++;
                if (enemy.gameObject.activeInHierarchy && enemy.IsAlive) active++;
            }

            if (remaining == 0) return "";
            return active == 0 ? "Đang tìm vị trí địch tiếp cận an toàn…" :
                $"{active}/{remaining} địch của đợt đang truy đuổi";
        }

        private bool TryAutoDeparture()
        {
            if (scenePath != FoundationScenes.FallenVillage || session.AshenAutoTransitioned ||
                !GameplayAvailable || session.TreasureOpening || HasLivingAmbush ||
                session.TreasureProgress(scenePath) != (9, 9) ||
                !session.OwnsArtifact("frostfire-excalibur") || !session.OwnsArtifact("emerald-vow") ||
                (!Complete && (current != objectives.Length - 1 || objectives[current].marker != victoryGate)))
            {
                departureElapsed = 0f;
                return false;
            }

            resultPanel.style.display = DisplayStyle.Flex;
            resultTitle.text = "LEVEL COMPLETED";
            resultBody.text = "Đang chuẩn bị tiến vào Whispering Forest…";
            departureElapsed += Time.deltaTime;
            if (departureElapsed < 2.5f || player.State != CombatState.Ready) return true;
            if (Time.time < nextDepartureAttempt) return false;

            int arrivalHealth = hp.Current;
            if (navigator.Load(destination) != SceneLoadResult.Started)
            {
                nextDepartureAttempt = Time.time + 2f;
                interactionLabel.text = "Chưa thể chuyển khu vực. Đang thử lại…";
                return false;
            }

            session.SetArrival(destination, arrivalHealth);
            session.AshenAutoTransitioned = true;
            current = objectives.Length;
            session.StoreMissionStage(scenePath, current);
            return true;
        }

        private bool TryReleaseWolf(Objective active)
        {
            if (!GameplayAvailable || Time.time < nextWolfProbe) return false;
            nextWolfProbe = Time.time + .6f;
            HealthSystem wolf = active.enemies[0];
            var agent = wolf.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var body = wolf.GetComponent<CapsuleCollider>();
            float radius = Mathf.Max(agent.radius, body.radius);
            float height = Mathf.Max(agent.height, body.center.y + (body.direction == 1 ? body.height * .5f : body.radius));
            wolfClearance ??= new AmbushClearance(radius, height);
            if (!wolfSpawn.TryFind(player.transform, gameplayCamera, new Vector3(radius * 2f, height, radius * 2f),
                agent, wolfClearance, session, scenePath, 8f, null, out Vector3 point)) return false;

            Vector3 forward = Vector3.ProjectOnPlane(player.transform.position - point, Vector3.up);
            wolf.transform.SetPositionAndRotation(point, Quaternion.LookRotation(forward));
            active.encounter.SetActive(true);
            wolf.GetComponent<EnemyController>().BeginArtifactPursuit();
            return true;
        }

        private static string DistanceLabel(Vector3 offset)
        {
            string direction = Mathf.Abs(offset.x) > Mathf.Abs(offset.z)
                ? (offset.x > 0 ? "ĐÔNG" : "TÂY")
                : (offset.z > 0 ? "BẮC" : "NAM");
            return $"{Mathf.RoundToInt(new Vector2(offset.x, offset.z).magnitude)} m · {direction}";
        }

        private bool WasDefeated(HealthSystem enemy) =>
            missionOpponentKeys.TryGetValue(enemy, out string key) && session.IsMissionOpponentDefeated(key);

        private bool EnemiesCleared(Objective step)
        {
            foreach (HealthSystem enemy in step.enemies)
                if (enemy.IsAlive && !WasDefeated(enemy)) return false;
            return true;
        }

        private string EnemyReadout(Objective active)
        {
            string target = "";
            if (active == null || active.encounter == null || !active.encounter.activeSelf) return target;
            int alive = 0;
            float best = 10f * 10f;
            foreach (HealthSystem enemy in active.enemies)
            {
                if (!enemy.IsAlive || WasDefeated(enemy)) continue;
                alive++;
                float distance = (enemy.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = $" · {VietnameseHudText.Enemy(enemy.name)} {enemy.Current}/{enemy.Maximum} Máu";
            }
            return $"{alive}/{active.enemies.Length} địch còn lại{target}";
        }

        private string Cooldown(ShadowSkill skill)
        {
            float seconds = skills.Remaining(skill);
            return seconds > 0f ? $"{seconds:0.0}s" : "sẵn sàng";
        }

        private bool Near(Transform point, float distance) =>
            (player.transform.position - point.position).sqrMagnitude <= distance * distance;

        private void PlacePlayer(Transform point)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(point.position, point.rotation);
            controller.enabled = true;
        }

        private void BuildHud()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            bool lastOath = TryGetComponent<ShadowArena.Presentation.LastOathIntro>(out _);
            var mission = Panel(lastOath);
            if (lastOath) mission.AddToClassList("oath-mission-hud");
            mission.style.top = 22;
            mission.style.right = 22;
            mission.style.width = 355;
            var title = Text(missionTitle, "mission-title");
            title.style.fontSize = 19;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            mission.Add(title);
            objectiveLabel = Text("", "mission-objective");
            mission.Add(objectiveLabel);
            encounterLabel = Text("", "mission-encounter");
            mission.Add(encounterLabel);
            if (scenePath == FoundationScenes.FallenVillage || scenePath == FoundationScenes.WhisperingForest)
            {
                treasureLabel = Text("", "mission-treasure-progress");
                treasureLabel.style.color = new Color(1f, .79f, .42f);
                mission.Add(treasureLabel);
                UpdateTreasureProgress();
            }
            interactionLabel = Text("", "mission-interaction");
            interactionLabel.style.color = new Color(.46f, 1f, .81f);
            mission.Add(interactionLabel);
            root.Add(mission);

            var weapon = Panel(lastOath);
            weapon.style.right = 22;
            weapon.style.bottom = 22;
            weapon.style.maxWidth = 350;
            skillsLabel = Text("", "mission-skills");
            skillsLabel.style.color = new Color(.80f, .66f, 1f);
            weapon.Add(skillsLabel);
            root.Add(weapon);

            resultPanel = Panel(lastOath);
            resultPanel.name = "mission-result";
            resultPanel.style.alignSelf = Align.Center;
            resultPanel.style.top = Length.Percent(25f);
            resultPanel.style.width = 400;
            resultPanel.style.display = DisplayStyle.None;
            resultTitle = Text("", "mission-result-title");
            resultTitle.style.fontSize = 25;
            resultTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            resultTitle.style.color = new Color(1f, .79f, .42f);
            resultPanel.Add(resultTitle);
            resultBody = Text("", "mission-result-body");
            resultPanel.Add(resultBody);
            root.Add(resultPanel);
        }

        private static VisualElement Panel(bool lastOath)
        {
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.position = Position.Absolute;
            panel.style.maxWidth = Length.Percent(90f);
            panel.style.backgroundColor = lastOath ? new Color(.08f, .062f, .067f, .95f) :
                new Color(.035f, .065f, .083f, .96f);
            panel.style.color = new Color(.92f, .94f, .91f);
            panel.style.paddingLeft = panel.style.paddingRight = 13;
            panel.style.paddingTop = panel.style.paddingBottom = 10;
            return panel;
        }

        private static Label Text(string contents, string id)
        {
            var text = new Label(contents) { name = id, pickingMode = PickingMode.Ignore };
            text.style.whiteSpace = WhiteSpace.Normal;
            return text;
        }
    }
}
