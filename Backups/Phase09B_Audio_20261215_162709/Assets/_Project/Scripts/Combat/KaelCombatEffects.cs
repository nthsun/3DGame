using ShadowArena.CameraSystem;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowArena.Combat
{
    [DefaultExecutionOrder(30)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SwordHitbox))]
    public sealed class KaelCombatEffects : MonoBehaviour
    {
        [SerializeField] private Material glow;
        [SerializeField] private KaelOrbitCamera orbitCamera;

        private static readonly Color Silver = new(.69f, .87f, 1f, .92f);
        private static readonly Color Ice = new(.40f, .76f, 1f, .92f);
        private static readonly Color Blue = new(.34f, .93f, 1f, .96f);
        private static readonly Color Heavy = new(.98f, .86f, .65f, 1f);
        private static readonly Color Shadow = new(.61f, .27f, 1f, .96f);
        private static readonly Color Parry = new(.53f, 1f, .88f, .98f);
        private static readonly Color Block = new(1f, .67f, .28f, .94f);

        private readonly System.Random noise = new(7216);
        private SwordHitbox sword;
        private BladeRibbon ribbon;
        private CombatAfterimages ghosts;
        private Material particleMaterial;
        private ParticleSystem sparks;
        private ParticleSystem flashes;
        private Pulse slash;
        private Pulse charge;
        private Pulse shockwave;
        private Pulse parry;
        private Pulse stepOut;
        private Pulse stepIn;
        private float bladeFrom;
        private float bladeUntil;
        private float dodgeStart;
        private int dodgeEchoes;
        private bool stepArrived;

        private void Awake()
        {
            sword = GetComponent<SwordHitbox>();
            if (glow == null)
            {
                Debug.LogError("Kael combat effects require a glow material.", this);
                enabled = false;
                return;
            }
            ribbon = new BladeRibbon(transform, glow);
            ghosts = new CombatAfterimages(transform, glow);
            particleMaterial = new Material(glow) { name = "Combat sparks soft edge" };
            particleMaterial.SetFloat("_SoftEdge", 1f);
            sparks = CreateParticles("Contact sparks", ParticleSystemRenderMode.Stretch, 220, .44f);
            flashes = CreateParticles("Contact flashes", ParticleSystemRenderMode.Billboard, 48, 0f);
            slash = new Pulse(transform, glow, "Shadow Slash wave", 33);
            charge = new Pulse(transform, glow, "Shadow Burst charge", 33);
            shockwave = new Pulse(transform, glow, "Shadow Burst shockwave", 49);
            parry = new Pulse(transform, glow, "Perfect Parry pulse", 33);
            stepOut = new Pulse(transform, glow, "Shadow Step origin", 29);
            stepIn = new Pulse(transform, glow, "Shadow Step arrival", 29);
        }

        internal void Swing(AttackDefinition attack, int index)
        {
            if (!isActiveAndEnabled) return;
            Color color = index switch { 0 => Silver, 1 => Ice, 2 => Blue, _ => Heavy };
            float innerEdge = index switch { 0 => .32f, 1 => .24f, 2 => .14f, _ => 0f };
            float lifetime = index switch { 0 => .15f, 1 => .17f, 2 => .19f, _ => .24f };
            ribbon.Begin(color, innerEdge, lifetime);
            bladeFrom = Time.time + Mathf.Max(.045f, attack.HitStart - (index < 0 ? .19f : .12f));
            bladeUntil = Time.time + Mathf.Min(attack.Duration, attack.HitEnd + .07f);
        }

        internal void EndSwing() => bladeUntil = 0f;

        internal void SwordHit(DamageResult result, bool heavy)
        {
            if (!isActiveAndEnabled || result.Damage <= 0) return;
            Vector3 point = result.Request.Point;
            Color tint = heavy ? Block : Silver;
            Scatter(point, result.Request.Impulse.normalized + Vector3.up * .5f,
                tint, heavy ? 28 : 12, heavy ? 6.2f : 3.8f, heavy ? .35f : .23f);
            Flash(point, heavy ? .79f : .37f, heavy ? Heavy : Silver, heavy ? .14f : .085f);
            if (heavy && orbitCamera != null) orbitCamera.AddImpact(.075f, .19f);
        }

        internal void Defense(DamageResult result)
        {
            if (!isActiveAndEnabled) return;
            Vector3 point = result.Request.Point;
            if (result.Outcome == DamageOutcome.Blocked)
            {
                Scatter(point, transform.forward + Vector3.up, Block, 13, 3.8f, .23f);
                Flash(point, .41f, Block, .09f);
            }
            else if (result.Outcome == DamageOutcome.Parried)
            {
                Scatter(point, transform.forward + Vector3.up * .35f, Parry, 29, 6f, .30f);
                Flash(point, .92f, Parry, .16f);
                parry.Play(point, transform.forward, .20f, 1.58f, 180f, .085f, .25f, Parry);
                if (orbitCamera != null) orbitCamera.AddImpact(.040f, .13f);
            }
        }

        internal void Dodge()
        {
            if (!isActiveAndEnabled) return;
            dodgeStart = Time.time;
            dodgeEchoes = 2;
            ghosts.Capture(Time.time);
        }

        internal void SkillStarted(ShadowSkill skill, float windup)
        {
            if (!isActiveAndEnabled) return;
            switch (skill)
            {
                case ShadowSkill.Slash:
                    ribbon.Begin(Shadow, .02f, .21f);
                    bladeFrom = Time.time;
                    bladeUntil = Time.time + windup + .20f;
                    Flash(sword.BladeTip, .38f, Shadow, .14f);
                    break;
                case ShadowSkill.Step:
                    ghosts.Capture(Time.time);
                    stepOut.Play(GroundPulseCenter(), transform.forward, .16f, 1.08f, 180f, .085f, .22f, Shadow);
                    Scatter(GroundPulseCenter(), Vector3.up, Shadow, 14, 2.5f, .22f);
                    break;
                case ShadowSkill.Burst:
                    charge.Play(GroundPulseCenter(), transform.forward, 2.1f, .36f, 180f, .11f, windup, Shadow);
                    Scatter(transform.position + Vector3.up * .7f, Vector3.up, Shadow, 23, 2.7f, windup);
                    break;
            }
        }

        internal void FinishStep() => stepArrived = true;

        internal void SkillReleased(bool burst, float range)
        {
            if (!isActiveAndEnabled) return;
            Vector3 origin = burst ? GroundPulseCenter() : transform.position + Vector3.up * .75f;
            if (burst)
            {
                charge.Stop();
                shockwave.Play(origin, transform.forward, .5f, range, 180f, .16f, .43f, Shadow);
                parry.Play(origin + Vector3.up * .16f, transform.forward, .24f, range * .8f, 180f, .09f, .30f, Ice);
                Scatter(origin + Vector3.up * .23f, Vector3.up * .45f, Shadow, 64, 9f, .48f);
                Flash(origin + Vector3.up * .7f, 2.5f, Shadow, .21f);
            }
            else
            {
                slash.Play(origin, transform.forward, .65f, range, 42f, .16f, .34f, Shadow);
                Scatter(sword.BladeTip, transform.forward, Shadow, 21, 6.9f, .29f);
            }
        }

        internal void SkillHit(DamageResult result)
        {
            if (!isActiveAndEnabled || result.Damage <= 0) return;
            Scatter(result.Request.Point, Vector3.up + result.Request.Impulse.normalized, Shadow, 16, 4.2f, .27f);
            Flash(result.Request.Point, .66f, Shadow, .14f);
        }

        internal void InterruptSkill()
        {
            if (!isActiveAndEnabled) return;
            charge.Stop();
            bladeUntil = 0f;
        }

        private void LateUpdate()
        {
            float now = Time.time;
            if (now >= bladeFrom && now <= bladeUntil) ribbon.Write(sword.BladeBase, sword.BladeTip, now);
            ribbon.Render(now);
            if (dodgeEchoes > 0 && now >= dodgeStart + (3 - dodgeEchoes) * .062f)
            {
                ghosts.Capture(now);
                dodgeEchoes--;
            }
            if (stepArrived)
            {
                stepArrived = false;
                ghosts.Capture(now);
                stepIn.Play(GroundPulseCenter(), transform.forward, .20f, .94f, 180f, .11f, .24f, Ice);
                Scatter(GroundPulseCenter(), Vector3.up, Shadow, 19, 3.4f, .24f);
            }
            ghosts.Render(now);
            slash.Render(now);
            charge.Render(now);
            shockwave.Render(now);
            parry.Render(now);
            stepOut.Render(now);
            stepIn.Render(now);
        }

        private Vector3 GroundPulseCenter() => transform.position + Vector3.up * .15f;

        private void Flash(Vector3 point, float size, Color color, float seconds)
        {
            flashes.Emit(new ParticleSystem.EmitParams
            {
                position = point,
                velocity = Vector3.zero,
                startColor = color,
                startSize = size,
                startLifetime = seconds
            }, 1);
        }

        private void Scatter(Vector3 point, Vector3 direction, Color color, int count, float speed, float seconds)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 random = new(NextSigned(), NextSigned(), NextSigned());
                Vector3 drift = (direction * .60f + random).normalized;
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = point,
                    velocity = drift * (speed * (.32f + Unit() * .68f)),
                    startSize = .024f + Unit() * .075f,
                    startColor = color,
                    startLifetime = seconds * (.58f + Unit() * .42f)
                }, 1);
            }
        }

        private float Unit() => (float)noise.NextDouble();
        private float NextSigned() => Unit() * 2f - 1f;

        private ParticleSystem CreateParticles(string name, ParticleSystemRenderMode mode, int capacity, float gravity)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var system = child.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = capacity;
            main.gravityModifier = gravity;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.75f, .38f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = mode;
            renderer.lengthScale = 2f;
            renderer.velocityScale = .18f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play(false);
            return system;
        }

        private void OnDisable()
        {
            bladeUntil = 0f;
            dodgeEchoes = 0;
            stepArrived = false;
            ribbon?.Clear();
            ghosts?.Clear();
            slash?.Stop();
            charge?.Stop();
            shockwave?.Stop();
            parry?.Stop();
            stepOut?.Stop();
            stepIn?.Stop();
            if (sparks != null) sparks.Clear();
            if (flashes != null) flashes.Clear();
        }

        private void OnDestroy()
        {
            ribbon?.Dispose();
            ghosts?.Dispose();
            if (particleMaterial != null) Destroy(particleMaterial);
        }

        private sealed class Pulse
        {
            private readonly LineRenderer line;
            private readonly Vector3[] points;
            private Vector3 origin;
            private Vector3 forward;
            private Color color;
            private float born;
            private float seconds;
            private float startRadius;
            private float endRadius;
            private float halfAngle;

            internal Pulse(Transform parent, Material material, string name, int segments)
            {
                var child = new GameObject(name);
                child.transform.SetParent(parent, false);
                line = child.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = segments;
                line.numCapVertices = 2;
                line.enabled = false;
                points = new Vector3[segments];
            }

            internal void Play(Vector3 center, Vector3 direction, float start, float end, float arc,
                float width, float duration, Color tint)
            {
                origin = center;
                forward = direction;
                startRadius = start;
                endRadius = end;
                halfAngle = arc;
                seconds = duration;
                color = tint;
                born = Time.time;
                line.startWidth = width;
                line.endWidth = width;
                line.enabled = true;
                Render(born);
            }

            internal void Render(float now)
            {
                if (!line.enabled) return;
                float progress = (now - born) / seconds;
                if (progress >= 1f)
                {
                    Stop();
                    return;
                }
                float ease = 1f - (1f - progress) * (1f - progress);
                float radius = Mathf.Lerp(startRadius, endRadius, ease);
                line.startColor = line.endColor = new Color(color.r, color.g, color.b, color.a * (1f - progress));
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / (points.Length - 1));
                    points[i] = origin + Quaternion.AngleAxis(angle, Vector3.up) * forward * radius;
                }
                line.SetPositions(points);
            }

            internal void Stop() => line.enabled = false;
        }
    }
}
