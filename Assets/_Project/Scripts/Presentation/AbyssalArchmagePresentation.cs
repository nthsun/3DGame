using System;
using System.Collections.Generic;
using ShadowArena.Boss;
using ShadowArena.CameraSystem;
using ShadowArena.Character;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace ShadowArena.Presentation
{
    [DefaultExecutionOrder(-120)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class AbyssalArchmagePresentation : MonoBehaviour
    {
        [SerializeField] private Material glow;
        [SerializeField] private Material runes;
        [SerializeField] private GameObject chargePrefab;
        [SerializeField] private GameObject impactPrefab;
        [SerializeField] private GameObject sparksPrefab;

        private static readonly Color Violet = new(.68f, .30f, 1f);
        private static readonly Color Gold = new(1f, .64f, .19f);
        private static readonly Color Red = new(1f, .17f, .30f);
        private static readonly Color Paper = new(1f, .92f, .78f);

        private UIDocument document;
        private HealthSystem health;
        private VisualElement bossCard, overlay, victoryCard;
        private Label phase, spell, title, subtitle;
        private ProgressBar meter;
        private LineRenderer ring, ribbon, aura;
        private Transform auraHost;
        private MeshRenderer runeDisc;
        private Mesh runeMesh;
        private ParticleSystem[] charge, impact, sparks;
        private Transform staff;
        private bool phaseTwo, charged;
        private float ribbonUntil, ringUntil;

        private readonly List<(VisualElement Element, StyleEnum<Visibility> Visibility)> hidden = new();
        private Action<bool> finished;
        private PlayerCombatController player;
        private KaelInput input;
        private KaelMotor motor;
        private CombatTargeting targeting;
        private WebcamCombatControl webcam;
        private Camera cameraView;
        private KaelOrbitCamera orbit;
        private Animator actor;
        private AnimatorUpdateMode savedAnimatorMode;
        private Vector3 cameraPosition, focus, eye;
        private Quaternion cameraRotation;
        private float cameraFov, scale, started;
        private bool captured, pointer, cursorVisible, enableInput, enableMotor, enableTargeting,
            enableOrbit, intro, safeEye, safeTravel;
        private CursorLockMode cursorLock;

        private VisualElement Root => (document ??= GetComponent<UIDocument>()).rootVisualElement;

        internal void Begin(PlayerCombatController owner, Camera view, Animator bossAnimator, bool opening,
            Action<bool> completion)
        {
            if (finished != null) throw new InvalidOperationException("A finale sequence is already active.");
            player = owner;
            cameraView = view;
            actor = bossAnimator;
            input = owner.GetComponent<KaelInput>();
            motor = owner.GetComponent<KaelMotor>();
            targeting = owner.GetComponent<CombatTargeting>();
            webcam = owner.GetComponent<WebcamCombatControl>();
            orbit = view.GetComponent<KaelOrbitCamera>();
            cameraPosition = view.transform.position;
            cameraRotation = view.transform.rotation;
            cameraFov = view.fieldOfView;
            scale = Time.timeScale;
            captured = input.CursorCaptured;
            pointer = input.PointerGameplay;
            cursorVisible = Cursor.visible;
            cursorLock = Cursor.lockState;
            enableInput = input.enabled;
            enableMotor = motor.enabled;
            enableTargeting = targeting.enabled;
            enableOrbit = orbit != null && orbit.enabled;
            savedAnimatorMode = actor.updateMode;
            intro = opening;
            started = Time.unscaledTime;
            finished = completion;

            player.PrepareArtifactPresentation();
            webcam?.PrepareArtifactPresentation();
            motor.enabled = false;
            targeting.enabled = false;
            input.enabled = false;
            if (orbit != null) orbit.enabled = false;
            Time.timeScale = 0f;
            actor.updateMode = AnimatorUpdateMode.UnscaledTime;
            focus = actor.GetComponentInParent<AmbushBoss>().transform.position + Vector3.up * 1.29f;
            var facing = Vector3.ProjectOnPlane(player.transform.position - focus, Vector3.up).normalized;
            if (facing.sqrMagnitude < .001f) facing = player.transform.forward;
            var side = Vector3.Cross(Vector3.up, facing);
            eye = focus + facing * 3.8f + side * 2.5f + Vector3.up * .69f;
            if (!SegmentClear(eye, focus))
                eye = focus + facing * 3.8f - side * 2.5f + Vector3.up * .69f;
            safeEye = SegmentClear(eye, focus);
            safeTravel = safeEye && SegmentClear(cameraPosition, eye);
            BuildSequence();
            EnsureEffects();
            if (intro)
            {
                var host = actor.GetComponentInParent<AmbushBoss>().transform;
                StartCharge(host);
                DrawRing(host.position, 1.35f, Violet);
            }
            else
            {
                EndSpell();
                PlayAt(sparks, sparksRoot, focus, Gold);
                DrawRing(focus - Vector3.up * 1.28f, 1.65f, Gold);
            }
        }

        private void BuildSequence()
        {
            overlay = new VisualElement { name = "abyssal-cinematic", pickingMode = PickingMode.Ignore };
            overlay.style.position = Position.Absolute;
            overlay.style.left = overlay.style.right = overlay.style.top = overlay.style.bottom = 0;
            overlay.style.justifyContent = Justify.FlexEnd;
            overlay.style.alignItems = Align.Center;
            var heading = Card(580f);
            heading.style.marginBottom = 40f;
            title = Text("", 32, Gold);
            subtitle = Text("", 16, Paper);
            heading.Add(title);
            heading.Add(subtitle);
            overlay.Add(heading);
            var skip = new Button(() => Finish(true)) { text = "Bỏ qua", name = "abyssal-skip" };
            skip.style.position = Position.Absolute;
            skip.style.right = 28f;
            skip.style.bottom = 22f;
            overlay.Add(skip);
            foreach (VisualElement existing in Root.Children())
            {
                hidden.Add((existing, existing.style.visibility));
                existing.style.visibility = Visibility.Hidden;
            }
            Root.Add(overlay);
        }

        private void Update()
        {
            // The preparation hook makes combat consume this frame before reading
            // either mouse or native hand attacks. Keep the controller enabled so
            // the arsenal does not unequip the active Legendary or close input.
            if (finished != null && player != null) player.PrepareArtifactPresentation();
        }

        private void LateUpdate()
        {
            if (finished != null)
            {
                float t = Time.unscaledTime - started;
                float duration = intro ? 5f : 9f;
                if (safeEye && cameraView != null)
                {
                    float returnAt = duration - (intro ? 1.1f : 1.3f);
                    float blend = t > returnAt ? 1f - Mathf.SmoothStep(0f, 1f, (t - returnAt) / (duration - returnAt))
                        : Mathf.SmoothStep(0f, 1f, t / .85f);
                    if (!safeTravel) blend = blend > .5f ? 1f : 0f;
                    cameraView.transform.SetPositionAndRotation(Vector3.Lerp(cameraPosition, eye, blend),
                        Quaternion.Slerp(cameraRotation, Quaternion.LookRotation(focus - eye), blend));
                    cameraView.fieldOfView = Mathf.Lerp(cameraFov, 49f, blend);
                }
                title.text = intro ? (t >= 2.7f ? "THE ABYSSAL ARCHMAGE" : "") :
                    (t >= 2.5f ? "VICTORY" : "THE SHADOW HAS FALLEN");
                subtitle.text = intro ? (t >= 2.7f ? "Pháp Sư Vực Thẳm" : "") : "The journey of Kael is complete.";
                if (t >= duration) Finish(true);
            }
            if (auraHost != null && aura != null && aura.enabled)
            {
                float spin = Time.time * 1.65f;
                Vector3 center = auraHost.position + Vector3.up * .26f;
                aura.startColor = aura.endColor = phaseTwo ? new Color(1f, .25f, .39f, .65f) :
                    new Color(.68f, .30f, 1f, .6f);
                for (int i = 0; i < aura.positionCount; i++)
                {
                    float a = spin + i * .32f;
                    aura.SetPosition(i, center + new Vector3(Mathf.Cos(a), i * .028f, Mathf.Sin(a)) * .22f);
                }
            }
            if (charged && staff != null && charge?.Length > 0)
                chargeRoot.position = staff.position + Vector3.up * .25f;
            if (ribbon != null && ribbon.enabled && Time.unscaledTime >= ribbonUntil) ribbon.enabled = false;
            if (ring != null && ring.enabled && ringUntil > 0f && Time.unscaledTime >= ringUntil)
            {
                ring.enabled = false;
                if (runeDisc != null) runeDisc.enabled = false;
            }
        }

        private static bool SegmentClear(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            foreach (var overlap in Physics.OverlapSphere(from, .23f, ~0, QueryTriggerInteraction.Ignore))
                if (overlap.GetComponentInParent<Damageable>() == null) return false;
            foreach (var hit in Physics.SphereCastAll(from, .23f, delta.normalized, delta.magnitude,
                ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Damageable>() == null) return false;
            return true;
        }

        internal void Cancel()
        {
            if (finished != null) Finish(false);
        }

        private void Finish(bool completed)
        {
            var callback = finished;
            if (callback == null) return;
            finished = null;
            overlay?.RemoveFromHierarchy();
            overlay = null;
            foreach (var previous in hidden) previous.Element.style.visibility = previous.Visibility;
            hidden.Clear();
            EndSpell();
            if (actor != null) actor.updateMode = savedAnimatorMode;
            if (cameraView != null)
            {
                cameraView.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                cameraView.fieldOfView = cameraFov;
            }
            if (orbit != null) orbit.enabled = enableOrbit;
            Time.timeScale = scale;
            if (player != null)
            {
                player.PrepareArtifactPresentation();
                webcam?.PrepareArtifactPresentation();
                motor.enabled = enableMotor;
                targeting.enabled = enableTargeting;
                input.enabled = enableInput;
                input.SetCursorCaptured(captured && Application.isFocused);
                input.PointerGameplay = pointer && Application.isFocused;
                if (Application.isFocused)
                {
                    Cursor.lockState = cursorLock;
                    Cursor.visible = cursorVisible;
                }
            }
            callback(completed);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        internal void ShowBoss(HealthSystem bossHealth, Transform host)
        {
            HideBoss();
            phaseTwo = false;
            health = bossHealth;
            EnsureEffects();
            auraHost = FindStaff(host);
            aura.enabled = true;
            bossCard = Card(480f);
            bossCard.name = "abyssal-boss-hud";
            bossCard.style.position = Position.Absolute;
            bossCard.style.top = 17f;
            bossCard.style.alignSelf = Align.Center;
            bossCard.pickingMode = PickingMode.Ignore;
            bossCard.Add(Text("THE ABYSSAL ARCHMAGE", 21, Gold));
            meter = new ProgressBar { lowValue = 0, highValue = health.Maximum };
            bossCard.Add(meter);
            phase = Text("PHASE I · ARCANE AWAKENING", 13, Violet);
            spell = Text("", 13, Paper);
            bossCard.Add(phase);
            bossCard.Add(spell);
            Root.Add(bossCard);
            health.Changed += RefreshBoss;
            RefreshBoss();
            PlayAt(charge, chargeRoot, bossHealth.transform.position + Vector3.up * .75f, Violet);
        }

        private void RefreshBoss()
        {
            if (health == null || meter == null) return;
            meter.value = health.Current;
            meter.title = $"{health.Current} / {health.Maximum} HP";
        }

        internal void EnterPhaseTwo(Vector3 point)
        {
            phaseTwo = true;
            if (phase != null) phase.text = "PHASE II · ABYSSAL JUDGMENT";
            PlayAt(sparks, sparksRoot, point + Vector3.up, Red);
            PlayAt(impact, impactRoot, point, Violet);
        }

        internal void HideBoss()
        {
            if (health != null) health.Changed -= RefreshBoss;
            health = null;
            auraHost = null;
            if (aura != null) aura.enabled = false;
            bossCard?.RemoveFromHierarchy();
            bossCard = null;
            spell = phase = null;
            meter = null;
        }

        internal void ShowVictory(int artifacts, int defeated, int total, int chapters)
        {
            victoryCard?.RemoveFromHierarchy();
            victoryCard = Card(520f);
            victoryCard.name = "abyssal-victory";
            victoryCard.style.position = Position.Absolute;
            victoryCard.style.top = Length.Percent(23);
            victoryCard.style.alignSelf = Align.Center;
            victoryCard.Add(Text("SHADOW ARENA", 19, Gold));
            victoryCard.Add(Text("VICTORY", 46, Gold));
            victoryCard.Add(Text("THE SHADOW HAS FALLEN", 22, Paper));
            victoryCard.Add(Text("The journey of Kael is complete.", 16, Paper));
            victoryCard.Add(Text($"Legendary {artifacts}/3  ·  Enemies {defeated}/{total}  ·  Levels {chapters}/2", 16, Paper));
            victoryCard.Add(Text("LIVE DRIFT STUDIO", 13, Gold));
            victoryCard.Add(new Button(() =>
            {
                if (GameBootstrap.SceneNavigator.Load(FoundationScenes.MainMenu) == SceneLoadResult.Started)
                    victoryCard.SetEnabled(false);
            }) { text = "Return to Main Menu", name = "abyssal-menu" });
            Root.Add(victoryCard);
        }

        private static VisualElement Card(float width)
        {
            var card = new VisualElement();
            card.style.width = width;
            card.style.maxWidth = Length.Percent(94);
            card.style.backgroundColor = new Color(.038f, .024f, .057f, .92f);
            card.style.paddingLeft = card.style.paddingRight = 18f;
            card.style.paddingTop = card.style.paddingBottom = 10f;
            card.style.borderBottomWidth = 2f;
            card.style.borderBottomColor = Gold;
            return card;
        }

        private static Label Text(string text, int size, Color color)
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            return label;
        }

        private Transform chargeRoot, impactRoot, sparksRoot;
        private void EnsureEffects()
        {
            if (ring != null) return;
            ring = MakeLine("Abyssal ground runes");
            ribbon = MakeLine("Abyssal cast arc");
            aura = MakeLine("Archmage staff aura");
            aura.positionCount = 16;
            aura.widthMultiplier = .042f;
            charge = MakeParticles(chargePrefab, out chargeRoot);
            impact = MakeParticles(impactPrefab, out impactRoot);
            sparks = MakeParticles(sparksPrefab, out sparksRoot);
            if (runes != null)
            {
                var disc = new GameObject("Abyssal rune circle");
                disc.transform.SetParent(transform, false);
                runeMesh = new Mesh { name = "Finale ground disc" };
                runeMesh.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1),
                    new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
                runeMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
                runeMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                disc.AddComponent<MeshFilter>().sharedMesh = runeMesh;
                runeDisc = disc.AddComponent<MeshRenderer>();
                runeDisc.sharedMaterial = runes;
                runeDisc.shadowCastingMode = ShadowCastingMode.Off;
                runeDisc.enabled = false;
            }
        }

        private LineRenderer MakeLine(string objectName)
        {
            var line = new GameObject(objectName).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = glow;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        private ParticleSystem[] MakeParticles(GameObject prefab, out Transform anchor)
        {
            anchor = new GameObject("Finale effect").transform;
            anchor.SetParent(transform, false);
            if (prefab == null) return Array.Empty<ParticleSystem>();
            var instance = Instantiate(prefab, anchor);
            var systems = instance.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var particles in systems)
            {
                var main = particles.main;
                main.loop = false;
                main.useUnscaledTime = true;
                var collision = particles.collision;
                collision.enabled = false;
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            return systems;
        }

        private static void PlayAt(ParticleSystem[] systems, Transform anchor, Vector3 position, Color color)
        {
            if (systems == null || systems.Length == 0) return;
            anchor.position = position;
            foreach (var particles in systems)
            {
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.startColor = color;
                particles.Play(false);
            }
        }

        internal void BeginSpell(string name, Transform host, Vector3 point, bool circle, bool judgment)
        {
            EnsureEffects();
            if (spell != null) spell.text = name;
            StartCharge(host);
            if (circle) DrawRing(point, 2f, Gold);
            else if (judgment) DrawCone(host, Red);
        }

        private void StartCharge(Transform host)
        {
            staff = FindStaff(host);
            charged = true;
            PlayAt(charge, chargeRoot, staff.position + Vector3.up * .25f, phaseTwo ? Red : Violet);
        }

        private static Transform FindStaff(Transform host)
        {
            foreach (Transform bone in host.GetComponentsInChildren<Transform>())
                if (string.Equals(bone.name, "staff", StringComparison.OrdinalIgnoreCase)) return bone;
            return host;
        }

        private void DrawRing(Vector3 point, float radius, Color color)
        {
            ring.enabled = true;
            ring.loop = true;
            ring.positionCount = 64;
            ring.widthMultiplier = .075f;
            ring.startColor = ring.endColor = color;
            ringUntil = -1f;
            if (runeDisc != null)
            {
                runeDisc.transform.position = ToGround(point);
                runeDisc.transform.localScale = Vector3.one * radius * .89f;
                runeDisc.enabled = true;
            }
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / ring.positionCount;
                Vector3 spot = point + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                ring.SetPosition(i, ToGround(spot));
            }
        }

        private void DrawCone(Transform host, Color color)
        {
            ring.enabled = true;
            ring.loop = true;
            ring.positionCount = 26;
            ring.widthMultiplier = .082f;
            ring.startColor = Gold;
            ring.endColor = color;
            ringUntil = -1f;
            ring.SetPosition(0, ToGround(host.position));
            for (int i = 1; i < ring.positionCount; i++)
            {
                float angle = Mathf.Lerp(-38f, 38f, (i - 1f) / (ring.positionCount - 2f));
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * host.forward;
                Vector3 point = host.position + direction * 6.5f;
                if (Physics.Raycast(host.position + Vector3.up * .5f, direction, out RaycastHit obstruction, 6.5f,
                        ~0, QueryTriggerInteraction.Ignore) && obstruction.collider.GetComponentInParent<Damageable>() == null)
                    point = obstruction.point - Vector3.up * .5f;
                ring.SetPosition(i, ToGround(point));
            }
        }

        private static Vector3 ToGround(Vector3 spot)
        {
            if (Physics.Raycast(spot + Vector3.up * .7f, Vector3.down, out var floor, 1.5f,
                ~0, QueryTriggerInteraction.Ignore) && floor.collider.GetComponentInParent<Damageable>() == null)
                spot.y = floor.point.y;
            return spot + Vector3.up * .05f;
        }

        internal void ReleaseSpell(Transform host, Vector3 point, bool circle, bool judgment, bool hit)
        {
            charged = false;
            StopParticles(charge);
            if (circle || judgment)
            {
                ring.startColor = ring.endColor = judgment ? Gold : Violet;
                ringUntil = Time.unscaledTime + .25f;
            }
            Vector3 origin = staff != null ? staff.position + Vector3.up * .24f : host.position + Vector3.up;
            Vector3 endpoint = point + Vector3.up * .8f;
            if (!circle && !hit)
            {
                endpoint = origin + host.forward * (judgment ? 6.5f : 5.4f);
                if (!BossStrike.FinaleClear(origin, endpoint)) endpoint = origin + host.forward * .45f;
            }
            if (!circle)
            {
                ribbon.enabled = true;
                ribbon.positionCount = 3;
                ribbon.widthMultiplier = judgment ? .24f : .12f;
                ribbon.startColor = judgment ? Gold : Violet;
                ribbon.endColor = judgment ? Red : new Color(.8f, .62f, 1f);
                ribbon.SetPosition(0, origin);
                ribbon.SetPosition(1, Vector3.Lerp(origin, endpoint, .52f) + Vector3.up * .18f);
                ribbon.SetPosition(2, endpoint);
                ribbonUntil = Time.unscaledTime + .20f;
            }
            if (circle || hit)
            {
                PlayAt(impact, impactRoot, circle ? point : endpoint, judgment ? Red : Violet);
                PlayAt(sparks, sparksRoot, circle ? point : endpoint, Gold);
            }
        }

        private static void StopParticles(ParticleSystem[] systems)
        {
            if (systems == null) return;
            foreach (var particles in systems) particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        internal void EndSpell()
        {
            if (spell != null) spell.text = "";
            charged = false;
            staff = null;
            if (ring != null) ring.enabled = false;
            if (runeDisc != null) runeDisc.enabled = false;
            if (ribbon != null) ribbon.enabled = false;
            StopParticles(charge);
            StopParticles(impact);
            StopParticles(sparks);
        }

        private void OnDestroy()
        {
            if (runeMesh != null) Destroy(runeMesh);
        }

        private void OnDisable()
        {
            GetComponent<AbyssalArchmageEncounter>()?.AbortFight();
            Cancel();
            HideBoss();
            EndSpell();
            victoryCard?.RemoveFromHierarchy();
        }
    }
}
