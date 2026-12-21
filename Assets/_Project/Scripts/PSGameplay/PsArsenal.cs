using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using ShadowArena.Audio;
using ShadowArena.Character;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Enemy;
using ShadowArena.Input;
using ShadowArena.Presentation;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace ShadowArena.PSGameplay
{
    [DefaultExecutionOrder(-110)]
    [DisallowMultipleComponent]
    public sealed class PsArsenal : MonoBehaviour
    {
        internal enum Cast { None, Rifle, Stink, Frost, Lightning, Slime, Magic, Shardpiercer, Emerald }

        [SerializeField] private Material glow;
        [SerializeField] private GameObject rifleVisual;
        [SerializeField, Range(0f, 1f)] private float startingMana = 1f;
        [SerializeField, Range(.01f, 1f)] private float magicCost = .8f;
        [SerializeField, Min(0f)] private float manaPerSecond = .015f;
        [SerializeField, Min(.1f)] private float shotHeight = .64f;
        private const int Port = 5055;
        private const string FrostfireId = "frostfire-excalibur";
        private const string ShardpiercerId = "shardpiercer";
        private const int RifleBaseDamage = 20;
        private const int LightningBaseDamage = 20;
        private const int SlimeInitialDamage = 8;
        private const int SlimeTickDamage = 6;
        private const float LightningRange = 20f;
        private const float LightningCooldown = 1f;
        private const int ShardpiercerMultiplier = 9;
        private const string EmeraldId = "emerald-vow";
        private const int GuardianMultiplier = 9;
        private const float GuardianDuration = 5f;
        private const float GuardianCooldown = 15f;
        internal const float GuardianReduction = .70f;
        private static readonly (Key Row, Key Pad)[] SlotKeys =
        {
            (Key.Digit1, Key.Numpad1), (Key.Digit2, Key.Numpad2), (Key.Digit3, Key.Numpad3),
            (Key.Digit4, Key.Numpad4), (Key.Digit5, Key.Numpad5), (Key.Digit6, Key.Numpad6)
        };
        private static readonly string[] SlotArt = { "sword", "rifle", "stink", "frost", "lightning", "slime" };
        private static readonly (string Id, string Name, Color Tint)[] LegendaryArtifacts =
        {
            ("frostfire-excalibur", "Frostfire Excalibur", new Color(.69f, .88f, 1f)),
            ("shardpiercer", "Shardpiercer", new Color(.85f, .74f, 1f)),
            ("emerald-vow", "Emerald Vow", new Color(.61f, .96f, .77f))
        };
        private static readonly Color LegendaryGold = new(1f, .76f, .40f);
        private static readonly Color ActiveSlot = new(.27f, .38f, .48f);
        private static readonly Color InactiveSlot = new(.14f, .17f, .22f);

        private Damageable owner;
        private SwordHitbox sword;
        private CombatFeedback feedback;
        private KaelCombatEffects effects;
        private KaelAppearance appearance;
        private PlayerCombatController combat;
        private PsCombatVisuals castVisuals;
        private WeaponParticleEffects.Ticket castCharge;
        private Cast bufferedWeapon;
        private float bufferedUntil;
        internal const int WeaponDamageMultiplier = 3;
        private const float StinkAttackInterval = .8f;
        private const float SlimeAttackInterval = .5f;
        private const float WeaponTapExpiry = .24f;
        internal WeaponParticleEffects WeaponParticles { get; private set; }
        private GameObject rifle;
        private Transform muzzle;
        private bool rifleVisible;
        private bool swordWasVisible;
        private float rifleAimUntil;
        private WebcamCombatControl webcam;
        private PsHandInput receiver;
        private bool received;
        private bool streamFresh;
        private bool sawStream;
        private bool waitForMouseRelease;
        private bool fireArmed;
        private bool fire;
        private bool skill;
        private Vector2 move;
        private Cast weapon;
        private float mana;
        private readonly float[] ready = new float[7];
        private readonly HashSet<Damageable> affected = new();
        private readonly Dictionary<Damageable, Coroutine> slime = new();
        private Label status;
        private Button[] slotButtons;
        private Cast displayedSlot = Cast.Magic;
        private bool displayedFrostfire;
        private ProgressBar manaBar;
        private Button webcamButton;
        private Label handHelp;
        private string connectionError;
        private bool iconHud;
        private KaelInput kaelInput;
        private Button legendarySlot;
        private Label legendarySummary;
        private VisualElement legendaryPicker;
        private Button[] legendaryChoices;
        private Mouse legendaryPressMouse;
        private int legendaryReleaseFrame = -1;
        private bool dismissLegendaryPicker;
        private CombatInputHandler previewInput;
        private bool frostfirePreview;
        private int previewSourceVersion;
        private Button equipLegendary;
        private Label legendaryNotice;
        private GameObject frostfireVisual;
        private AttackDefinition frostfireHeavy;
        private bool frostfireEquipped;
        private bool frostfireAwaitingRelease;
        private int frostfireEquipFrame;
        private Cast? deferredSlot;
        private GameObject shardpiercerVisual;
        private AttackDefinition shardpiercerCast;
        private bool shardpiercerEquipped;
        private bool shardpiercerAwaitingRelease;
        private int shardpiercerEquipFrame;
        private float shardpiercerReadyAt;
        private Transform shardpiercerPendingTip;
        private bool displayedShardpiercer;
        private bool displayedEmerald;
        private bool emeraldEquipped, emeraldAwaitingRelease, emeraldFireHeld;
        private int emeraldEquipFrame;
        private float emeraldReadyAt, guardianActiveUntil, guardianReadyAt, guardianRippleAt;
        private GameObject emeraldVisual;
        private AttackDefinition emeraldCast;
        private Label guardianStatus;
        private (Transform Core, AttackDefinition Definition, int Multiplier, Color Tint) pendingGuardian;
        private readonly RaycastHit[] guardianVisualHits = new RaycastHit[16];

        internal AttackDefinition EmeraldCast => emeraldCast;
        internal bool EmeraldEquipped => emeraldEquipped;
        internal bool EmeraldInputArmed => !emeraldAwaitingRelease && emeraldEquipFrame != Time.frameCount;
        internal bool GuardianBarrierActive => emeraldEquipped && Alive && isActiveAndEnabled &&
            appearance != null && appearance.isActiveAndEnabled && combat != null && combat.isActiveAndEnabled &&
            !LegendaryArtifactCinematic.Locks(gameObject.scene) && Time.time < guardianActiveUntil;
        internal float GuardianActiveUntil => guardianActiveUntil;
        internal bool GuardianPresentation => emeraldEquipped && Alive && Focused;
        internal Transform VisibleGuardianCore => GuardianPresentation && combat != null && !combat.IsEmeraldHeavy
            ? appearance.GuardianCore : null;
        private readonly RaycastHit[] shardpiercerVisualHits = new RaycastHit[16];

        internal bool ShardpiercerEquipped => shardpiercerEquipped;
        internal bool ShardpiercerInputArmed => !shardpiercerAwaitingRelease && shardpiercerEquipFrame != Time.frameCount;
        internal AttackDefinition ShardpiercerCast => shardpiercerCast;

        internal bool TryGetShardpiercerTip(out Transform tip)
        {
            tip = shardpiercerEquipped && Alive && Focused && appearance != null && appearance.ShardpiercerVisible &&
                combat != null && combat.State is not (CombatState.Dodging or CombatState.HitStun)
                ? appearance.ShardpiercerTip : null;
            return tip != null;
        }

        internal bool FrostfireEquipped => frostfireEquipped && appearance != null && appearance.FrostfireVisible;
        internal bool FrostfirePresentation => FrostfireEquipped && Focused && Alive && combat != null &&
            combat.State is not (CombatState.Dodging or CombatState.HitStun);
        internal bool FrostfireInputArmed => !frostfireEquipped ||
            (!frostfireAwaitingRelease && frostfireEquipFrame != Time.frameCount);
        internal bool FrostfireSwapQueued => deferredSlot.HasValue;
        internal AttackDefinition FrostfireHeavy => frostfireHeavy;

        internal bool Selected => isActiveAndEnabled && receiver != null;
        internal bool OwnsGameplayInput => Selected && streamFresh;
        internal bool MouseAttackAllowed => !waitForMouseRelease &&
            legendaryPressMouse == null && legendaryReleaseFrame != Time.frameCount;
        internal bool ControlsActive => Selected && received && Focused;
        internal bool Fire => ControlsActive && fire;
        internal Vector2 Move => ControlsActive ? move : Vector2.zero;
        internal int Version { get; private set; }
        private bool Focused => !LegendaryArtifactCinematic.Locks(gameObject.scene) && Application.isFocused && (webcam == null || !webcam.SettingsOpen) && Time.timeScale > 0f;
        private bool Alive => owner != null && owner.Health != null && owner.Health.IsAlive;
        internal static bool Supports(string path) =>
            path == FoundationScenes.FallenVillage || path == FoundationScenes.WhisperingForest;

        private void Awake()
        {
            if (!Supports(gameObject.scene.path))
            {
                enabled = false;
                return;
            }
            owner = GetComponent<Damageable>();
            sword = GetComponentInChildren<SwordHitbox>(true);
            effects = GetComponent<KaelCombatEffects>();
            feedback = GetComponent<CombatFeedback>();
            webcam = GetComponent<WebcamCombatControl>();
            appearance = GetComponent<KaelAppearance>();
            combat = GetComponent<PlayerCombatController>();
            kaelInput = GetComponent<KaelInput>();
            previewInput = GetComponent<CombatInputHandler>();
            frostfireVisual = Resources.Load<GameObject>("Legendary/FrostfireCombatVisual");
            frostfireHeavy = Resources.Load<AttackDefinition>("Legendary/FrostfireHeavy");
            shardpiercerVisual = Resources.Load<GameObject>("Legendary/ShardpiercerCombatVisual");
            shardpiercerCast = Resources.Load<AttackDefinition>("Legendary/ShardpiercerCast");
            emeraldVisual = Resources.Load<GameObject>("Legendary/EmeraldVowCombatVisual");
            emeraldCast = Resources.Load<AttackDefinition>("Legendary/EmeraldVowCast");
            mana = startingMana;
        }

        private void OnEnable()
        {
            if (glow != null) castVisuals = new PsCombatVisuals(transform, glow);
            if (Supports(gameObject.scene.path))
            {
                WeaponParticles = new WeaponParticleEffects(transform);
                InputSystem.onEvent += OnLegendaryMouseEvent;
            }
        }

        private void Update()
        {
            UpdateLegendaryMouseCapture();
            skill = false;
            if (!LegendaryArtifactCinematic.Locks(gameObject.scene) && Application.isFocused && Keyboard.current?.f6Key.wasPressedThisFrame == true) ToggleWebcam();
            if (receiver != null)
            {
                bool fresh = receiver.Read(out move, out bool held, out bool pulse);
                if (fresh != streamFresh)
                {
                    if (!fresh) waitForMouseRelease = true;
                    streamFresh = fresh;
                    Version++;
                }
                sawStream |= fresh;
                emeraldFireHeld = fresh && held;
                bool active = fresh && Focused && Alive;
                if (active != received)
                {
                    Version++;
                    fireArmed = false;
                }
                received = active;
                if (active && !held) fireArmed = true;
                fire = active && held && fireArmed;
                skill = active && pulse;
            }
            if (frostfirePreview && !CanKeepFrostfirePreview()) EndFrostfirePreview();
            if (frostfireEquipped && (!Alive || !FrostfireEquipped || !FrostfireSelected ||
                combat == null || !combat.isActiveAndEnabled))
            {
                combat?.CancelFrostfireSwing();
                UnequipFrostfire();
            }
            if (frostfireAwaitingRelease && FrostfirePresentation && !Fire &&
                Mouse.current?.leftButton.isPressed != true && Mouse.current?.rightButton.isPressed != true)
                frostfireAwaitingRelease = false;
            if (shardpiercerEquipped && (!Alive || !ShardpiercerSelected || appearance == null ||
                !appearance.isActiveAndEnabled || combat == null || !combat.isActiveAndEnabled))
            {
                UnequipShardpiercer();
                combat?.CancelShardpiercerAction();
            }
            if (shardpiercerAwaitingRelease && Focused && !Fire &&
                Mouse.current?.leftButton.isPressed != true && Mouse.current?.rightButton.isPressed != true)
                shardpiercerAwaitingRelease = false;
            if (emeraldEquipped && (!Alive || !EmeraldSelected || appearance == null ||
                !appearance.isActiveAndEnabled || combat == null || !combat.isActiveAndEnabled))
            {
                UnequipEmerald();
                combat?.CancelEmeraldAction();
            }
            if (emeraldAwaitingRelease && Focused && !emeraldFireHeld &&
                Mouse.current?.leftButton.isPressed != true && Mouse.current?.rightButton.isPressed != true)
                emeraldAwaitingRelease = false;
            if (deferredSlot.HasValue && combat != null && !combat.IsFrostfireSwing &&
                !combat.IsShardpiercerAction && !combat.IsEmeraldAction && Focused && Alive)
                SelectSlot(deferredSlot.Value);
            if (waitForMouseRelease && Mouse.current?.leftButton.isPressed != true &&
                Mouse.current?.rightButton.isPressed != true) waitForMouseRelease = false;
            if (Alive)
            {
                mana = Mathf.Min(1f, mana + manaPerSecond * Time.deltaTime);
                var keys = Keyboard.current;
                if (Focused && keys != null)
                {
                    if (keys.digit7Key.wasPressedThisFrame) TryEquipLegendary();
                    for (int i = 0; i < SlotKeys.Length; i++)
                    {
                        if (keys[SlotKeys[i].Row].wasPressedThisFrame || keys[SlotKeys[i].Pad].wasPressedThisFrame)
                        {
                            SelectSlot((Cast)i);
                            break;
                        }
                    }
                }
            }
            RefreshHud();
        }

        private void LateUpdate()
        {
            UpdateWeaponVisual();
            if (rifleVisible)
            {
                Vector3 direction = Time.time < rifleAimUntil ? transform.forward :
                    transform.forward * .65f + transform.right * 1.14f + Vector3.up * .12f;
                rifle.transform.rotation = Quaternion.RotateTowards(rifle.transform.rotation,
                    Quaternion.LookRotation(direction, Vector3.up), 850f * Time.deltaTime);
            }
            castVisuals?.Tick(Time.time);
            if (!Alive) WeaponParticles?.Clear();
            else WeaponParticles?.Tick(Time.time);
        }

        // A presentation fixture supplies the asset and suspends combat before entering.
        // The live Legendary picker never calls this path.
        internal bool TryBeginFrostfirePreview(GameObject visualPrefab)
        {
            if (frostfirePreview || visualPrefab == null || !CanPreviewFrostfire() ||
                combat.State != CombatState.Ready || appearance == null || previewInput == null) return false;

            previewSourceVersion = previewInput.SourceVersion;
            HideRifle();
            frostfirePreview = appearance.TryShowWeaponPreview(visualPrefab);
            return frostfirePreview;
        }

        internal void EndFrostfirePreview()
        {
            if (!frostfirePreview) return;
            frostfirePreview = false;
            if (appearance != null) appearance.ClearWeaponPreview();
        }

        private bool CanPreviewFrostfire()
        {
            if (!isActiveAndEnabled || !Supports(gameObject.scene.path) || !Alive || !Focused ||
                combat == null || combat.enabled || kaelInput == null || !kaelInput.isActiveAndEnabled) return false;

            var travel = GameBootstrap.SceneNavigator.WorldTravel;
            return travel.SelectedArtifactId == "frostfire-excalibur" &&
                travel.OwnsArtifact("frostfire-excalibur");
        }

        private bool CanKeepFrostfirePreview() => CanPreviewFrostfire() && appearance != null &&
            appearance.IsWeaponPreviewing && previewInput != null && previewInput.SourceVersion == previewSourceVersion;

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            EndFrostfirePreview();
            if (shardpiercerEquipped)
            {
                shardpiercerAwaitingRelease = true;
                combat?.CancelShardpiercerAction();
                ClearShardpiercerPresentation();
            }
            if (emeraldEquipped)
            {
                emeraldAwaitingRelease = true;
                combat?.CancelEmeraldAction();
                ClearGuardianEffects();
            }
            if (!frostfireEquipped) return;
            frostfireAwaitingRelease = true;
            combat?.CancelFrostfireSwing();
            effects?.ClearFrostfireEffects();
        }

        private void UpdateWeaponVisual()
        {
            if (frostfirePreview)
            {
                if (CanKeepFrostfirePreview()) return;
                EndFrostfirePreview();
            }

            if (frostfireEquipped || shardpiercerEquipped || emeraldEquipped) return;
            bool shouldShow = weapon == Cast.Rifle && Alive && combat != null && !combat.IsSwordSwing;
            if (shouldShow == rifleVisible) return;
            if (!shouldShow)
            {
                HideRifle();
                return;
            }
            if (appearance == null || appearance.RightWeaponSocket == null || rifleVisual == null) return;
            if (rifle == null)
            {
                rifle = Instantiate(rifleVisual, appearance.RightWeaponSocket, false);
                muzzle = rifle.transform.Find("Muzzle");
            }
            var defaultWeapon = appearance.DefaultWeapon;
            swordWasVisible = defaultWeapon != null && defaultWeapon.activeSelf;
            if (swordWasVisible) defaultWeapon.SetActive(false);
            rifle.SetActive(true);
            rifleVisible = true;
        }

        private void HideRifle()
        {
            if (!rifleVisible) return;
            if (rifle != null) rifle.SetActive(false);
            if (swordWasVisible && appearance != null && appearance.DefaultWeapon != null)
                appearance.DefaultWeapon.SetActive(true);
            rifleVisible = false;
        }

        private void SelectSlot(Cast slot)
        {
            if (!Focused || !Alive) return;
            EndFrostfirePreview();
            if (combat != null && (combat.IsFrostfireSwing || combat.IsShardpiercerAction || combat.IsEmeraldAction))
            {
                deferredSlot = slot;
                return;
            }
            bool hadLegendary = frostfireEquipped || shardpiercerEquipped || emeraldEquipped;
            UnequipFrostfire();
            UnequipShardpiercer();
            UnequipEmerald();
            if (weapon == slot && !hadLegendary) return;
            feedback?.ClearImpactNumbers();
            ClearBufferedTap();
            weapon = slot;
            rifleAimUntil = 0f;
            SceneAudio.Equip(this);
        }

        private bool FrostfireSelected
        {
            get
            {
                var travel = GameBootstrap.SceneNavigator.WorldTravel;
                return travel.SelectedArtifactId == FrostfireId && travel.OwnsArtifact(FrostfireId);
            }
        }

        private bool FrostfireResourcesReady => appearance != null && appearance.RightWeaponSocket != null &&
            KaelAppearance.ReadFrostfireMarkers(frostfireVisual, out _, out _) &&
            combat != null && combat.IsFrostfireConfigured(frostfireHeavy) &&
            effects != null && effects.isActiveAndEnabled && WeaponParticles != null &&
            WeaponParticles.FrostfireReady;

        private void TryEquipFrostfire()
        {
            if (frostfireEquipped || !CanChooseArtifact || !FrostfireSelected || !FrostfireResourcesReady) return;
            EndFrostfirePreview();
            UnequipShardpiercer();
            UnequipEmerald();
            HideRifle();
            if (!appearance.ShowFrostfire(frostfireVisual)) return;

            ClearBufferedTap();
            feedback?.ClearImpactNumbers();
            frostfireEquipped = true;
            deferredSlot = null;
            frostfireAwaitingRelease = true;
            frostfireEquipFrame = Time.frameCount;
            if (legendaryPicker != null) legendaryPicker.style.display = DisplayStyle.None;
            SceneAudio.Equip(this);
        }

        private void UnequipFrostfire()
        {
            deferredSlot = null;
            if (!frostfireEquipped) return;
            frostfireEquipped = false;
            frostfireAwaitingRelease = false;
            appearance?.HideFrostfire();
            effects?.ClearFrostfireEffects();
        }

        internal bool TryGetFrostfireBlade(out Transform bladeStart, out Transform bladeEnd)
        {
            bladeStart = FrostfireEquipped ? appearance.FrostfireBladeBase : null;
            bladeEnd = FrostfireEquipped ? appearance.FrostfireBladeTip : null;
            return bladeStart != null && bladeEnd != null;
        }

        private bool ShardpiercerSelected
        {
            get
            {
                var travel = GameBootstrap.SceneNavigator.WorldTravel;
                return travel.SelectedArtifactId == ShardpiercerId && travel.OwnsArtifact(ShardpiercerId);
            }
        }

        private bool ShardpiercerResourcesReady => shardpiercerVisual != null &&
            shardpiercerVisual.transform.Find("SpearTip") != null && appearance != null &&
            appearance.RightWeaponSocket != null && combat != null && combat.IsRangedLegendaryConfigured(shardpiercerCast) &&
            effects != null && effects.isActiveAndEnabled && castVisuals != null &&
            WeaponParticles != null && WeaponParticles.ShardpiercerReady;

        private void TryEquipLegendary()
        {
            if (EmeraldSelected)
            {
                TryEquipEmerald();
                return;
            }
            if (!ShardpiercerSelected)
            {
                TryEquipFrostfire();
                return;
            }
            if (shardpiercerEquipped || !CanChooseArtifact || !ShardpiercerResourcesReady) return;
            EndFrostfirePreview();
            UnequipFrostfire();
            UnequipEmerald();
            HideRifle();
            if (!appearance.ShowShardpiercer(shardpiercerVisual)) return;

            ClearBufferedTap();
            feedback?.ClearImpactNumbers();
            shardpiercerEquipped = true;
            deferredSlot = null;
            shardpiercerAwaitingRelease = true;
            shardpiercerEquipFrame = Time.frameCount;
            if (legendaryPicker != null) legendaryPicker.style.display = DisplayStyle.None;
            SceneAudio.Equip(this);
        }

        private void UnequipShardpiercer()
        {
            if (!shardpiercerEquipped) return;
            shardpiercerEquipped = false;
            shardpiercerAwaitingRelease = false;
            shardpiercerPendingTip = null;
            appearance?.HideShardpiercer();
            ClearShardpiercerPresentation();
        }

        internal void StowShardpiercerForHeavy()
        {
            appearance?.HideShardpiercer();
            ClearShardpiercerPresentation();
        }

        internal void RestoreShardpiercerAfterHeavy()
        {
            if (shardpiercerEquipped && Alive && isActiveAndEnabled && !deferredSlot.HasValue)
                appearance.ShowShardpiercer(shardpiercerVisual);
        }

        internal void EndShardpiercerCast(bool completed)
        {
            shardpiercerPendingTip = null;
            if (!completed) ClearShardpiercerPresentation();
        }

        internal void ClearShardpiercerPresentation()
        {
            effects?.EndShardpiercerCharge(true);
            effects?.HideShardpiercerAura();
            WeaponParticles?.ClearShardpiercer();
            castVisuals?.ClearShardpiercer();
        }

        private bool EmeraldSelected
        {
            get
            {
                var travel = GameBootstrap.SceneNavigator.WorldTravel;
                return travel.SelectedArtifactId == EmeraldId && travel.OwnsArtifact(EmeraldId);
            }
        }

        private bool EmeraldResourcesReady => appearance != null && appearance.CanShowEmerald(emeraldVisual) &&
            combat != null && combat.IsRangedLegendaryConfigured(emeraldCast) &&
            effects != null && effects.isActiveAndEnabled && castVisuals != null &&
            WeaponParticles != null && WeaponParticles.EmeraldReady;

        private void TryEquipEmerald()
        {
            if (emeraldEquipped || !CanChooseArtifact || !EmeraldResourcesReady) return;
            EndFrostfirePreview();
            UnequipFrostfire();
            UnequipShardpiercer();
            HideRifle();
            if (!appearance.ShowEmerald(emeraldVisual)) return;
            ClearBufferedTap();
            deferredSlot = null;
            feedback?.ClearImpactNumbers();
            emeraldEquipped = true;
            emeraldAwaitingRelease = true;
            emeraldEquipFrame = Time.frameCount;
            if (legendaryPicker != null) legendaryPicker.style.display = DisplayStyle.None;
            SceneAudio.Equip(this);
        }

        private void UnequipEmerald()
        {
            if (!emeraldEquipped) return;
            emeraldEquipped = false;
            emeraldAwaitingRelease = false;
            pendingGuardian = default;
            appearance?.HideEmerald();
            CancelGuardianBarrier();
        }

        internal void PresentEmeraldHeavy(bool heavy)
        {
            if (!emeraldEquipped) return;
            appearance?.PresentEmeraldHeavy(heavy);
            if (heavy) effects?.HideGuardianShieldAura();
        }

        internal void EndGuardianCast(bool completed)
        {
            pendingGuardian = default;
            effects?.EndGuardianCharge(!completed);
        }

        internal void CancelGuardianBarrier()
        {
            guardianActiveUntil = 0f;
            ClearGuardianEffects();
        }

        private void ClearGuardianEffects()
        {
            effects?.ClearGuardianEffects();
            WeaponParticles?.ClearEmerald();
            castVisuals?.ClearEmerald();
        }

        internal void GuardianDefenseImpact(Vector3 point)
        {
            if (!GuardianPresentation || Time.time < guardianRippleAt) return;
            guardianRippleAt = Time.time + .11f;
            Vector3 center = transform.position + Vector3.up * .84f;
            Vector3 normal = point - center;
            if (normal.sqrMagnitude < .04f) normal = transform.forward;
            normal.Normalize();
            Vector3 surface = center + normal * .89f;
            castVisuals?.GuardianRipple(surface, normal);
            effects?.GuardianImpact(surface, false, false);
        }

        private void ToggleWebcam()
        {
            if (Selected)
            {
                StopWebcam();
                return;
            }
            try
            {
                receiver = new PsHandInput(Port);
                webcam?.SuspendForPs();
                connectionError = null;
                Version++;
            }
            catch (SocketException)
            {
                connectionError = $"Không thể mở cổng {Port}";
            }
        }

        internal void StopWebcam()
        {
            if (receiver == null) return;
            receiver.Dispose();
            receiver = null;
            waitForMouseRelease |= streamFresh;
            streamFresh = sawStream = false;
            received = fire = skill = fireArmed = emeraldFireHeld = false;
            move = Vector2.zero;
            Version++;
        }

        private void OnDisable()
        {
            EndFrostfirePreview();
            combat?.CancelFrostfireSwing();
            UnequipShardpiercer();
            combat?.CancelShardpiercerAction();
            UnequipEmerald();
            combat?.CancelEmeraldAction();
            UnequipFrostfire();
            InputSystem.onEvent -= OnLegendaryMouseEvent;
            if (legendaryPicker != null) legendaryPicker.style.display = DisplayStyle.None;
            StopWebcam();
            StopAllCoroutines();
            ClearBufferedTap();
            slime.Clear();
            HideRifle();
            castVisuals?.Dispose();
            castVisuals = null;
            EndChargePresentation();
            WeaponParticles?.Dispose();
            WeaponParticles = null;
        }

        internal static bool IsBufferedWeapon(Cast cast) => cast is Cast.Stink or Cast.Slime;

        internal bool HasReadyBufferedTap => IsBufferedWeapon(weapon) && bufferedWeapon == weapon &&
            Time.time <= bufferedUntil && Time.time >= ready[(int)weapon];

        internal void BufferWeaponTap()
        {
            if (frostfireEquipped || shardpiercerEquipped || emeraldEquipped) return;
            if (!IsBufferedWeapon(weapon) || !Focused || !Alive) return;
            float cooldownEnds = ready[(int)weapon];
            if (Time.time >= cooldownEnds) return;
            bufferedWeapon = weapon;
            bufferedUntil = cooldownEnds + WeaponTapExpiry;
        }

        internal void ClearBufferedTap()
        {
            bufferedWeapon = Cast.None;
            bufferedUntil = 0f;
        }

        internal bool UsesSwordLight => !isActiveAndEnabled || !shardpiercerEquipped && !emeraldEquipped && (weapon == Cast.None || FrostfireEquipped);

        // Called only once the existing combat controller allows a new action.
        internal Cast RequestedCast(bool light)
        {
            if (!isActiveAndEnabled || !Alive || !Focused) return Cast.None;
            bool magic = OwnsGameplayInput ? skill : Keyboard.current?.gKey.wasPressedThisFrame == true;
            if (magic) return Cast.Magic;
            if (emeraldEquipped) return light && EmeraldInputArmed ? Cast.Emerald : Cast.None;
            if (shardpiercerEquipped) return light && ShardpiercerInputArmed ? Cast.Shardpiercer : Cast.None;
            return light && !FrostfireEquipped ? weapon : Cast.None;
        }

        internal bool TryBegin(Cast cast, out float recovery)
        {
            recovery = 0f;
            if (cast == Cast.Emerald)
            {
                var core = VisibleGuardianCore;
                if (!EmeraldInputArmed || core == null || emeraldCast == null || Time.time < emeraldReadyAt)
                    return false;
                pendingGuardian = (core, emeraldCast, GuardianMultiplier, Tint(cast));
                recovery = emeraldCast.Duration;
                emeraldReadyAt = Time.time + emeraldCast.Cooldown;
                feedback?.Show("Guardian Judgment", Tint(cast));
                return true;
            }
            if (cast == Cast.Shardpiercer)
            {
                if (!ShardpiercerInputArmed || Time.time < shardpiercerReadyAt ||
                    !TryGetShardpiercerTip(out var tip)) return false;
                shardpiercerPendingTip = tip;
                shardpiercerReadyAt = Time.time + LightningCooldown;
                recovery = shardpiercerCast.Duration;
                feedback?.Show("Divine Thunder Spear", Tint(cast));
                return true;
            }
            if (cast == Cast.None || Time.time < ready[(int)cast]) return false;
            if (cast == Cast.Magic && mana < magicCost)
            {
                feedback?.Show("Magic needs mana", Color.cyan);
                return false;
            }

            float cooldown = cast switch
            {
                Cast.Rifle => .50f, Cast.Stink => StinkAttackInterval, Cast.Frost => .63f,
                Cast.Lightning => LightningCooldown, Cast.Slime => SlimeAttackInterval, _ => 1.2f
            };
            recovery = cast == Cast.Magic ? .86f : .45f;
            ready[(int)cast] = Time.time + cooldown;
            if (bufferedWeapon == cast) ClearBufferedTap();
            if (cast == Cast.Rifle) rifleAimUntil = Time.time + recovery;
            if (cast == Cast.Magic) mana -= magicCost;
            feedback?.Show(SlotLabel(cast), Tint(cast));
            return true;
        }

        internal void BeginChargePresentation(Cast cast, float until)
        {
            EndChargePresentation();
            if (cast == Cast.Emerald)
            {
                effects?.BeginGuardianCharge(pendingGuardian.Core, until);
                return;
            }
            if (cast == Cast.Shardpiercer)
            {
                if (shardpiercerPendingTip != null) effects?.BeginShardpiercerCharge(shardpiercerPendingTip, until);
                return;
            }
            if (WeaponParticles == null || appearance == null) return;
            var anchor = appearance.RightWeaponSocket;
            switch (cast)
            {
                case Cast.Rifle when rifleVisible && muzzle != null:
                    castCharge = WeaponParticles.Charge(WeaponParticleEffects.Cue.RifleCharge, muzzle,
                        new Color(1f, .71f, .27f, .90f), .65f, until);
                    break;
                case Cast.Frost:
                    castCharge = WeaponParticles.Charge(WeaponParticleEffects.Cue.IceCharge, anchor,
                        new Color(.59f, .88f, 1f, .82f), .75f, until);
                    break;
                case Cast.Stink:
                    castCharge = WeaponParticles.Charge(WeaponParticleEffects.Cue.StinkCharge, anchor,
                        new Color(.55f, .76f, .19f, .88f), .97f, until);
                    break;
                case Cast.Lightning:
                    castCharge = WeaponParticles.Charge(WeaponParticleEffects.Cue.ElectricCharge, anchor,
                        new Color(.83f, .64f, 1f, .90f), .85f, until);
                    break;
                case Cast.Slime:
                    castCharge = WeaponParticles.Charge(WeaponParticleEffects.Cue.SlimeCharge, anchor,
                        new Color(.37f, .92f, .17f, .93f), .94f, until);
                    break;
            }
        }

        internal void EndChargePresentation() => WeaponParticleEffects.Stop(ref castCharge);

        internal void Release(Cast cast)
        {
            if (cast == Cast.Emerald)
            {
                ReleaseGuardian();
                return;
            }
            if (cast == Cast.Shardpiercer)
            {
                ReleaseShardpiercer();
                return;
            }
            if (IsBufferedWeapon(cast) && Alive) WeaponParticleEffects.Fade(ref castCharge, .19f);
            else EndChargePresentation();
            if (LegendaryArtifactCinematic.Locks(gameObject.scene) || !isActiveAndEnabled || !Alive) return;
            Vector3 origin = transform.position + Vector3.up * shotHeight;
            Vector3 forward = transform.forward;
            Vector3 hand = appearance != null && appearance.RightWeaponSocket != null
                ? appearance.RightWeaponSocket.position : sword != null ? sword.BladeBase : origin;
            Color tint = Tint(cast);
            var cue = cast switch
            {
                Cast.Rifle => AudioCue.Rifle,
                Cast.Stink => AudioCue.StinkCast,
                Cast.Frost => AudioCue.FrostCast,
                Cast.Lightning => AudioCue.LightningCast,
                Cast.Slime => AudioCue.SlimeCast,
                Cast.Magic => AudioCue.MagicCast,
                _ => AudioCue.None
            };
            SceneAudio.At(this, cue, cast == Cast.Rifle && rifleVisible && muzzle != null ? muzzle.position : hand);

            switch (cast)
            {
                case Cast.Stink:
                case Cast.Slime:
                    if (cast == Cast.Stink) castVisuals?.Burst(hand, forward, tint, 10, 1.2f, .22f, .38f);
                    Vector3 destination = cast == Cast.Stink ? Trace(origin, forward, 5f, out _) : origin + forward * 9f;
                    var launchOffset = Vector3.ClampMagnitude(hand - origin + transform.right * .23f, .72f);
                    StartCoroutine(Projectile(cast, origin, destination, launchOffset));
                    break;
                case Cast.Frost:
                    WeaponParticles?.Burst(WeaponParticleEffects.Cue.IceMist, hand,
                        Quaternion.LookRotation(forward), new Color(.68f, .89f, 1f, .75f), .75f, .52f);
                    Area(origin, 5f, 8, forward, .74f, true, tint, AudioCue.FrostFreeze, Cast.Frost);
                    FrostFan(origin, hand, forward, 5f, .74f, tint);
                    break;
                case Cast.Magic:
                    Area(origin, 5.3f, 30, forward, -1f, false, tint);
                    castVisuals?.Burst(origin, Vector3.up * .65f, tint, 48, 3.4f, .27f, .72f);
                    castVisuals?.Ring(transform.position + Vector3.up * .09f, .65f, 5.3f, tint, .135f, .80f);
                    castVisuals?.Ring(origin, .44f, 3.7f, Color.Lerp(tint, Color.white, .52f), .07f, .61f);
                    break;
                default:
                    Vector3 end = Trace(origin, forward, cast == Cast.Rifle ? 18f : LightningRange,
                        out var target, out bool contact, out RaycastHit surface);
                    Vector3 start = cast == Cast.Rifle && muzzle != null && rifleVisible ? muzzle.position : hand;
                    castVisuals?.Burst(start, forward, tint, 10, 1.7f, .17f, .33f);
                    if (Supports(gameObject.scene.path))
                    {
                        Vector3 visualStart = ClipRangedVisual(origin, start, guardianVisualHits);
                        if ((visualStart - start).sqrMagnitude > .0004f) visualStart = origin;
                        Vector3 visualEnd = ClipRangedVisual(visualStart, end, guardianVisualHits);
                        castVisuals?.Beam(visualStart, visualEnd, tint, cast == Cast.Lightning, enhanced: true);
                    }
                    else castVisuals?.Beam(start, end, tint, cast == Cast.Lightning);
                    if (cast == Cast.Rifle && muzzle != null && rifleVisible)
                    {
                        WeaponParticles?.Burst(WeaponParticleEffects.Cue.MuzzleFlash, start, muzzle.rotation,
                            tint, .91f, .16f);
                        if (Supports(gameObject.scene.path))
                        {
                            WeaponParticles?.Burst(WeaponParticleEffects.Cue.Smoke, start, muzzle.rotation,
                                new Color(.79f, .68f, .55f, .58f), .55f, .30f);
                            effects?.RifleKick();
                        }
                    }
                    if (target != null)
                    {
                        var hit = Deal(target, cast == Cast.Rifle ? RifleBaseDamage : LightningBaseDamage, end, tint, cast);
                        WeaponImpact(cast, hit);
                        if (cast == Cast.Lightning && hit.Damage > 0)
                            SceneAudio.At(this, AudioCue.LightningHit, end);
                    }
                    else if (contact && surface.collider != null &&
                        surface.collider.GetComponentInParent<Damageable>() == null)
                    {
                        Quaternion aligned = SurfaceRotation(surface.normal);
                        if (cast == Cast.Lightning)
                            WeaponParticles?.Burst(WeaponParticleEffects.Cue.ElectricHit, end + surface.normal * .03f,
                                aligned, tint, .68f, .32f);
                        else if (cast == Cast.Rifle)
                        {
                            bool dust = surface.normal.y > .5f || surface.collider is TerrainCollider;
                            WeaponParticles?.Burst(dust ? WeaponParticleEffects.Cue.Dust : WeaponParticleEffects.Cue.RifleImpact,
                                end + surface.normal * .035f, aligned,
                                dust ? new Color(.77f, .64f, .49f, .82f) : tint, .72f, .40f);
                        }
                    }
                    if (cast == Cast.Rifle && contact) SceneAudio.At(this, AudioCue.RifleImpact, end, .62f);
                    break;
            }
        }

        private void ReleaseGuardian()
        {
            var shot = pendingGuardian;
            pendingGuardian = default;
            if (shot.Core == null || shot.Definition == null || !GuardianPresentation || !isActiveAndEnabled)
                return;

            effects?.EndGuardianCharge(false);
            if (Time.time >= guardianReadyAt)
            {
                guardianActiveUntil = Time.time + GuardianDuration;
                guardianReadyAt = Time.time + GuardianCooldown;
                effects?.GuardianBarrierStarted();
            }

            Vector3 origin = transform.position + Vector3.up * shotHeight;
            Vector3 end = Trace(origin, transform.forward, shot.Definition.Reach, out var target, out bool contact);
            Vector3 start = shot.Core.position;
            if ((ClipRangedVisual(origin, start, guardianVisualHits) - start).sqrMagnitude > .0004f ||
                Vector3.Dot(end - start, transform.forward) <= 0f) start = origin;
            Vector3 visibleEnd = ClipRangedVisual(start, end, guardianVisualHits);
            castVisuals?.GuardianPulse(start, visibleEnd, ClipGuardianVisual);
            SceneAudio.At(this, AudioCue.MagicCast, start, .59f, 1.12f);
            if (target == null)
            {
                if (contact) effects?.GuardianImpact(visibleEnd, false, false);
                return;
            }

            var result = Deal(target, shot.Definition.Damage, end, shot.Tint, Cast.Emerald, multiplier: shot.Multiplier);
            if (result.Outcome is DamageOutcome.Hit or DamageOutcome.Killed)
            {
                castVisuals?.GuardianRipple(end, -transform.forward);
                effects?.GuardianImpact(end, true, false);
            }
            else if ((visibleEnd - end).sqrMagnitude <= .01f &&
                result.Outcome is DamageOutcome.Blocked or DamageOutcome.Parried)
                effects?.GuardianImpact(end, false, result.Outcome == DamageOutcome.Parried);
        }

        private void ReleaseShardpiercer()
        {
            var tip = shardpiercerPendingTip;
            shardpiercerPendingTip = null;
            if (tip == null || !shardpiercerEquipped || !Focused || !Alive || !isActiveAndEnabled) return;
            effects?.EndShardpiercerCharge(false);

            var origin = transform.position + Vector3.up * shotHeight;
            var end = Trace(origin, transform.forward, LightningRange, out var target,
                out bool contact, out var surface);
            Vector3 start = tip.position;
            // Keep a protruding spear from drawing the shot on the opposite side of a close wall.
            if ((ClipShardpiercerVisual(origin, start) - start).sqrMagnitude > .0004f ||
                Vector3.Dot(end - start, transform.forward) <= 0f) start = origin;
            Vector3 visibleEnd = ClipShardpiercerVisual(start, end);
            SceneAudio.At(this, AudioCue.LightningCast, start, 1f, .86f);
            castVisuals?.ShardpiercerBeam(start, visibleEnd, ClipShardpiercerVisual);

            if (target != null)
            {
                var hit = Deal(target, LightningBaseDamage, end, Tint(Cast.Shardpiercer), Cast.Shardpiercer);
                if (hit.Damage > 0 && hit.Outcome is DamageOutcome.Hit or DamageOutcome.Killed)
                {
                    SceneAudio.At(this, AudioCue.LightningHit, end, 1f, .88f);
                    effects?.ShardpiercerImpact(end);
                    castVisuals?.ShardpiercerStrike(end, ClipShardpiercerVisual);
                    if (Physics.Raycast(end + Vector3.up * .12f, Vector3.down, out var ground,
                        1.4f, ~0, QueryTriggerInteraction.Ignore) && ground.normal.y > .72f &&
                        ground.collider.GetComponentInParent<Damageable>() == null)
                        castVisuals?.ShardpiercerGroundSeal(ground.point + Vector3.up * .045f, ClipShardpiercerVisual);
                }
                else if ((end - visibleEnd).sqrMagnitude <= .01f &&
                    hit.Outcome is DamageOutcome.Blocked or DamageOutcome.Parried)
                {
                    effects?.ShardpiercerContact(end, hit.Outcome == DamageOutcome.Parried);
                }
            }
            else if (contact && surface.collider != null)
            {
                effects?.ShardpiercerContact(visibleEnd);
            }
        }

        // Cosmetic clipping never participates in the Lightning trace or damage resolution.
        private Vector3 ClipGuardianVisual(Vector3 origin, Vector3 end) =>
            ClipRangedVisual(origin, end, guardianVisualHits);

        private Vector3 ClipShardpiercerVisual(Vector3 origin, Vector3 end) =>
            ClipRangedVisual(origin, end, shardpiercerVisualHits);

        private Vector3 ClipRangedVisual(Vector3 origin, Vector3 end, RaycastHit[] hits)
        {
            Vector3 offset = end - origin;
            float length = offset.magnitude;
            if (length < .001f) return end;
            Vector3 direction = offset / length;
            int count = Physics.RaycastNonAlloc(origin, direction, hits,
                length, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return origin;
            float distance = length;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance >= distance || hit.transform.IsChildOf(transform) ||
                    hit.collider.GetComponentInParent<Damageable>() != null) continue;
                distance = hit.distance;
            }
            return distance < length ? origin + direction * Mathf.Max(0f, distance - .018f) : end;
        }

        private IEnumerator Projectile(Cast cast, Vector3 origin, Vector3 destination, Vector3 launchOffset)
        {
            float duration = Mathf.Max(.12f, Vector3.Distance(origin, destination) / 13f);
            float age = 0f;
            Color tint = Tint(cast);
            var visual = castVisuals?.BeginProjectile(origin + launchOffset, tint, cast == Cast.Stink ? .25f : .19f, cast == Cast.Slime);
            bool stink = cast == Cast.Stink;
            var trail = WeaponParticles?.Trail(stink ? WeaponParticleEffects.Cue.StinkTrail : WeaponParticleEffects.Cue.SlimeTrail,
                origin + launchOffset, Quaternion.identity, stink ? new Color(.52f, .71f, .20f, .76f) : tint,
                stink ? 1.04f : .98f, duration + .20f) ?? default;
            Vector3 previous = origin;
            Vector3 impact = origin;
            Damageable target = null;
            bool contacted = false;
            RaycastHit surface = default;
            while (age < duration && Alive)
            {
                yield return null;
                if (!Alive) break;
                if (LegendaryArtifactCinematic.Locks(gameObject.scene)) continue;
                age = Mathf.Min(duration, age + Time.deltaTime);
                float t = age / duration;
                Vector3 next = Vector3.Lerp(origin, destination, t);
                if (cast == Cast.Stink) next += Vector3.up * (.85f * 4f * t * (1f - t));
                Vector3 delta = next - previous;
                impact = delta.sqrMagnitude > 0f
                    ? Trace(previous, delta.normalized, delta.magnitude, out target, out contacted, out surface)
                    : next;
                // The mesh starts at the casting hand and converges on the unchanged collision path.
                Vector3 visualOffset = contacted ? Vector3.zero : launchOffset * (1f - t) * (1f - t);
                Vector3 visiblePosition = impact + visualOffset;
                float squeeze = stink ? 1f : .96f + .18f * Mathf.Sin(age * 26f);
                castVisuals?.MoveProjectile(visual, visiblePosition, delta, squeeze);
                WeaponParticleEffects.Move(trail, visiblePosition, Quaternion.identity, squeeze);
                if (contacted) break;
                previous = next;
            }
            castVisuals?.EndProjectile(visual, !Alive);
            if (!Alive)
            {
                WeaponParticleEffects.Stop(ref trail);
                yield break;
            }
            WeaponParticleEffects.Fade(ref trail, stink ? .32f : .24f);
            if (cast == Cast.Stink)
            {
                // Keep the AoE center on the incoming side of a wall.
                Vector3 center = impact + (previous - impact).normalized * .06f;
                if (contacted) SceneAudio.At(this, AudioCue.StinkImpact, impact);
                bool confirmedImpact = Area(center, 2.6f, 25, Vector3.forward, -1f, false, tint,
                    contacted ? AudioCue.None : AudioCue.StinkImpact, Cast.Stink);
                if (confirmedImpact || (contacted && surface.collider != null &&
                    surface.collider.GetComponentInParent<Damageable>() == null))
                    WeaponParticles?.Burst(WeaponParticleEffects.Cue.StinkBloom, center, Quaternion.identity,
                        new Color(.49f, .70f, .18f, .88f), 1.10f, .61f);
                float cloudHeight = contacted && surface.normal.y > .6f ? .035f : .055f - shotHeight;
                WeaponParticles?.Burst(WeaponParticleEffects.Cue.PoisonCloud, center + Vector3.up * cloudHeight,
                    Quaternion.identity, new Color(.39f, .58f, .14f, .88f), 1.24f, .78f);
                castVisuals?.Burst(center, Vector3.up * .55f, tint, 40, 2.6f, .34f, .85f);
                castVisuals?.Ring(center + Vector3.down * .19f, .26f, 2.6f, new Color(.53f, .70f, .17f, .46f), .085f, .81f);
            }
            else
            {
                if (contacted)
                {
                    SceneAudio.At(this, AudioCue.SlimeSplash, impact);

                    if (target == null && surface.collider != null &&
                        surface.collider.GetComponentInParent<Damageable>() == null)
                        WeaponParticles?.Burst(WeaponParticleEffects.Cue.SlimeImpact, impact,
                            Quaternion.identity, tint, .65f, .43f);
                }
                if (target != null)
                {
                    if (slime.TryGetValue(target, out var existing)) StopCoroutine(existing);
                    WeaponImpact(Cast.Slime, Deal(target, SlimeInitialDamage, impact, tint, Cast.Slime));
                    if (target.CanBeHitBy(owner)) slime[target] = StartCoroutine(SlimeTicks(target));
                    else slime.Remove(target);
                }
            }
        }

        private IEnumerator SlimeTicks(Damageable target)
        {
            var tickDelay = new WaitForSeconds(.5f);
            for (int i = 0; i < 4; i++)
            {
                yield return tickDelay;
                while (LegendaryArtifactCinematic.Locks(gameObject.scene)) yield return null;
                if (!Alive || target == null || !target.CanBeHitBy(owner)) break;
                Deal(target, SlimeTickDamage, target.transform.position + Vector3.up, Tint(Cast.Slime), Cast.Slime, slimeTick: true);
            }
            slime.Remove(target);
        }

        private bool Area(Vector3 origin, float radius, int damage, Vector3 forward, float cone, bool slow, Color tint,
            AudioCue hitCue = AudioCue.None, Cast visualCast = Cast.None)
        {
            affected.Clear();
            bool confirmedStinkHit = false;
            foreach (var collider in Physics.OverlapSphere(origin, radius, ~0, QueryTriggerInteraction.Collide))
            {
                if (!collider.TryGetComponent(out Hurtbox box) || box.Target == null ||
                    affected.Contains(box.Target) || !box.Target.CanBeHitBy(owner)) continue;
                Vector3 point = collider.ClosestPoint(origin);
                Vector3 delta = point - origin;
                Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
                if (flat.sqrMagnitude > .0001f && Vector3.Dot(flat.normalized, forward) < cone) continue;
                if (delta.sqrMagnitude > .0001f && Obstructed(origin, delta, box.Target)) continue;
                affected.Add(box.Target);
                var result = Deal(box.Target, damage, point, tint, visualCast);
                WeaponImpact(visualCast, result);
                if (visualCast == Cast.Stink && result.Outcome is DamageOutcome.Hit or DamageOutcome.Killed)
                    confirmedStinkHit = true;
                if (result.Damage <= 0) continue;
                bool applied = !slow;
                if (slow && box.Target.TryGetComponent(out EnemyMovement movement))
                {
                    movement.ApplyPsFrost(this);
                    WeaponParticles?.FrostOn(box.Target, movement, new Color(.67f, .88f, 1f, .63f), point);
                    applied = true;
                }
                if (applied && hitCue != AudioCue.None)
                {
                    SceneAudio.At(this, hitCue, point);
                    hitCue = AudioCue.None;
                }
            }
            return confirmedStinkHit;
        }

        // Resolve nearest contact in one query. Environment and non-target bodies stop shots.
        private bool Obstructed(Vector3 origin, Vector3 delta, Damageable expected)
        {
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(transform) &&
                    !hit.collider.transform.IsChildOf(expected.transform)) return true;
            return false;
        }

        private Vector3 Trace(Vector3 origin, Vector3 direction, float range, out Damageable target) =>
            Trace(origin, direction, range, out target, out _);

        private Vector3 Trace(Vector3 origin, Vector3 direction, float range, out Damageable target, out bool hitSurface) =>
            Trace(origin, direction, range, out target, out hitSurface, out _);

        private Vector3 Trace(Vector3 origin, Vector3 direction, float range, out Damageable target,
            out bool hitSurface, out RaycastHit surface)
        {
            surface = default;
            target = null;
            float distance = range;
            Vector3 point = origin + direction * range;
            hitSurface = false;
            foreach (var hit in Physics.RaycastAll(origin, direction, range, ~0, QueryTriggerInteraction.Collide))
            {
                var collider = hit.collider;
                if (collider.transform.IsChildOf(transform) || hit.distance > distance) continue;
                bool hurt = collider.TryGetComponent(out Hurtbox box);
                var candidate = hurt ? box.Target : collider.GetComponentInParent<Damageable>();
                if (collider.isTrigger && !hurt) continue;
                bool valid = candidate != null && candidate.CanBeHitBy(owner);
                if (hit.distance == distance && hitSurface && target == null && valid) continue;
                hitSurface = true;
                surface = hit;
                distance = hit.distance;
                point = hit.point;
                target = valid ? candidate : null;
            }
            return point;
        }

        private DamageResult Deal(Damageable target, int damage, Vector3 point, Color tint, Cast cast, bool slimeTick = false, int multiplier = 1)
        {
            Vector3 impact = (target.transform.position - transform.position).normalized;
            int finalDamage = Supports(gameObject.scene.path) ? cast switch
            {
                Cast.Rifle => 110,
                Cast.Stink => 135,
                Cast.Frost => 90,
                Cast.Lightning => 150,
                Cast.Slime => slimeTick ? 30 : 60,
                Cast.Shardpiercer => 300,
                Cast.Emerald => 300,
                _ => 0
            } : 0;
            if (finalDamage > 0) damage = finalDamage;
            else if (cast == Cast.Emerald) damage *= multiplier;
            else if (cast == Cast.Shardpiercer) damage *= ShardpiercerMultiplier;
            else if (cast is Cast.Rifle or Cast.Stink or Cast.Frost or Cast.Lightning or Cast.Slime)
                damage *= WeaponDamageMultiplier;
            var result = target.Receive(new DamageRequest(owner, damage, point, cast == Cast.Emerald ? Vector3.zero : impact * .65f));
            if (cast is Cast.None or Cast.Magic) feedback?.ShowOutgoing(target, result);
            else feedback?.ShowWeaponImpact(target, result, tint, false, slimeTick);
            if (slimeTick)
            {
                if (result.Damage > 0)
                    castVisuals?.Burst(point, Vector3.up * .4f, tint, 3, .8f, .06f, .17f);
                return result;
            }
            if (cast is Cast.None or Cast.Magic or Cast.Lightning) effects?.SkillHit(result);
            if (result.Damage > 0 && cast is not (Cast.Slime or Cast.Shardpiercer or Cast.Emerald))
                castVisuals?.Burst(point, Vector3.up * .4f, tint, 12, 2.5f, .17f, .42f);
            return result;
        }

        private void FrostFan(Vector3 origin, Vector3 hand, Vector3 forward, float radius, float cone, Color tint)
        {
            if (castVisuals == null) return;
            const int segments = 18;
            float angle = Mathf.Acos(cone) * Mathf.Rad2Deg;
            var outer = new Vector3[segments + 3];
            var inner = new Vector3[segments + 1];
            outer[0] = outer[outer.Length - 1] = origin;
            castVisuals.Burst(hand, forward, tint, 22, 2.1f, .20f, .49f);
            for (int i = 0; i <= segments; i++)
            {
                Vector3 ray = Quaternion.AngleAxis(Mathf.Lerp(-angle, angle, i / (float)segments), Vector3.up) * forward;
                Vector3 end = Trace(origin, ray, radius, out _);
                outer[1 + i] = end;
                inner[i] = Vector3.Lerp(origin, end, .64f);
                if (i % 3 == 0) castVisuals.Burst(inner[i], forward * .5f, tint, 6, .8f, .27f, .53f);
                if ((i == 3 || i == 9 || i == 15) && (end - origin).sqrMagnitude > 1f)
                    WeaponParticles?.Burst(WeaponParticleEffects.Cue.IceShards,
                        Vector3.Lerp(origin, end, .44f) + Vector3.up * .06f,
                        Quaternion.LookRotation(ray), tint, .74f, .43f);
            }
            castVisuals.Path(outer, new Color(tint.r, tint.g, tint.b, .43f), .064f, .56f);
            castVisuals.Path(inner, new Color(.65f, .90f, 1f, .54f), .041f, .44f);
        }

        private static Quaternion SurfaceRotation(Vector3 normal) =>
            normal.sqrMagnitude > .01f ? Quaternion.FromToRotation(Vector3.up, normal) : Quaternion.identity;

        private void WeaponImpact(Cast cast, DamageResult result)
        {
            if (WeaponParticles == null || cast is Cast.None or Cast.Magic) return;
            var point = result.Request.Point;
            switch (result.Outcome)
            {
                case DamageOutcome.Blocked:
                    WeaponParticles.Burst(WeaponParticleEffects.Cue.SilverSparks, point, Quaternion.identity,
                        new Color(1f, .57f, .23f), .64f, .30f);
                    return;
                case DamageOutcome.Parried:
                    WeaponParticles.Burst(WeaponParticleEffects.Cue.ElectricHit, point, Quaternion.identity,
                        new Color(.53f, 1f, .88f), .71f, .31f);
                    return;
                case DamageOutcome.Hit:
                case DamageOutcome.Killed:
                    break;
                default:
                    return;
            }

            var cue = cast switch
            {
                Cast.Rifle => WeaponParticleEffects.Cue.RifleImpact,
                Cast.Stink => WeaponParticleEffects.Cue.GreenImpact,
                Cast.Frost => WeaponParticleEffects.Cue.IceBurst,
                Cast.Lightning => WeaponParticleEffects.Cue.ElectricHit,
                _ => WeaponParticleEffects.Cue.SlimeImpact
            };
            float impactScale = result.Outcome == DamageOutcome.Killed ? 1.16f : .90f;
            if (Supports(gameObject.scene.path))
            {
                if (cast == Cast.Frost)
                    WeaponParticles.Burst(WeaponParticleEffects.Cue.IceShards, point, Quaternion.identity,
                        Tint(cast), .64f, .40f);
                if (cast == Cast.Lightning)
                    castVisuals?.Ring(point, .08f, .43f, new Color(.82f, .66f, 1f, .72f), .036f, .25f);
                if (cast == Cast.Slime)
                    WeaponParticles.Burst(WeaponParticleEffects.Cue.SlimeSplash, point, Quaternion.identity,
                        Tint(cast), .73f, .43f);
                effects?.RangedImpact(result, Tint(cast));
            }
            WeaponParticles.Burst(cue, point, Quaternion.identity, Tint(cast),
                cast == Cast.Slime ? impactScale * 1.24f : impactScale, .47f);
        }

        private static string LabelFor(Cast cast) => cast == Cast.None ? "Ancient Sword" : cast.ToString();

        private static Color Tint(Cast cast) => cast switch
        {
            Cast.Rifle => new Color(1f, .69f, .30f), Cast.Stink => new Color(.69f, .72f, .17f),
            Cast.Frost => new Color(.32f, .86f, 1f), Cast.Lightning => new Color(.77f, .65f, 1f),
            Cast.Shardpiercer => new Color(.81f, .56f, 1f),
            Cast.Emerald => new Color(.33f, 1f, .68f),
            Cast.Slime => new Color(.40f, 1f, .39f), _ => new Color(.71f, .43f, 1f)
        };

        internal VisualElement BuildHud(VisualElement iconRoot)
        {
            iconHud = iconRoot != null;
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            status = new Label();
            status.style.whiteSpace = WhiteSpace.Normal;
            manaBar = new ProgressBar { lowValue = 0f, highValue = 100f };
            panel.Add(status);
            panel.Add(manaBar);
            slotButtons = new Button[SlotKeys.Length];
            if (iconRoot != null)
            {
                manaBar.name = "oath-mana";
                var dock = new VisualElement { name = "oath-weapon-dock", pickingMode = PickingMode.Ignore };
                dock.AddToClassList("oath-weapon-dock");
                var tooltip = new Label { name = "oath-weapon-tooltip", pickingMode = PickingMode.Ignore };
                tooltip.AddToClassList("oath-weapon-tooltip");
                tooltip.style.display = DisplayStyle.None;
                dock.Add(tooltip);
                for (int index = 0; index < SlotKeys.Length; index++)
                {
                    Button button = SlotButton(index);
                    button.AddToClassList("oath-slot");
                    button.RegisterCallback<PointerEnterEvent>(_ =>
                    {
                        tooltip.text = button.tooltip;
                        tooltip.style.display = DisplayStyle.Flex;
                    });
                    button.RegisterCallback<PointerLeaveEvent>(_ => tooltip.style.display = DisplayStyle.None);
                    var art = new Image
                    {
                        image = LastOathIntro.Art(SlotArt[index]),
                        scaleMode = ScaleMode.ScaleToFit,
                        pickingMode = PickingMode.Ignore
                    };
                    art.AddToClassList("oath-slot-image");
                    button.Add(art);
                    var key = new Label((index + 1).ToString()) { pickingMode = PickingMode.Ignore };
                    key.AddToClassList("oath-slot-key");
                    button.Add(key);
                    dock.Add(button);
                }
                if (Supports(gameObject.scene.path)) BuildLegendarySlot(dock);
                iconRoot.Add(dock);
            }
            else
            {
                for (int row = 0; row < 2; row++)
                {
                    var slots = new VisualElement { pickingMode = PickingMode.Ignore };
                    slots.style.flexDirection = FlexDirection.Row;
                    panel.Add(slots);
                    for (int column = 0; column < 3; column++)
                    {
                        int index = row * 3 + column;
                        Button button = SlotButton(index);
                        button.text = $"{index + 1}  {(index == 0 ? "Sword" : LabelFor((Cast)index))}";
                        button.style.flexGrow = 1;
                        button.style.flexBasis = 0;
                        button.style.minHeight = 24;
                        button.style.color = Color.white;
                        slots.Add(button);
                    }
                }
            }
            if (iconRoot == null && Supports(gameObject.scene.path)) BuildLegendarySlot(panel);
            displayedSlot = Cast.Magic;
            var help = new Label(iconHud ? "1–6 / bàn phím số · T mở con trỏ" : "1–6 / NumPad · T unlocks the pointer");
            help.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(help);
            webcamButton = new Button(ToggleWebcam);
            if (iconHud)
            {
                webcamButton.AddToClassList("oath-hud-button");
                webcamButton.style.whiteSpace = WhiteSpace.Normal;
            }
            panel.Add(webcamButton);
            handHelp = new Label("Mở tay: di chuyển · nắm tay: tấn công · chỉ tay: dùng phép");
            handHelp.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(handHelp);
            RefreshHud();
            return panel;
        }

        private void BuildLegendarySlot(VisualElement dock)
        {
            var group = new VisualElement { pickingMode = PickingMode.Ignore };
            group.style.width = 132f;
            group.style.flexShrink = 0;
            dock.Add(group);

            legendarySlot = new Button(ToggleLegendaryPicker) { name = "weapon-slot-7" };
            legendarySlot.AddToClassList("oath-slot");
            legendarySlot.style.width = 126f;
            legendarySlot.style.height = 57f;
            legendarySlot.style.justifyContent = Justify.Center;
            legendarySlot.style.paddingTop = legendarySlot.style.paddingBottom = 0f;
            legendarySlot.style.borderLeftColor = legendarySlot.style.borderRightColor = LegendaryGold;
            legendarySlot.style.borderTopColor = legendarySlot.style.borderBottomColor = LegendaryGold;
            var title = new Label("7   Legendary") { pickingMode = PickingMode.Ignore };
            title.style.color = LegendaryGold;
            title.style.fontSize = 13;
            title.style.marginTop = title.style.marginBottom = 0f;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            legendarySlot.Add(title);
            legendarySummary = new Label { pickingMode = PickingMode.Ignore };
            legendarySummary.style.fontSize = 10;
            legendarySummary.style.marginTop = legendarySummary.style.marginBottom = 0f;
            legendarySummary.style.whiteSpace = WhiteSpace.Normal;
            legendarySummary.style.unityTextAlign = TextAnchor.MiddleCenter;
            legendarySummary.style.color = Color.white;
            legendarySlot.Add(legendarySummary);
            guardianStatus = new Label { name = "guardian-barrier-status", pickingMode = PickingMode.Ignore };
            guardianStatus.style.fontSize = 9;
            guardianStatus.style.marginTop = guardianStatus.style.marginBottom = 0;
            guardianStatus.style.unityTextAlign = TextAnchor.MiddleCenter;
            guardianStatus.style.color = new Color(.53f, 1f, .75f);
            guardianStatus.style.display = DisplayStyle.None;
            legendarySlot.Add(guardianStatus);
            group.Add(legendarySlot);

            legendaryPicker = new VisualElement { name = "legendary-weapon-picker" };
            legendaryPicker.style.display = DisplayStyle.None;
            legendaryPicker.style.position = Position.Absolute;
            legendaryPicker.style.right = 3f;
            legendaryPicker.style.bottom = 65f;
            legendaryPicker.style.width = 246f;
            legendaryPicker.style.paddingTop = legendaryPicker.style.paddingBottom = 6f;
            legendaryPicker.style.paddingLeft = legendaryPicker.style.paddingRight = 6f;
            legendaryPicker.style.backgroundColor = new Color(.10f, .075f, .085f, .98f);
            group.Add(legendaryPicker);
            legendaryNotice = new Label("COMBAT NOT READY") { pickingMode = PickingMode.Ignore };
            legendaryNotice.style.color = LegendaryGold;
            legendaryPicker.Add(legendaryNotice);

            legendaryChoices = new Button[LegendaryArtifacts.Length];
            for (int i = 0; i < LegendaryArtifacts.Length; i++)
            {
                var artifact = LegendaryArtifacts[i];
                var choice = new Button(() => ChooseArtifact(artifact.Id))
                {
                    name = "legendary-choice-" + artifact.Id
                };
                choice.style.color = artifact.Tint;
                choice.style.backgroundColor = new Color(.16f, .12f, .17f);
                choice.style.minHeight = 30f;
                choice.style.unityTextAlign = TextAnchor.MiddleLeft;
                legendaryPicker.Add(choice);
                legendaryChoices[i] = choice;
            }
            equipLegendary = new Button(TryEquipLegendary) { name = "legendary-equip-frostfire", text = "Trang bị" };
            legendaryPicker.Add(equipLegendary);
        }

        private bool CanChooseArtifact => isActiveAndEnabled && Supports(gameObject.scene.path) &&
            Alive && Focused && combat != null && combat.isActiveAndEnabled && combat.State == CombatState.Ready;

        private void ToggleLegendaryPicker()
        {
            if (!CanChooseArtifact) return;
            legendaryPicker.style.display = legendaryPicker.style.display == DisplayStyle.None
                ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ChooseArtifact(string id)
        {
            if (!CanChooseArtifact || legendaryPicker.style.display == DisplayStyle.None) return;
            if (!GameBootstrap.SceneNavigator.WorldTravel.TrySelectOwnedArtifact(id)) return;
            if (frostfireEquipped && id != FrostfireId) UnequipFrostfire();
            if (shardpiercerEquipped && id != ShardpiercerId) UnequipShardpiercer();
            if (emeraldEquipped && id != EmeraldId) UnequipEmerald();
            RefreshLegendaryHud();
        }

        private void RefreshLegendaryHud()
        {
            if (legendarySlot == null) return;
            var travel = GameBootstrap.SceneNavigator.WorldTravel;
            int ownedCount = 0;
            string selectedName = null;
            bool canChoose = CanChooseArtifact;
            if (!canChoose) legendaryPicker.style.display = DisplayStyle.None;
            for (int i = 0; i < LegendaryArtifacts.Length; i++)
            {
                var artifact = LegendaryArtifacts[i];
                bool owned = travel.OwnsArtifact(artifact.Id);
                bool selected = owned && travel.SelectedArtifactId == artifact.Id;
                if (owned) ownedCount++;
                if (selected) selectedName = artifact.Name;

                Button choice = legendaryChoices[i];
                string state = selected ? "SELECTED" : owned ? "OWNED" : "LOCKED";
                string label = $"{artifact.Name} · {state}";
                if (choice.text != label) choice.text = label;
                choice.SetEnabled(owned && canChoose);
            }

            string summary = $"{ownedCount}/3 · {(ownedCount == 0 ? "LOCKED" : "AVAILABLE")}";
            if (ownedCount > 0) summary += "\n" + (selectedName ?? "Chọn bảo vật");
            bool readyForCombat = (FrostfireSelected && FrostfireResourcesReady) ||
                (ShardpiercerSelected && ShardpiercerResourcesReady) || (EmeraldSelected && EmeraldResourcesReady);
            string notice = readyForCombat ? "COMBAT READY" : "COMBAT NOT READY";
            if (legendaryNotice.text != notice) legendaryNotice.text = notice;
            equipLegendary.style.display = readyForCombat ? DisplayStyle.Flex : DisplayStyle.None;
            equipLegendary.SetEnabled(canChoose && !frostfireEquipped && !shardpiercerEquipped && !emeraldEquipped);
            if (frostfireEquipped) summary = $"{ownedCount}/3 · ĐANG TRANG BỊ\nFrostfire Excalibur";
            if (shardpiercerEquipped) summary = $"{ownedCount}/3 · ĐANG TRANG BỊ\nShardpiercer";
            if (emeraldEquipped)
            {
                summary = $"{ownedCount}/3 · Emerald Vow";
                string barrier = GuardianBarrierActive ? $"ACTIVE · {Mathf.CeilToInt(guardianActiveUntil - Time.time)}s" :
                    Time.time < guardianReadyAt ? $"COOLDOWN · {Mathf.CeilToInt(guardianReadyAt - Time.time)}s" : "READY";
                if (guardianStatus.text != barrier) guardianStatus.text = barrier;
            }
            guardianStatus.style.display = emeraldEquipped ? DisplayStyle.Flex : DisplayStyle.None;
            legendarySlot.EnableInClassList("oath-equipped", frostfireEquipped || shardpiercerEquipped || emeraldEquipped);
            if (legendarySummary.text != summary) legendarySummary.text = summary;
        }

        private void OnLegendaryMouseEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (legendaryPressMouse != null || !(device is Mouse mouse) ||
                (!StartsPress(mouse.leftButton, eventPtr) && !StartsPress(mouse.rightButton, eventPtr))) return;

            // A merged mouse event can already contain a position outside the control.
            Vector2 previous = mouse.position.ReadValue();
            if (!mouse.position.ReadValueFromEvent(eventPtr, out Vector2 position)) position = previous;
            CaptureLegendaryPress(mouse, position, previous);
        }

        private static bool StartsPress(UnityEngine.InputSystem.Controls.ButtonControl button, InputEventPtr eventPtr) =>
            !button.isPressed && button.ReadValueFromEvent(eventPtr, out float value) && value >= button.pressPointOrDefault;

        private bool IsLegendaryControlAt(IPanel panel, Vector2 screen)
        {
            Vector2 point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var picked = panel.Pick(point);
            return picked != null && (picked == legendarySlot || legendarySlot.Contains(picked) ||
                picked == legendaryPicker || legendaryPicker.Contains(picked));
        }

        private void CaptureLegendaryPress(Mouse mouse, Vector2 screen, Vector2 previous)
        {
            var panel = legendarySlot?.panel;
            if (panel == null || kaelInput == null) return;
            bool pickerOpen = legendaryPicker.style.display != DisplayStyle.None;
            bool overControl = !kaelInput.CursorCaptured &&
                (IsLegendaryControlAt(panel, screen) || IsLegendaryControlAt(panel, previous));
            if (!pickerOpen && !overControl) return;

            // The picker owns any gesture begun while it is open. Clicking outside dismisses
            // it, but the held buttons still belong to the UI until the release frame ends.
            legendaryPressMouse = mouse;
            dismissLegendaryPicker = pickerOpen && !overControl;
        }

        private void UpdateLegendaryMouseCapture()
        {
            if (legendaryPressMouse == null)
            {
                var mouse = Mouse.current;
                if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                {
                    Vector2 position = mouse.position.ReadValue();
                    CaptureLegendaryPress(mouse, position, position);
                }
            }

            if (dismissLegendaryPicker)
            {
                dismissLegendaryPicker = false;
                legendaryPicker.style.display = DisplayStyle.None;
            }

            if (legendaryPressMouse != null && (!legendaryPressMouse.added ||
                (!legendaryPressMouse.leftButton.isPressed && !legendaryPressMouse.rightButton.isPressed)))
            {
                legendaryPressMouse = null;
                legendaryReleaseFrame = Time.frameCount;
            }
        }

        private Button SlotButton(int index)
        {
            var slot = (Cast)index;
            var button = new Button(() => SelectSlot(slot))
            {
                name = $"weapon-slot-{index + 1}",
                tooltip = SlotLabel(slot)
            };
            slotButtons[index] = button;
            return button;
        }

        private string SlotLabel(Cast slot) => !iconHud ? LabelFor(slot) : slot switch
        {
            Cast.None => "Kiếm", Cast.Rifle => "Súng", Cast.Stink => "Độc", Cast.Frost => "Băng",
            Cast.Lightning => "Sét", Cast.Slime => "Slime", _ => "Phép"
        };

        private void RefreshHud()
        {
            if (status == null || manaBar == null) return;
            RefreshLegendaryHud();
            float cooldown = Mathf.Max(0f, ready[(int)weapon] - Time.time);
            string kind = weapon == Cast.None || weapon == Cast.Rifle ? "Vũ khí" : "Phép";
            string availability = weapon == Cast.Rifle && rifleVisual == null ? "Thiếu mô hình" :
                cooldown > 0f ? $"{cooldown:0.0}s" : "Sẵn sàng";
            string weaponStatus = frostfireEquipped ? "Vũ khí · Frostfire Excalibur · COMBAT READY" :
                shardpiercerEquipped ? "Vũ khí · Shardpiercer · " +
                    (Time.time < shardpiercerReadyAt ? $"{shardpiercerReadyAt - Time.time:0.0}s" : "COMBAT READY") :
                emeraldEquipped ? "Vũ khí · Emerald Vow · " +
                    (Time.time < emeraldReadyAt ? $"{emeraldReadyAt - Time.time:0.0}s" : "COMBAT READY") :
                $"{kind} · {SlotLabel(weapon)} · {availability}";
            if (status.text != weaponStatus) status.text = weaponStatus;
            if (displayedSlot != weapon || displayedFrostfire != frostfireEquipped ||
                displayedShardpiercer != shardpiercerEquipped || displayedEmerald != emeraldEquipped)
            {
                displayedSlot = weapon;
                displayedFrostfire = frostfireEquipped;
                displayedShardpiercer = shardpiercerEquipped;
                displayedEmerald = emeraldEquipped;
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    Button button = slotButtons[i];
                    bool equipped = !frostfireEquipped && !shardpiercerEquipped && !emeraldEquipped && (Cast)i == weapon;
                    if (button.ClassListContains("oath-slot")) button.EnableInClassList("oath-equipped", equipped);
                    else button.style.backgroundColor = equipped ? ActiveSlot : InactiveSlot;
                }
            }
            int percent = Mathf.FloorToInt(mana * 100f);
            if (manaBar.value != percent || string.IsNullOrEmpty(manaBar.title))
            {
                manaBar.value = percent;
                manaBar.title = $"Mana {percent}% · G dùng phép";
            }
            string cameraStatus = !Selected ? connectionError ?? "Webcam PS đang tắt" :
                received ? "Đang điều khiển qua PS" :
                streamFresh ? "Đã kết nối PS · tạm dừng điều khiển" :
                sawStream ? "Mất tín hiệu PS · Bàn phím và chuột" :
                receiver.ClientConnected ? "Đã kết nối PS · đang chờ dữ liệu" : "Đang chờ Terminal · Bàn phím và chuột";
            string buttonText = $"F6  {cameraStatus}";
            if (webcamButton.text != buttonText) webcamButton.text = buttonText;
            handHelp.style.display = Selected ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
