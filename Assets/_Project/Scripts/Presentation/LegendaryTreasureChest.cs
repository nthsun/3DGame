using System;
using System.Linq;
using ShadowArena.Boss;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using TreasureState = ShadowArena.SceneManagement.WorldTravelState.TreasureState;

namespace ShadowArena.Presentation
{
    [DefaultExecutionOrder(-75)]
    [DisallowMultipleComponent]
    public sealed class LegendaryTreasureChest : MonoBehaviour
    {
        private const float SummonDuration = 2f;
        private const float InteractionRadius = 2.05f;

        [SerializeField] private Transform chestVisual;
        [SerializeField] private Animation lid;
        [SerializeField] private GameObject summonEffect;

        private WorldTravelState.TreasureReward reward;
        private BossAmbush encounter;
        private PlayerCombatController player;
        private HealthSystem health;
        private WebcamCombatControl webcam;
        private Camera gameplayCamera;
        private KaelInput input;
        private CombatTargeting targeting;
        private UIDocument hud;
        private string scenePath;
        private WorldTravelState travel;
        private Label lockedHint;
        private AnimationState lidState;
        private GameObject effect;
        private ParticleSystem[] summonParticles;
        private Vector3 visualScale;
        private Vector3 visualOffset;
        private float stateSince;
        private LegendaryArtifactCinematic cinematic;
        private Button openButton;
        private Label pointerHint;
        private bool mouseOwned;
        private bool restoreTargeting;
        private bool recaptureCursor;

        internal event Action<string> OpenStarted;

        internal void Initialize(BossAmbush source, PlayerCombatController recipient, HealthSystem recipientHealth,
            WebcamCombatControl controls, Camera view, WorldTravelState.TreasureReward treasure, bool placedNow)
        {
            cinematic = GetComponent<LegendaryArtifactCinematic>();
            encounter = source;
            player = recipient;
            health = recipientHealth;
            webcam = controls;
            gameplayCamera = view;
            reward = treasure;
            scenePath = gameObject.scene.path;
            travel = GameBootstrap.SceneNavigator.WorldTravel;
            input = player.GetComponent<KaelInput>();
            targeting = player.GetComponent<CombatTargeting>();
            hud = gameObject.scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<LevelMission>(true))
                .FirstOrDefault(mission => mission != null)?.GetComponent<UIDocument>();

            lidState = lid[lid.clip.name];
            lidState.wrapMode = WrapMode.ClampForever;
            visualScale = chestVisual.localScale;
            visualOffset = chestVisual.localPosition;

            if (reward.State == TreasureState.Opening) travel.CancelTreasure(scenePath, reward);
            if (!placedNow && reward.State == TreasureState.Summoning) reward.State = TreasureState.Locked;
            RefreshSeal();
            SetLidPose(reward.LidOpened ? lidState.length : 0f);
            stateSince = Time.time;
            if (reward.State == TreasureState.Summoning)
            {
                ScaleVisual(.06f);
                effect = Instantiate(summonEffect, transform);
                summonParticles = effect.GetComponentsInChildren<ParticleSystem>();
                foreach (ParticleSystem system in summonParticles) system.Play(false);
            }
        }

        private void Update()
        {
            if (reward == null) return;
            if (reward.Invalidated)
            {
                Destroy(gameObject);
                return;
            }

            if (reward.State == TreasureState.Summoning)
            {
                float age = Time.time - stateSince;
                float progress = Mathf.Clamp01(age / SummonDuration);
                ScaleVisual(Mathf.Lerp(.06f, 1f, Mathf.SmoothStep(0f, 1f, progress)));
                if (age >= SummonDuration - .6f && summonParticles != null)
                {
                    foreach (ParticleSystem system in summonParticles)
                        system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                    summonParticles = null;
                }
                if (progress >= 1f)
                {
                    Destroy(effect);
                    reward.State = TreasureState.Locked;
                }
            }
            RefreshSeal();
            UpdatePrompt();
        }

        private void ScaleVisual(float scale)
        {
            chestVisual.localScale = visualScale * scale;
            chestVisual.localPosition = visualOffset * scale;
        }

        private void SetLidPose(float time)
        {
            if (!lid.IsPlaying(lidState.name)) lid.Play(lidState.name);
            lidState.speed = 0f;
            lidState.time = time;
            lid.Sample();
        }

        private void RefreshSeal()
        {
            if (reward.State == TreasureState.Locked || reward.State == TreasureState.Available)
                reward.State = travel.IsTreasureUnsealed(scenePath, reward.ArtifactId) ? TreasureState.Available : TreasureState.Locked;
        }

        private bool CanInspect()
        {
            if (reward == null || reward.Invalidated || player == null || !player.isActiveAndEnabled ||
                !health.IsAlive || player.State != CombatState.Ready || Time.timeScale <= 0f ||
                !Application.isFocused || GameBootstrap.SceneNavigator.IsLoading ||
                (webcam != null && webcam.SettingsOpen) ||
                (player.transform.position - transform.position).sqrMagnitude > InteractionRadius * InteractionRadius)
                return false;

            return !Physics.Linecast(player.transform.position + Vector3.up * .65f,
                transform.position + Vector3.up * .42f, ~0, QueryTriggerInteraction.Ignore);
        }

        private bool CanOpen() => CanInspect() && reward.State == TreasureState.Available &&
            travel.IsTreasureUnsealed(scenePath, reward.ArtifactId) && !encounter.HasLivingAmbush;

        private void Open()
        {
            if (!CanOpen() || input.CursorCaptured) return;
            BeginPresentation();
        }

        private void BeginPresentation()
        {
            if (cinematic == null) return;
            ReleasePointer();
            if (!travel.TryBeginTreasure(scenePath, encounter.EncounterKey, reward)) return;
            cinematic.PresentationEnded += OnPresentationEnded;
            if (cinematic.TryPlay(reward.ArtifactId, player, webcam, gameplayCamera, hud,
                reward.LidOpened ? null : SampleCinematicLid))
            {
                RemovePrompt();
                OpenStarted?.Invoke(reward.ArtifactId);
                return;
            }

            cinematic.PresentationEnded -= OnPresentationEnded;
            travel.CancelTreasure(scenePath, reward);
        }

        private void SampleCinematicLid(float elapsed)
        {
            if (reward == null || reward.Invalidated || lid == null || !gameObject.activeInHierarchy) return;
            SetLidPose(Mathf.Min(elapsed, lidState.length));
            if (elapsed >= lidState.length) reward.LidOpened = true;
        }

        private void OnPresentationEnded(string artifactId, bool completed)
        {
            cinematic.PresentationEnded -= OnPresentationEnded;
            if (completed && isActiveAndEnabled && gameObject.scene.isLoaded &&
                !GameBootstrap.SceneNavigator.IsLoading && player != null && player.isActiveAndEnabled &&
                player.gameObject.scene == gameObject.scene && health.IsAlive &&
                travel.TryCollectTreasure(scenePath, encounter.EncounterKey, reward, artifactId))
            {
                ReleasePointer();
                RemovePrompt();
                foreach (Collider collider in GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            travel.CancelTreasure(scenePath, reward);
            if (isActiveAndEnabled && lidState != null) SetLidPose(reward.LidOpened ? lidState.length : 0f);
        }

        private void UpdatePrompt()
        {
            var root = hud != null ? hud.rootVisualElement : null;
            if (root?.panel == null || reward.State == TreasureState.Opening) return;
            if (openButton == null || openButton.parent != root) BuildPrompt(root);

            var mouse = Mouse.current;
            if (mouseOwned && (mouse == null || !mouse.leftButton.isPressed || !Application.isFocused))
                ReleasePointer();

            bool available = CanOpen();
            openButton.text = reward.LidOpened ? "Xem bảo vật" : "Mở rương";
            Vector3 anchor = transform.position + Vector3.up * 1.22f;
            Vector3 screen = gameplayCamera.WorldToScreenPoint(anchor);
            bool visible = available && screen.z > 0f && gameplayCamera.pixelRect.Contains(screen);
            Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, anchor, gameplayCamera);
            openButton.style.left = pointerHint.style.left = point.x - 62f;
            openButton.style.top = pointerHint.style.top = point.y - 18f;
            openButton.style.display = visible && !input.CursorCaptured ? DisplayStyle.Flex : DisplayStyle.None;
            pointerHint.style.display = visible && input.CursorCaptured ? DisplayStyle.Flex : DisplayStyle.None;

            bool showLocked = reward.State == TreasureState.Locked && CanInspect() &&
                screen.z > 0f && gameplayCamera.pixelRect.Contains(screen);
            if (showLocked)
            {
                var (defeated, total) = travel.ArtifactProgress(scenePath, reward.ArtifactId);
                lockedHint.text = total == 0 ? LevelMission.TreasureLockedMessage :
                    $"{LevelMission.TreasureLockedMessage}\n{defeated}/{total}";
                float panelWidth = root.contentRect.width;
                float width = Mathf.Min(300f, panelWidth);
                lockedHint.style.width = width;
                lockedHint.style.left = Mathf.Clamp(point.x - width * .5f, 0f, panelWidth - width);
                lockedHint.style.top = Mathf.Clamp(point.y - 42f, 0f, Mathf.Max(0f, root.contentRect.height - 76f));
            }
            lockedHint.style.display = showLocked ? DisplayStyle.Flex : DisplayStyle.None;

            if (!mouseOwned && visible && !input.CursorCaptured && mouse?.leftButton.wasPressedThisFrame == true)
            {
                Vector2 mousePosition = mouse.position.ReadValue();
                var picked = root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel,
                    new Vector2(mousePosition.x, Screen.height - mousePosition.y)));
                if (picked == openButton || (picked != null && openButton.Contains(picked)))
                {
                    // The existing targeting code excludes Buttons. Hold that exclusion if a UI press drags
                    // off the button before release so continuous attack cannot consume the same mouse press.
                    mouseOwned = true;
                    restoreTargeting = targeting != null && targeting.enabled;
                    if (restoreTargeting) targeting.enabled = false;
                }
            }

            if (mouseOwned && input.CursorCaptured)
            {
                recaptureCursor = true;
                input.SetCursorCaptured(false);
            }
        }

        private void BuildPrompt(VisualElement root)
        {
            RemovePrompt();
            openButton = new Button(Open) { name = "legendary-treasure-open", text = "Mở rương" };
            pointerHint = new Label("T · Mở con trỏ") { pickingMode = PickingMode.Ignore };
            lockedHint = new Label { name = "legendary-treasure-locked", pickingMode = PickingMode.Ignore };
            foreach (VisualElement element in new VisualElement[] { openButton, pointerHint, lockedHint })
            {
                element.style.position = Position.Absolute;
                element.style.width = 124f;
                element.style.height = 36f;
                element.style.unityTextAlign = TextAnchor.MiddleCenter;
                element.style.color = new Color(1f, .88f, .60f);
                element.style.backgroundColor = new Color(.11f, .08f, .04f, .95f);
                element.style.display = DisplayStyle.None;
                root.Add(element);
            }
            lockedHint.style.height = 76f;
            lockedHint.style.paddingLeft = lockedHint.style.paddingRight = 6f;
            lockedHint.style.whiteSpace = WhiteSpace.Normal;
        }

        private void ReleasePointer()
        {
            if (!mouseOwned) return;
            mouseOwned = false;
            if (restoreTargeting && targeting != null) targeting.enabled = true;
            if (recaptureCursor && input != null && Application.isFocused) input.SetCursorCaptured(true);
            restoreTargeting = recaptureCursor = false;
        }

        private void RemovePrompt()
        {
            openButton?.RemoveFromHierarchy();
            pointerHint?.RemoveFromHierarchy();
            lockedHint?.RemoveFromHierarchy();
        }

        private void OnEnable()
        {
            if (reward != null && lidState != null) SetLidPose(reward.LidOpened ? lidState.length : 0f);
        }

        private void OnDisable()
        {
            if (cinematic != null)
            {
                cinematic.Cancel();
                cinematic.PresentationEnded -= OnPresentationEnded;
            }
            if (reward != null) travel.CancelTreasure(scenePath, reward);
            ReleasePointer();
            RemovePrompt();
        }
    }
}
