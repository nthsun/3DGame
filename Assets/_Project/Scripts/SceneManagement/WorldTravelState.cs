using System.Collections.Generic;
using UnityEngine;

namespace ShadowArena.SceneManagement
{
    internal sealed class WorldTravelState
    {
        private readonly Dictionary<string, int> missions = new();
        private readonly HashSet<string> checkpoints = new();
        private readonly Dictionary<string, AmbushSequence> ambushSequences = new();
        internal HashSet<string> DefeatedAmbushes { get; } = new();
        private readonly Dictionary<string, CrystalReward> crystalRewards = new();
        private readonly Dictionary<string, TreasureReward> treasureRewards = new();
        private readonly Dictionary<string, HashSet<string>> requiredOpponents = new();
        private readonly HashSet<string> defeatedMissionOpponents = new();
        private readonly HashSet<string> announcedSeals = new();
        private readonly HashSet<string> ownedArtifacts = new();
        private TreasureReward openingTreasure;
        internal bool TreasureOpening => openingTreasure != null;
        internal bool AshenAutoTransitioned { get; set; }
        private readonly Dictionary<string, int> recoveryHealth = new();

        internal void RememberRecoveryHealth(string key, int health) => recoveryHealth[key] = health;
        internal bool TryTakeRecoveryHealth(string key, out int health) => recoveryHealth.Remove(key, out health);

        private static readonly string[] FrostfireRoster =
        {
            "mission/gate-scout-01", "mission/gate-scout-02", "mission/yard-goblin",
            "mission/district-skeleton", "mission/yard-skeleton", "mission/district-wolf",
            "Skell_Warrior_Ambush"
        };
        private static readonly string[] ShardpiercerRoster =
        {
            "mission/entrance-scout", "mission/trail-goblin", "mission/arena-goblin",
            "mission/trail-wolf", "mission/grove-wolf", "mission/arena-wolf",
            "mission/grove-skeleton", "mission/arena-skeleton", "WereWolf", "Minotaur_Ambush"
        };
        private (string Scene, int Health, bool AtCheckpoint)? arrival;

        internal sealed class AmbushVisit
        {
            internal float QueuedAt = -1f;
            internal float BlockedFor;
            internal readonly int TieBreak;

            internal AmbushVisit(int tieBreak) => TieBreak = tieBreak;
        }

        internal sealed class AmbushSequence
        {
            private readonly System.Random random;
            internal readonly Dictionary<string, AmbushVisit> Visits = new();
            internal int Capacity;
            internal float Elapsed;

            internal AmbushSequence(int seed)
            {
                random = new System.Random(seed);
                int roll = random.Next(100);
                Capacity = roll < 50 ? 1 : roll < 85 ? 2 : 3;
            }

            internal void Visit(string key)
            {
                if (!Visits.ContainsKey(key)) Visits.Add(key, new AmbushVisit(random.Next()));
            }

            internal float SpawnSpacing() => 1f + (float)random.NextDouble();
            internal float ArrivalGrace() => 1.5f + (float)random.NextDouble();
        }

        internal AmbushSequence GetAmbushSequence(string scene)
        {
            if (!ambushSequences.TryGetValue(scene, out var sequence))
            {
                sequence = new AmbushSequence(System.Guid.NewGuid().GetHashCode());
                ambushSequences.Add(scene, sequence);
            }
            return sequence;
        }

        internal sealed class CrystalReward
        {
            internal Vector3 Position;
            internal bool Placed;
            internal bool Collected;
            internal bool Invalidated;
        }

        internal enum TreasureState { PendingPlacement, Summoning, Locked, Available, Opening, Collected }

        internal sealed class TreasureReward
        {
            internal readonly string ArtifactId;
            internal readonly Vector3 DefeatPosition;
            internal Vector3 Position;
            internal Quaternion Rotation;
            internal TreasureState State;
            internal bool LidOpened;
            internal bool Invalidated;

            internal TreasureReward(string artifactId, Vector3 defeatPosition)
            {
                ArtifactId = artifactId;
                DefeatPosition = defeatPosition;
            }
        }

        internal void RegisterTreasureSeal(string scene, HashSet<string> roster)
        {
            if (roster == null) requiredOpponents.Remove(scene);
            else requiredOpponents[scene] = roster;
        }

        internal void RecordMissionDefeat(string scene, string key)
        {
            if (requiredOpponents.TryGetValue(scene, out var roster) && roster.Contains(key))
                defeatedMissionOpponents.Add(key);
        }

        internal bool IsMissionOpponentDefeated(string key) => defeatedMissionOpponents.Contains(key);

        internal (int Defeated, int Total) TreasureProgress(string scene)
        {
            if (!requiredOpponents.TryGetValue(scene, out var roster)) return default;
            int defeated = 0;
            foreach (string key in roster)
                if (DefeatedAmbushes.Contains(key) || defeatedMissionOpponents.Contains(key)) defeated++;
            return (defeated, roster.Count);
        }

        internal bool IsTreasureUnsealed(string scene)
        {
            var (defeated, total) = TreasureProgress(scene);
            return total > 0 && defeated == total;
        }

        internal (int Defeated, int Total) ArtifactProgress(string scene, string artifact)
        {
            if (!requiredOpponents.TryGetValue(scene, out var roster)) return default;
            if (scene == Settings.FoundationScenes.FallenVillage && artifact == "emerald-vow")
                return roster.Count == 9 && roster.Contains(scene + "/Orc") ? TreasureProgress(scene) : default;

            string[] stage = scene == Settings.FoundationScenes.FallenVillage && artifact == "frostfire-excalibur"
                ? FrostfireRoster : scene == Settings.FoundationScenes.WhisperingForest && artifact == "shardpiercer"
                    ? ShardpiercerRoster : null;
            if (stage == null || roster.Count != (stage == FrostfireRoster ? 9 : 11)) return default;
            int defeated = 0;
            foreach (string id in stage)
            {
                string key = scene + "/" + id;
                if (!roster.Contains(key)) return default;
                if (DefeatedAmbushes.Contains(key) || defeatedMissionOpponents.Contains(key)) defeated++;
            }
            return (defeated, stage.Length);
        }

        internal bool IsTreasureUnsealed(string scene, string artifact)
        {
            var (defeated, total) = ArtifactProgress(scene, artifact);
            return total > 0 && defeated == total;
        }

        internal bool TryAnnounceTreasureUnlock(string scene, string artifact) =>
            IsTreasureUnsealed(scene, artifact) && announcedSeals.Add(scene + "/" + artifact);

        internal bool FinaleCompleted { get; private set; }
        internal int FinaleArtifacts => (OwnsArtifact("frostfire-excalibur") ? 1 : 0) +
            (OwnsArtifact("emerald-vow") ? 1 : 0) + (OwnsArtifact("shardpiercer") ? 1 : 0);

        internal bool FinaleUnlocked =>
            TreasureProgress(Settings.FoundationScenes.FallenVillage) == (9, 9) &&
            TreasureProgress(Settings.FoundationScenes.WhisperingForest) == (11, 11) &&
            FinaleArtifacts == 3 && openingTreasure == null;

        internal bool CompleteFinale()
        {
            if (FinaleCompleted || !FinaleUnlocked) return false;
            FinaleCompleted = true;
            return true;
        }

        internal bool OwnsArtifact(string id) => ownedArtifacts.Contains(id);
        internal string SelectedArtifactId { get; private set; }

        internal bool TrySelectOwnedArtifact(string id)
        {
            if (!OwnsArtifact(id)) return false;
            SelectedArtifactId = id;
            return true;
        }

        internal bool TryBeginTreasure(string scene, string key, TreasureReward reward)
        {
            if (openingTreasure != null || reward.Invalidated || reward.State != TreasureState.Available ||
                OwnsArtifact(reward.ArtifactId) || !IsTreasureUnsealed(scene, reward.ArtifactId) ||
                !key.StartsWith(scene + "/", System.StringComparison.Ordinal) ||
                !treasureRewards.TryGetValue(key, out var stored) || stored != reward) return false;

            openingTreasure = reward;
            reward.State = TreasureState.Opening;
            return true;
        }

        internal bool TryCollectTreasure(string scene, string key, TreasureReward reward, string artifactId)
        {
            if (openingTreasure != reward || reward.Invalidated || reward.State != TreasureState.Opening ||
                reward.ArtifactId != artifactId || !IsTreasureUnsealed(scene, reward.ArtifactId) ||
                !key.StartsWith(scene + "/", System.StringComparison.Ordinal) ||
                !treasureRewards.TryGetValue(key, out var stored) || stored != reward ||
                !ownedArtifacts.Add(artifactId)) return false;

            if (ownedArtifacts.Count == 1) SelectedArtifactId = artifactId;
            reward.State = TreasureState.Collected;
            openingTreasure = null;
            return true;
        }

        internal void CancelTreasure(string scene, TreasureReward reward)
        {
            if (reward == null || openingTreasure != reward) return;
            openingTreasure = null;
            reward.State = IsTreasureUnsealed(scene, reward.ArtifactId) ? TreasureState.Available : TreasureState.Locked;
        }

        internal void RememberTreasure(string encounterKey, string artifactId, Vector3 defeatPosition) =>
            treasureRewards.TryAdd(encounterKey, new TreasureReward(artifactId, defeatPosition));

        internal bool TryGetTreasure(string encounterKey, out TreasureReward reward) =>
            treasureRewards.TryGetValue(encounterKey, out reward);

        internal bool NearPlacedTreasure(string scenePath, Vector3 position, float distance)
        {
            foreach (var pair in treasureRewards)
            {
                var reward = pair.Value;
                if (reward.State != TreasureState.PendingPlacement && reward.State != TreasureState.Collected &&
                    pair.Key.StartsWith(scenePath + "/", System.StringComparison.Ordinal) &&
                    Vector3.ProjectOnPlane(reward.Position - position, Vector3.up).sqrMagnitude < distance * distance)
                    return true;
            }
            return false;
        }

        internal bool NearPlacedCrystal(string scenePath, Vector3 position, float distance)
        {
            foreach (var pair in crystalRewards)
            {
                var reward = pair.Value;
                if (reward.Placed && !reward.Collected &&
                    pair.Key.StartsWith(scenePath + "/", System.StringComparison.Ordinal) &&
                    Mathf.Abs(reward.Position.y - position.y) < 1f &&
                    Vector3.ProjectOnPlane(reward.Position - position, Vector3.up).sqrMagnitude < distance * distance)
                    return true;
            }
            return false;
        }

        internal void RememberCrystal(string encounterKey, Vector3 position) =>
            crystalRewards.TryAdd(encounterKey, new CrystalReward { Position = position });

        internal bool TryGetCrystal(string encounterKey, out CrystalReward reward) =>
            crystalRewards.TryGetValue(encounterKey, out reward);

        public bool HasCheckpoint(string scene) => checkpoints.Contains(scene);
        public void ActivateCheckpoint(string scene) => checkpoints.Add(scene);
        public void SetArrival(string scene, int health, bool atCheckpoint = false) =>
            arrival = (scene, health, atCheckpoint);

        internal bool HasArrivalFor(string scene) => arrival.HasValue && arrival.Value.Scene == scene;

        public bool TryTakeArrival(string scene, out int health, out bool atCheckpoint)
        {
            health = 0;
            atCheckpoint = false;
            if (!HasArrivalFor(scene)) return false;
            (_, health, atCheckpoint) = arrival.Value;
            arrival = null;
            return true;
        }

        public int MissionStage(string scene) => missions.TryGetValue(scene, out int stage) ? stage : 0;
        public void StoreMissionStage(string scene, int stage) => missions[scene] = stage;

        public void Clear()
        {
            FinaleCompleted = false;
            AshenAutoTransitioned = false;
            recoveryHealth.Clear();
            checkpoints.Clear();
            DefeatedAmbushes.Clear();
            ambushSequences.Clear();
            foreach (CrystalReward reward in crystalRewards.Values) reward.Invalidated = true;
            crystalRewards.Clear();
            foreach (TreasureReward reward in treasureRewards.Values) reward.Invalidated = true;
            treasureRewards.Clear();
            openingTreasure = null;
            requiredOpponents.Clear();
            defeatedMissionOpponents.Clear();
            announcedSeals.Clear();
            ownedArtifacts.Clear();
            SelectedArtifactId = null;
            missions.Clear();
            arrival = null;
        }
    }
}
