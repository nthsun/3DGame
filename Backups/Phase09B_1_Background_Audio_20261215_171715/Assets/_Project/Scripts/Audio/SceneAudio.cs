using System;
using System.Collections.Generic;
using ShadowArena.Combat;
using ShadowArena.Enemy;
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
        [SerializeField] private AudioBank bank;
        private readonly List<(EnemyHealth enemy, Action death, Action<DamageResult> impact)> enemyHooks = new();
        private AudioSource[] effects, ui;
        private AudioSource music, ambience;
        private UIDocument document;
        private Foldout volumePanel;
        private bool started;
        private bool forest;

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
            music = CreateSource("Music", false);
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
                foreach (var enemy in root.GetComponentsInChildren<EnemyHealth>(true))
                {
                    if (!enemy.TryGetComponent(out EnemyController brain)) continue;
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
            source.minDistance = 2.2f;
            source.maxDistance = 28f;
            source.dopplerLevel = 0f;
            source.outputAudioMixerGroup = Array.Find(bank.Mixer.FindMatchingGroups(bus), group => group.name == bus);
            return source;
        }

        private void ActiveSceneChanged(Scene previous, Scene next) => SyncLoops();

        private void SyncLoops()
        {
            if (SceneManager.GetActiveScene() != gameObject.scene)
            {
                StopLoops();
                return;
            }
            StartLoop(music, bank.Music(forest), .48f);
            StartLoop(ambience, bank.Ambience(forest), .52f);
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
            if (music != null) music.Stop();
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
            var clip = bank.Effect(cue);
            if (clip == null) return;
            foreach (var voice in pool)
            {
                if (voice.isPlaying) continue;
                voice.transform.position = point;
                voice.clip = clip;
                voice.volume = volume;
                voice.pitch = pitch;
                voice.Play();
                return;
            }
        }
    }
}
