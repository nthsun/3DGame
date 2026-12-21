using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using ShadowArena.Audio;
using ShadowArena.Character;
using ShadowArena.Combat;
using ShadowArena.Enemy;
using ShadowArena.Input;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ShadowArena.PSGameplay
{
    [DefaultExecutionOrder(-110)]
    [DisallowMultipleComponent]
    public sealed class PsArsenal : MonoBehaviour
    {
        internal enum Cast { None, Rifle, Stink, Frost, Lightning, Slime, Magic }

        [SerializeField] private Material glow;
        [SerializeField] private GameObject rifleVisual;
        [SerializeField, Range(0f, 1f)] private float startingMana = 1f;
        [SerializeField, Range(.01f, 1f)] private float magicCost = .8f;
        [SerializeField, Min(0f)] private float manaPerSecond = .015f;
        [SerializeField, Min(.1f)] private float shotHeight = .64f;
        private const int Port = 5055;
        private static readonly (Key Row, Key Pad)[] SlotKeys =
        {
            (Key.Digit1, Key.Numpad1), (Key.Digit2, Key.Numpad2), (Key.Digit3, Key.Numpad3),
            (Key.Digit4, Key.Numpad4), (Key.Digit5, Key.Numpad5), (Key.Digit6, Key.Numpad6)
        };
        private static readonly Color ActiveSlot = new(.27f, .38f, .48f);
        private static readonly Color InactiveSlot = new(.14f, .17f, .22f);

        private Damageable owner;
        private SwordHitbox sword;
        private CombatFeedback feedback;
        private KaelCombatEffects effects;
        private KaelAppearance appearance;
        private PlayerCombatController combat;
        private PsCombatVisuals castVisuals;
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
        private ProgressBar manaBar;
        private Button webcamButton;
        private Label handHelp;
        private string connectionError;

        internal bool Selected => isActiveAndEnabled && receiver != null;
        internal bool OwnsGameplayInput => Selected && streamFresh;
        internal bool MouseAttackAllowed => !waitForMouseRelease;
        internal bool ControlsActive => Selected && received && Focused;
        internal bool Fire => ControlsActive && fire;
        internal Vector2 Move => ControlsActive ? move : Vector2.zero;
        internal int Version { get; private set; }
        private bool Focused => Application.isFocused && (webcam == null || !webcam.SettingsOpen) && Time.timeScale > 0f;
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
            mana = startingMana;
        }

        private void OnEnable()
        {
            if (glow != null) castVisuals = new PsCombatVisuals(transform, glow);
        }

        private void Update()
        {
            skill = false;
            if (Application.isFocused && Keyboard.current?.f6Key.wasPressedThisFrame == true) ToggleWebcam();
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
            if (waitForMouseRelease && Mouse.current?.leftButton.isPressed != true &&
                Mouse.current?.rightButton.isPressed != true) waitForMouseRelease = false;
            if (Alive)
            {
                mana = Mathf.Min(1f, mana + manaPerSecond * Time.deltaTime);
                var keys = Keyboard.current;
                if (Focused && keys != null)
                {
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
        }

        private void UpdateWeaponVisual()
        {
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
            if (!Focused || !Alive || weapon == slot) return;
            weapon = slot;
            rifleAimUntil = 0f;
            SceneAudio.Equip(this);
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
                connectionError = $"Port {Port} unavailable";
            }
        }

        internal void StopWebcam()
        {
            if (receiver == null) return;
            receiver.Dispose();
            receiver = null;
            waitForMouseRelease |= streamFresh;
            streamFresh = sawStream = false;
            received = fire = skill = fireArmed = false;
            move = Vector2.zero;
            Version++;
        }

        private void OnDisable()
        {
            StopWebcam();
            StopAllCoroutines();
            slime.Clear();
            HideRifle();
            castVisuals?.Dispose();
            castVisuals = null;
        }

        internal bool UsesSwordLight => !isActiveAndEnabled || weapon == Cast.None;

        // Called only once the existing combat controller allows a new action.
        internal Cast RequestedCast(bool light)
        {
            if (!isActiveAndEnabled || !Alive || !Focused) return Cast.None;
            bool magic = OwnsGameplayInput ? skill : Keyboard.current?.gKey.wasPressedThisFrame == true;
            if (magic) return Cast.Magic;
            return light ? weapon : Cast.None;
        }

        internal bool TryBegin(Cast cast, out float recovery)
        {
            recovery = 0f;
            if (cast == Cast.None || Time.time < ready[(int)cast]) return false;
            if (cast == Cast.Magic && mana < magicCost)
            {
                feedback?.Show("Magic needs mana", Color.cyan);
                return false;
            }

            float cooldown = cast switch
            {
                Cast.Rifle => .50f, Cast.Stink => 5f, Cast.Frost => .63f,
                Cast.Lightning => 1f, Cast.Slime => 3.5f, _ => 1.2f
            };
            recovery = cast == Cast.Magic ? .86f : .45f;
            ready[(int)cast] = Time.time + cooldown;
            if (cast == Cast.Rifle) rifleAimUntil = Time.time + recovery;
            if (cast == Cast.Magic) mana -= magicCost;
            feedback?.Show(LabelFor(cast), Tint(cast));
            return true;
        }

        internal void Release(Cast cast)
        {
            if (!isActiveAndEnabled || !Alive) return;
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
                    castVisuals?.Burst(hand, forward, tint, 10, 1.2f, .22f, .38f);
                    Vector3 destination = cast == Cast.Stink ? Trace(origin, forward, 5f, out _) : origin + forward * 9f;
                    var launchOffset = Vector3.ClampMagnitude(hand - origin + transform.right * .23f, .72f);
                    StartCoroutine(Projectile(cast, origin, destination, launchOffset));
                    break;
                case Cast.Frost:
                    Area(origin, 5f, 8, forward, .74f, true, tint, AudioCue.FrostFreeze);
                    FrostFan(origin, hand, forward, 5f, .74f, tint);
                    break;
                case Cast.Magic:
                    Area(origin, 5.3f, 30, forward, -1f, false, tint);
                    castVisuals?.Burst(origin, Vector3.up * .65f, tint, 48, 3.4f, .27f, .72f);
                    castVisuals?.Ring(transform.position + Vector3.up * .09f, .65f, 5.3f, tint, .135f, .80f);
                    castVisuals?.Ring(origin, .44f, 3.7f, Color.Lerp(tint, Color.white, .52f), .07f, .61f);
                    break;
                default:
                    Vector3 end = Trace(origin, forward, cast == Cast.Rifle ? 18f : 20f, out var target, out bool contact);
                    Vector3 start = cast == Cast.Rifle && muzzle != null && rifleVisible ? muzzle.position : hand;
                    castVisuals?.Burst(start, forward, tint, 10, 1.7f, .17f, .33f);
                    castVisuals?.Beam(start, end, tint, cast == Cast.Lightning);
                    if (target != null)
                    {
                        var hit = Deal(target, 20, end, tint);
                        if (cast == Cast.Lightning && hit.Damage > 0)
                            SceneAudio.At(this, AudioCue.LightningHit, end);
                    }
                    if (cast == Cast.Rifle && contact) SceneAudio.At(this, AudioCue.RifleImpact, end, .62f);
                    break;
            }
        }

        private IEnumerator Projectile(Cast cast, Vector3 origin, Vector3 destination, Vector3 launchOffset)
        {
            float duration = Mathf.Max(.12f, Vector3.Distance(origin, destination) / 13f);
            float age = 0f;
            Color tint = Tint(cast);
            var visual = castVisuals?.BeginProjectile(origin + launchOffset, tint, cast == Cast.Stink ? .25f : .19f);
            Vector3 previous = origin;
            Vector3 impact = origin;
            Damageable target = null;
            bool contacted = false;
            while (age < duration && Alive)
            {
                yield return null;
                if (!Alive) break;
                age = Mathf.Min(duration, age + Time.deltaTime);
                float t = age / duration;
                Vector3 next = Vector3.Lerp(origin, destination, t);
                if (cast == Cast.Stink) next += Vector3.up * (.85f * 4f * t * (1f - t));
                Vector3 delta = next - previous;
                impact = delta.sqrMagnitude > 0f
                    ? Trace(previous, delta.normalized, delta.magnitude, out target, out contacted)
                    : next;
                // The mesh starts at the casting hand and converges on the unchanged collision path.
                Vector3 visualOffset = contacted ? Vector3.zero : launchOffset * (1f - t) * (1f - t);
                castVisuals?.MoveProjectile(visual, impact + visualOffset);
                if (contacted) break;
                previous = next;
            }
            castVisuals?.EndProjectile(visual);
            if (!Alive) yield break;
            if (cast == Cast.Stink)
            {
                // Keep the AoE center on the incoming side of a wall.
                Vector3 center = impact + (previous - impact).normalized * .06f;
                if (contacted) SceneAudio.At(this, AudioCue.StinkImpact, impact);
                Area(center, 2.6f, 25, Vector3.forward, -1f, false, tint,
                    contacted ? AudioCue.None : AudioCue.StinkImpact);
                castVisuals?.Burst(center, Vector3.up * .55f, tint, 40, 2.6f, .34f, .85f);
                castVisuals?.Ring(center + Vector3.down * .19f, .26f, 2.6f, tint, .12f, .81f);
            }
            else
            {
                if (contacted)
                {
                    SceneAudio.At(this, AudioCue.SlimeSplash, impact);
                    castVisuals?.Burst(impact, Vector3.up * .4f, tint, 28, 2.5f, .26f, .53f);
                }
                if (target != null)
                {
                    if (slime.TryGetValue(target, out var existing)) StopCoroutine(existing);
                    Deal(target, 8, impact, tint);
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
                if (!Alive || target == null || !target.CanBeHitBy(owner)) break;
                Deal(target, 6, target.transform.position + Vector3.up, Tint(Cast.Slime));
            }
            slime.Remove(target);
        }

        private void Area(Vector3 origin, float radius, int damage, Vector3 forward, float cone, bool slow, Color tint,
            AudioCue hitCue = AudioCue.None)
        {
            affected.Clear();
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
                var result = Deal(box.Target, damage, point, tint);
                if (result.Damage <= 0) continue;
                bool applied = !slow;
                if (slow && box.Target.TryGetComponent(out EnemyMovement movement))
                {
                    movement.ApplyPsFrost(this);
                    applied = true;
                }
                if (applied && hitCue != AudioCue.None)
                {
                    SceneAudio.At(this, hitCue, point);
                    hitCue = AudioCue.None;
                }
            }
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

        private Vector3 Trace(Vector3 origin, Vector3 direction, float range, out Damageable target, out bool hitSurface)
        {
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
                distance = hit.distance;
                point = hit.point;
                target = valid ? candidate : null;
            }
            return point;
        }

        private DamageResult Deal(Damageable target, int damage, Vector3 point, Color tint)
        {
            Vector3 impact = (target.transform.position - transform.position).normalized;
            var result = target.Receive(new DamageRequest(owner, damage, point, impact * .65f));
            feedback?.ShowOutgoing(target, result);
            effects?.SkillHit(result);
            if (result.Damage > 0) castVisuals?.Burst(point, Vector3.up * .4f, tint, 12, 2.5f, .17f, .42f);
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
                if (i % 3 == 0) castVisuals.Burst(inner[i], forward * .5f, tint, 5, .9f, .24f, .53f);
            }
            castVisuals.Path(outer, tint, .13f, .56f);
            castVisuals.Path(inner, Color.Lerp(tint, Color.white, .5f), .085f, .44f);
        }

        private static string LabelFor(Cast cast) => cast == Cast.None ? "Ancient Sword" : cast.ToString();

        private static Color Tint(Cast cast) => cast switch
        {
            Cast.Rifle => new Color(1f, .69f, .30f), Cast.Stink => new Color(.69f, .72f, .17f),
            Cast.Frost => new Color(.32f, .86f, 1f), Cast.Lightning => new Color(.77f, .65f, 1f),
            Cast.Slime => new Color(.40f, 1f, .39f), _ => new Color(.71f, .43f, 1f)
        };

        internal VisualElement BuildHud()
        {
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            status = new Label();
            status.style.whiteSpace = WhiteSpace.Normal;
            manaBar = new ProgressBar { lowValue = 0f, highValue = 100f };
            panel.Add(status);
            panel.Add(manaBar);
            slotButtons = new Button[SlotKeys.Length];
            for (int row = 0; row < 2; row++)
            {
                var slots = new VisualElement { pickingMode = PickingMode.Ignore };
                slots.style.flexDirection = FlexDirection.Row;
                panel.Add(slots);
                for (int column = 0; column < 3; column++)
                {
                    int index = row * 3 + column;
                    var slot = (Cast)index;
                    var button = new Button(() => SelectSlot(slot))
                    {
                        name = $"weapon-slot-{index + 1}",
                        text = $"{index + 1}  {(slot == Cast.None ? "Sword" : LabelFor(slot))}"
                    };
                    button.style.flexGrow = 1;
                    button.style.flexBasis = 0;
                    button.style.minHeight = 24;
                    button.style.color = Color.white;
                    slotButtons[index] = button;
                    slots.Add(button);
                }
            }
            displayedSlot = Cast.Magic;
            var help = new Label("1–6 / NumPad · T unlocks the pointer");
            help.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(help);
            webcamButton = new Button(ToggleWebcam);
            panel.Add(webcamButton);
            handHelp = new Label("Open palm Move · Fist Fire · Point Magic");
            handHelp.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(handHelp);
            RefreshHud();
            return panel;
        }

        private void RefreshHud()
        {
            if (status == null || manaBar == null) return;
            float cooldown = Mathf.Max(0f, ready[(int)weapon] - Time.time);
            string kind = weapon == Cast.None || weapon == Cast.Rifle ? "Weapon" : "Cast";
            string availability = weapon == Cast.Rifle && rifleVisual == null ? "Model unavailable" :
                cooldown > 0f ? $"{cooldown:0.0}s" : "Ready";
            string weaponStatus = $"{kind} · {LabelFor(weapon)} · {availability}";
            if (status.text != weaponStatus) status.text = weaponStatus;
            if (displayedSlot != weapon)
            {
                displayedSlot = weapon;
                for (int i = 0; i < slotButtons.Length; i++)
                    slotButtons[i].style.backgroundColor = (Cast)i == weapon ? ActiveSlot : InactiveSlot;
            }
            int percent = Mathf.FloorToInt(mana * 100f);
            if (manaBar.value != percent || string.IsNullOrEmpty(manaBar.title))
            {
                manaBar.value = percent;
                manaBar.title = $"Mana {percent}% · G Magic";
            }
            string cameraStatus = !Selected ? connectionError ?? "PS webcam off" :
                received ? "PS input active" :
                streamFresh ? "PS connected · input paused" :
                sawStream ? "PS signal lost · Keyboard & Mouse" :
                receiver.ClientConnected ? "PS connected · waiting for frames" : "Waiting for Terminal · Keyboard & Mouse";
            string buttonText = $"F6  {cameraStatus}";
            if (webcamButton.text != buttonText) webcamButton.text = buttonText;
            handHelp.style.display = Selected ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
