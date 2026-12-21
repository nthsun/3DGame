using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatTraining : MonoBehaviour
    {
        [SerializeField] private PlayerCombatController player;
        [SerializeField] private CombatTrainingTarget[] targets;
        [SerializeField, Min(1)] private int practiceDamage = 30;
        [SerializeField, Min(0.01f)] private float windup = 0.5f;
        [SerializeField, Min(0.1f)] private float strikeRange = 3.25f;
        [SerializeField, Min(0f)] private float knockback = 2f;

        private Damageable target;
        private CombatFeedback feedback;
        private CombatInputHandler input;
        private CombatTrainingTarget striker;
        private float strikeTime;

        private void Awake()
        {
            target = player.GetComponent<Damageable>();
            feedback = player.GetComponent<CombatFeedback>();
            input = player.GetComponent<CombatInputHandler>();
        }

        private void Update()
        {
            if (Keyboard.current?.rKey.wasPressedThisFrame == true)
            {
                CancelStrike();
                foreach (CombatTrainingTarget dummy in targets) dummy.ResetTarget();
                player.ResetPractice();
                feedback.Show("Practice reset", Color.white);
                return;
            }

            if (striker != null && Time.time >= strikeTime)
            {
                ResolveStrike();
            }
            if (input.IsCaptured && Keyboard.current?.tKey.wasPressedThisFrame == true)
            {
                QueueStrike();
            }
        }

        private void QueueStrike()
        {
            if (striker != null || !target.Health.IsAlive) return;
            float nearestDistance = strikeRange * strikeRange;
            foreach (CombatTrainingTarget dummy in targets)
            {
                float distance = (dummy.transform.position - target.transform.position).sqrMagnitude;
                if (dummy.Damageable.Health.IsAlive && distance <= nearestDistance)
                {
                    nearestDistance = distance;
                    striker = dummy;
                }
            }
            if (striker == null)
            {
                feedback.Show("Move closer to a standing practice target", Color.white);
                return;
            }
            strikeTime = Time.time + windup;
            striker.SetTelegraph(true);
            feedback.Show("PRACTICE STRIKE · watch the red target", new Color(1f, 0.51f, 0.36f));
        }

        private void ResolveStrike()
        {
            var source = striker.Damageable;
            CancelStrike();
            if (!source.Health.IsAlive) return;

            Vector3 offset = target.transform.position - source.transform.position;
            if (offset.sqrMagnitude > strikeRange * strikeRange)
            {
                feedback.Show("Practice strike missed", Color.white);
                return;
            }

            target.Receive(new DamageRequest(source, practiceDamage, target.transform.position + Vector3.up,
                Vector3.ProjectOnPlane(offset, Vector3.up).normalized * knockback));
        }

        private void CancelStrike()
        {
            if (striker == null) return;
            striker.SetTelegraph(false);
            striker = null;
        }
    }
}
