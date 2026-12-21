using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowArena.Combat
{
    // Owns only Frostfire presentation. World-space samples are the source of the
    // sweep silhouettes and the advancing tip. The current blade owns the aura.
    internal sealed class FrostfireCombatVfx : IDisposable
    {
        private static readonly Color Silver = new(.949f, .988f, 1f);
        private static readonly Color Ice = new(.220f, .784f, 1f);
        private static readonly Color Gold = new(1f, .749f, .220f);
        private static readonly Color Deep = new(.08f, .23f, 1f);
        private const int PoseCapacity = 48;
        private const int GroundSegments = 44;
        private const float GroundResampleSeconds = 1f / 32f;
        private const float AwakeningSeconds = .75f;
        private const int ContactCapacity = 8;
        private readonly Transform owner;
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly CombatAfterimages echoes;
        private readonly Vector3[] vertices = new Vector3[16384];
        private readonly Color32[] colors = new Color32[16384];
        private readonly int[] triangles = new int[32768];
        private readonly Pose[] poses = new Pose[PoseCapacity];
        private readonly GroundFront iceFront = new();
        private readonly GroundFront goldFront = new();
        private readonly Vector3[] groundHeadings = new Vector3[GroundSegments + 1];
        private readonly SweepSample[] sweep = new SweepSample[PoseCapacity];
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private readonly Contact[] contacts = new Contact[ContactCapacity];
        private readonly Vector3[] shardFeet = new Vector3[14];
        private readonly bool[] shardGrounded = new bool[14];
        private AttackDefinition attack;
        private Transform bladeStart;
        private Transform bladeEnd;
        private Camera view;
        private Vector3 eye;
        private Matrix4x4 worldToMesh;
        private Vector3 topPlane;
        private bool canFrameSweep;
        private float swingStart, releaseAt, awakeningAt = -10f, waveAt = -10f;
        private Vector3 waveOrigin, waveNormal, waveForward;
        private int index, poseCount, vertexCount, triangleCount, contactIndex;
        private bool released, waveAttempted;

        private readonly struct Pose
        {
            internal readonly Vector3 Base, Axis;
            internal readonly float At;
            internal Pose(Vector3 start, Vector3 axis, float time) { Base = start; Axis = axis; At = time; }
        }

        private sealed class GroundFront
        {
            internal readonly Vector3[] Points = new Vector3[GroundSegments + 1];
            internal readonly bool[] Segments = new bool[GroundSegments + 1];
            internal readonly Vector3[] Rays = new Vector3[GroundSegments + 1];
            internal readonly bool[] RayVisible = new bool[GroundSegments + 1];
            internal float NextProbe;
        }

        private struct SweepSample
        {
            internal Vector3 Base, Direction, Curl;
            internal float Length, Taper, Fade, Along;

            internal readonly Vector3 At(float radius) => Base + Direction * (Length * radius) + Curl * radius * radius;
        }

        private struct Contact
        {
            internal Vector3 Point;
            internal float At;
            internal int Style;
            internal bool Killed, Active;
        }

        internal bool Swinging => attack != null;
        internal bool Heavy => index < 0;
        internal int Index => index;
        internal Vector3 BladeCenter => (bladeStart.position + bladeEnd.position) * .5f;

        internal FrostfireCombatVfx(Transform owner, Material glow)
        {
            this.owner = owner;
            root = new GameObject("Frostfire • Divine Frostfire Judgment");
            root.layer = owner.gameObject.layer;
            root.transform.SetParent(owner, false);
            mesh = new Mesh { name = "Frostfire bounded combat geometry" };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            view = Camera.main;
            echoes = new CombatAfterimages(owner, glow);
        }

        internal void Awaken(float now) => awakeningAt = now;

        internal void Begin(AttackDefinition definition, int combo, Transform start, Transform end, float now)
        {
            attack = definition;
            index = combo;
            bladeStart = start;
            bladeEnd = end;
            swingStart = now;
            poseCount = 0;
            released = waveAttempted = false;
            Sample(start.position, end.position, now);
        }

        internal bool Release(float now)
        {
            if (attack == null || released) return false;
            releaseAt = swingStart + attack.HitStart;
            released = true;
            if (index != 0)
                echoes.CaptureSword(now, Ink(index == 1 ? Gold : Ice, index == 1 ? .18f : .12f));
            return true;
        }

        internal void End()
        {
            attack = null;
            // Normally the release has already faded by recovery. Clear pose history
            // here so a chained attack cannot inherit a stale arc.
            poseCount = 0;
            released = false;
        }

        internal void Clear()
        {
            End();
            bladeStart = bladeEnd = null;
            awakeningAt = waveAt = -10f;
            Array.Clear(contacts, 0, contacts.Length);
            echoes.Clear();
            renderer.enabled = false;
        }

        internal void Hit(Vector3 point, bool killed, float now)
        {
            contacts[contactIndex] = new Contact { Active = true, Point = point, At = now, Style = index, Killed = killed };
            contactIndex = (contactIndex + 1) % contacts.Length;
            if (!Heavy || waveAttempted) return;
            waveAttempted = true;
            if (!FindGround(point, out var floor)) return;
            waveAt = now;
            waveOrigin = floor.point + floor.normal * .035f;
            waveNormal = floor.normal;
            waveForward = Vector3.ProjectOnPlane(owner.forward, waveNormal).normalized;
            iceFront.NextProbe = goldFront.NextProbe = now;
            for (int i = 0; i <= GroundSegments; i++)
                groundHeadings[i] = Quaternion.AngleAxis(i * (360f / GroundSegments), waveNormal) * waveForward;
            for (int i = 0; i < shardFeet.Length; i++)
            {
                Vector3 heading = Quaternion.AngleAxis(i * 137.508f, waveNormal) * waveForward;
                shardGrounded[i] = GroundPoint(heading, 1.2f + Noise(i + 4) * 3.3f, out shardFeet[i]);
            }
        }

        internal bool Render(Transform startMarker, Transform endMarker, float now)
        {
            if (!view || !view.isActiveAndEnabled) view = Camera.main;
            eye = view ? view.transform.position : owner.position - owner.forward * 6f;
            canFrameSweep = view != null && !view.orthographic;
            if (canFrameSweep)
            {
                Transform cameraTransform = view.transform;
                // Use a soft ceiling inside the existing lens. Only the illustrative
                // reach above the blade is folded; authored camera and hit geometry stay intact.
                float topSlope = Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad) * .86f;
                topPlane = cameraTransform.up - cameraTransform.forward * topSlope;
            }
            vertexCount = triangleCount = 0;
            worldToMesh = root.transform.worldToLocalMatrix;
            Vector3 start = startMarker.position;
            Vector3 end = endMarker.position;
            float elapsed = now - swingStart;
            bool firstRelease = false;
            if (attack != null)
            {
                start = bladeStart.position;
                end = bladeEnd.position;
                // Capture the actual acceleration into contact, not an authored slash plane.
                if (elapsed >= attack.HitStart - (Heavy ? .22f : .14f) && elapsed <= attack.HitEnd + .055f)
                    Sample(start, end, now);
                if (elapsed >= attack.HitStart) firstRelease = Release(now);
            }

            float windup = Heavy && Swinging && !released ? Mathf.Clamp01(elapsed / attack.HitStart) : 0f;
            float awake = (now - awakeningAt) / AwakeningSeconds;
            bool awakening = awake >= 0f && awake < 1f;
            DrawBlade(start, end, now, windup, awakening ? awake : -1f);
            if (awakening || windup > 0f) DrawGather(start, end, now, awakening ? awake : windup, windup > 0f);
            if (released) DrawSweep(now);
            DrawContacts(now);
            if (now - waveAt < .72f) DrawShockwave(now);
            Upload();
            echoes.Render(now);
            return firstRelease;
        }

        private void DrawBlade(Vector3 start, Vector3 end, float now, float charge, float awakening)
        {
            Vector3 along = (end - start).normalized;
            Vector3 side = Vector3.Cross(along, owner.forward).normalized;
            if (side.sqrMagnitude < .1f) side = Vector3.Cross(along, Vector3.up).normalized;
            Vector3 up = Vector3.Cross(along, side).normalized;
            float gain = .60f + .29f * charge;
            Beam(start, end, .043f + .034f * charge, Ink(Ice, gain * .55f));
            Beam(start, end, .014f + .015f * charge, Ink(Silver, gain));
            for (int track = 0; track < 2; track++)
            {
                Vector3 previous = start;
                for (int i = 1; i <= 14; i++)
                {
                    float t = i / 14f;
                    float angle = 14f * t - now * (track == 0 ? 11f : 16f) + track * 2.7f;
                    float radius = (.050f + charge * .064f) * Mathf.Sin(t * Mathf.PI);
                    Vector3 next = Vector3.Lerp(start, end, t) + (side * Mathf.Sin(angle) + up * Mathf.Cos(angle)) * radius;
                    Beam(previous, next, track == 0 ? .015f : .010f, Ink(track == 0 ? Ice : Gold, gain));
                    previous = next;
                }
            }

            for (int i = 0; i < 4; i++)
            {
                float t = Mathf.Repeat(now * (1.01f + charge) + i / 4f, 1f);
                float angle = now * 5.5f + i * 2.12f;
                Vector3 radial = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                Vector3 point = Vector3.Lerp(start, end, t) + radial * (.055f + .023f * Noise(i));
                Crystal(point, (along * .75f + radial * .5f).normalized, .075f + .027f * Noise(i + 17),
                    .021f, Ice, .77f);
                if ((i & 1) == 0)
                    Bolt(point, point + along * .095f + radial * .035f, .018f, .008f,
                        i == 0 ? Gold : Ice, .85f, Mathf.FloorToInt(now * 19f) + i * 31, 4, false);
            }

            if (awakening < 0f) return;
            float travel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.1f, .63f, awakening));
            Vector3 flare = Vector3.Lerp(start, end, travel);
            Star(flare, along, side, .14f + .11f * Mathf.Sin(awakening * Mathf.PI), Ink(Silver, .82f));
            Bolt(Vector3.Lerp(start, end, Mathf.Max(0f, travel - .27f)), flare, .13f, .015f,
                Gold, 1f - awakening, Mathf.FloorToInt(now * 24f), 8, true);
        }

        private void DrawGather(Vector3 start, Vector3 end, float now, float phase, bool heavy)
        {
            float alpha = heavy ? Mathf.Lerp(.32f, .83f, phase) : .63f * Mathf.Sin(phase * Mathf.PI);
            Vector3 target = Vector3.Lerp(start, end, heavy ? .38f + .48f * phase : phase);
            Vector3 center = owner.position;
            for (int i = 0; i < (heavy ? 8 : 4); i++)
            {
                float spin = i * 2.39996f + now * (heavy ? 5f + phase * 8f : 4f);
                Vector3 dir = new(Mathf.Cos(spin), 0f, Mathf.Sin(spin));
                Vector3 origin = center + dir * (heavy ? 1.05f + .4f * Noise(i) : .78f) +
                    Vector3.up * (.21f + 1.37f * Noise(i + 9));
                Vector3 point = Vector3.Lerp(origin, target, Mathf.Repeat(now * (2f + phase * 3f) + i * .23f, .7f));
                Bolt(point, target, .11f, i % 3 == 0 ? .019f : .012f, i % 3 == 0 ? Gold : Ice,
                    alpha, i * 17 + Mathf.FloorToInt(now * 21f), 7, i % 3 == 0);
                if (heavy && (i & 1) == 0)
                    Crystal(point, (target - point).normalized, .12f + .11f * Noise(i), .042f, Ice, alpha);
            }
            if (!FindGround(center + Vector3.up * .24f, out var floor)) return;
            Vector3 foot = floor.point + floor.normal * .038f;
            RuneRing(foot, floor.normal, heavy ? .90f + .21f * phase : .40f + phase * 1.07f, now * 1.9f,
                Ink(Ice, alpha));
            RuneRing(foot + floor.normal * .008f, floor.normal, heavy ? 1.29f + .18f * phase : .59f + phase * 1.12f,
                -now * 1.4f, Ink(Gold, alpha * .84f));
        }

        private void Sample(Vector3 start, Vector3 end, float now)
        {
            Vector3 raw = end - start;
            if (raw.sqrMagnitude < .0001f) return;
            Vector3 direction = raw.normalized;
            if (poseCount > 0)
            {
                Pose last = poses[poseCount - 1];
                float gap = now - last.At;
                if (gap < .003f) return;
                if ((last.Base - start).sqrMagnitude > 1.7f || gap > .30f) poseCount = 0;
                else if (Vector3.Dot(direction, last.Axis) > .9998f && (last.Base - start).sqrMagnitude < .00008f) return;
                else if (gap > .018f)
                {
                    int steps = Mathf.Min(5, Mathf.CeilToInt(gap / .012f));
                    for (int i = 1; i < steps; i++)
                    {
                        float t = (float)i / steps;
                        Append(Vector3.Lerp(last.Base, start, t), Vector3.Slerp(last.Axis, direction, t),
                            Mathf.Lerp(last.At, now, t));
                    }
                }
            }
            Append(start, direction, now);
        }

        private void Append(Vector3 point, Vector3 axis, float at)
        {
            if (poseCount == PoseCapacity)
            {
                Array.Copy(poses, 1, poses, 0, PoseCapacity - 1);
                poseCount--;
            }
            poses[poseCount++] = new Pose(point, axis, at);
        }

        private void DrawSweep(float now)
        {
            float life = index switch { 0 => .23f, 1 => .29f, 2 => .34f, _ => .41f };
            float age = (now - releaseAt) / life;
            if (age >= 1f || poseCount < 2) return;
            float opacity = Mathf.Clamp01(1f - age);
            float length = index switch { 0 => 1.80f, 1 => 2.28f, 2 => 2.77f, _ => 3.39f };
            length *= Mathf.Lerp(.80f, 1.06f, Mathf.SmoothStep(0f, 1f, age * 2.7f));

            float sweepLast = poseCount - 1f;
            for (int i = 0; i < poseCount; i++)
            {
                Pose pose = poses[i];
                float along = i / sweepLast;
                float taper = Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(along * Mathf.PI)));
                float radius = length * Mathf.Lerp(.59f, 1f, taper);
                Vector3 extended = pose.Axis * radius;
                Vector3 curl = Vector3.zero;
                if (canFrameSweep && Vector3.Dot(topPlane, pose.Axis) > .001f)
                {
                    float ceiling = -Vector3.Dot(topPlane, pose.Base - eye);
                    float over = (Vector3.Dot(topPlane, extended) - ceiling) / topPlane.sqrMagnitude;
                    // A feathered bend keeps the leading edge curved at the screen boundary.
                    const float knee = .39f;
                    float bend = over < -knee ? 0f : over >= knee ? over : (over + knee) * (over + knee) / (4f * knee);
                    curl -= topPlane * bend;
                }
                sweep[i] = new SweepSample
                {
                    Base = pose.Base, Direction = pose.Axis, Curl = curl, Length = radius,
                    Taper = taper, Along = along,
                    Fade = opacity * Mathf.Lerp(.54f, 1f, Mathf.Clamp01(1f - (now - pose.At) / .62f)) *
                        Mathf.Lerp(.56f, 1f, taper)
                };
            }

            for (int i = 1; i < poseCount; i++)
            {
                SweepSample a = sweep[i - 1];
                SweepSample b = sweep[i];
                SweepBand(a, b, .32f, .83f, Deep, .70f);
                SweepBand(a, b, .46f, .91f, Ice, .81f);
                SweepBand(a, b, .66f, .82f, Silver, .97f);
                SweepBand(a, b, .92f, 1f, Gold, .89f);
                if (Heavy || index > 0)
                {
                    float shiftA = Mathf.Sin(a.Along * 22f - age * 16f) * .045f;
                    float shiftB = Mathf.Sin(b.Along * 22f - age * 16f) * .045f;
                    Quad(Edge(a, .55f + shiftA), Edge(a, .60f + shiftA), Edge(b, .55f + shiftB), Edge(b, .60f + shiftB),
                        Ink(Ice, 0f), Ink(Silver, a.Fade * .62f), Ink(Ice, 0f), Ink(Silver, b.Fade * .62f));
                }
            }

            int stride = Mathf.Max(1, Mathf.CeilToInt((poseCount - 2) / (Heavy ? 7f : 5f)));
            int pulse = Mathf.FloorToInt(now * 36f);
            for (int i = 1; i < poseCount - 1; i += stride)
            {
                SweepSample sample = sweep[i];
                float fade = opacity * sample.Taper;
                Vector3 edge = Edge(sample, .98f);
                Vector3 before = Edge(sweep[i - 1], .98f);
                Vector3 motion = (edge - before).normalized;
                Beam(edge - motion * (.22f + length * .13f), edge + motion * .035f,
                    .022f + length * .006f, Ink(i % 2 == 0 ? Silver : Ice, fade));
                if (Heavy || index == 1)
                {
                    SweepSample after = sweep[Mathf.Min(i + stride, poseCount - 1)];
                    Vector3 tail = Edge(sample, .86f);
                    Bolt(tail, Edge(after, .981f), .13f, Heavy ? .035f : .025f, Gold,
                        fade, i * 11 + pulse, Heavy ? 7 : 5, Heavy);
                    if (Heavy && i % 2 != 0)
                        Bolt(before, Vector3.Lerp(edge, tail, .6f), .071f, .018f, Silver,
                            fade * .72f, i * 59 + pulse * 3, 4, false);
                }
                if (index >= 2 || Heavy)
                    Crystal(edge + motion * (.13f * age), sample.Direction + motion, .22f + .18f * Noise(i),
                        .045f, Ice, fade * .70f);
            }
        }

        private static Vector3 Edge(SweepSample sample, float fraction) =>
            sample.At(Mathf.Lerp(.74f, fraction, sample.Taper));

        private void SweepBand(SweepSample a, SweepSample b, float inner, float outer, Color color, float fill)
        {
            Quad(Edge(a, inner), Edge(a, outer), Edge(b, inner), Edge(b, outer),
                Ink(color, 0f), Ink(color, a.Fade * fill), Ink(color, 0f), Ink(color, b.Fade * fill));
        }

        private void DrawContacts(float now)
        {
            for (int j = 0; j < contacts.Length; j++)
            {
                Contact contact = contacts[j];
                if (!contact.Active) continue;
                bool heavy = contact.Style < 0;
                float age = (now - contact.At) / (heavy ? .43f : .28f);
                if (age >= 1f) { contacts[j].Active = false; continue; }
                float alpha = 1f - age;
                Vector3 point = contact.Point;
                float power = heavy ? 1.16f : .48f + contact.Style * .16f;
                if (contact.Killed) power *= 1.10f;
                Vector3 facing = (eye - point).normalized;
                Vector3 sideways = Vector3.Cross(Vector3.up, facing).normalized;
                if (sideways.sqrMagnitude < .01f) sideways = owner.right;
                Vector3 upwards = Vector3.Cross(facing, sideways);
                float size = power * (.73f + age * .80f);
                Star(point, upwards, sideways, size, Ink(Ice, alpha * .77f));
                Star(point, (upwards + sideways).normalized, (upwards - sideways).normalized,
                    size * .83f, Ink(Gold, alpha * .94f));
                float flash = 1f - Mathf.SmoothStep(0f, 1f, age * 3.6f);
                Star(point, upwards, sideways, size * .46f, Ink(Silver, flash * alpha));
                if (heavy && flash > .04f)
                    Star(point, (upwards - sideways * .35f).normalized, sideways, size * 1.03f,
                        Ink(Silver, flash * .88f));
                for (int i = 0; i < (heavy ? 12 : 7); i++)
                {
                    float r = i * 2.39996f + j;
                    Vector3 direction = new Vector3(Mathf.Cos(r), Noise(i + j) - .21f, Mathf.Sin(r)).normalized;
                    Vector3 tail = point + direction * (size * (.24f + age));
                    Vector3 tip = point + direction * (size * (1.07f + .70f * Noise(i + 2) + age));
                    Beam(tail, tip, (.045f + .023f * Noise(i)) * alpha, Ink(i % 3 == 0 ? Silver : Gold, alpha));
                    if ((i & 1) == 0)
                    {
                        Crystal(tail, direction + Vector3.up * .6f, power * (.20f + .20f * Noise(i)),
                            .063f, Ice, alpha);
                        if (heavy) Bolt(point, tail, .087f, .017f, i % 4 == 0 ? Gold : Ice,
                            alpha, i + j * 15 + Mathf.FloorToInt(now * 34f), 5, (i & 3) == 0);
                    }
                }
            }
        }

        private void DrawShockwave(float now)
        {
            float age = (now - waveAt) / .72f;
            float first = Mathf.Clamp01(age * 1.43f);
            float second = Mathf.Clamp01(age * 1.16f);
            DrawGroundFront(iceFront, Mathf.Lerp(.55f, 4.80f, first), Ink(Ice, (1f - first) * .92f), now, false);
            DrawGroundFront(goldFront, Mathf.Lerp(.40f, 4.50f, second), Ink(Gold, (1f - second) * .89f), now, true);
            RuneRing(waveOrigin, waveNormal, .85f + age * .31f, now * 3.4f, Ink(Gold, (1f - age) * .90f));
            RuneRing(waveOrigin - waveNormal * .005f, waveNormal, 1.27f + age * .47f, -now * 2.65f,
                Ink(Ice, (1f - age) * .84f));

            for (int i = 0; i < shardFeet.Length; i++)
            {
                if (!shardGrounded[i]) continue;
                float distance = Vector3.Distance(waveOrigin, shardFeet[i]);
                float onset = Mathf.InverseLerp(.55f, 4.80f, distance) / 1.43f;
                float localAge = age - onset;
                if (localAge < 0f) continue;
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .17f, localAge));
                float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, 1f, age));
                if (rise * fade < .02f) continue;
                Vector3 foot = shardFeet[i];
                Vector3 drift = Vector3.ProjectOnPlane(foot - waveOrigin, waveNormal).normalized;
                Vector3 tangent = Vector3.Cross(waveNormal, drift);
                float height = (.34f + .83f * Noise(i + 23)) * rise * Mathf.Lerp(.63f, 1f, fade);
                Crystal(foot, (waveNormal + drift * .39f).normalized, height, height * .20f, Ice, fade);
                Crystal(foot - drift * .11f, (waveNormal - drift * .48f).normalized,
                    height * .56f, height * .13f, Deep, fade * .92f);
                float daughter = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.07f, .26f, localAge));
                if (daughter > .05f && fade > .12f)
                {
                    Crystal(foot + tangent * .12f, waveNormal + tangent * .48f,
                        height * daughter * .46f, height * .082f, Ice, fade * .83f);
                    Crystal(foot - tangent * .14f, waveNormal - tangent * .38f + drift * .24f,
                        height * daughter * .29f, height * .061f, Silver, fade * .60f);
                }
                if (age > .63f && fade > .03f)
                {
                    Vector3 tip = foot + waveNormal * (height + .2f * localAge) + drift * localAge * .23f;
                    Beam(tip - waveNormal * .11f, tip, .019f, Ink(Ice, fade * .80f));
                }
            }
        }

        private void DrawGroundFront(GroundFront front, float radius, Color tint, float now, bool gold)
        {
            if (tint.a < .015f) return;
            if (now >= front.NextProbe)
            {
                front.NextProbe = now + GroundResampleSeconds;
                SampleGroundFront(front, radius, gold);
            }

            int pulse = Mathf.FloorToInt(now * 33f);
            for (int i = 1; i <= GroundSegments; i++)
            {
                if (!front.Segments[i]) continue;
                Vector3 a = front.Points[i - 1];
                Vector3 b = front.Points[i];
                float flow = .73f + .27f * Mathf.Sin(i * .75f - now * (gold ? 19f : 13f));
                GroundStrip(a, b, waveNormal, gold ? .135f : .19f, Ink(tint, tint.a * flow));
                GroundStrip(a, b, waveNormal, gold ? .046f : .062f, Ink(Silver, tint.a));
                if (!gold || i % 4 != 0) continue;
                if (front.RayVisible[i])
                    GroundStrip(front.Rays[i], b, waveNormal, .048f, Ink(Gold, tint.a * flow));
                Vector3 tip = b + waveNormal * (.09f + .19f * Noise(i + pulse));
                Bolt(a, tip, .078f, .022f, Gold, tint.a * flow, i + pulse * 17, 5, true);
            }
        }

        private void SampleGroundFront(GroundFront front, float radius, bool gold)
        {
            bool previous = false;
            for (int i = 0; i <= GroundSegments; i++)
            {
                Vector3 dir = groundHeadings[i];
                bool valid = GroundPoint(dir, radius, out front.Points[i]);
                front.Segments[i] = i > 0 && previous && valid &&
                    Mathf.Abs(front.Points[i].y - front.Points[i - 1].y) <= .26f &&
                    !Occluded(front.Points[i - 1], front.Points[i]);
                if (gold && i % 4 == 0)
                    front.RayVisible[i] = front.Segments[i] &&
                        GroundPoint(dir, radius * .69f, out front.Rays[i]) &&
                        !Occluded(front.Rays[i], front.Points[i]);
                previous = valid;
            }
        }

        private bool GroundPoint(Vector3 direction, float radius, out Vector3 point)
        {
            Vector3 probe = waveOrigin + direction * radius;
            point = default;
            if (!FindGround(probe + Vector3.up * .48f, out var floor)) return false;
            Vector3 p = floor.point + floor.normal * .046f;
            if (Mathf.Abs(p.y - waveOrigin.y) > .65f || Occluded(waveOrigin, p)) return false;
            point = p;
            return true;
        }

        private bool FindGround(Vector3 origin, out RaycastHit floor)
        {
            int count = Physics.RaycastNonAlloc(origin + Vector3.up * .28f, Vector3.down, hits, 1.64f, ~0,
                QueryTriggerInteraction.Ignore);
            floor = default;
            if (count == hits.Length) return false;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance >= nearest || hit.normal.y < .72f || hit.transform.IsChildOf(owner) ||
                    hit.collider.GetComponentInParent<Damageable>() != null) continue;
                nearest = hit.distance;
                floor = hit;
            }
            return floor.collider != null;
        }

        private bool Occluded(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            int count = Physics.RaycastNonAlloc(from + Vector3.up * .15f, delta.normalized, hits, delta.magnitude, ~0,
                QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return true;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (!hit.transform.IsChildOf(owner) && hit.collider.GetComponentInParent<Damageable>() == null)
                    return true;
            }
            return false;
        }

        private void RuneRing(Vector3 center, Vector3 normal, float radius, float spin, Color color)
        {
            if (color.a < .01f) return;
            Vector3 across = Vector3.ProjectOnPlane(owner.right, normal).normalized;
            Vector3 tangent = Vector3.Cross(normal, across);
            Vector3 previous = center + across * radius;
            for (int i = 1; i <= 36; i++)
            {
                float a = i * (Mathf.PI * 2f / 36f);
                Vector3 p = center + (across * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * radius;
                GroundStrip(previous, p, normal, .026f, color);
                previous = p;
                if (i % 3 != 0) continue;
                a += spin;
                Vector3 radial = across * Mathf.Cos(a) + tangent * Mathf.Sin(a);
                Vector3 side = Vector3.Cross(normal, radial);
                Vector3 origin = center + radial * (radius * .84f);
                GroundStrip(origin - side * .085f, origin + radial * .072f, normal, .018f, color);
                GroundStrip(origin + radial * .072f, origin + side * .085f, normal, .018f, color);
                GroundStrip(origin, origin - radial * .084f, normal, .016f, Ink(Silver, color.a * .91f));
            }
        }

        private void Bolt(Vector3 start, Vector3 end, float jag, float width, Color color, float alpha,
            int seed, int steps, bool fork)
        {
            Vector3 direction = (end - start).normalized;
            Vector3 side = Vector3.Cross(direction, (eye - start).normalized).normalized;
            Vector3 height = Vector3.Cross(side, direction);
            Vector3 previous = start;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float envelope = Mathf.Sin(t * Mathf.PI);
                Vector3 point = Vector3.Lerp(start, end, t) + envelope * jag *
                    (side * (Noise(seed + i * 5) * 2f - 1f) + height * (Noise(seed + i * 11) - .5f));
                Beam(previous, point, width * (1f - .50f * t), Ink(color, alpha));
                if (fork && i == steps / 2)
                {
                    Vector3 elbow = point + direction * jag * .52f + side * jag * .7f;
                    Beam(point, elbow, width * .66f, Ink(Silver, alpha * .76f));
                    Beam(elbow, elbow + direction * jag * .46f - side * jag * .40f,
                        width * .36f, Ink(color, alpha * .58f));
                }
                previous = point;
            }
        }

        private void Crystal(Vector3 foot, Vector3 axis, float height, float width, Color tint, float opacity)
        {
            axis.Normalize();
            Vector3 side = Vector3.Cross(axis, Vector3.forward).normalized;
            if (side.sqrMagnitude < .1f) side = Vector3.Cross(axis, Vector3.right).normalized;
            Vector3 up = Vector3.Cross(axis, side).normalized;
            Vector3 point = foot + axis * height;
            Vector3 center = foot + axis * height * .31f;
            Vector3 a = center + side * width;
            Vector3 b = center + up * width * .67f;
            Vector3 c = center - side * width;
            Vector3 d = center - up * width * .67f;
            Color edge = Ink(Silver, opacity);
            Color blue = Ink(tint, opacity * .79f);
            Color dark = Ink(Deep, opacity * .68f);
            Triangle(a, b, point, edge, blue, edge);
            Triangle(b, c, point, blue, dark, edge);
            Triangle(c, d, point, dark, blue, edge);
            Triangle(d, a, point, blue, edge, edge);
            Triangle(foot, b, a, dark, blue, edge);
            Triangle(foot, c, b, dark, dark, blue);
            Triangle(foot, d, c, dark, blue, dark);
            Triangle(foot, a, d, dark, edge, blue);
        }

        private void Star(Vector3 center, Vector3 vertical, Vector3 horizontal, float size, Color color)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 dir = i == 0 ? vertical : i == 1 ? horizontal : i == 2 ? -vertical : -horizontal;
                Vector3 side = (i & 1) == 0 ? horizontal : vertical;
                Vector3 tip = center + dir * size * ((i & 1) == 0 ? 1f : .65f);
                Vector3 baseA = center + side * size * .12f;
                Vector3 baseB = center - side * size * .12f;
                Triangle(baseA, baseB, tip, color, color, Ink(color, color.a * .13f));
            }
        }

        private void GroundStrip(Vector3 a, Vector3 b, Vector3 normal, float width, Color color)
        {
            Vector3 side = Vector3.Cross((b - a).normalized, normal) * width * .5f;
            Quad(a - side, a + side, b - side, b + side, color, color, color, color);
        }

        private void Beam(Vector3 a, Vector3 b, float width, Color color)
        {
            Vector3 side = Vector3.Cross((b - a).normalized, (eye - (a + b) * .5f).normalized) * width * .5f;
            if (side.sqrMagnitude < 1e-8f) return;
            Quad(a - side, a + side, b - side * .33f, b + side * .33f, color, color, color, color);
        }

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color x, Color y, Color z)
        {
            if (vertexCount + 3 > vertices.Length || triangleCount + 3 > triangles.Length) return;
            int at = vertexCount;
            Vertex(a, x);
            Vertex(b, y);
            Vertex(c, z);
            triangles[triangleCount++] = at;
            triangles[triangleCount++] = at + 1;
            triangles[triangleCount++] = at + 2;
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color w, Color x, Color y, Color z)
        {
            if (vertexCount + 4 > vertices.Length || triangleCount + 6 > triangles.Length) return;
            int at = vertexCount;
            Vertex(a, w);
            Vertex(b, x);
            Vertex(c, y);
            Vertex(d, z);
            triangles[triangleCount++] = at;
            triangles[triangleCount++] = at + 1;
            triangles[triangleCount++] = at + 2;
            triangles[triangleCount++] = at + 1;
            triangles[triangleCount++] = at + 3;
            triangles[triangleCount++] = at + 2;
        }

        private void Vertex(Vector3 point, Color color)
        {
            vertices[vertexCount] = worldToMesh.MultiplyPoint3x4(point);
            colors[vertexCount++] = color;
        }

        private void Upload()
        {
            renderer.enabled = triangleCount > 0;
            if (!renderer.enabled) return;
            mesh.Clear(false);
            mesh.SetVertices(vertices, 0, vertexCount);
            mesh.SetColors(colors, 0, vertexCount);
            mesh.SetIndices(triangles, 0, triangleCount, MeshTopology.Triangles, 0, true);
        }

        private static Color Ink(Color color, float alpha) => new(color.r, color.g, color.b, Mathf.Clamp01(alpha));

        private static float Noise(int seed)
        {
            uint bits = unchecked((uint)seed * 747796405u + 2891336453u);
            bits = ((bits >> ((int)(bits >> 28) + 4)) ^ bits) * 277803737u;
            return ((bits >> 22) ^ bits) / (float)uint.MaxValue;
        }

        public void Dispose()
        {
            echoes.Dispose();
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(root);
        }
    }
}
