using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.SceneManagement;
using UnityEngine;

namespace ShadowArena.Boss
{
    [DisallowMultipleComponent]
    public sealed class HealingCrystalPickup : MonoBehaviour
    {
        private const int HealAmount = 30;
        private const float PickupRadius = 1.2f;

        private PlayerCombatController player;
        private HealthSystem health;
        private WebcamCombatControl webcam;
        private WorldTravelState.CrystalReward reward;
        private bool collecting;

        internal void Initialize(PlayerCombatController recipient, HealthSystem recipientHealth,
            WebcamCombatControl controls, WorldTravelState.CrystalReward crystal)
        {
            player = recipient;
            health = recipientHealth;
            webcam = controls;
            reward = crystal;
        }

        private void Update()
        {
            if (reward != null && reward.Invalidated)
            {
                Destroy(gameObject);
                return;
            }

            if (reward == null || reward.Collected || collecting || player == null ||
                !player.isActiveAndEnabled || player.gameObject.scene != gameObject.scene ||
                !health.IsAlive || health.Current >= health.Maximum || Time.timeScale <= 0f ||
                GameBootstrap.SceneNavigator.IsLoading || (webcam != null && webcam.SettingsOpen)) return;

            Vector3 playerPosition = player.transform.position;
            if ((playerPosition - transform.position).sqrMagnitude > PickupRadius * PickupRadius ||
                Physics.Linecast(playerPosition + Vector3.up * .6f, transform.position + Vector3.up * .32f,
                    ~0, QueryTriggerInteraction.Ignore)) return;

            collecting = true;
            if (health.Heal(HealAmount) > 0)
            {
                reward.Collected = true;
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
            collecting = false;
        }
    }
}
