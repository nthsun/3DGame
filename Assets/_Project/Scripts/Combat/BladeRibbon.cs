using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowArena.Combat
{
    internal sealed class BladeRibbon : IDisposable
    {
        private const int Capacity = 24;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly Vector3[] roots = new Vector3[Capacity];
        private readonly Vector3[] tips = new Vector3[Capacity];
        private readonly float[] timestamps = new float[Capacity];
        private readonly Vector3[] vertices = new Vector3[Capacity * 3];
        private readonly Color[] colors = new Color[Capacity * 3];
        private readonly int[] indices = new int[(Capacity - 1) * 12];
        private int next;
        private int count;
        private Color hue;
        private float rootFraction;
        private float lifetime;
        private float spineFraction;
        private float spineBrightness;
        private bool smoothGaps;

        internal BladeRibbon(Transform parent, Material material)
        {
            var child = new GameObject("Animated sword ribbon");
            child.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Sword pose history" };
            mesh.MarkDynamic();
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            for (int i = 0; i < Capacity - 1; i++)
            {
                int p = i * 3;
                int t = i * 12;
                indices[t] = p;
                indices[t + 1] = p + 3;
                indices[t + 2] = p + 1;
                indices[t + 3] = p + 1;
                indices[t + 4] = p + 3;
                indices[t + 5] = p + 4;
                indices[t + 6] = p + 1;
                indices[t + 7] = p + 4;
                indices[t + 8] = p + 2;
                indices[t + 9] = p + 2;
                indices[t + 10] = p + 4;
                indices[t + 11] = p + 5;
            }
        }

        internal void Begin(Color color, float innerEdge, float seconds,
            float spine = .72f, float brightness = 0f, bool interpolate = false)
        {
            Clear();
            hue = color;
            rootFraction = innerEdge;
            lifetime = seconds;
            spineFraction = spine;
            spineBrightness = brightness;
            smoothGaps = interpolate;
        }

        internal void Write(Vector3 bladeBase, Vector3 bladeTip, float now)
        {
            Vector3 root = Vector3.Lerp(bladeBase, bladeTip, rootFraction);
            int last = (next - 1 + Capacity) % Capacity;
            if (count > 0 && (tips[last] - bladeTip).sqrMagnitude + (roots[last] - root).sqrMagnitude < 0.000025f) return;
            if (smoothGaps && count > 0)
            {
                float gap = now - timestamps[last];
                if (gap >= .09f || (roots[last] - root).sqrMagnitude > 1.44f)
                {
                    Clear();
                }
                else if (gap > .025f)
                {
                    // Bridge a slow frame using the observed blade orientations and exact endpoints.
                    int steps = Mathf.Clamp(Mathf.CeilToInt(gap / .02f), 2, 4);
                    Vector3 oldRoot = roots[last];
                    Vector3 oldBlade = tips[last] - oldRoot;
                    float oldTime = timestamps[last];
                    for (int step = 1; step < steps; step++)
                    {
                        float t = (float)step / steps;
                        Vector3 middle = Vector3.Lerp(oldRoot, root, t);
                        Vector3 span = Vector3.Slerp(oldBlade, bladeTip - root, t);
                        Append(middle, middle + span, Mathf.Lerp(oldTime, now, t));
                    }
                }
            }
            Append(root, bladeTip, now);
        }

        private void Append(Vector3 root, Vector3 tip, float now)
        {
            roots[next] = root;
            tips[next] = tip;
            timestamps[next] = now;
            next = (next + 1) % Capacity;
            count = Mathf.Min(count + 1, Capacity);
        }

        internal void Render(float now)
        {
            int oldest = (next - count + Capacity) % Capacity;
            while (count > 0 && now - timestamps[oldest] >= lifetime)
            {
                oldest = (oldest + 1) % Capacity;
                count--;
            }

            renderer.enabled = count > 1;
            if (!renderer.enabled) return;

            Transform basis = renderer.transform;
            for (int i = 0; i < count; i++)
            {
                int sample = (oldest + i) % Capacity;
                int v = i * 3;
                float age = Mathf.Clamp01((now - timestamps[sample]) / lifetime);
                float alpha = (1f - age) * (1f - age) * hue.a;
                Vector3 root = roots[sample];
                Vector3 tip = tips[sample];
                vertices[v] = basis.InverseTransformPoint(root);
                vertices[v + 1] = basis.InverseTransformPoint(Vector3.Lerp(root, tip, spineFraction));
                vertices[v + 2] = basis.InverseTransformPoint(tip);
                colors[v] = new Color(hue.r, hue.g, hue.b, 0f);
                Color spine = Color.Lerp(hue, Color.white, spineBrightness);
                spine.a = alpha;
                colors[v + 1] = spine;
                colors[v + 2] = new Color(hue.r, hue.g, hue.b, alpha * .12f);
            }

            mesh.Clear(false);
            mesh.SetVertices(vertices, 0, count * 3);
            mesh.SetColors(colors, 0, count * 3);
            mesh.SetIndices(indices, 0, (count - 1) * 12, MeshTopology.Triangles, 0);
        }

        internal void Clear()
        {
            count = next = 0;
            renderer.enabled = false;
        }

        public void Dispose() => UnityEngine.Object.Destroy(mesh);
    }
}
