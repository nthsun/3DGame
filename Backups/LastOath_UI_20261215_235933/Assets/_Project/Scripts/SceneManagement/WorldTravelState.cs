using System.Collections.Generic;

namespace ShadowArena.SceneManagement
{
    internal sealed class WorldTravelState
    {
        private readonly Dictionary<string, int> missions = new();
        private readonly HashSet<string> checkpoints = new();
        private (string Scene, int Health, bool AtCheckpoint)? arrival;

        public bool HasCheckpoint(string scene) => checkpoints.Contains(scene);
        public void ActivateCheckpoint(string scene) => checkpoints.Add(scene);
        public void SetArrival(string scene, int health, bool atCheckpoint = false) =>
            arrival = (scene, health, atCheckpoint);

        public bool TryTakeArrival(string scene, out int health, out bool atCheckpoint)
        {
            health = 0;
            atCheckpoint = false;
            if (!arrival.HasValue || arrival.Value.Scene != scene) return false;
            (_, health, atCheckpoint) = arrival.Value;
            arrival = null;
            return true;
        }

        public int MissionStage(string scene) => missions.TryGetValue(scene, out int stage) ? stage : 0;
        public void StoreMissionStage(string scene, int stage) => missions[scene] = stage;

        public void Clear()
        {
            checkpoints.Clear();
            missions.Clear();
            arrival = null;
        }
    }
}
