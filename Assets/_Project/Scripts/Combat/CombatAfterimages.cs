using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ShadowArena.Combat
{
    internal sealed class CombatAfterimages : IDisposable
    {
        private const float Lifetime = .21f;
        private static readonly Color ShadowTint = new(.39f, .20f, .71f, .42f);
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new();
        private readonly SkinnedMeshRenderer[] bodies;
        private readonly Snapshot[] snapshots = { new(), new(), new() };
        private int cursor;

        private sealed class Snapshot
        {
            internal Mesh[] Meshes;
            internal Matrix4x4[] Transforms;
            internal bool[] Visible;
            internal float Expires;
            internal float Duration;
            internal Color Color;
            internal bool Sword;
        }

        internal CombatAfterimages(Transform owner, Material source)
        {
            bodies = owner.GetComponentsInChildren<SkinnedMeshRenderer>();
            material = new Material(source) { name = "Kael afterimage alpha blend" };
            material.SetFloat("_VertexColorWeight", 0f);
            material.SetFloat("_DestinationBlend", (float)BlendMode.OneMinusSrcAlpha);
            foreach (Snapshot slot in snapshots)
            {
                slot.Meshes = new Mesh[bodies.Length];
                slot.Transforms = new Matrix4x4[bodies.Length];
                slot.Visible = new bool[bodies.Length];
            }
        }

        internal void Capture(float now) => Capture(now, ShadowTint, Lifetime, false);

        internal void CaptureSword(float now, Color tint) => Capture(now, tint, .15f, true);

        private void Capture(float now, Color tint, float duration, bool sword)
        {
            Snapshot slot = snapshots[cursor];
            cursor = (cursor + 1) % snapshots.Length;
            slot.Expires = now + duration;
            slot.Duration = duration;
            slot.Color = tint;
            slot.Sword = sword;
            for (int i = 0; i < bodies.Length; i++)
            {
                SkinnedMeshRenderer body = bodies[i];
                slot.Visible[i] = body.enabled && body.gameObject.activeInHierarchy && body.sharedMesh != null;
                if (!slot.Visible[i]) continue;
                slot.Meshes[i] ??= new Mesh { name = "Frozen Kael pose" };
                body.BakeMesh(slot.Meshes[i]);
                slot.Transforms[i] = body.localToWorldMatrix;
            }
        }

        internal void Render(float now)
        {
            foreach (Snapshot slot in snapshots)
            {
                if (slot.Expires <= now) continue;
                float fade = (slot.Expires - now) / slot.Duration;
                Color tint = slot.Color;
                tint.a *= fade;
                properties.SetColor(Tint, tint);
                for (int i = 0; i < slot.Meshes.Length; i++)
                    if (slot.Visible[i])
                        Graphics.DrawMesh(slot.Meshes[i], slot.Transforms[i], material, bodies[i].gameObject.layer,
                            null, 0, properties, ShadowCastingMode.Off, false);
            }
        }

        internal void Clear()
        {
            foreach (Snapshot slot in snapshots) slot.Expires = 0f;
        }

        internal void ClearSword()
        {
            foreach (Snapshot slot in snapshots)
                if (slot.Sword) slot.Expires = 0f;
        }

        public void Dispose()
        {
            foreach (Snapshot slot in snapshots)
                foreach (Mesh pose in slot.Meshes)
                    if (pose != null) Object.Destroy(pose);
            Object.Destroy(material);
        }
    }
}
