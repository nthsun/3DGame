using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowArena.Audio
{
    internal sealed class MusicStreamingPlayer
    {
        internal enum Cue { Village, Forest, NormalCombat, BossCombat, Treasure, FinalBoss, Victory }

        [Serializable]
        private sealed class Catalog
        {
            public string baseUrl;
            public Track[] tracks;
        }

        [Serializable]
        private sealed class Track
        {
            public string cue, file, downloadFile, title, artist, source, license, licenseUrl, changes, sha256;
            public int expectedBytes;
            public bool loop;
        }

        private sealed class Voice
        {
            public readonly AudioSource Source;
            public Cue? Cue;
            public string CachePath;
            public bool RuntimeClip;

            public Voice(AudioSource source) => Source = source;
        }

        private const long CacheLimit = 64L * 1024 * 1024;
        private const long TrackLimit = 24L * 1024 * 1024;
        private const float FadeSeconds = 2f;
        private const float DownloadDeadline = 150f;
        private const float FailureCooldown = 120f;
        private const string DirectAudioFlag = "-shadow-arena-direct-audio";
        private const float MusicGain = .35f;
        private static readonly object CacheLock = new();
        private static readonly Dictionary<string, int> Pinned = new();
        private static readonly HashSet<string> Evicting = new();
        private static bool downloadReserved;
        private static readonly Dictionary<Cue, float> RetryAfter = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCooldowns() => RetryAfter.Clear();

        private readonly Dictionary<Cue, Track> tracks = new();
        private readonly string cacheDirectory;
        private readonly string temporaryDirectory;
        private readonly Uri host;
        private Voice current, incoming;
        private Cue? wanted, loading;
        private Track loadingTrack;
        private UnityWebRequest request;
        private Task<bool> diskOperation;
        private string cachePath, partialPath;
        private bool requestIsDownload, waitingForReservation, preparingDownload, ownsReservation;
        private bool selectionFailed, prefetchRequested, prefetchStarted, prefetching;
        private float requestedAt, fadeElapsed;
        private float duckGain = 1f;
        private AudioClip fallback;

        internal MusicStreamingPlayer(AudioSource primary, AudioSource secondary)
        {
            current = new Voice(primary);
            incoming = new Voice(secondary);
            cacheDirectory = Path.Combine(Application.persistentDataPath, "ShadowArenaMusic", "v1");
            temporaryDirectory = Path.Combine(Application.temporaryCachePath, "ShadowArenaMusic");
            var asset = Resources.Load<TextAsset>("ShadowArenaMusicCatalog");
            if (asset == null) return;

            Catalog catalog;
            try { catalog = JsonUtility.FromJson<Catalog>(asset.text); }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"Invalid background music catalog: {exception.Message}");
                return;
            }
            if (catalog?.tracks == null) return;
            if (DirectAudioEnabled() && Uri.TryCreate(catalog.baseUrl, UriKind.Absolute, out Uri url) && url.Scheme == "https" &&
                string.IsNullOrEmpty(url.UserInfo) && string.IsNullOrEmpty(url.Query) &&
                string.IsNullOrEmpty(url.Fragment) && url.AbsolutePath.EndsWith("/", StringComparison.Ordinal))
                host = url;

            foreach (Track track in catalog.tracks)
            {
                if (track != null && Enum.TryParse(track.cue, out Cue cue) && SafeFile(track.file) && SafeFile(Uri.UnescapeDataString(track.downloadFile ?? track.file), true) &&
                    AudioFormat(track.file) == AudioFormat(track.downloadFile ?? track.file) &&
                    track.expectedBytes > 0 && track.expectedBytes <= TrackLimit &&
                    track.sha256?.Length == 64 && track.sha256.All(Uri.IsHexDigit))
                    tracks.TryAdd(cue, track);
            }
        }

        private static bool DirectAudioEnabled()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(DirectAudioPreferenceKey,
                Array.Exists(Environment.GetCommandLineArgs(), arg => arg == DirectAudioFlag));
#elif DEVELOPMENT_BUILD
            return Debug.isDebugBuild && Array.Exists(Environment.GetCommandLineArgs(), arg => arg == DirectAudioFlag);
#else
            return false;
#endif
        }

#if UNITY_EDITOR
        private const string DirectAudioMenu = "Shadow Arena/Audio/Enable Direct URL Music";
        private static string DirectAudioPreferenceKey => $"ShadowArena.Audio.DirectUrl:{Application.dataPath}";

        [UnityEditor.MenuItem(DirectAudioMenu)]
        private static void ToggleDirectAudio()
        {
            bool enabled = !DirectAudioEnabled();
            UnityEditor.EditorPrefs.SetBool(DirectAudioPreferenceKey, enabled);
            UnityEditor.Menu.SetChecked(DirectAudioMenu, enabled);
        }

        [UnityEditor.MenuItem(DirectAudioMenu, true)]
        private static bool ValidateDirectAudioMenu()
        {
            UnityEditor.Menu.SetChecked(DirectAudioMenu, DirectAudioEnabled());
            return !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;
        }
#endif

        internal IEnumerable<(string Title, string Artist, string License, string Source, string LicenseUrl, string Changes)> Credits
        {
            get
            {
                foreach (Track track in tracks.Values)
                    yield return (track.title, track.artist, track.license, track.source, track.licenseUrl, track.changes);
            }
        }

        private static bool SafeFile(string name, bool remote = false) =>
            !string.IsNullOrEmpty(name) && AudioFormat(name) != AudioType.UNKNOWN &&
            name.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '.' or '_' ||
                (remote && (c is >= 'A' and <= 'Z' or ' ')));

        private static AudioType AudioFormat(string name) => Path.GetExtension(name)?.ToLowerInvariant() switch
        {
            ".ogg" => AudioType.OGGVORBIS,
            ".wav" => AudioType.WAV,
            ".mp3" => AudioType.MPEG,
            _ => AudioType.UNKNOWN
        };

        internal void EnsureFallback(AudioClip clip, float level)
        {
            fallback = clip;
            if (current.Source.clip == null && clip != null)
            {
                current.Source.clip = clip;
                current.Source.loop = true;
                current.Source.volume = level * duckGain;
                current.Source.Play();
            }
            else if (current.Source.clip != null && current.Source.loop && !current.Source.isPlaying)
            {
                current.Source.Play();
            }
        }

        internal void Select(Cue cue)
        {
            if (wanted == cue) return;
            wanted = cue;
            selectionFailed = false;
            if (prefetching && loading == cue)
            {
                prefetching = false;
                return;
            }
            CancelLoad();
            if (current.Cue == cue && incoming.Source.clip != null)
            {
                (current, incoming) = (incoming, current);
                fadeElapsed = Mathf.Clamp(FadeSeconds - fadeElapsed, 0f, FadeSeconds);
            }
        }

        internal void PrefetchFinalBoss()
        {
            if (host != null) prefetchRequested = true;
        }

        internal void Tick(float now, float delta, bool ducking, float fallbackGain)
        {
            float referenceGain = current.RuntimeClip ? MusicGain : fallbackGain;
            duckGain = Mathf.MoveTowards(duckGain, ducking ? .74f : 1f,
                delta * (ducking ? 3f : .9f) / referenceGain);
            if (incoming.Source.clip != null)
            {
                fadeElapsed += delta;
                float blend = Mathf.Clamp01(fadeElapsed / FadeSeconds);
                current.Source.volume = Gain(current, fallbackGain) * (1f - blend);
                incoming.Source.volume = Gain(incoming, fallbackGain) * blend;
                if (blend < 1f) return;
                ClearVoice(current);
                (current, incoming) = (incoming, current);
            }

            current.Source.volume = Gain(current, fallbackGain);
            if (loading != null)
            {
                AdvanceLoad(now);
                return;
            }

            if (wanted != null && wanted != current.Cue && !selectionFailed)
            {
                BeginLoad(wanted.Value, false);
                return;
            }
            if (prefetchRequested && !prefetchStarted && wanted != Cue.FinalBoss && wanted != Cue.Victory)
                prefetchStarted = BeginLoad(Cue.FinalBoss, true);
        }

        private bool BeginLoad(Cue cue, bool cacheOnly)
        {
            if (!tracks.TryGetValue(cue, out Track track)) return false;
            string path = Path.Combine(cacheDirectory, track.file);
            if (!TryPin(path)) return false;
            loading = cue;
            loadingTrack = track;
            cachePath = path;
            prefetching = cacheOnly;
            diskOperation = Task.Run(() => UseCachedFile(path, track));
            return true;
        }

        private float Gain(Voice voice, float fallbackGain) => (voice.RuntimeClip ? MusicGain : fallbackGain) * duckGain;

        private void AdvanceLoad(float now)
        {
            if (waitingForReservation)
            {
                if (!ReserveDownload()) return;
                waitingForReservation = false;
                ownsReservation = true;
                partialPath = Path.Combine(temporaryDirectory, Guid.NewGuid().ToString("N") + ".part");
                string directory = temporaryDirectory;
                string cache = cacheDirectory;
                int expected = loadingTrack.expectedBytes;
                diskOperation = Task.Run(() => PrepareDownload(directory, cache, expected));
                requestIsDownload = preparingDownload = true;
                return;
            }

            if (diskOperation != null)
            {
                if (!diskOperation.IsCompleted) return;
                bool success = diskOperation.Status == TaskStatus.RanToCompletion && diskOperation.Result;
                if (diskOperation.IsFaulted) _ = diskOperation.Exception;
                diskOperation = null;
                if (preparingDownload)
                {
                    preparingDownload = false;
                    if (!success)
                    {
                        Fail(now);
                        return;
                    }
                    var handler = new DownloadHandlerFile(partialPath) { removeFileOnAbort = true };
                    request = new UnityWebRequest(new Uri(host, loadingTrack.downloadFile ?? loadingTrack.file), UnityWebRequest.kHttpVerbGET)
                    {
                        downloadHandler = handler
                    };
                    Send(now);
                }
                else if (success)
                {
                    if (prefetching)
                    {
                        CancelLoad();
                        return;
                    }
                    request = UnityWebRequestMultimedia.GetAudioClip(new Uri(cachePath).AbsoluteUri, AudioFormat(cachePath));
                    ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio = AudioFormat(cachePath) != AudioType.WAV;
                    requestIsDownload = false;
                    Send(now);
                }
                else if (host != null && partialPath == null &&
                         (!RetryAfter.TryGetValue(loading.Value, out float retryAfter) || now >= retryAfter))
                {
                    waitingForReservation = true;
                }
                else
                {
                    Fail(now);
                }
                return;
            }

            if (request == null) return;
            if (request.downloadedBytes > (ulong)loadingTrack.expectedBytes)
            {
                Fail(now);
                return;
            }
            if (!request.isDone)
            {
                if (now - requestedAt >= DownloadDeadline) Fail(now);
                return;
            }
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Music cue {loading}: HTTP {request.responseCode} / {request.error}");
                Fail(now);
                return;
            }

            if (requestIsDownload)
            {
                DisposeRequest();
                string path = cachePath;
                string temporary = partialPath;
                Track track = loadingTrack;
                diskOperation = Task.Run(() => Commit(temporary, path, track));
                return;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
            if (clip == null || clip.loadState == AudioDataLoadState.Failed || clip.samples <= 0)
            {
                if (clip != null) UnityEngine.Object.Destroy(clip);
                Fail(now);
                return;
            }

            incoming.Cue = loading;
            incoming.CachePath = cachePath;
            cachePath = null;
            incoming.RuntimeClip = true;
            incoming.Source.clip = clip;
            incoming.Source.loop = loadingTrack.loop;
            incoming.Source.volume = 0f;
            incoming.Source.Play();
            fadeElapsed = 0f;
            CancelLoad();
        }

        private void Send(float now)
        {
            request.timeout = (int)DownloadDeadline;
            request.redirectLimit = 0;
            requestedAt = now;
            request.SendWebRequest();
        }

        private void Fail(float now)
        {
            bool cacheOnly = prefetching;
            if (ownsReservation) RetryAfter[loading.Value] = now + FailureCooldown;
            CancelLoad();
            if (cacheOnly) return;
            selectionFailed = true;
            if (!current.RuntimeClip || fallback == null) return;

            // If a new cue is unavailable, return smoothly to the shipped scene bed.
            incoming.Source.clip = fallback;
            incoming.Source.loop = true;
            incoming.Source.volume = 0f;
            incoming.Source.Play();
            fadeElapsed = 0f;
        }

        internal void Stop()
        {
            CancelLoad();
            ClearVoice(current);
            ClearVoice(incoming);
            wanted = null;
            selectionFailed = prefetchRequested = prefetchStarted = false;
            duckGain = 1f;
        }

        private void DisposeRequest()
        {
            if (request == null) return;
            if (!request.isDone) request.Abort();
            request.Dispose();
            request = null;
        }

        private void CancelLoad()
        {
            DisposeRequest();
            if (cachePath != null) Unpin(cachePath);
            if (partialPath != null || ownsReservation)
            {
                string temporary = partialPath;
                if (diskOperation == null)
                    Task.Run(() => FinishDownload(temporary));
                else
                    _ = diskOperation.ContinueWith(task =>
                    {
                        if (task.IsFaulted) _ = task.Exception;
                        FinishDownload(temporary);
                    }, TaskScheduler.Default);
            }
            loading = null;
            loadingTrack = null;
            cachePath = partialPath = null;
            diskOperation = null;
            requestIsDownload = waitingForReservation = preparingDownload = ownsReservation = prefetching = false;
        }

        private static void ClearVoice(Voice voice)
        {
            AudioClip clip = voice.Source.clip;
            voice.Source.Stop();
            voice.Source.clip = null;
            if (voice.RuntimeClip && clip != null) UnityEngine.Object.Destroy(clip);
            if (voice.CachePath != null) Unpin(voice.CachePath);
            voice.CachePath = null;
            voice.RuntimeClip = false;
            voice.Cue = null;
        }

        private static bool TryPin(string path)
        {
            lock (CacheLock)
            {
                if (Evicting.Contains(path)) return false;
                Pinned[path] = Pinned.TryGetValue(path, out int count) ? count + 1 : 1;
                return true;
            }
        }

        private static void Unpin(string path)
        {
            lock (CacheLock)
            {
                if (Pinned[path] > 1) Pinned[path]--;
                else Pinned.Remove(path);
            }
        }

        private static bool ReserveDownload()
        {
            lock (CacheLock)
            {
                if (downloadReserved) return false;
                downloadReserved = true;
                return true;
            }
        }

        private static void FinishDownload(string temporary)
        {
            TryFileOperation(() =>
            {
                if (temporary != null) File.Delete(temporary);
                return true;
            });
            lock (CacheLock) downloadReserved = false;
        }

        private static bool PrepareDownload(string temporary, string cache, int expected) => TryFileOperation(() =>
        {
            Directory.CreateDirectory(temporary);
            Directory.CreateDirectory(cache);
            return MakeRoom(cache, expected);
        });

        private static bool MatchesTrack(string path, Track track)
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length != track.expectedBytes) return false;
            using var stream = file.OpenRead();
            using var sha = SHA256.Create();
            string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            return actual.Equals(track.sha256, StringComparison.OrdinalIgnoreCase);
        }

        private static bool UseCachedFile(string path, Track track) => TryFileOperation(() =>
        {
            if (!MatchesTrack(path, track))
            {
                if (File.Exists(path)) TryEvict(path, 1);
                return false;
            }
            TryFileOperation(() => { File.SetLastWriteTimeUtc(path, DateTime.UtcNow); return true; });
            return true;
        });

        private static bool Commit(string temporary, string path, Track track) => TryFileOperation(() =>
        {
            if (!MatchesTrack(temporary, track)) return false;
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            if (File.Exists(path))
            {
                if (MatchesTrack(path, track)) return true;
                if (!TryEvict(path, 1)) return false;
            }
            if (!MakeRoom(directory, track.expectedBytes)) return false;
            File.Move(temporary, path);
            return true;
        });

        private static bool MakeRoom(string directory, long required)
        {
            FileInfo[] entries = new DirectoryInfo(directory).GetFiles()
                .Where(file => SafeFile(file.Name))
                .OrderBy(file => file.LastWriteTimeUtc).ToArray();
            long used = entries.Sum(file => file.Length);
            foreach (FileInfo entry in entries)
            {
                if (used + required <= CacheLimit) break;
                long size = entry.Length;
                if (TryEvict(entry.FullName, 0)) used -= size;
            }
            return used + required <= CacheLimit;
        }

        private static bool TryEvict(string path, int allowedReaders)
        {
            lock (CacheLock)
            {
                if (Pinned.TryGetValue(path, out int readers) && readers > allowedReaders) return false;
                if (!Evicting.Add(path)) return false;
            }
            try
            {
                File.Delete(path);
                return true;
            }
            finally
            {
                lock (CacheLock) Evicting.Remove(path);
            }
        }

        private static bool TryFileOperation(Func<bool> operation)
        {
            try { return operation(); }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
