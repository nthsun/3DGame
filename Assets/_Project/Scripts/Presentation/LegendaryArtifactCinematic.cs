using System;
using System.Collections.Generic;
using ShadowArena.CameraSystem;
using ShadowArena.Character;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace ShadowArena.Presentation
{
    [DisallowMultipleComponent]
    public sealed class LegendaryArtifactCinematic : MonoBehaviour
    {
        private const float Duration = 13f;
        private const float LidEnd = 3.2f;
        private const float ReturnAt = 12f;
        private static LegendaryArtifactCinematic active;

        [SerializeField] private GameObject frostfire;
        [SerializeField] private GameObject shardpiercer;
        [SerializeField] private GameObject emeraldVow;
        [SerializeField] private GameObject emeraldGuard;

        private readonly List<(Behaviour Component, bool Enabled)> suspended = new();
        private readonly List<(VisualElement Element, StyleEnum<Visibility> Visibility)> hidden = new();
        private readonly RaycastHit[] obstructions = new RaycastHit[24];
        private readonly List<LineRenderer> energy = new();
        private readonly List<Bounds> nearbyGeometry = new();
        private Camera view;
        private Transform kael;
        private KaelInput input;
        private KaelOrbitCamera orbit;
        private Action<float> sampleLid;
        private GameObject presentation;
        private Transform display;
        private Quaternion shieldFacing;
        private Light glow;
        private Material lineMaterial;
        private VisualElement overlay;
        private VisualElement titleCard;
        private VisualElement shutter;
        private VisualElement topBar;
        private VisualElement bottomBar;
        private Vector3 savedEye;
        private Quaternion savedRotation;
        private bool savedOrbit, savedCapture, savedVisible, savedPointer;
        private CursorLockMode savedLock;
        private float savedFov, savedScale, started;
        private string artifactId;
        private Color tint;
        private int beat;
        private bool playing;
        private Vector3 shotDirection;
        private bool entranceCut, returnCut;
        private float obstructedSince, reframeSince;

        internal event Action<string, bool> PresentationEnded;
        internal static bool Locks(Scene scene) => active != null && active.playing && active.gameObject.scene == scene;

        internal bool TryPlay(string id, PlayerCombatController player, WebcamCombatControl webcam, Camera camera,
            UIDocument hud, Action<float> animateLid)
        {
            string path = gameObject.scene.path;
            if (!isActiveAndEnabled || active != null || camera == null || hud == null ||
                hud.rootVisualElement?.panel == null || Time.timeScale <= 0f ||
                (path != FoundationScenes.FallenVillage && path != FoundationScenes.WhisperingForest) ||
                player.GetComponent<KaelShadowSkills>()?.HasPendingStrike == true) return false;

            GameObject model;
            string title, subtitle, notes;
            switch (id)
            {
                case "frostfire-excalibur":
                    model = frostfire;
                    title = "FROSTFIRE EXCALIBUR";
                    subtitle = "The Blade of Eternal Frost";
                    notes = "Băng vĩnh cửu ngưng tụ trên lưỡi kiếm.";
                    tint = new Color(.32f, .79f, 1f);
                    break;
                case "shardpiercer":
                    model = shardpiercer;
                    title = "SHARDPIERCER";
                    subtitle = "The Arcane Awakening";
                    notes = "Ma lực nguyên tố thức tỉnh từ mũi thương.";
                    tint = new Color(.69f, .47f, 1f);
                    break;
                case "emerald-vow":
                    model = emeraldVow;
                    title = "EMERALD VOW";
                    subtitle = "The Eternal Guardian";
                    notes = "Ấn ngọc lục bảo kết thành vòng bảo hộ.";
                    tint = new Color(.39f, 1f, .64f);
                    break;
                default:
                    return false;
            }
            if (model == null) return false;

            view = camera;
            kael = player.transform;
            input = player.GetComponent<KaelInput>();
            if (input == null) return false;
            orbit = view.GetComponent<KaelOrbitCamera>();
            savedEye = view.transform.position;
            savedRotation = view.transform.rotation;
            savedFov = view.fieldOfView;
            savedOrbit = orbit != null && orbit.enabled;
            savedCapture = input.CursorCaptured;
            savedPointer = input.PointerGameplay;
            savedLock = Cursor.lockState;
            savedVisible = Cursor.visible;
            savedScale = Time.timeScale;
            sampleLid = animateLid;
            artifactId = id;
            started = Time.unscaledTime;
            beat = 0;
            playing = true;
            active = this;

            try
            {
                player.PrepareArtifactPresentation();
                webcam?.PrepareArtifactPresentation();
                Suspend(player.GetComponent<KaelMotor>());
                Suspend(player.GetComponent<CombatTargeting>());
                Suspend(hud.GetComponent<LevelMission>());
                if (savedOrbit) orbit.enabled = false;
                input.SetCursorCaptured(false);
                Time.timeScale = 0f;
                BuildOverlay(hud.rootVisualElement, title, subtitle, notes);
                PrepareStage(model);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                Finish(false, false);
                return false;
            }
        }

        private void Suspend(Behaviour component)
        {
            if (component == null) return;
            suspended.Add((component, component.enabled));
            if (component.enabled) component.enabled = false;
        }

        private void PrepareStage(GameObject model)
        {
            presentation = new GameObject("Artifact presentation");
            presentation.transform.SetParent(transform, false);
            display = new GameObject("Artifact display pivot").transform;
            display.SetParent(presentation.transform, false);
            var instance = Instantiate(model, display);
            foreach (Collider col in instance.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("Artifact prefab has no mesh renderer.");
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer part in renderers) bounds.Encapsulate(part.bounds);
            float extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (artifactId == "emerald-vow")
            {
                var local = new Bounds(display.InverseTransformPoint(bounds.center), Vector3.zero);
                foreach (Renderer renderer in renderers)
                {
                    Bounds shape = renderer.localBounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = shape.center + Vector3.Scale(shape.extents, new Vector3(
                            (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                        local.Encapsulate(display.InverseTransformPoint(renderer.transform.TransformPoint(corner)));
                    }
                }
                var normal = local.size.x < local.size.z ? Vector3.right : Vector3.forward;
                shieldFacing = Quaternion.FromToRotation(normal, Vector3.forward);
            }
            float scale = (artifactId == "shardpiercer" ? 1.40f : 1.27f) / Mathf.Max(.01f, extent);
            instance.transform.localPosition -= display.InverseTransformPoint(bounds.center);
            display.localScale = Vector3.one * scale;
            display.gameObject.SetActive(false);

            displayScale = scale;
            var source = new GameObject("Treasure light");
            source.transform.SetParent(presentation.transform, false);
            glow = source.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.range = 3.8f;
            glow.color = new Color(1f, .65f, .28f);
            glow.intensity = 0f;
            CacheOccluders();
            var chestFocus = transform.position + Vector3.up * .58f;
            shotDirection = FindViewDirection(transform.position + Vector3.up * 1.2f);
            Vector3 openingEye = ChooseEye(chestFocus, shotDirection, 2.84f, .60f, true);
            entranceCut = !PathClear(savedEye, openingEye) || KaelOccludes(chestFocus, savedEye) || VisualOcclusion(chestFocus, savedEye) > 0f;
            returnCut = false;
            obstructedSince = reframeSince = -1f;
            Shader shader = Shader.Find("Shadow Arena/Combat Glow");
            if (shader != null) lineMaterial = new Material(shader);
            SpawnParticles(Resources.Load<GameObject>("WeaponParticles/RifleImpact"),
                transform.position + Vector3.up * .63f, new Color(1f, .75f, .35f), .65f);
        }

        private void Update()
        {
            if (!playing) return;
            if (view == null || kael == null || overlay?.panel == null || GameBootstrap.SceneNavigator.IsLoading)
            {
                Cancel();
                return;
            }
            if (input.CursorCaptured) input.SetCursorCaptured(false);

            float elapsed = Time.unscaledTime - started;
            if (elapsed >= Duration)
            {
                Finish(true);
                return;
            }

            try
            {
                sampleLid?.Invoke(Mathf.Min(elapsed, LidEnd));
                UpdateStage(elapsed);
                UpdateCamera(elapsed);
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                Cancel();
            }
        }

        private void UpdateStage(float t)
        {
            Vector3 chest = transform.position;
            Vector3 player = kael.position + Vector3.up * 1.15f;
            Vector3 displayCenter = chest + shotDirection * (.16f + .35f * Ease(LidEnd, 5.7f, t)) +
                Vector3.up * Mathf.Lerp(.82f, 2.34f, Ease(LidEnd, 5.22f, t));
            if (t >= LidEnd)
            {
                bool firstFrame = !display.gameObject.activeSelf;
                if (firstFrame) display.gameObject.SetActive(true);
                Quaternion pose = Quaternion.LookRotation(shotDirection) *
                    Quaternion.Euler(12f, Mathf.Sin((t - LidEnd) * 1.03f) * 47f, -23f);
                if (artifactId == "emerald-vow")
                {
                    Vector3 eye = view.transform.position - displayCenter;
                    if (eye.sqrMagnitude < .01f) eye = shotDirection;
                    pose = Quaternion.LookRotation(eye) * Quaternion.Euler(-4f,
                        Mathf.Lerp(34f, 9f, Ease(LidEnd, 5.73f, t)) * Mathf.Cos((t - LidEnd) * 1.14f), 0f) * shieldFacing;
                    if (!firstFrame) pose = Quaternion.Slerp(display.rotation, pose, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
                }
                display.SetPositionAndRotation(displayCenter, pose);
                display.localScale = Vector3.one * displayScale * Mathf.Lerp(.22f, 1f, Ease(LidEnd, 4.9f, t));
            }

            if (beat < 1 && t >= 3.25f)
            {
                beat = 1;
                string cue = artifactId == "frostfire-excalibur" ? "IceMist" :
                    artifactId == "shardpiercer" ? "ElectricCharge" : null;
                SpawnParticles(cue == null ? emeraldGuard : Resources.Load<GameObject>("WeaponParticles/" + cue),
                    displayCenter + Vector3.up * .25f, tint, .7f);
                BuildEnergy();
            }
            if (beat < 2 && t >= 6f)
            {
                beat = 2;
                string cue = artifactId == "frostfire-excalibur" ? "HeavyArc" : "ElectricHit";
                SpawnParticles(artifactId == "emerald-vow" ? emeraldGuard : Resources.Load<GameObject>("WeaponParticles/" + cue),
                    displayCenter, tint, artifactId == "emerald-vow" ? .56f : .9f);
            }
            if (beat < 3 && t >= 9.65f)
            {
                beat = 3;
                SpawnParticles(artifactId == "emerald-vow" ? emeraldGuard : Resources.Load<GameObject>(
                    "WeaponParticles/" + (artifactId == "frostfire-excalibur" ? "IceBurst" : "ElectricCharge")), player, tint, .80f);
            }

            glow.color = Color.Lerp(new Color(1f, .69f, .33f), Color.Lerp(Color.white, tint, .43f), Ease(2.85f, 4.25f, t));
            glow.intensity = 1.14f * Ease(.65f, 2.9f, t) * (1f - .83f * Ease(10.2f, 12.45f, t));
            glow.transform.position = Vector3.Lerp(chest + Vector3.up * .72f, displayCenter + shotDirection * .7f, Ease(2.7f, 4.5f, t));
            UpdateEnergy(t, displayCenter, player);
            titleCard.style.opacity = Ease(10.85f, 11.25f, t) * (1f - Ease(12.25f, 12.92f, t));
            float framing = Ease(0f, .55f, t) * (1f - Ease(12.3f, 13f, t));
            topBar.style.height = bottomBar.style.height = Length.Percent(8f * framing);
        }

        private float displayScale;

        private void SpawnParticles(GameObject prefab, Vector3 point, Color color, float scale)
        {
            if (prefab == null) return;
            var fx = Instantiate(prefab, point, Quaternion.LookRotation(-shotDirection), presentation.transform);
            fx.transform.localScale *= scale;
            foreach (Light light in fx.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (Collider col in fx.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            foreach (ParticleSystem system in fx.GetComponentsInChildren<ParticleSystem>())
            {
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var settings = system.main;
                settings.useUnscaledTime = true;
                settings.loop = false;
                settings.startColor = new ParticleSystem.MinMaxGradient(color * new Color(1, 1, 1, .65f), color);
                settings.maxParticles = Mathf.Min(settings.maxParticles, 80);
                var collision = system.collision;
                collision.enabled = false;
                var trigger = system.trigger;
                trigger.enabled = false;
                system.Play(false);
            }
        }

        private void BuildEnergy()
        {
            if (lineMaterial == null) return;
            for (int i = 0; i < 3; i++)
            {
                var path = new GameObject("Artifact energy strand");
                path.transform.SetParent(presentation.transform, false);
                var line = path.AddComponent<LineRenderer>();
                line.sharedMaterial = lineMaterial;
                line.useWorldSpace = true;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = 32;
                energy.Add(line);
            }
        }

        private void UpdateEnergy(float t, Vector3 center, Vector3 player)
        {
            for (int strand = 0; strand < energy.Count; strand++)
            {
                var line = energy[strand];
                float alpha = .62f * Ease(3.35f, 4.23f, t) * (1f - Ease(10.1f, 10.95f, t));
                line.startColor = new Color(tint.r, tint.g, tint.b, alpha * .32f);
                line.endColor = new Color(.78f + tint.r * .22f, .78f + tint.g * .22f, .78f + tint.b * .22f, alpha);
                line.widthMultiplier = (.018f + .015f * Ease(5.8f, 6.35f, t)) * (strand == 0 ? 1f : .62f);
                for (int index = 0; index < line.positionCount; index++)
                {
                    float u = index / (float)(line.positionCount - 1);
                    Vector3 position;
                    if (t >= 9f)
                    {
                        float head = Ease(9f, 10.66f, t);
                        float along = Mathf.Clamp01(head - (1f - u) * .37f);
                        Vector3 swirl = Quaternion.AngleAxis(strand * 120f + along * 300f + t * 120f, Vector3.up) *
                            Vector3.right * (.22f * Mathf.Sin(along * Mathf.PI));
                        position = Vector3.Lerp(center, player, along) + swirl + Vector3.up * (.46f * Mathf.Sin(along * Mathf.PI));
                    }
                    else
                    {
                        bool shield = artifactId == "emerald-vow";
                        float angle = t * (shield ? 1.1f : 2.35f) + strand * 2.0944f + u * (shield ? 5.8f : 2.65f);
                        float radius = (shield ? .63f : .43f) + .23f * Ease(5.9f, 6.7f, t);
                        if (artifactId == "shardpiercer") radius += Mathf.Sin(index * 7f + t * 27f) * .07f;
                        position = center + new Vector3(Mathf.Cos(angle) * radius,
                            shield ? (strand - 1) * .22f : (u - .5f) * .58f + Mathf.Sin(angle) * .17f, Mathf.Sin(angle) * radius);
                    }
                    line.SetPosition(index, position);
                }
            }
        }

        private Vector3 FindViewDirection(Vector3 focus)
        {
            for (int index = 0; index < 12; index++)
            {
                int sign = index % 2 == 0 ? 1 : -1;
                var direction = Quaternion.Euler(0f, ((index + 1) / 2) * 30f * sign + 22f, 0f) * transform.right;
                var eye = focus + direction * 2.65f + Vector3.up * .34f;
                if (!KaelOccludes(focus, eye) && ClearDistance(focus, eye) > 2.55f &&
                    ClearDistance(transform.position + Vector3.up * .55f, eye) > 2.60f)
                    return direction;
            }
            Vector3 fallback = Vector3.ProjectOnPlane(savedEye - focus, Vector3.up);
            return fallback.sqrMagnitude > .1f ? fallback.normalized : transform.right;
        }

        private float ClearDistance(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < .001f) return distance;
            int count = Physics.SphereCastNonAlloc(from, .14f, delta / distance, obstructions, distance,
                ~0, QueryTriggerInteraction.Ignore);
            if (count == obstructions.Length) return 0f;
            for (int i = 0; i < count; i++)
            {
                var hit = obstructions[i];
                if (hit.transform == null || hit.transform.IsChildOf(kael) || hit.transform.IsChildOf(transform)) continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - .12f));
            }
            return distance;
        }

        private void CacheOccluders()
        {
            nearbyGeometry.Clear();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!renderer.enabled || renderer.transform.IsChildOf(transform) ||
                        renderer.transform.IsChildOf(kael) || renderer.GetComponentInParent<Damageable>() != null)
                        continue;
                    Bounds box = renderer.bounds;
                    if (box.size.y < .65f || box.size.y > 30f || box.SqrDistance(transform.position) > 45f)
                        continue;
                    // Some trees and trim render beyond their collision shape.
                    box.Expand(-.08f);
                    nearbyGeometry.Add(box);
                }
            }
        }

        private float VisualOcclusion(Vector3 focus, Vector3 eye)
        {
            Vector3 line = focus - eye;
            float length = line.magnitude;
            if (length < .05f) return 0f;
            var ray = new Ray(eye, line / length);
            float penalty = 0f;
            foreach (Bounds box in nearbyGeometry)
            {
                if (box.Contains(eye)) return 6f;
                if (box.IntersectRay(ray, out float depth) && depth < length - .24f)
                    penalty += depth < .65f ? 2.8f : 1.9f;
            }
            return penalty;
        }

        private bool PathClear(Vector3 a, Vector3 b) => ClearDistance(a, b) + .025f >= Vector3.Distance(a, b);

        private bool KaelOccludes(Vector3 focus, Vector3 eye)
        {
            if (kael == null) return false;
            Vector3 line = eye - focus;
            float length = line.sqrMagnitude;
            if (length < .0001f) return false;
            for (int i = 0; i < 3; i++)
            {
                Vector3 body = kael.position + Vector3.up * (.56f + i * .40f);
                float fraction = Mathf.Clamp01(Vector3.Dot(body - focus, line) / length);
                if ((body - (focus + line * fraction)).sqrMagnitude < .57f * .57f) return true;
            }
            return false;
        }

        private Vector3 ChooseEye(Vector3 focus, Vector3 direction, float distance, float height, bool avoidKael)
        {
            Vector3 best = savedEye;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < 18; i++)
            {
                int angle = ((i % 12 + 1) / 2) * 30 * (i % 2 == 0 ? 1 : -1);
                float lift = i < 12 ? height : height + 1.12f;
                Vector3 arm = Quaternion.Euler(0f, angle, 0f) * direction * distance + Vector3.up * lift;
                float clear = ClearDistance(focus, focus + arm);
                if (clear < 1.28f) continue;
                Vector3 eye = focus + arm.normalized * clear;
                if (avoidKael && KaelOccludes(focus, eye)) continue;
                float visual = VisualOcclusion(focus, eye) + VisualOcclusion(focus + Vector3.up * .42f, eye) * .43f;
                float score = Mathf.Min(clear, distance + .15f) - Mathf.Abs(angle) * .0019f -
                    visual * 1.5f - (i < 12 ? 0f : .12f);
                if (score <= bestScore) continue;
                best = eye;
                bestScore = score;
                if (clear >= arm.magnitude - .04f && visual == 0f && i == 0) break;
            }
            return best;
        }

        private void UpdateCamera(float t)
        {
            float rise = Ease(3.22f, 4.72f, t);
            float hero = Ease(8.85f, 10.12f, t) * (1f - Ease(10.58f, 11.22f, t));
            Vector3 chest = transform.position + Vector3.up * .58f;
            Vector3 focus = Vector3.Lerp(chest, display.position, rise);
            focus = Vector3.Lerp(focus, kael.position + Vector3.up * 1.17f, hero * .48f);
            Vector3 side = Quaternion.Euler(0f, Mathf.Lerp(-8f, 13f, Ease(3.3f, 8.8f, t)), 0f) * shotDirection;
            float distance = Mathf.Lerp(2.84f, 2.37f, rise) + .48f * hero;
            Vector3 ideal = ChooseEye(focus, side, distance, Mathf.Lerp(.61f, .32f, rise), hero < .74f);
            float enter = entranceCut ? (t < .37f ? 0f : 1f) : Ease(0f, 1.12f, t);
            if (t >= ReturnAt && t < ReturnAt + .15f)
                returnCut |= !PathClear(view.transform.position, savedEye);
            float exit = returnCut ? (t < 12.51f ? 0f : 1f) : Ease(ReturnAt, Duration, t);
            Vector3 eye = Vector3.Lerp(Vector3.Lerp(savedEye, ideal, enter), savedEye, exit);
            float entryFade = entranceCut ? Ease(.02f, .34f, t) * (1f - Ease(.42f, .81f, t)) : 0f;
            float revealFade = Ease(3.02f, 3.28f, t) * (1f - Ease(3.48f, 3.82f, t));
            float returnFade = returnCut ? Ease(12.05f, 12.49f, t) * (1f - Ease(12.54f, 12.96f, t)) : 0f;
            bool blocked = !PathClear(view.transform.position, eye);
            if (t > 3.9f && t < 11.6f && blocked && VisualOcclusion(focus, view.transform.position) > 2.5f &&
                VisualOcclusion(focus, ideal) < 1f)
            {
                if (obstructedSince < 0f) obstructedSince = t;
                if (reframeSince < 0f && t - obstructedSince > .22f) reframeSince = t;
            }
            else obstructedSince = -1f;
            float reframeFade = 0f;
            if (reframeSince >= 0f)
            {
                float age = t - reframeSince;
                reframeFade = Ease(0f, .17f, age) * (1f - Ease(.24f, .49f, age));
                if (age >= .50f) reframeSince = -1f;
            }
            float fade = Mathf.Max(Mathf.Max(entryFade, revealFade), Mathf.Max(returnFade, reframeFade));
            shutter.style.opacity = fade;
            // Fully covered reframes reach a checked destination even when a straight camera path is blocked.
            if (fade < .96f && blocked)
            {
                float clear = ClearDistance(view.transform.position, eye);
                eye = view.transform.position + (eye - view.transform.position).normalized * clear;
            }
            Quaternion look = (focus - eye).sqrMagnitude > .001f ? Quaternion.LookRotation(focus - eye) : savedRotation;
            view.transform.SetPositionAndRotation(eye,
                Quaternion.Slerp(Quaternion.Slerp(savedRotation, look, enter), savedRotation, exit));
            float fov = Mathf.Clamp(2f * Mathf.Atan(1.18f / Mathf.Max(1.1f, Vector3.Distance(focus, eye))) * Mathf.Rad2Deg, 42f, 68f);
            view.fieldOfView = Mathf.Lerp(Mathf.Lerp(savedFov, fov, enter), savedFov, exit);
        }

        private static float Ease(float start, float end, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));

        private void BuildOverlay(VisualElement root, string title, string subtitle, string notes)
        {
            foreach (VisualElement element in root.Children())
            {
                hidden.Add((element, element.style.visibility));
                element.style.visibility = Visibility.Hidden;
            }

            overlay = new VisualElement { name = "legendary-artifact-cinematic" };
            overlay.style.position = Position.Absolute;
            overlay.style.left = overlay.style.right = overlay.style.top = overlay.style.bottom = 0f;
            root.Add(overlay);
            topBar = Bar(true);
            bottomBar = Bar(false);

            titleCard = new VisualElement { pickingMode = PickingMode.Ignore };
            titleCard.style.position = Position.Absolute;
            titleCard.style.left = titleCard.style.right = Length.Percent(15f);
            titleCard.style.bottom = Length.Percent(9f);
            titleCard.style.paddingTop = titleCard.style.paddingBottom = 12f;
            titleCard.style.backgroundColor = new Color(.03f, .028f, .04f, .91f);
            titleCard.style.borderTopWidth = 1f;
            titleCard.style.borderTopColor = new Color(.64f, .49f, .27f);
            titleCard.style.opacity = 0f;
            titleCard.Add(Caption(title, 30, new Color(1f, .84f, .54f)));
            titleCard.Add(Caption(subtitle, 19, tint));
            titleCard.Add(Caption(notes, 14, new Color(.86f, .83f, .76f)));
            overlay.Add(titleCard);
            shutter = new VisualElement { pickingMode = PickingMode.Ignore };
            shutter.style.position = Position.Absolute;
            shutter.style.left = shutter.style.right = shutter.style.top = shutter.style.bottom = 0f;
            shutter.style.backgroundColor = Color.black;
            shutter.style.opacity = 0f;
            overlay.Add(shutter);

            var skip = new Button(() => Finish(true)) { name = "legendary-artifact-skip", text = "Bỏ qua" };
            skip.style.position = Position.Absolute;
            skip.style.right = 28f;
            skip.style.top = 20f;
            skip.style.width = 110f;
            skip.style.height = 36f;
            skip.style.backgroundColor = new Color(.10f, .08f, .07f, .96f);
            skip.style.color = new Color(1f, .84f, .54f);
            overlay.Add(skip);
            skip.Focus();
        }

        private VisualElement Bar(bool top)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = 0f;
            element.style.height = 0f;
            if (top) element.style.top = 0f;
            else element.style.bottom = 0f;
            element.style.backgroundColor = Color.black;
            overlay.Add(element);
            return element;
        }

        private static Label Caption(string text, int size, Color color)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.fontSize = size;
            label.style.color = color;
            return label;
        }

        internal void Cancel() => Finish(false);
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        private void OnDisable() => Cancel();
        private void OnDestroy() => Cancel();

        private void Finish(bool completed, bool completeLid = true)
        {
            if (!playing) return;
            playing = false;
            if (completeLid && sampleLid != null)
            {
                try { sampleLid(LidEnd); }
                catch (Exception error) { Debug.LogException(error, this); }
            }
            sampleLid = null;
            if (active == this)
            {
                active = null;
                Time.timeScale = savedScale;
            }
            if (view != null)
            {
                view.transform.SetPositionAndRotation(savedEye, savedRotation);
                view.fieldOfView = savedFov;
            }
            if (orbit != null) orbit.enabled = savedOrbit;
            foreach (var entry in suspended)
                if (entry.Component != null) entry.Component.enabled = entry.Enabled;
            suspended.Clear();
            overlay?.RemoveFromHierarchy();
            overlay = null;
            foreach (var entry in hidden) entry.Element.style.visibility = entry.Visibility;
            hidden.Clear();
            if (input != null && Application.isFocused)
            {
                input.SetCursorCaptured(savedCapture);
                input.PointerGameplay = savedPointer;
                Cursor.lockState = savedLock;
                Cursor.visible = savedVisible;
            }
            if (presentation != null)
            {
                presentation.SetActive(false);
                Destroy(presentation);
            }
            if (lineMaterial != null) Destroy(lineMaterial);
            energy.Clear();
            PresentationEnded?.Invoke(artifactId, completed);
        }
    }
}
