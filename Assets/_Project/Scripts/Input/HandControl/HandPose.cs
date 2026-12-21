using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ShadowArena.Input
{
    internal enum HandSide { Unknown, Left, Right }

    internal sealed class HandPose
    {
        private readonly float[] values;
        private readonly int offset;
        public HandSide Side => values[offset] < 0 ? HandSide.Left : values[offset] > 0 ? HandSide.Right : HandSide.Unknown;

        public HandPose(float[] values, int index)
        {
            this.values = values;
            offset = index * 64;
        }

        public Vector2 Joint(int index) => new(values[offset + 1 + index * 3], values[offset + 2 + index * 3]);
        public float Confidence(int index) => values[offset + 3 + index * 3];
    }

    internal static class HandVision
    {
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        private const string Library = "ShadowArenaHandVision";
        [DllImport(Library, EntryPoint = "SAHandPermission")] private static extern int GetPermission();
        [DllImport(Library, EntryPoint = "SAHandRequestPermission")] private static extern void RequestAccess();
        [DllImport(Library, EntryPoint = "SAHandTrack")] private static extern int TrackNative(
            [In] Color32[] pixels, int width, int height, int rotation, int mirrored, [Out] float[] buffer, int capacity);

        public static bool Supported => true;
        public static int Permission() => GetPermission();
        public static void Request() => RequestAccess();
        public static HandPose[] Track(Color32[] pixels, int width, int height, int rotation, bool mirrored)
        {
            var buffer = new float[128];
            int count = TrackNative(pixels, width, height, rotation, mirrored ? 1 : 0, buffer, buffer.Length);
            if (count < 0) throw new InvalidOperationException($"Apple Vision hand request failed ({count}).");
            if (count == 0) return Array.Empty<HandPose>();
            var poses = new HandPose[count];
            for (int i = 0; i < count; ++i) poses[i] = new HandPose(buffer, i);
            return poses;
        }
#else
        public static bool Supported => false;
        public static int Permission() => 1;
        public static void Request() { }
        public static HandPose[] Track(Color32[] pixels, int width, int height, int rotation, bool mirrored) =>
            throw new PlatformNotSupportedException("This hand tracking backend requires macOS.");
#endif
    }
}
