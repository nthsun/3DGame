using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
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
        [SerializeField, Range(0f, 1f)] private float startingMana = 1f;
        [SerializeField, Range(.01f, 1f)] private float magicCost = .8f;
        [SerializeField, Min(0f)] private float manaPerSecond = .015f;
        [SerializeField, Min(.1f)] private float shotHeight = .64f;
        private const int Port = 5055;

        private Damageable owner;
        private SwordHitbox sword;
        private CombatFeedback feedback;
        private KaelCombatEffects effects;
        private WebcamCombatControl webcam;
        private PsHandInput receiver;
        private bool received;
        private bool fireArmed;
        private bool fire;
        private bool skill;
        private Vector2 move;
        private Cast weapon;
        private float mana;
        private readonly float[] ready = new float[7];
        private readonly HashSet<Damageable> affected = new();
        private readonly Dictionary<Damageable, Coroutine> slime = new();
        private readonly List<GameObject> visuals = new();
        private Label status;
        private ProgressBar manaBar;
        private Button webcamButton;
        private Label handHelp;
        private string connectionError;

        internal bool Selected => isActiveAndEnabled && receiver != null;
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
            mana = startingMana;
        }

        private void Update()
        {
            skill = false;
            if (Application.isFocused && Keyboard.current?.f6Key.wasPressedThisFrame == true) ToggleWebcam();
            if (receiver != null)
            {
                bool fresh = receiver.Read(out move, out bool held, out bool pulse);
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
            if (Alive)
            {
                mana = Mathf.Min(1f, mana + manaPerSecond * Time.deltaTime);
                var keys = Keyboard.current;
                if (Focused && keys != null)
                {
                    if (keys.digit1Key.wasPressedThisFrame) weapon = Cast.None;
                    if (keys.digit2Key.wasPressedThisFrame) weapon = Cast.Rifle;
                    if (keys.digit3Key.wasPressedThisFrame) weapon = Cast.Stink;
                    if (keys.digit4Key.wasPressedThisFrame) weapon = Cast.Frost;
                    if (keys.digit5Key.wasPressedThisFrame) weapon = Cast.Lightning;
                    if (keys.digit6Key.wasPressedThisFrame) weapon = Cast.Slime;
                }
            }
            RefreshHud();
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
            received = fire = skill = fireArmed = false;
            move = Vector2.zero;
            Version++;
        }

        private void OnDisable()
        {
            StopWebcam();
            StopAllCoroutines();
            slime.Clear();
            foreach (var item in visuals)
                if (item != null) Destroy(item);
            visuals.Clear();
        }

        internal bool UsesSwordLight => !isActiveAndEnabled || weapon == Cast.None;

        // Called only once the existing combat controller allows a new action.
        internal Cast RequestedCast(bool light)
        {
            if (!isActiveAndEnabled || !Alive || !Focused) return Cast.None;
            bool magic = Selected ? skill : Keyboard.current?.gKey.wasPressedThisFrame == true;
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
            if (cast == Cast.Magic) mana -= magicCost;
            feedback?.Show(LabelFor(cast), Tint(cast));
            return true;
        }

        internal void Release(Cast cast)
        {
            if (!isActiveAndEnabled || !Alive) return;
            Vector3 origin = transform.position + Vector3.up * shotHeight;
            Vector3 forward = transform.forward;
            Vector3 tip = sword != null ? sword.BladeTip : origin;

            switch (cast)
            {
                case Cast.Stink:
                case Cast.Slime:
                    Vector3 destination = cast == Cast.Stink ? Trace(origin, forward, 5f, out _) : origin + forward * 9f;
                    StartCoroutine(Projectile(cast, origin, destination));
                    break;
                case Cast.Frost:
                    Area(origin, 5f, 8, forward, .74f, true);
                    Fan(origin, forward, 5f, .74f, Tint(cast));
                    break;
                case Cast.Magic:
                    Area(origin, 5.3f, 30, forward, -1f, false);
                    Fan(origin, forward, 5.3f, -1f, Tint(cast));
                    break;
                default:
                    Vector3 end = Trace(origin, forward, cast == Cast.Rifle ? 18f : 20f, out var target);
                    DrawLine(new[] { tip, end }, Tint(cast), cast == Cast.Rifle ? .035f : .10f, .16f);
                    if (target != null) Deal(target, 20, end);
                    break;
            }
        }

        private IEnumerator Projectile(Cast cast, Vector3 origin, Vector3 destination)
        {
            float duration = Mathf.Max(.12f, Vector3.Distance(origin, destination) / 13f);
            float age = 0f;
            var renderer = CreateLine(Tint(cast), .14f);
            Vector3 previous = origin;
            Vector3 impact = origin;
            Damageable target = null;
            while (age < duration && Alive)
            {
                yield return null;
                if (!Alive) break;
                age = Mathf.Min(duration, age + Time.deltaTime);
                float t = age / duration;
                Vector3 next = Vector3.Lerp(origin, destination, t);
                if (cast == Cast.Stink) next += Vector3.up * (.85f * 4f * t * (1f - t));
                Vector3 delta = next - previous;
                bool contacted = false;
                impact = delta.sqrMagnitude > 0f
                    ? Trace(previous, delta.normalized, delta.magnitude, out target, out contacted)
                    : next;
                if (renderer != null)
                {
                    renderer.SetPosition(0, previous);
                    renderer.SetPosition(1, impact);
                }
                if (contacted) break;
                previous = next;
            }
            if (renderer != null)
            {
                visuals.Remove(renderer.gameObject);
                Destroy(renderer.gameObject);
            }
            if (!Alive) yield break;
            if (cast == Cast.Stink)
            {
                // Keep the AoE center on the incoming side of a wall.
                Vector3 center = impact + (previous - impact).normalized * .06f;
                Area(center, 2.6f, 25, Vector3.forward, -1f, false);
                Fan(center, Vector3.forward, 2.6f, -1f, Tint(cast));
            }
            else if (target != null)
            {
                if (slime.TryGetValue(target, out var existing)) StopCoroutine(existing);
                Deal(target, 8, impact);
                if (target.CanBeHitBy(owner)) slime[target] = StartCoroutine(SlimeTicks(target));
                else slime.Remove(target);
            }
        }

        private IEnumerator SlimeTicks(Damageable target)
        {
            var tickDelay = new WaitForSeconds(.5f);
            for (int i = 0; i < 4; i++)
            {
                yield return tickDelay;
                if (!Alive || target == null || !target.CanBeHitBy(owner)) break;
                Deal(target, 6, target.transform.position + Vector3.up);
            }
            slime.Remove(target);
        }

        private void Area(Vector3 origin, float radius, int damage, Vector3 forward, float cone, bool slow)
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
                var result = Deal(box.Target, damage, point);
                if (slow && result.Damage > 0 && box.Target.TryGetComponent(out EnemyMovement movement))
                    movement.ApplyPsFrost(this);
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

        private DamageResult Deal(Damageable target, int damage, Vector3 point)
        {
            Vector3 impact = (target.transform.position - transform.position).normalized;
            var result = target.Receive(new DamageRequest(owner, damage, point, impact * .65f));
            feedback?.ShowOutgoing(target, result);
            effects?.SkillHit(result);
            return result;
        }

        private void Fan(Vector3 origin, Vector3 forward, float radius, float cone, Color tint)
        {
            int segments = cone < 0f ? 28 : 12;
            float angle = Mathf.Acos(cone) * Mathf.Rad2Deg;
            var points = new Vector3[segments + (cone < 0f ? 1 : 3)];
            int start = cone < 0f ? 0 : 1;
            points[0] = points[points.Length - 1] = origin;
            for (int i = 0; i <= segments; i++)
            {
                Vector3 ray = Quaternion.AngleAxis(Mathf.Lerp(-angle, angle, i / (float)segments), Vector3.up) * forward;
                points[start + i] = Trace(origin, ray, radius, out _);
            }
            DrawLine(points, tint, .085f, .35f);
        }

        private LineRenderer CreateLine(Color color, float width)
        {
            if (glow == null) return null;
            var item = new GameObject("PS cast effect");
            item.transform.SetParent(transform, false);
            visuals.Add(item);
            var line = item.AddComponent<LineRenderer>();
            line.sharedMaterial = glow;
            line.startColor = line.endColor = color;
            line.startWidth = width;
            line.endWidth = width * .65f;
            line.positionCount = 2;
            return line;
        }

        private void DrawLine(Vector3[] points, Color color, float width, float duration)
        {
            visuals.RemoveAll(item => item == null);
            var line = CreateLine(color, width);
            if (line == null) return;
            line.positionCount = points.Length;
            line.SetPositions(points);
            Destroy(line.gameObject, duration);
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
            var help = new Label("1 Sword · 2 Rifle · 3 Stink · 4 Frost · 5 Lightning · 6 Slime");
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
            string weaponStatus = $"{LabelFor(weapon)} · {(cooldown > 0f ? $"{cooldown:0.0}s" : "Ready")}";
            if (status.text != weaponStatus) status.text = weaponStatus;
            int percent = Mathf.FloorToInt(mana * 100f);
            if (manaBar.value != percent || string.IsNullOrEmpty(manaBar.title))
            {
                manaBar.value = percent;
                manaBar.title = $"Mana {percent}% · G Magic";
            }
            string cameraStatus = Selected ? received ? "Receiving hand input" : "Waiting for PS input" :
                connectionError ?? "PS webcam off";
            string buttonText = $"F6  {cameraStatus}";
            if (webcamButton.text != buttonText) webcamButton.text = buttonText;
            handHelp.style.display = Selected ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
