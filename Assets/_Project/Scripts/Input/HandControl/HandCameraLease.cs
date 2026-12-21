using System;
using System.IO;
using System.Runtime.InteropServices;

namespace ShadowArena.Input
{
    // The Terminal launcher uses the same macOS advisory lock as the native Unity backend.
    internal static class HandCameraLease
    {
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        private const int ExclusiveNonBlocking = 2 | 4;
        [DllImport("libSystem.B.dylib")] private static extern uint getuid();
        [DllImport("libSystem.B.dylib")] private static extern int flock(int fd, int operation);
#endif

        internal static bool TryAcquire(out FileStream lease)
        {
            lease = null;
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
            try
            {
                lease = new FileStream($"/tmp/shadowarena-camera-{getuid()}.lock",
                    FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
                if (flock(lease.SafeFileHandle.DangerousGetHandle().ToInt32(), ExclusiveNonBlocking) == 0) return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // A hold or an inaccessible lock both make it unsafe to open the device.
            }
            lease?.Dispose();
            lease = null;
            return false;
#else
            return true;
#endif
        }
    }
}
