using System.Collections.Generic;
using ShadowArena.PSGameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowArena.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private PlayerCombatController player;
        [SerializeField, Min(0.1f)] private float messageDuration = 2.25f;
        [SerializeField] private bool showPracticeControls = true;
        [SerializeField] private bool missionPalette;
        private readonly Queue<Label> visibleMessages = new();
        private HealthSystem health;
        private CombatFeedback feedback;
        private VisualElement messageList;
        private ProgressBar meter;
        private Label state;
        private float clearTime;
        private int displayedParryTenths = -1;
        private CombatState displayedState;

        private void Start()
        {
            health = player.GetComponent<HealthSystem>();
            feedback = player.GetComponent<CombatFeedback>();
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            var panel = new VisualElement();
            panel.pickingMode = PickingMode.Ignore;
            panel.style.position = Position.Absolute;
            panel.style.left = 22f;
            panel.style.bottom = 22f;
            panel.style.width = 370f;
            panel.style.maxWidth = Length.Percent(90f);
            panel.style.paddingLeft = 12f;
            panel.style.paddingRight = 12f;
            panel.style.paddingTop = 9f;
            panel.style.paddingBottom = 9f;
            panel.style.backgroundColor = new Color(0.06f, 0.075f, 0.10f, 0.95f);
            panel.style.color = Color.white;

            meter = new ProgressBar { lowValue = 0f };
            meter.style.height = 22f;
            if (missionPalette)
            {
                meter.Q(className: "unity-progress-bar__background").style.backgroundColor = new Color(.14f, .18f, .21f);
                meter.Q(className: "unity-progress-bar__progress").style.backgroundColor = new Color(.57f, .16f, .20f);
                meter.Q<Label>(className: "unity-progress-bar__title").style.color = Color.white;
            }
            panel.Add(meter);
            state = new Label();
            panel.Add(state);
            panel.Add(new Label("LMB Light · RMB Heavy · Hold Left Ctrl Block"));
            if (showPracticeControls) panel.Add(new Label("T Practice strike · R Reset"));
            if (player.TryGetComponent(out PsArsenal arsenal) && arsenal.isActiveAndEnabled)
                panel.Add(arsenal.BuildHud());
            messageList = new VisualElement();
            panel.Add(messageList);
            root.Add(panel);

            health.Changed += RefreshHealth;
            feedback.Reported += AddMessage;
            RefreshHealth();
        }

        private void OnDestroy()
        {
            if (health != null) health.Changed -= RefreshHealth;
            if (feedback != null) feedback.Reported -= AddMessage;
        }

        private void Update()
        {
            int tenths = Mathf.CeilToInt(player.ParryCooldownRemaining * 10f);
            if (tenths != displayedParryTenths || player.State != displayedState)
            {
                displayedParryTenths = tenths;
                displayedState = player.State;
                string parry = tenths > 0 ? $"Parry {tenths / 10f:0.0}s" : "Parry ready";
                state.text = $"{displayedState} · {parry}";
            }
            if (visibleMessages.Count > 0 && Time.unscaledTime >= clearTime)
            {
                ClearFeedback();
            }
        }

        public void ClearFeedback()
        {
            visibleMessages.Clear();
            messageList?.Clear();
        }

        private void RefreshHealth()
        {
            meter.highValue = health.Maximum;
            meter.value = health.Current;
            meter.title = $"KAEL  {health.Current}/{health.Maximum} HP";
        }

        private void AddMessage(string message, Color color)
        {
            if (visibleMessages.Count >= 3)
            {
                visibleMessages.Dequeue().RemoveFromHierarchy();
            }
            var label = new Label(message);
            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;
            messageList.Add(label);
            visibleMessages.Enqueue(label);
            clearTime = Time.unscaledTime + messageDuration;
        }
    }
}
