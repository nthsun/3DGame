using System.Collections.Generic;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.Presentation;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ShadowArena.Boss
{
    [DisallowMultipleComponent]
    public sealed class BossAmbush : MonoBehaviour
    {
        private const int MaximumLivingBosses = 3;
        private const float CapacityWait = 7f;
        private static readonly Dictionary<Scene, SceneAmbushes> ActiveBosses = new();

        private sealed class SceneAmbushes
        {
            internal readonly List<BossAmbush> Directors = new(MaximumLivingBosses);
            internal readonly List<BossAmbush> Ready = new(MaximumLivingBosses);
            internal WorldTravelState.AmbushSequence Sequence;
            internal int UpdatedFrame = -1;
            internal float NextSpawn;
            internal bool HasSpawned;
            internal readonly NavMeshSpawnSearch Search = new();
        }

        private readonly struct SpawnSpace
        {
            internal readonly Vector3 Position;
            internal readonly float Radius;
            internal readonly float Height;

            internal SpawnSpace(Vector3 position, NavMeshAgent agent)
            {
                Position = position;
                Radius = agent.radius;
                Height = agent.height;
            }

            internal bool Overlaps(SpawnSpace other)
            {
                if (Position.y >= other.Position.y + other.Height ||
                    other.Position.y >= Position.y + Height) return false;
                float separation = Radius + other.Radius + .30f;
                return Vector3.ProjectOnPlane(Position - other.Position, Vector3.up).sqrMagnitude <
                    separation * separation;
            }
        }

        [SerializeField] private string encounterId;
        [SerializeField] private string requiredArtifact;
        [SerializeField] private PlayerCombatController player;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private AmbushBoss bossPrefab;
        [SerializeField] private AmbushBoss[] preferredBosses;
        [SerializeField] private HealingCrystalPickup healingCrystalPrefab;
        [SerializeField] private LegendaryTreasureChest treasurePrefab;
        [SerializeField] private string treasureArtifactId;
        [SerializeField] private LevelMission mission;
        [SerializeField, Min(0)] private int minimumCompletedObjectives;
        [SerializeField] private Transform encounterCenter;
        [SerializeField] private Transform[] spawnCandidates;
        [SerializeField, Min(1f)] private float encounterRadius = 8f;
        [SerializeField, Min(1f)] private float minimumSpawnDistance = 8f;
        [SerializeField, Min(.1f)] private float arrivalDelay = 1.5f;
        [SerializeField, Min(.25f)] private float retryInterval = 1.1f;

        private HealthSystem playerHealth;
        private WebcamCombatControl webcam;
        private readonly List<SpawnTemplate> spawnTemplates = new();

        private readonly struct SpawnTemplate
        {
            internal readonly AmbushBoss Prefab;
            internal readonly NavMeshAgent Agent;
            internal readonly AmbushClearance Clearance;

            internal SpawnTemplate(AmbushBoss prefab, NavMeshAgent agent)
            {
                Prefab = prefab;
                Agent = agent;
                Clearance = new AmbushClearance(agent.radius, agent.height);
            }
        }

        private NavMeshPath route;
        private Scene encounterScene;
        private SceneAmbushes registry;
        private SpawnSpace? reservation;
        private NavMeshAgent spawnedAgent;
        private WorldTravelState.AmbushVisit visit;
        private bool ownedInstance;
        private int pursuitLane;
        private string sessionKey;
        private AmbushBoss spawnedBoss;
        private HealthSystem spawnedHealth;
        private float eligibleSince = -1f;
        private float firstSpawnDelay;
        private bool nearTrigger;
        private float nextProbe;
        private float nextCrystalProbe;
        private HealingCrystalPickup liveCrystal;
        private LegendaryTreasureChest liveTreasure;
        private float nextTreasureProbe;
        private bool TreasureEnabled => treasurePrefab != null && !string.IsNullOrWhiteSpace(treasureArtifactId) &&
            (encounterScene.path == FoundationScenes.FallenVillage || encounterScene.path == FoundationScenes.WhisperingForest);

        internal string EncounterKey
        {
            get
            {
                string id = string.IsNullOrWhiteSpace(encounterId) ? bossPrefab?.name : encounterId;
                return string.IsNullOrWhiteSpace(id) ? null : gameObject.scene.path + "/" + id;
            }
        }

        internal Transform EncounterCenter => encounterCenter;

        internal bool ArtifactGateOpen(WorldTravelState travel) =>
            string.IsNullOrEmpty(requiredArtifact) || travel.OwnsArtifact(requiredArtifact);

        private bool Living => spawnedBoss != null && spawnedHealth != null && spawnedHealth.IsAlive;

        internal bool HasLivingAmbush
        {
            get
            {
                if (registry != null)
                    foreach (BossAmbush director in registry.Directors)
                        if (director.Living) return true;
                return false;
            }
        }
        private bool HealingEnabled => healingCrystalPrefab != null &&
            (encounterScene.path == FoundationScenes.FallenVillage || encounterScene.path == FoundationScenes.WhisperingForest);

        private void Awake()
        {
            route = new NavMeshPath();
            encounterScene = gameObject.scene;
            sessionKey = EncounterKey;
            if (encounterScene.path != FoundationScenes.FallenVillage &&
                encounterScene.path != FoundationScenes.WhisperingForest)
            {
                enabled = false;
                return;
            }
            if (!ActiveBosses.TryGetValue(encounterScene, out registry))
            {
                registry = new SceneAmbushes();
                ActiveBosses.Add(encounterScene, registry);
            }
            registry.Directors.Add(this);
            playerHealth = player.GetComponent<HealthSystem>();
            webcam = player.GetComponent<WebcamCombatControl>();
            if (preferredBosses == null || preferredBosses.Length == 0)
            {
                AddSpawnTemplate(bossPrefab);
                return;
            }

            foreach (AmbushBoss prefab in preferredBosses)
                AddSpawnTemplate(prefab);
        }

        private void AddSpawnTemplate(AmbushBoss prefab)
        {
            if (prefab != null && prefab.TryGetComponent(out NavMeshAgent agent))
                spawnTemplates.Add(new SpawnTemplate(prefab, agent));
        }

        private bool GameplayAvailable => player != null && player.isActiveAndEnabled && playerHealth.IsAlive &&
            (webcam == null || !webcam.SettingsOpen) && !LegendaryArtifactCinematic.Locks(encounterScene);

        private void LateUpdate()
        {
            UpdateCrystalReward();
            UpdateTreasureReward();
            var navigator = GameBootstrap.SceneNavigator;
            if (Time.timeScale <= 0f || navigator.IsLoading || !encounterScene.isLoaded ||
                !GameplayAvailable || registry.UpdatedFrame == Time.frameCount) return;

            registry.UpdatedFrame = Time.frameCount;
            UpdateSpawnQueue(navigator.WorldTravel);
        }

        private void UpdateSpawnQueue(WorldTravelState travel)
        {
            var sequence = travel.GetAmbushSequence(encounterScene.path);
            if (registry.Sequence != sequence)
            {
                registry.Sequence = sequence;
                registry.NextSpawn = sequence.Elapsed;
                registry.HasSpawned = false;
                foreach (BossAmbush director in registry.Directors)
                {
                    director.eligibleSince = -1f;
                    director.nextProbe = 0f;
                }
            }

            registry.Search.Track(player.transform);
            sequence.Elapsed += Time.deltaTime;
            float now = sequence.Elapsed;
            int occupied = 0;
            registry.Ready.Clear();
            foreach (BossAmbush director in registry.Directors)
            {
                if (director.Living || director.reservation.HasValue) occupied++;
                if (director.CheckQueue(travel, sequence, now)) registry.Ready.Add(director);
            }
            if (registry.Ready.Count == 0) return;

            registry.Ready.Sort(CompareQueue);
            if (occupied >= sequence.Capacity)
            {
                if (sequence.Capacity == MaximumLivingBosses) return;
                BossAmbush oldest = registry.Ready[0];
                oldest.visit.BlockedFor += Time.deltaTime;
                if (oldest.visit.BlockedFor < CapacityWait) return;
                oldest.visit.BlockedFor = 0f;
                sequence.Capacity++;
            }
            if (now < registry.NextSpawn) return;

            foreach (BossAmbush director in registry.Ready)
            {
                if (now < director.nextProbe) continue;
                director.nextProbe = now + Mathf.Min(.65f, director.retryInterval);
                if (!director.TrySpawnQueued()) continue;
                director.visit.BlockedFor = 0f;
                registry.HasSpawned = true;
                registry.NextSpawn = now + sequence.SpawnSpacing();
                return;
            }
        }

        private static int CompareQueue(BossAmbush left, BossAmbush right)
        {
            int age = left.visit.QueuedAt.CompareTo(right.visit.QueuedAt);
            if (age != 0) return age;
            if (left.nearTrigger != right.nearTrigger) return left.nearTrigger ? -1 : 1;
            return left.visit.TieBreak.CompareTo(right.visit.TieBreak);
        }

        private bool CheckQueue(WorldTravelState travel, WorldTravelState.AmbushSequence sequence, float now)
        {
            if (!isActiveAndEnabled || !GameplayAvailable || sessionKey == null || spawnTemplates.Count == 0 ||
                travel.DefeatedAmbushes.Contains(sessionKey) || spawnedBoss != null || reservation.HasValue) return false;

            foreach (BossAmbush other in registry.Directors)
                if (other != this && other.sessionKey == sessionKey &&
                    (other.spawnedBoss != null || other.reservation.HasValue)) return false;

            if (ownedInstance)
            {
                if (spawnedHealth != null) spawnedHealth.Changed -= RecordDefeat;
                spawnedHealth = null;
                spawnedAgent = null;
                ownedInstance = false;
                nextProbe = now + retryInterval;
            }

            nearTrigger = (player.transform.position - encounterCenter.position).sqrMagnitude <= encounterRadius * encounterRadius;
            if (!ArtifactGateOpen(travel) ||
                mission != null && mission.CompletedObjectives < minimumCompletedObjectives) return false;

            sequence.Visit(sessionKey);
            visit = sequence.Visits[sessionKey];
            if (eligibleSince < 0f)
            {
                eligibleSince = now;
                firstSpawnDelay = sequence.ArrivalGrace();
                if (encounterScene.path == FoundationScenes.WhisperingForest) firstSpawnDelay -= .5f;
            }
            // A restored queue skips the per-director wait, but still honors the first spawn grace.
            if (now < eligibleSince + (!registry.HasSpawned ? firstSpawnDelay : visit.QueuedAt < 0f ? arrivalDelay : 0f))
                return false;
            if (visit.QueuedAt < 0f) visit.QueuedAt = now;
            return true;
        }

        private bool TrySpawnQueued()
        {
            var travel = GameBootstrap.SceneNavigator.WorldTravel;
            foreach (SpawnTemplate template in spawnTemplates)
            {
                var agent = template.Agent;
                if (!registry.Search.TryFind(player.transform, gameplayCamera, template.Prefab.VisibilitySize, agent,
                    template.Clearance, travel, encounterScene.path, minimumSpawnDistance,
                    point => Occupied(new SpawnSpace(point, agent)), out Vector3 point, spawnCandidates)) continue;

                reservation = new SpawnSpace(point, agent);
                try
                {
                    Vector3 heading = Vector3.ProjectOnPlane(player.transform.position - point, Vector3.up);
                    AmbushBoss boss = Instantiate(template.Prefab, point, Quaternion.LookRotation(heading), transform);
                    if (!string.IsNullOrWhiteSpace(encounterId)) boss.name = boss.DisplayName;
                    spawnedBoss = boss;
                    spawnedHealth = boss.GetComponent<HealthSystem>();
                    spawnedAgent = boss.GetComponent<NavMeshAgent>();
                    if (travel.TryTakeRecoveryHealth(sessionKey, out int health))
                        spawnedHealth.ApplyDamage(spawnedHealth.Maximum - Mathf.Clamp(health, 1, spawnedHealth.Maximum));
                    spawnedHealth.Changed += RecordDefeat;
                    ownedInstance = true;
                    pursuitLane = GetPursuitLane();
                    boss.ConfigurePursuit(this, pursuitLane, gameplayCamera);
                    return true;
                }
                finally
                {
                    reservation = null;
                }
            }
            return false;
        }

        internal void RecoverLiving(AmbushBoss boss)
        {
            if (boss != spawnedBoss || !Living) return;
            GameBootstrap.SceneNavigator.WorldTravel.RememberRecoveryHealth(sessionKey, spawnedHealth.Current);
            boss.gameObject.SetActive(false);
            Destroy(boss.gameObject);
        }

        private bool Occupied(SpawnSpace space)
        {
            foreach (BossAmbush director in registry.Directors)
            {
                if (director.reservation is SpawnSpace reserved && space.Overlaps(reserved)) return true;
                if (director.Living && space.Overlaps(new SpawnSpace(director.spawnedBoss.transform.position,
                        director.spawnedAgent))) return true;
            }
            return false;
        }

        internal bool HasBossTraffic(Vector3 from, Vector3 to, float padding, bool convergingOnly)
        {
            foreach (BossAmbush other in registry.Directors)
            {
                if (other == this || !other.Living) continue;
                Vector3 offset = other.spawnedBoss.transform.position - to;
                if (offset.y >= spawnedAgent.height || offset.y <= -other.spawnedAgent.height) continue;
                float spacing = spawnedAgent.radius + other.spawnedAgent.radius + padding;
                float distance = Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude;
                if (distance >= spacing * spacing) continue;
                if (!convergingOnly || distance < Vector3.ProjectOnPlane(
                    other.spawnedBoss.transform.position - from, Vector3.up).sqrMagnitude)
                    return true;
            }
            return false;
        }

        private int GetPursuitLane()
        {
            int lane = 0;
            foreach (BossAmbush director in registry.Directors)
                if (string.CompareOrdinal(director.sessionKey, sessionKey) > 0) lane++;
            return lane % MaximumLivingBosses;
        }

        private void RecordDefeat()
        {
            var navigator = GameBootstrap.SceneNavigator;
            if (spawnedHealth == null || spawnedHealth.IsAlive || !spawnedHealth.gameObject.activeInHierarchy ||
                navigator.IsLoading || !encounterScene.isLoaded) return;

            var travel = navigator.WorldTravel;
            if (!travel.DefeatedAmbushes.Add(sessionKey)) return;
            Vector3 defeatPosition = spawnedHealth.transform.position;
            if (HealingEnabled) travel.RememberCrystal(sessionKey, defeatPosition);
            if (TreasureEnabled) travel.RememberTreasure(sessionKey, treasureArtifactId, defeatPosition);
        }

        private void UpdateCrystalReward()
        {
            if (sessionKey == null || !HealingEnabled || liveCrystal != null || Time.time < nextCrystalProbe ||
                Time.timeScale <= 0f || GameBootstrap.SceneNavigator.IsLoading ||
                !GameBootstrap.SceneNavigator.WorldTravel.TryGetCrystal(sessionKey, out var reward) ||
                reward.Collected) return;

            if (!reward.Placed)
            {
                nextCrystalProbe = Time.time + 1f;
                if (!TryPlaceCrystal(reward.Position, playerHealth, player.transform.position, route,
                    encounterScene.path, out var position)) return;

                reward.Position = position;
                reward.Placed = true;
            }

            liveCrystal = Instantiate(healingCrystalPrefab, reward.Position, Quaternion.identity, transform);
            liveCrystal.Initialize(player, playerHealth, webcam, reward);
        }

        internal static bool TryPlaceCrystal(Vector3 deathPosition, HealthSystem health, Vector3 playerPosition,
            NavMeshPath route, string scenePath, out Vector3 position)
        {
            position = default;
            if (!health.IsAlive ||
                !NavMesh.SamplePosition(playerPosition, out var playerPoint, .9f, NavMesh.AllAreas))
                return false;

            if (TryCrystalFloor(deathPosition, playerPoint.position, route, scenePath, out position)) return true;

            // Keep the death position as the search origin even if the first attempt is obstructed.
            for (int ring = 1; ring <= 6; ring++)
            {
                for (int sector = 0; sector < 8; sector++)
                {
                    float angle = sector * (Mathf.PI / 4f);
                    var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (.65f * ring);
                    if (TryCrystalFloor(deathPosition + offset, playerPoint.position, route, scenePath, out position)) return true;
                }
            }
            return false;
        }

        private static bool TryCrystalFloor(Vector3 candidate, Vector3 playerPoint, NavMeshPath route,
            string scenePath, out Vector3 position)
        {
            position = default;
            if (!NavMesh.SamplePosition(candidate, out var navPoint, .75f, NavMesh.AllAreas) ||
                !Physics.Raycast(navPoint.position + Vector3.up * .65f, Vector3.down, out var floor,
                    1.3f, ~0, QueryTriggerInteraction.Ignore) ||
                floor.normal.y < .72f || Mathf.Abs(floor.point.y - navPoint.position.y) > .22f ||
                floor.collider.GetComponentInParent<Damageable>() != null ||
                Physics.CheckCapsule(floor.point + Vector3.up * .24f, floor.point + Vector3.up * .48f,
                    .19f, ~0, QueryTriggerInteraction.Ignore)) return false;

            if (!NavMesh.CalculatePath(playerPoint, navPoint.position, NavMesh.AllAreas, route) ||
                route.status != NavMeshPathStatus.PathComplete) return false;

            position = floor.point + Vector3.up * .008f;
            var travel = GameBootstrap.SceneNavigator.WorldTravel;
            return !travel.NearPlacedCrystal(scenePath, position, .55f) &&
                !travel.NearPlacedTreasure(scenePath, position, 1.3f);
        }

        private void UpdateTreasureReward()
        {
            if (!TreasureEnabled || liveTreasure != null || !player.isActiveAndEnabled || Time.timeScale <= 0f ||
                Time.time < nextTreasureProbe || GameBootstrap.SceneNavigator.IsLoading) return;

            var travel = GameBootstrap.SceneNavigator.WorldTravel;
            if (sessionKey == null || !travel.TryGetTreasure(sessionKey, out var reward) ||
                reward.State == WorldTravelState.TreasureState.Collected) return;
            bool placedNow = reward.State == WorldTravelState.TreasureState.PendingPlacement;
            if (placedNow)
            {
                nextTreasureProbe = Time.time + 1f;
                if (!playerHealth.IsAlive || (HealingEnabled &&
                    (!travel.TryGetCrystal(sessionKey, out var crystal) || !crystal.Placed))) return;
                if (!TryPlaceTreasure(travel, reward, out var position, out var rotation)) return;

                reward.Position = position;
                reward.Rotation = rotation;
                reward.State = WorldTravelState.TreasureState.Summoning;
            }

            liveTreasure = Instantiate(treasurePrefab, reward.Position, reward.Rotation, transform);
            liveTreasure.Initialize(this, player, playerHealth, webcam, gameplayCamera, reward, placedNow);
        }

        private bool TryPlaceTreasure(WorldTravelState travel, WorldTravelState.TreasureReward reward,
            out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (!NavMesh.SamplePosition(player.transform.position, out var origin, .9f, NavMesh.AllAreas)) return false;
            bool hasCrystal = travel.TryGetCrystal(sessionKey, out var crystal);
            Vector3 direction = Vector3.ProjectOnPlane(origin.position - reward.DefeatPosition, Vector3.up);
            float startAngle = direction.sqrMagnitude > .01f ? Mathf.Atan2(direction.x, direction.z) : 0f;

            for (int ring = 0; ring < 5; ring++)
            {
                for (int sector = 0; sector < 8; sector++)
                {
                    float angle = startAngle + sector * (Mathf.PI / 4f);
                    Vector3 offset = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (1.9f + .65f * ring);
                    Vector3 candidate = reward.DefeatPosition + offset;
                    if (!NavMesh.SamplePosition(candidate, out var navPoint, .6f, NavMesh.AllAreas) ||
                        Vector3.ProjectOnPlane(navPoint.position - reward.DefeatPosition, Vector3.up).sqrMagnitude < 1.75f * 1.75f ||
                        (hasCrystal && Vector3.ProjectOnPlane(navPoint.position - crystal.Position, Vector3.up).sqrMagnitude < 1.3f * 1.3f) ||
                        travel.NearPlacedTreasure(encounterScene.path, navPoint.position, 1.65f) ||
                        travel.NearPlacedCrystal(encounterScene.path, navPoint.position, 1.3f)) continue;

                    rotation = Quaternion.LookRotation(offset.normalized) * Quaternion.Euler(0f, -90f, 0f);
                    if (!TryTreasureFloor(navPoint.position, rotation, out position)) continue;
                    Vector3 interactionPoint = position + rotation * (Vector3.right * .90f);
                    if (!NavMesh.SamplePosition(interactionPoint, out var access, .45f, NavMesh.AllAreas) ||
                        !NavMesh.CalculatePath(origin.position, access.position, NavMesh.AllAreas, route) ||
                        route.status != NavMeshPathStatus.PathComplete ||
                        Physics.Linecast(access.position + Vector3.up * .65f, position + Vector3.up * .4f,
                            ~0, QueryTriggerInteraction.Ignore)) continue;
                    return true;
                }
            }
            return false;
        }

        private static bool TryTreasureFloor(Vector3 navPoint, Quaternion rotation, out Vector3 position)
        {
            position = default;
            if (!TreasureGround(navPoint, out var center) || Mathf.Abs(center - navPoint.y) > .22f) return false;
            float baseHeight = center;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 corner = navPoint + rotation * new Vector3(side * .37f, 0f, end * .65f);
                    if (!TreasureGround(corner, out var floor) || Mathf.Abs(floor - center) > .09f) return false;
                    baseHeight = Mathf.Max(baseHeight, floor);
                }
            }

            position = new Vector3(navPoint.x, baseHeight + .008f, navPoint.z);
            // Reserve the volume swept by the raised lid in addition to the closed chest footprint.
            return !Physics.CheckBox(position + Vector3.up * .66f, new Vector3(.57f, .57f, .72f),
                rotation, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool TreasureGround(Vector3 near, out float height)
        {
            height = default;
            if (!Physics.Raycast(near + Vector3.up * .55f, Vector3.down, out var floor,
                1.1f, ~0, QueryTriggerInteraction.Ignore) || floor.normal.y < .90f ||
                floor.collider.GetComponentInParent<Damageable>() != null) return false;
            height = floor.point.y;
            return true;
        }

        private void OnDestroy()
        {
            if (spawnedHealth != null) spawnedHealth.Changed -= RecordDefeat;
            if (registry == null) return;
            registry.Directors.Remove(this);
            if (registry.Directors.Count == 0) ActiveBosses.Remove(encounterScene);
        }
    }
}
