using UnityEngine;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Damageable), typeof(CharacterController))]
    public sealed class CombatTrainingTarget : MonoBehaviour
    {
        [SerializeField] private Renderer surface;
        [SerializeField, Min(0.01f)] private float knockbackDeceleration = 12f;
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color HitColor = new(1f, 0.48f, 0.25f);
        private static readonly Color WarningColor = new(1f, 0.26f, 0.16f);
        private static readonly Color DefeatedColor = new(0.20f, 0.21f, 0.23f);

        private Damageable damageable;
        private CharacterController controller;
        private MaterialPropertyBlock properties;
        private Vector3 origin;
        private Vector3 impulse;
        private Color baseColor;
        private float flashUntil;
        private bool telegraph;

        public Damageable Damageable => damageable;

        private void Awake()
        {
            damageable = GetComponent<Damageable>();
            controller = GetComponent<CharacterController>();
            properties = new MaterialPropertyBlock();
            baseColor = surface.sharedMaterial.color;
            origin = transform.position;
        }

        private void OnEnable() => damageable.Resolved += OnHit;
        private void OnDisable() => damageable.Resolved -= OnHit;

        private void Update()
        {
            if (impulse.sqrMagnitude > 0.0001f)
            {
                Vector3 previous = impulse;
                impulse = Vector3.MoveTowards(impulse, Vector3.zero, knockbackDeceleration * Time.deltaTime);
                controller.Move((previous + impulse) * (0.5f * Time.deltaTime));
            }
            if (flashUntil > 0f && Time.time >= flashUntil)
            {
                flashUntil = 0f;
                RefreshColor();
            }
        }

        public void SetTelegraph(bool shown)
        {
            telegraph = shown;
            RefreshColor();
        }

        public void ResetTarget()
        {
            controller.enabled = false;
            transform.position = origin;
            controller.enabled = true;
            damageable.Health.ResetHealth();
            impulse = Vector3.zero;
            flashUntil = 0f;
            telegraph = false;
            RefreshColor();
        }

        private void OnHit(DamageResult result)
        {
            if (result.Damage <= 0) return;
            impulse += result.Request.Impulse;
            flashUntil = Time.time + 0.15f;
            RefreshColor();
        }

        private void RefreshColor()
        {
            Color color = !damageable.Health.IsAlive ? DefeatedColor :
                telegraph ? WarningColor : flashUntil > 0f ? HitColor : baseColor;
            properties.SetColor(ColorId, color);
            surface.SetPropertyBlock(properties);
        }
    }
}
