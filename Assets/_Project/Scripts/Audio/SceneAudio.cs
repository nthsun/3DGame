using System;
using System.Collections.Generic;
using ShadowArena.Boss;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Enemy;
using ShadowArena.Presentation;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ShadowArena.Audio
{
    [DisallowMultipleComponent]
    public sealed class SceneAudio : MonoBehaviour
    {
        private static readonly Dictionary<Scene, SceneAudio> scenes = new();
        private static readonly string[] parameters = { "MasterVolume", "MusicVolume", "AmbienceVolume", "SfxVolume", "UiVolume" };
        private const float NearDistance = 4f;
        private const float RifleDistance = 2.2f;
        private const float NormalCombatHold = 5f;
        [SerializeField] private AudioBank bank;
        private readonly List<(EnemyHealth enemy, Action death, Action<DamageResult> impact)> enemyHooks = new();
        private AudioSource[] effects, ui;
        private AudioSource ambience;
        private MusicStreamingPlayer backgroundMusic;
        private LevelMission mission;
        private AbyssalArchmageEncounter finale;
        private HealthSystem kaelHealth;
        private readonly List<(EnemyController Brain, EnemyHealth Health)> missionEnemies = new();
        private UIDocument document;
        private Foldout volumePanel;
        private bool started;
        private bool forest;
        private float nextLoopCheck;
        private float duckUntil;
        private float nextMusicCheck;
        private float normalCombatUntil;
        private float MusicLevel => forest ? .63f : .72f;
        private float AmbienceLevel => forest ? .66f : .76f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => scenes.Clear();

        private void Awake()
        {
            forest = gameObject.scene.path == FoundationScenes.WhisperingForest;
            if ((!forest && gameObject.scene.path != FoundationScenes.FallenVillage) || bank == null || bank.Mixer == null)
            {
                enabled = false;
                return;
            }
            effects = CreatePool(16, "SFX", true);
            ui = CreatePool(3, "UI", false);
            backgroundMusic = new MusicStreamingPlayer(CreateSource("Music", false), CreateSource("Music", false));
            ambience = CreateSource("Ambience", false);
        }

        private void OnEnable()
        {
            if (effects == null) return;
            if (scenes.TryGetValue(gameObject.scene, out var other) && other != this)
            {
                enabled = false;
                return;
            }
            scenes.Add(gameObject.scene, this);
            SceneManager.activeSceneChanged += ActiveSceneChanged;
            if (started) AttachPresentation();
        }

        private void Start()
        {
            started = true;
            AttachPresentation();
        }

        private void AttachPresentation()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (mission == null) mission = root.GetComponentInChildren<LevelMission>(true);
                if (finale == null && forest) finale = root.GetComponentInChildren<AbyssalArchmageEncounter>(true);
                foreach (var enemy in root.GetComponentsInChildren<EnemyHealth>(true))
                {
                    if (!enemy.TryGetComponent(out EnemyController brain)) continue;
                    missionEnemies.Add((brain, enemy));
                    Action death = () => PlaySpatial(EnemyCue(brain, 2), enemy.transform.position + Vector3.up * .45f, .86f);
                    Action<DamageResult> impact = result =>
                    {
                        if (result.Outcome == DamageOutcome.Hit && result.Damage > 0)
                            PlaySpatial(EnemyCue(brain, 1), result.Request.Point, .66f);
                    };
                    enemy.Died += death;
                    enemy.Impact += impact;
                    enemyHooks.Add((enemy, death, impact));
                }
                if (document == null)
                {
                    var hud = root.GetComponentInChildren<CombatHud>(true);
                    if (hud != null) document = hud.GetComponent<UIDocument>();
                }
            }
            if (document != null) AttachHud(document.rootVisualElement);
            SyncLoops();
        }

        private void OnDisable()
        {
            if (scenes.TryGetValue(gameObject.scene, out var active) && active == this)
                scenes.Remove(gameObject.scene);
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            foreach (var hook in enemyHooks)
            {
                if (hook.enemy == null) continue;
                hook.enemy.Died -= hook.death;
                hook.enemy.Impact -= hook.impact;
            }
            enemyHooks.Clear();
            missionEnemies.Clear();
            mission = null;
            finale = null;
            kaelHealth = null;
            if (document != null)
            {
                document.rootVisualElement.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
                document.rootVisualElement.UnregisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
            }
            volumePanel?.RemoveFromHierarchy();
            document = null;
            StopPool(effects);
            StopPool(ui);
            StopLoops();
        }

        private AudioSource[] CreatePool(int count, string bus, bool spatial)
        {
            var result = new AudioSource[count];
            for (int i = 0; i < count; i++) result[i] = CreateSource(bus, spatial);
            return result;
        }

        private AudioSource CreateSource(string bus, bool spatial)
        {
            var output = new GameObject("Audio " + bus);
            output.transform.SetParent(transform, false);
            var source = output.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = NearDistance;
            source.maxDistance = 28f;
            source.dopplerLevel = 0f;
            source.outputAudioMixerGroup = Array.Find(bank.Mixer.FindMatchingGroups(bus), group => group.name == bus);
            return source;
        }

        private void ActiveSceneChanged(Scene previous, Scene next) => SyncLoops();

        private void LateUpdate()
        {
            if (!started || SceneManager.GetActiveScene() != gameObject.scene || AudioListener.pause) return;
            float now = Time.unscaledTime;
            // Recover a stopped loop after output changes without restarting one that's already playing.
            if (now >= nextLoopCheck)
            {
                nextLoopCheck = now + 1f;
                SyncLoops();
            }
            bool ducking = now < duckUntil;
            float change = Time.unscaledDeltaTime * (ducking ? 3f : .9f);
            if (now >= nextMusicCheck)
            {
                nextMusicCheck = now + .2f;
                backgroundMusic.Select(SelectMusic(now));
                if (CanPrefetchFinalBoss()) backgroundMusic.PrefetchFinalBoss();
            }
            backgroundMusic.Tick(now, Time.unscaledDeltaTime, ducking, MusicLevel);
            ambience.volume = Mathf.MoveTowards(ambience.volume, AmbienceLevel * (ducking ? .88f : 1f), change);
        }

        private void SyncLoops()
        {
            if (SceneManager.GetActiveScene() != gameObject.scene)
            {
                StopLoops();
                return;
            }
            if (AudioListener.pause) return;
            backgroundMusic.EnsureFallback(bank.Music(forest), MusicLevel);
            StartLoop(ambience, bank.Ambience(forest), AmbienceLevel);
        }

        private bool CanPrefetchFinalBoss()
        {
            if (!forest || finale == null || !finale.isActiveAndEnabled ||
                kaelHealth == null || !kaelHealth.IsAlive) return false;
            var travel = GameBootstrap.SceneNavigator?.WorldTravel;
            if (travel == null || travel.FinaleCompleted || !travel.OwnsArtifact("frostfire-excalibur") ||
                !travel.OwnsArtifact("emerald-vow")) return false;
            var (defeated, total) = travel.TreasureProgress(gameObject.scene.path);
            return total == 11 && defeated >= 8;
        }

        private MusicStreamingPlayer.Cue SelectMusic(float now)
        {
            if (finale != null && finale.isActiveAndEnabled)
            {
                if (GameBootstrap.SceneNavigator?.WorldTravel.FinaleCompleted == true)
                    return MusicStreamingPlayer.Cue.Victory;
                if (finale.Presenting || finale.Fighting)
                    return MusicStreamingPlayer.Cue.FinalBoss;
            }
            if (LegendaryArtifactCinematic.Locks(gameObject.scene))
                return MusicStreamingPlayer.Cue.Treasure;

            if (kaelHealth == null && mission != null && mission.Player != null)
                kaelHealth = mission.Player.GetComponent<HealthSystem>();
            if (kaelHealth == null || kaelHealth.IsAlive)
            {
                if (mission != null && mission.HasLivingAmbush)
                    return MusicStreamingPlayer.Cue.BossCombat;
                foreach (var (brain, health) in missionEnemies)
                {
                    if (brain == null || !brain.isActiveAndEnabled || health == null || health.Dead) continue;
                    if (brain.State is EnemyState.Chase or EnemyState.Circle or EnemyState.Attack or EnemyState.Defend)
                    {
                        normalCombatUntil = now + NormalCombatHold;
                        break;
                    }
                }
                if (now < normalCombatUntil) return MusicStreamingPlayer.Cue.NormalCombat;
            }
            else
            {
                normalCombatUntil = 0f;
            }
            return forest ? MusicStreamingPlayer.Cue.Forest : MusicStreamingPlayer.Cue.Village;
        }

        private static void StartLoop(AudioSource source, AudioClip clip, float volume)
        {
            if (clip == null || source.isPlaying) return;
            source.clip = clip;
            source.volume = volume;
            source.loop = true;
            source.Play();
        }

        private void StopLoops()
        {
            duckUntil = 0f;
            normalCombatUntil = nextMusicCheck = 0f;
            backgroundMusic?.Stop();
            if (ambience != null) ambience.Stop();
        }

        private static void StopPool(AudioSource[] pool)
        {
            if (pool == null) return;
            foreach (var source in pool) if (source != null) source.Stop();
        }

        public bool SetVolume(AudioBus bus, float linear)
        {
            return started && bank.Mixer.SetFloat(parameters[(int)bus],
                linear > .0001f ? Mathf.Max(-80f, 20f * Mathf.Log10(Mathf.Clamp01(linear))) : -80f);
        }

        private void AttachHud(VisualElement root)
        {
            root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
            volumePanel = new Foldout { name = "scene-audio-controls", text = "Audio", value = false };
            volumePanel.style.position = Position.Absolute;
            volumePanel.style.top = 12;
            volumePanel.style.left = Length.Percent(50);
            volumePanel.style.translate = new Translate(Length.Percent(-50), 0);
            volumePanel.style.width = 178;
            volumePanel.style.color = Color.white;
            volumePanel.style.backgroundColor = new Color(.06f, .08f, .11f, .93f);
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                bank.Mixer.GetFloat(parameters[(int)bus], out float db);
                var slider = new Slider(bus.ToString(), 0f, 1f)
                    { value = db <= -80f ? 0 : Mathf.Clamp01(Mathf.Pow(10, db / 20f)) };
                slider.labelElement.style.minWidth = 63;
                slider.labelElement.style.width = 63;
                slider.RegisterValueChangedCallback(change => SetVolume(bus, change.newValue));
                volumePanel.Add(slider);
            }
            var credits = new Foldout { text = "Music credits", value = false };
            foreach (var credit in backgroundMusic.Credits)
            {
                var label = new Label($"{credit.Title} — {credit.Artist}\n{credit.License}")
                {
                    tooltip = credit.Source
                };
                label.style.whiteSpace = WhiteSpace.Normal;
                credits.Add(label);
                if (credit.License != "CC BY 3.0") continue;
                credits.Add(new Button(() => Application.OpenURL(credit.Source)) { text = "Track source" });
                credits.Add(new Button(() => Application.OpenURL(credit.LicenseUrl)) { text = "CC BY 3.0 license" });
            }
            volumePanel.Add(credits);
            root.Add(volumePanel);
        }

        private void OnClick(ClickEvent evt) => ButtonClick(evt.target as VisualElement);
        private void OnSubmit(NavigationSubmitEvent evt) => ButtonClick(evt.target as VisualElement);

        private void ButtonClick(VisualElement element)
        {
            for (; element != null; element = element.parent)
            {
                if (element is not Button && element is not Toggle) continue;
                if (element.enabledInHierarchy && !element.name.StartsWith("weapon-slot-", StringComparison.Ordinal))
                    PlayOneShot(ui, AudioCue.UiClick, Vector3.zero, .75f, 1f);
                break;
            }
        }

        internal static void At(Component owner, AudioCue cue, Vector3 point, float volume = .9f, float pitch = 1f)
        {
            if (scenes.TryGetValue(owner.gameObject.scene, out var audio))
                audio.PlayOneShot(audio.effects, cue, point, volume, pitch);
        }

        internal static void Equip(Component owner)
        {
            if (scenes.TryGetValue(owner.gameObject.scene, out var audio))
                audio.PlayOneShot(audio.ui, AudioCue.UiEquip, Vector3.zero, .85f, 1f);
        }

        internal static void EnemyAttack(EnemyCombat combat)
        {
            if (scenes.TryGetValue(combat.gameObject.scene, out var audio) &&
                combat.TryGetComponent(out EnemyController brain))
                audio.PlaySpatial(EnemyCue(brain, 0), combat.transform.position + Vector3.up * .5f, .85f);
        }

        private static AudioCue EnemyCue(EnemyController enemy, int action)
        {
            AudioCue first = enemy.AudioTactic switch
            {
                EnemyTactic.Guard => AudioCue.SkeletonAttack,
                EnemyTactic.Flanker => AudioCue.WolfAttack,
                _ => AudioCue.GoblinAttack
            };
            return first + action;
        }

        private void PlaySpatial(AudioCue cue, Vector3 position, float volume)
            => PlayOneShot(effects, cue, position, volume, 1f);

        private void PlayOneShot(AudioSource[] pool, AudioCue cue, Vector3 point, float volume, float pitch)
        {
            if (SceneManager.GetActiveScene() != gameObject.scene) return;
            var clip = bank.Effect(cue);
            if (clip == null) return;
            foreach (var voice in pool)
            {
                if (voice.isPlaying) continue;
                voice.transform.position = point;
                voice.clip = clip;
                voice.volume = volume;
                voice.pitch = pitch;
                if (voice.spatialBlend > 0f)
                    voice.minDistance = cue is AudioCue.Rifle or AudioCue.RifleImpact ? RifleDistance : NearDistance;
                voice.Play();
                if (cue is AudioCue.SwordLightSwing or AudioCue.SwordHeavySwing or AudioCue.Rifle or
                    AudioCue.StinkCast or AudioCue.FrostCast or AudioCue.LightningCast or AudioCue.SlimeCast or
                    AudioCue.MagicCast or AudioCue.ShadowSlash or AudioCue.ShadowStep or AudioCue.ShadowBurst or AudioCue.Parry)
                    duckUntil = Time.unscaledTime + .34f;
                return;
            }
        }
    }
}
