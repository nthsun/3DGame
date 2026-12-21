using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowArena.PSGameplay
{
    // Presentation only. Collision and damage are resolved by PsArsenal.
    internal sealed class PsCombatVisuals
    {
        private const int RingSegments = 40;
        private readonly GameObject root;
        private readonly Material lineMaterial;
        private readonly Material particleMaterial;
        private readonly ParticleSystem particles;
        private readonly Stroke[] pool = new Stroke[32];
        private readonly Stroke[] shardpiercerPool = new Stroke[16];
        private readonly Stroke[] emeraldPool = new Stroke[12];
        private readonly Vector3[] shardBeam = new Vector3[13];
        private readonly Vector3[] shardBranch = new Vector3[4];
        private uint seed = 947u;

        internal sealed class Stroke
        {
            internal LineRenderer Line;
            internal float Started, Until, Width, FromRadius, ToRadius;
            internal Vector3 Center, RingRight, RingUp;
            internal Color Color;
            internal bool Ring;
            internal bool LightningBranch;
            internal Vector3 BranchRoot, BranchTip, BranchBend;
            internal bool Follow;
            internal bool Active;
        }

        internal sealed class Projectile
        {
            internal readonly Stroke[] Body = new Stroke[3];
            internal Stroke Trail;
            internal Vector3 Last;
            internal Color Color;
            internal float Radius;
            internal bool Slime;
            internal Vector3 Forward = Vector3.forward;
        }

        internal PsCombatVisuals(Transform owner, Material glow)
        {
            lineMaterial = glow;
            root = new GameObject("PS combat visuals");
            root.transform.SetParent(owner, false);
            var child = new GameObject("Cast and impact particles");
            child.transform.SetParent(root.transform, false);
            particles = child.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 320;
            main.gravityModifier = .26f;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.75f, .4f), new GradientAlphaKey(0, 1) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            particleMaterial = new Material(glow) { name = "PS soft sparks" };
            particleMaterial.SetFloat("_SoftEdge", .86f);
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        internal void Dispose()
        {
            if (root != null)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
            if (particleMaterial != null) Object.Destroy(particleMaterial);
        }

        private Stroke Rent(Color tint, float width, float lifetime, int count, bool shardpiercer = false, bool emerald = false)
        {
            var entries = emerald ? emeraldPool : shardpiercer ? shardpiercerPool : pool;
            for (int i = 0; i < entries.Length; i++)
            {
                var stroke = entries[i];
                if (stroke != null && stroke.Active) continue;
                if (stroke == null)
                {
                    var item = new GameObject("VFX stroke");
                    item.transform.SetParent(root.transform, false);
                    var line = item.AddComponent<LineRenderer>();
                    line.useWorldSpace = true;
                    line.sharedMaterial = lineMaterial;
                    line.shadowCastingMode = ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    line.numCornerVertices = 2;
                    line.numCapVertices = 2;
                    stroke = entries[i] = new Stroke { Line = line };
                }
                stroke.Active = true;
                stroke.Ring = stroke.Follow = stroke.LightningBranch = false;
                stroke.RingRight = Vector3.right;
                stroke.RingUp = Vector3.forward;
                stroke.Color = tint;
                stroke.Width = width;
                stroke.Started = Time.time;
                stroke.Until = Time.time + lifetime;
                stroke.Line.enabled = false;
                stroke.Line.positionCount = count;
                Style(stroke, 1f);
                return stroke;
            }
            return null;
        }

        private static void Free(Stroke stroke)
        {
            if (stroke == null) return;
            stroke.Line.enabled = false;
            stroke.Active = false;
        }

        private static void Style(Stroke stroke, float alpha)
        {
            stroke.Line.startWidth = stroke.Width;
            stroke.Line.endWidth = stroke.Width * (stroke.Follow && !stroke.Ring ? .35f : 1f);
            var tint = stroke.Color;
            tint.a *= alpha;
            stroke.Line.startColor = tint;
            tint.a *= stroke.Follow && !stroke.Ring ? .25f : 1f;
            stroke.Line.endColor = tint;
        }

        internal void Tick(float now)
        {
            TickStrokes(pool, now);
            TickStrokes(shardpiercerPool, now);
            TickStrokes(emeraldPool, now);
        }

        private static void TickStrokes(Stroke[] entries, float now)
        {
            foreach (var stroke in entries)
            {
                if (stroke == null || !stroke.Active || stroke.Follow) continue;
                if (now >= stroke.Until)
                {
                    Free(stroke);
                    continue;
                }
                float t = Mathf.InverseLerp(stroke.Started, stroke.Until, now);
                if (stroke.Ring) Circle(stroke, stroke.Center, stroke.RingRight, stroke.RingUp,
                    Mathf.Lerp(stroke.FromRadius, stroke.ToRadius, 1 - (1 - t) * (1 - t)));
                if (stroke.LightningBranch) DrawLightningBranch(stroke, t);
                Style(stroke, t < .25f ? 1f : Mathf.Lerp(1f, 0f, (t - .25f) / .75f));
            }
        }

        private static void Circle(Stroke stroke, Vector3 center, Vector3 a, Vector3 b, float radius)
        {
            int segments = stroke.Line.positionCount - 1;
            for (int i = 0; i <= segments; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                stroke.Line.SetPosition(i, center + radius * (a * Mathf.Cos(angle) + b * Mathf.Sin(angle)));
            }
            stroke.Line.enabled = true;
        }

        internal void Ring(Vector3 center, float from, float to, Color color, float width, float lifetime)
        {
            var stroke = Rent(color, width, lifetime, RingSegments + 1);
            if (stroke == null) return;
            stroke.Ring = true;
            stroke.Center = center;
            stroke.FromRadius = from;
            stroke.ToRadius = to;
            Circle(stroke, center, Vector3.right, Vector3.forward, from);
        }

        internal void Path(Vector3[] points, Color tint, float width, float lifetime)
        {
            var stroke = Rent(tint, width, lifetime, points.Length);
            if (stroke == null) return;
            stroke.Line.SetPositions(points);
            stroke.Line.enabled = true;
        }

        private void ShardpiercerPath(Vector3[] points, Color tint, float width, float lifetime)
        {
            var stroke = Rent(tint, width, lifetime, points.Length, true);
            if (stroke == null) return;
            stroke.Line.SetPositions(points);
            stroke.Line.enabled = true;
        }

        internal void ShardpiercerBeam(Vector3 start, Vector3 end,
            System.Func<Vector3, Vector3, Vector3> clip)
        {
            Vector3 direction = (end - start).normalized;
            if ((end - start).sqrMagnitude < .0025f) return;
            Vector3 side = Vector3.Cross(direction, Vector3.up).normalized;
            if (side.sqrMagnitude < .1f) side = Vector3.right;
            Vector3 up = Vector3.Cross(side, direction);
            shardBeam[0] = start;
            // Keep the main core on the confirmed line and clip each decorative segment.
            for (int i = 1; i < shardBeam.Length; i++)
            {
                float t = i / (shardBeam.Length - 1f);
                float envelope = Mathf.Sin(t * Mathf.PI);
                var desired = Vector3.Lerp(start, end, t) +
                    (side * Mathf.Sin(i * 1.77f) + up * Mathf.Cos(i * 2.19f)) * (.13f * envelope);
                shardBeam[i] = clip(shardBeam[i - 1], desired);
            }
            ShardpiercerPath(shardBeam, new Color(.64f, .27f, 1f, .82f), .19f, .25f);
            ShardpiercerPath(shardBeam, new Color(1f, .98f, 1f, .98f), .062f, .145f);
            for (int i = 0; i < 4; i++)
            {
                int anchor = 2 + 2 * i;
                float sign = i % 2 == 0 ? 1f : -1f;
                shardBranch[0] = shardBeam[anchor];
                for (int j = 1; j < shardBranch.Length; j++)
                {
                    var desired = Vector3.Lerp(shardBeam[anchor], shardBeam[anchor + 2], j / 3f) +
                        sign * side * (.12f * j) + up * (.09f * (j % 2));
                    shardBranch[j] = clip(shardBranch[j - 1], desired);
                }
                ShardpiercerPath(shardBranch, i == 1 ? new Color(1f, .74f, .32f, .89f) :
                    new Color(.78f, .49f, 1f, .90f), .038f, .19f);
            }
        }

        internal void ShardpiercerStrike(Vector3 contact, System.Func<Vector3, Vector3, Vector3> clip)
        {
            Vector3 crown = clip(contact, contact + Vector3.up * 3.3f);
            shardBeam[0] = contact;
            for (int i = 1; i < shardBeam.Length; i++)
            {
                float t = i / (shardBeam.Length - 1f);
                var desired = Vector3.Lerp(contact, crown, t) +
                    new Vector3(Mathf.Sin(i * 2.5f), 0f, Mathf.Cos(i * 1.61f)) * (.20f * Mathf.Sin(t * Mathf.PI));
                shardBeam[i] = clip(shardBeam[i - 1], desired);
            }
            ShardpiercerPath(shardBeam, new Color(.66f, .23f, 1f, .87f), .26f, .29f);
            ShardpiercerPath(shardBeam, new Color(1f, .94f, 1f, 1f), .075f, .17f);
            for (int i = 0; i < 3; i++)
            {
                int anchor = 3 + i * 2;
                shardBranch[0] = shardBeam[anchor];
                Vector3 side = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.right;
                for (int j = 1; j < shardBranch.Length; j++)
                {
                    var desired = Vector3.Lerp(shardBeam[anchor], crown, j / 5f) + side * (.16f * j);
                    shardBranch[j] = clip(shardBranch[j - 1], desired);
                }
                ShardpiercerPath(shardBranch, new Color(.83f, .58f, 1f, .80f), .043f, .21f);
            }
        }

        internal void ShardpiercerGroundSeal(Vector3 center, System.Func<Vector3, Vector3, Vector3> clip)
        {
            var stroke = Rent(new Color(1f, .70f, .24f, .83f), .034f, .34f, 49, true);
            if (stroke == null) return;
            Vector3 previous = clip(center, center + Vector3.right * .66f);
            for (int i = 0; i <= 48; i++)
            {
                float angle = i * Mathf.PI / 24f;
                float radius = i % 6 == 3 ? .81f : .66f;
                var desired = center + radius * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                previous = clip(previous, clip(center, desired));
                stroke.Line.SetPosition(i, previous);
            }
            stroke.Line.enabled = true;
        }

        internal void GuardianPulse(Vector3 start, Vector3 end, System.Func<Vector3, Vector3, Vector3> clip)
        {
            Vector3 direction = end - start;
            if (direction.sqrMagnitude < .008f) return;
            direction.Normalize();
            Quaternion facing = Quaternion.LookRotation(direction);
            var beam = Rent(new Color(.72f, 1f, .84f, .94f), .105f, .16f, 2, emerald: true);
            if (beam != null)
            {
                beam.Line.SetPosition(0, start);
                beam.Line.SetPosition(1, end);
                beam.Line.enabled = true;
            }
            for (int layer = 0; layer < 4; layer++)
            {
                Vector3 center = Vector3.Lerp(start, end, .16f + .22f * layer);
                var tint = layer % 2 == 0 ? new Color(.20f, .98f, .62f, .93f) : new Color(1f, .76f, .30f, .88f);
                var stroke = Rent(tint, .048f - .005f * layer, .30f - .03f * layer, 7, emerald: true);
                if (stroke == null) continue;
                Vector3 previous = center;
                for (int i = 0; i <= 6; i++)
                {
                    float angle = i * Mathf.PI / 3f + layer * .14f;
                    Vector3 offset = facing * (new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (.34f - layer * .044f));
                    previous = clip(previous, clip(center, center + offset));
                    stroke.Line.SetPosition(i, previous);
                }
                stroke.Line.enabled = true;
            }
        }

        internal void GuardianRipple(Vector3 point, Vector3 normal)
        {
            var stroke = Rent(new Color(.35f, 1f, .69f, .92f), .031f, .34f, 13, emerald: true);
            if (stroke == null) return;
            Quaternion facing = Quaternion.LookRotation(normal);
            stroke.Ring = true;
            stroke.Center = point;
            stroke.RingRight = facing * Vector3.right;
            stroke.RingUp = facing * Vector3.up;
            stroke.FromRadius = .07f;
            stroke.ToRadius = .46f;
            Circle(stroke, point, stroke.RingRight, stroke.RingUp, stroke.FromRadius);
        }

        internal void ClearEmerald()
        {
            foreach (var stroke in emeraldPool) Free(stroke);
        }

        internal void ClearShardpiercer()
        {
            foreach (var stroke in shardpiercerPool) Free(stroke);
        }

        internal void Beam(Vector3 start, Vector3 end, Color tint, bool lightning, bool enhanced = false)
        {
            var delta = end - start;
            if (delta.sqrMagnitude < .0001f) return;
            int segments = lightning ? Mathf.Clamp(Mathf.CeilToInt(delta.magnitude * 2f), 4, 24) : 1;
            var points = new Vector3[segments + 1];
            points[0] = start;
            points[segments] = end;
            Vector3 side = Vector3.Cross(delta.normalized, Vector3.up);
            if (side.sqrMagnitude < .01f) side = Vector3.right;
            side.Normalize();
            Vector3 up = Vector3.Cross(side, delta.normalized);
            for (int i = 1; i < segments; i++)
                points[i] = Vector3.Lerp(start, end, i / (float)segments) +
                    side * ((Unit() - .5f) * .47f) + up * ((Unit() - .5f) * .36f);
            Path(points, tint, lightning ? .22f : .077f, lightning ? .36f : .19f);
            Path(points, Color.Lerp(tint, Color.white, enhanced ? .91f : .78f),
                lightning ? .068f : enhanced ? .042f : .030f, .15f);
            if (!lightning || delta.sqrMagnitude < 1f) return;

            for (int i = 0; i < 3; i++)
            {
                int anchor = Mathf.Clamp(Mathf.RoundToInt((.22f + .21f * i) * segments), 1, segments - 2);
                var branch = Rent(new Color(.79f, .63f, 1f, .80f), .038f, .22f, 5);
                if (branch == null) return;
                float sideSign = i % 2 == 0 ? 1f : -1f;
                branch.LightningBranch = true;
                branch.BranchRoot = points[anchor];
                branch.BranchBend = side * sideSign * .28f + up * .15f;
                branch.BranchTip = points[anchor + 1] + branch.BranchBend * 1.50f;
                DrawLightningBranch(branch, 0f);
                branch.Line.enabled = true;
            }
        }

        private static void DrawLightningBranch(Stroke stroke, float time)
        {
            stroke.Line.SetPosition(0, stroke.BranchRoot);
            for (int i = 1; i <= 4; i++)
            {
                float along = i * .25f;
                float bend = Mathf.Sin(along * Mathf.PI) * Mathf.Sin(time * 13f + i * 2.1f);
                stroke.Line.SetPosition(i, Vector3.Lerp(stroke.BranchRoot, stroke.BranchTip, along) +
                    stroke.BranchBend * bend * .70f);
            }
        }

        internal Projectile BeginProjectile(Vector3 start, Color tint, float radius, bool slime)
        {
            var shot = new Projectile { Last = start, Color = tint, Radius = radius, Slime = slime };
            shot.Trail = Rent(tint, radius * 1.2f, 0, 12);
            if (shot.Trail != null)
            {
                shot.Trail.Follow = true;
                for (int i = 0; i < shot.Trail.Line.positionCount; i++) shot.Trail.Line.SetPosition(i, start);
                Style(shot.Trail, .85f);
            }
            for (int i = 0; i < shot.Body.Length; i++)
            {
                var stroke = Rent(Color.Lerp(tint, Color.white, i == 0 ? .34f : .07f), .055f, 0, 17);
                shot.Body[i] = stroke;
                if (stroke == null) continue;
                stroke.Follow = stroke.Ring = true;
            }
            MoveProjectile(shot, start, Vector3.forward, 1f);
            return shot;
        }

        internal void MoveProjectile(Projectile shot, Vector3 position, Vector3 travel, float squeeze)
        {
            if (shot == null) return;
            Vector3 right = Vector3.right;
            Vector3 up = Vector3.up;
            Vector3 forward = Vector3.forward;
            if (shot.Slime)
            {
                if (travel.sqrMagnitude > .000001f) shot.Forward = travel.normalized;
                var side = Vector3.Cross(Vector3.up, shot.Forward).normalized;
                if (side.sqrMagnitude < .001f) side = Vector3.right;
                right = side * squeeze;
                up = Vector3.Cross(shot.Forward, side) * squeeze;
                forward = shot.Forward * (1.62f / squeeze);
            }
            if (shot.Body[0] != null) Circle(shot.Body[0], position, right, up, shot.Radius);
            if (shot.Body[1] != null) Circle(shot.Body[1], position, forward, up, shot.Radius);
            if (shot.Body[2] != null) Circle(shot.Body[2], position, right, forward, shot.Radius);
            if (shot.Trail != null)
            {
                var line = shot.Trail.Line;
                const float spacing = .13f;
                Vector3 offset = position - shot.Last;
                float distance = offset.magnitude;
                if (distance >= spacing)
                {
                    int steps = Mathf.Min(Mathf.FloorToInt(distance / spacing), line.positionCount - 1);
                    Vector3 axis = offset / distance;
                    for (int i = line.positionCount - 1; i > steps; i--) line.SetPosition(i, line.GetPosition(i - steps));
                    for (int i = 1; i <= steps; i++) line.SetPosition(i, shot.Last + axis * ((steps - i) * spacing));
                    shot.Last += axis * (steps * spacing);
                }
                line.SetPosition(0, position);
                line.enabled = true;
            }
        }

        internal void EndProjectile(Projectile shot, bool interrupted)
        {
            if (shot == null) return;
            foreach (var stroke in shot.Body) Free(stroke);
            var trail = shot.Trail;
            if (trail == null) return;
            if (interrupted)
            {
                Free(trail);
                return;
            }
            trail.Follow = false;
            trail.Started = Time.time;
            trail.Until = Time.time + .18f;
        }

        internal void Burst(Vector3 point, Vector3 bias, Color tint, int count, float speed, float size, float lifetime)
        {
            if (!particles.isPlaying) particles.Play();
            for (int i = 0; i < count; i++)
            {
                float y = 2f * Unit() - 1f;
                float angle = 2f * Mathf.PI * Unit();
                float radius = Mathf.Sqrt(1f - y * y);
                Vector3 direction = new Vector3(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));
                var particle = new ParticleSystem.EmitParams
                {
                    position = point + direction * .045f,
                    velocity = (direction + bias) * (speed * Mathf.Lerp(.36f, 1f, Unit())),
                    startColor = Color.Lerp(tint, Color.white, Unit() * .37f),
                    startSize = size * Mathf.Lerp(.40f, 1f, Unit()),
                    startLifetime = lifetime * Mathf.Lerp(.52f, 1f, Unit())
                };
                particles.Emit(particle, 1);
            }
        }

        private float Unit()
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return (seed >> 8) * (1f / 16777216f);
        }
    }
}
