using System.Collections.Generic;
using ShadowArena.PSGameplay;
using ShadowArena.Presentation;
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
        private bool vietnamese;
        private int displayedParryTenths = -1;
        private CombatState displayedState;

        private void Start()
        {
            health = player.GetComponent<HealthSystem>();
            feedback = player.GetComponent<CombatFeedback>();
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            bool lastOath = TryGetComponent<LastOathIntro>(out _);
            vietnamese = lastOath;
            var panel = new VisualElement();
            if (lastOath) panel.AddToClassList("oath-vitals");
            panel.pickingMode = PickingMode.Ignore;
            panel.style.position = Position.Absolute;
            panel.style.left = 22f;
            panel.style.bottom = 22f;
            panel.style.width = lastOath ? 277f : 370f;
            panel.style.maxWidth = Length.Percent(90f);
            panel.style.paddingLeft = 12f;
            panel.style.paddingRight = 12f;
            panel.style.paddingTop = 9f;
            panel.style.paddingBottom = 9f;
            panel.style.backgroundColor = lastOath ? new Color(.08f, .062f, .067f, .95f) :
                new Color(.06f, .075f, .10f, .95f);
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
            if (vietnamese) state.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(state);
            var controls = new Label(vietnamese ? "Chuột trái: nhẹ · Chuột phải: mạnh\nGiữ Ctrl trái: đỡ đòn" :
                "LMB Light · RMB Heavy · Hold Left Ctrl Block");
            if (lastOath) controls.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(controls);
            if (showPracticeControls) panel.Add(new Label("T Practice strike · R Reset"));
            if (player.TryGetComponent(out PsArsenal arsenal) && (lastOath || arsenal.isActiveAndEnabled))
                panel.Add(arsenal.BuildHud(lastOath ? root : null));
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
                state.text = vietnamese
                    ? $"{VietnameseHudText.Combat(displayedState)} · {(tenths > 0 ? $"Hồi đỡ chuẩn {tenths / 10f:0.0} giây" : "Sẵn sàng đỡ chuẩn")}"
                    : $"{displayedState} · {parry}";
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
            meter.title = vietnamese ? $"Kael  {health.Current}/{health.Maximum} Máu" :
                $"KAEL  {health.Current}/{health.Maximum} HP";
        }

        private void AddMessage(string message, Color color)
        {
            if (visibleMessages.Count >= 3)
            {
                visibleMessages.Dequeue().RemoveFromHierarchy();
            }
            var label = new Label(vietnamese ? VietnameseHudText.Feedback(message) : message);
            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;
            messageList.Add(label);
            visibleMessages.Enqueue(label);
            clearTime = Time.unscaledTime + messageDuration;
        }
    }
}
