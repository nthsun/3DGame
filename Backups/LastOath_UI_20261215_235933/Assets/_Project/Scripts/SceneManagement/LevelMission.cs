using System;
using ShadowArena.Combat;
using ShadowArena.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ShadowArena.SceneManagement
{
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class LevelMission : MonoBehaviour
    {
        [Serializable]
        public sealed class Objective
        {
            [SerializeField] internal string description;
            [SerializeField] internal Transform marker;
            [SerializeField] internal bool requiresInteraction;
            [SerializeField] internal GameObject encounter;
            [SerializeField] internal HealthSystem[] enemies;
        }

        [SerializeField] private string missionTitle;
        [SerializeField] private string returnLabel;
        [SerializeField] private string victoryText;
        [SerializeField] private string destination;
        [SerializeField] private PlayerCombatController player;
        [SerializeField] private Transform entry;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform checkpointArrival;
        [SerializeField] private Transform victoryGate;
        [SerializeField] private Transform legacyGate;
        [SerializeField] private string legacyDestination;
        [SerializeField] private Transform optionalDiscovery;
        [SerializeField] private string discoveryText;
        [SerializeField] private Objective[] objectives;

        private string scenePath;
        private SceneNavigator navigator;
        private WorldTravelState session;
        private HealthSystem hp;
        private KaelShadowSkills skills;
        private Label objectiveLabel;
        private Label interactionLabel;
        private Label encounterLabel;
        private Label skillsLabel;
        private VisualElement resultPanel;
        private Label resultTitle;
        private Label resultBody;
        private int current;
        private string travelProblem;
        private float wardMessageUntil;
        private float discoveryUntil;

        public int CompletedObjectives => current;
        public bool Complete => current == objectives.Length;

        private void Start()
        {
            scenePath = gameObject.scene.path;
            navigator = GameBootstrap.SceneNavigator;
            session = navigator.WorldTravel;
            hp = player.GetComponent<HealthSystem>();
            skills = player.GetComponent<KaelShadowSkills>();
            if (session.TryTakeArrival(scenePath, out int health, out _))
            {
                PlacePlayer(entry);
                hp.ApplyDamage(hp.Maximum - health);
            }

            current = Mathf.Clamp(session.MissionStage(scenePath), 0, objectives.Length);
            for (int i = 0; i < objectives.Length; i++)
                if (objectives[i].encounter != null) objectives[i].encounter.SetActive(false);
            BuildHud();
        }

        private void Update()
        {
            if (navigator.IsLoading)
            {
                interactionLabel.text = "Travelling…";
                return;
            }

            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true ||
                           Gamepad.current?.buttonWest.wasPressedThisFrame == true;
            bool dead = !hp.IsAlive;
            skillsLabel.text = $"Q  Slash {Cooldown(ShadowSkill.Slash)}  ·  E  Step {Cooldown(ShadowSkill.Step)}\n" +
                $"R  Burst {Cooldown(ShadowSkill.Burst)}  ·  Sword hits {skills.ChargeCount}/{skills.RequiredHits}";

            resultPanel.style.display = dead || Complete ? DisplayStyle.Flex : DisplayStyle.None;
            resultTitle.text = dead ? "KAEL DEFEATED" : "LEVEL COMPLETED";
            resultBody.text = dead
                ? (session.HasCheckpoint(scenePath) ? "[F / X] Return to the checkpoint" : "[F / X] Return to the entrance")
                : victoryText;

            if (dead)
            {
                if (pressed)
                {
                    PlacePlayer(session.HasCheckpoint(scenePath) ? checkpointArrival : entry);
                    player.ResetPractice();
                    GetComponent<CombatHud>()?.ClearFeedback();
                }
                return;
            }

            bool gate = Complete && Near(victoryGate, 3.1f);
            bool oldGate = legacyGate != null && Near(legacyGate, 2.5f);
            bool ward = Near(checkpoint, 2.4f);
            bool nearDiscovery = optionalDiscovery != null && Near(optionalDiscovery, 2.6f);
            Objective active = Complete ? null : objectives[current];
            Vector3 targetPosition = (Complete ? victoryGate : active.marker).position;
            Vector3 heading = targetPosition - player.transform.position;
            objectiveLabel.text = Complete ? $"{objectives.Length}/{objectives.Length} · All objectives completed\n{(heading.sqrMagnitude < 9f ? "At the exit" : DistanceLabel(heading) + " to the exit")}" :
                $"{current + 1}/{objectives.Length} · {active.description}\n{DistanceLabel(heading)}";
            encounterLabel.text = EnemyReadout(active);
            string interact = travelProblem;
            if (gate) interact ??= $"[F / X] {returnLabel}";
            else if (oldGate) interact ??= "[F / X] Return to Ashen Village hub";
            else if (ward) interact = Time.unscaledTime < wardMessageUntil ? "Ward lit · checkpoint saved" : "[F / X] Rest at the ward";
            else if (nearDiscovery) interact = Time.unscaledTime < discoveryUntil ? discoveryText : "[F / X] Read the weathered cairn";
            else if (active != null && active.requiresInteraction && Near(active.marker, 2.7f)) interact = "[F / X] Examine the sign";
            else travelProblem = null;
            interactionLabel.text = interact ?? "Amber markers show the route · teal marks the ward";

            if (pressed && (gate || oldGate))
            {
                string path = gate ? destination : legacyDestination;
                if (navigator.Load(path) == SceneLoadResult.Started) session.SetArrival(path, hp.Current);
                else travelProblem = "The route is unavailable.";
                return;
            }
            if (pressed && ward)
            {
                session.ActivateCheckpoint(scenePath);
                hp.ResetHealth();
                wardMessageUntil = Time.unscaledTime + 2.5f;
                return;
            }

            if (pressed && nearDiscovery)
            {
                discoveryUntil = Time.unscaledTime + 5f;
                return;
            }

            if (active == null) return;
            if (active.encounter != null && !active.encounter.activeSelf)
            {
                foreach (HealthSystem enemy in active.enemies)
                {
                    if (!Near(enemy.transform, 3.3f)) continue;
                    interactionLabel.text = "Step back from the encounter marker.";
                    return;
                }
                active.encounter.SetActive(true);
            }
            bool satisfied = active.enemies.Length > 0 ? EnemiesCleared(active) :
                Near(active.marker, active.requiresInteraction ? 2.7f : 4.5f) && (!active.requiresInteraction || pressed);
            if (!satisfied) return;
            current++;
            session.StoreMissionStage(scenePath, current);

        }

        private static string DistanceLabel(Vector3 offset)
        {
            string direction = Mathf.Abs(offset.x) > Mathf.Abs(offset.z)
                ? (offset.x > 0 ? "EAST" : "WEST")
                : (offset.z > 0 ? "NORTH" : "SOUTH");
            return $"{Mathf.RoundToInt(new Vector2(offset.x, offset.z).magnitude)} m · {direction}";
        }

        private static bool EnemiesCleared(Objective step)
        {
            foreach (HealthSystem enemy in step.enemies)
                if (enemy.IsAlive) return false;
            return true;
        }

        private string EnemyReadout(Objective active)
        {
            string target = "";
            if (active == null || active.encounter == null || !active.encounter.activeSelf) return target;
            int alive = 0;
            float best = 10f * 10f;
            foreach (HealthSystem enemy in active.enemies)
            {
                if (!enemy.IsAlive) continue;
                alive++;
                float distance = (enemy.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                target = $" · {enemy.name.Replace('_', ' ')} {enemy.Current}/{enemy.Maximum} HP";
            }
            return $"{alive}/{active.enemies.Length} enemies remaining{target}";
        }

        private string Cooldown(ShadowSkill skill)
        {
            float seconds = skills.Remaining(skill);
            return seconds > 0f ? $"{seconds:0.0}s" : "ready";
        }

        private bool Near(Transform point, float distance) =>
            (player.transform.position - point.position).sqrMagnitude <= distance * distance;

        private void PlacePlayer(Transform point)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(point.position, point.rotation);
            controller.enabled = true;
        }

        private void BuildHud()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            var mission = Panel();
            mission.style.top = 22;
            mission.style.right = 22;
            mission.style.width = 355;
            var title = Text(missionTitle, "mission-title");
            title.style.fontSize = 19;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            mission.Add(title);
            objectiveLabel = Text("", "mission-objective");
            mission.Add(objectiveLabel);
            encounterLabel = Text("", "mission-encounter");
            mission.Add(encounterLabel);
            interactionLabel = Text("", "mission-interaction");
            interactionLabel.style.color = new Color(.46f, 1f, .81f);
            mission.Add(interactionLabel);
            root.Add(mission);

            var weapon = Panel();
            weapon.style.right = 22;
            weapon.style.bottom = 22;
            skillsLabel = Text("", "mission-skills");
            skillsLabel.style.color = new Color(.80f, .66f, 1f);
            weapon.Add(skillsLabel);
            root.Add(weapon);

            resultPanel = Panel();
            resultPanel.name = "mission-result";
            resultPanel.style.alignSelf = Align.Center;
            resultPanel.style.top = Length.Percent(25f);
            resultPanel.style.width = 400;
            resultPanel.style.display = DisplayStyle.None;
            resultTitle = Text("", "mission-result-title");
            resultTitle.style.fontSize = 25;
            resultTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            resultTitle.style.color = new Color(1f, .79f, .42f);
            resultPanel.Add(resultTitle);
            resultBody = Text("", "mission-result-body");
            resultPanel.Add(resultBody);
            root.Add(resultPanel);
        }

        private static VisualElement Panel()
        {
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.position = Position.Absolute;
            panel.style.maxWidth = Length.Percent(90f);
            panel.style.backgroundColor = new Color(.035f, .065f, .083f, .96f);
            panel.style.color = new Color(.92f, .94f, .91f);
            panel.style.paddingLeft = panel.style.paddingRight = 13;
            panel.style.paddingTop = panel.style.paddingBottom = 10;
            return panel;
        }

        private static Label Text(string contents, string id)
        {
            var text = new Label(contents) { name = id, pickingMode = PickingMode.Ignore };
            text.style.whiteSpace = WhiteSpace.Normal;
            return text;
        }
    }
}
