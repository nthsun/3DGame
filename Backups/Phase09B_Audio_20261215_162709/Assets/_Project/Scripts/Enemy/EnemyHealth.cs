using System;
using ShadowArena.Combat;
using ShadowArena.Diagnostics;
using UnityEngine;

namespace ShadowArena.Enemy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Damageable))]
    public sealed class EnemyHealth : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        [SerializeField] private Renderer[] surfaces;
        [SerializeField] private Collider hurtbox;
        private Damageable damageable;
        private HealthSystem health;
        private bool ownsEnemyDeath;
        private MaterialPropertyBlock properties;
        private float clearFlashAt;
        private bool warning;
        private bool dead;

        public event Action<DamageResult> Impact;
        public event Action Died;
        internal bool Dead => dead;

        private void Awake()
        {
            damageable = GetComponent<Damageable>();
            health = GetComponent<HealthSystem>();
            ownsEnemyDeath = GetComponent<EnemyController>() != null;
            properties = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            damageable.Resolved += OnResolved;
            if (ownsEnemyDeath) health.Changed += CheckDeath;
        }

        private void Start()
        {
            if (ownsEnemyDeath) CheckDeath();
        }

        private void OnDisable()
        {
            damageable.Resolved -= OnResolved;
            if (ownsEnemyDeath) health.Changed -= CheckDeath;
        }

        private void CheckDeath()
        {
            RuntimeDiagnostics.EnemyChanged(health);
            if (dead || health.IsAlive) return;
            dead = true;
            if (hurtbox != null) hurtbox.enabled = false;
            foreach (var collider in GetComponentsInChildren<Collider>())
                if (collider.GetComponentInParent<Damageable>() == damageable) collider.enabled = false;
            RefreshColor();
            Died?.Invoke();
        }

        public void SetWarning(bool shown)
        {
            if (warning == shown) return;
            warning = shown;
            RefreshColor();
        }

        private void Update()
        {
            if (clearFlashAt > 0f && Time.time >= clearFlashAt)
            {
                clearFlashAt = 0f;
                RefreshColor();
            }
        }

        private void OnResolved(DamageResult result)
        {
            RuntimeDiagnostics.EnemyResolved(health, result);
            if (result.Outcome == DamageOutcome.Killed && !dead)
            {
                dead = true;
                if (hurtbox != null) hurtbox.enabled = false;
            }
            clearFlashAt = Time.time + 0.14f;
            RefreshColor();
            Impact?.Invoke(result);
        }

        private void RefreshColor()
        {
            Color color = dead ? new Color(0.22f, 0.23f, 0.26f) :
                clearFlashAt > 0f ? new Color(1f, 0.72f, 0.48f) : new Color(1f, 0.43f, 0.34f);
            properties.SetColor(ColorId, color);
            foreach (Renderer surface in surfaces)
            {
                surface.SetPropertyBlock(dead || warning || clearFlashAt > 0f ? properties : null);
            }
        }
    }
}
