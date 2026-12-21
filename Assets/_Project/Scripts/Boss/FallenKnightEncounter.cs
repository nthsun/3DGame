using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ShadowArena.Boss
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class FallenKnightEncounter : MonoBehaviour
    {
        [SerializeField] private FallenKnight boss;
        [SerializeField] private Damageable player;
        private KaelInput input;
        private VisualElement bossHud;
        private VisualElement resultCard;
        private Button exitButton;
        private ProgressBar meter;
        private Label phase;
        private Label callout;
        private Label result;
        private Label status;
        private bool finished;

        private void Start()
        {
            input = player.GetComponent<KaelInput>();
            BuildHud(GetComponent<UIDocument>().rootVisualElement);
            boss.StateChanged += OnState;
            boss.PhaseChanged += RefreshPhase;
            boss.Health.Changed += RefreshHealth;
            player.Resolved += OnPlayerDamage;
            RefreshHealth();
            RefreshPhase(boss.Phase);
            OnState(boss.State);
        }

        private void OnDestroy()
        {
            if (bossHud == null) return;
            boss.StateChanged -= OnState;
            boss.PhaseChanged -= RefreshPhase;
            boss.Health.Changed -= RefreshHealth;
            player.Resolved -= OnPlayerDamage;
        }

        private void Update()
        {
            bool freeCursor = !input.CursorCaptured;
            exitButton.style.display = freeCursor && !finished ? DisplayStyle.Flex : DisplayStyle.None;
            Keyboard keyboard = Keyboard.current;
            if (finished)
            {
                if (!freeCursor) input.SetCursorCaptured(false);
                if (keyboard?.rKey.wasPressedThisFrame == true) Replay();
                else if (keyboard?.escapeKey.wasPressedThisFrame == true) ReturnToMenu();
                return;
            }

            if (boss.State is FallenKnightState.Idle or FallenKnightState.Patrol && keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) ReturnToMenu();
            }
        }

        private void BuildHud(VisualElement root)
        {
            bossHud = MakeCard("fallen-knight-hud", 540f);
            bossHud.pickingMode = PickingMode.Ignore;
            bossHud.style.marginTop = 24f;
            bossHud.Add(new Label("FALLEN KNIGHT") { style = { fontSize = 23f, unityFontStyleAndWeight = FontStyle.Bold } });
            phase = new Label { name = "fallen-knight-phase" };
            bossHud.Add(phase);
            meter = new ProgressBar { name = "fallen-knight-health", lowValue = 0f };
            meter.style.height = 22f;
            bossHud.Add(meter);
            callout = new Label { name = "fallen-knight-callout" };
            callout.style.color = new Color(1f, 0.72f, 0.46f);
            bossHud.Add(callout);
            root.Add(bossHud);

            exitButton = new Button(ReturnToMenu) { text = "Main Menu", name = "arena-main-menu" };
            exitButton.style.position = Position.Absolute;
            exitButton.style.right = 24f;
            exitButton.style.bottom = 24f;
            root.Add(exitButton);

            resultCard = MakeCard("fallen-knight-result", 390f);
            resultCard.style.position = Position.Absolute;
            resultCard.style.top = Length.Percent(34f);
            result = new Label();
            result.style.fontSize = 24f;
            result.style.unityFontStyleAndWeight = FontStyle.Bold;
            resultCard.Add(result);
            resultCard.Add(new Button(Replay) { text = "Fight Again [R]", name = "arena-replay" });
            resultCard.Add(new Button(ReturnToMenu) { text = "Main Menu [Esc]" });
            status = new Label();
            resultCard.Add(status);
            resultCard.style.display = DisplayStyle.None;
            root.Add(resultCard);
        }

        private static VisualElement MakeCard(string name, float width)
        {
            var card = new VisualElement { name = name };
            card.style.alignSelf = Align.Center;
            card.style.width = width;
            card.style.maxWidth = Length.Percent(90f);
            card.style.paddingLeft = card.style.paddingRight = 16f;
            card.style.paddingTop = card.style.paddingBottom = 12f;
            card.style.backgroundColor = new Color(0.048f, 0.035f, 0.065f, 0.95f);
            card.style.color = new Color(0.96f, 0.88f, 0.76f);
            return card;
        }

        private void RefreshHealth()
        {
            meter.highValue = boss.Health.Maximum;
            meter.value = boss.Health.Current;
            meter.title = $"{boss.Health.Current} / {boss.Health.Maximum} HP";
        }

        private void RefreshPhase(int value) =>
            phase.text = value == 1 ? "Phase 1 · Fallen Guardian" : "Phase 2 · Corrupted Knight";

        private void OnState(FallenKnightState state)
        {
            bossHud.style.display = state is FallenKnightState.Idle or FallenKnightState.Patrol or
                FallenKnightState.Dead or FallenKnightState.DefeatedKael ? DisplayStyle.None : DisplayStyle.Flex;
            callout.text = state switch
            {
                FallenKnightState.Alert => "The guardian awakens",
                FallenKnightState.Attack => boss.CurrentAttack.DisplayName,
                FallenKnightState.Transition => "Corruption rising · Guarded",
                FallenKnightState.Guard => "Guarding",
                FallenKnightState.Stagger => "Staggered",
                _ => string.Empty
            };
            if (state == FallenKnightState.Dead) Finish("VICTORY · Fallen Knight defeated");
        }

        private void OnPlayerDamage(DamageResult hit)
        {
            if (hit.Outcome != DamageOutcome.Killed || finished) return;
            boss.Halt();
            Finish("DEFEAT · Kael has fallen");
        }

        private void Finish(string message)
        {
            if (finished) return;
            finished = true;
            input.SetCursorCaptured(false);
            result.text = message;
            resultCard.style.display = DisplayStyle.Flex;
        }

        private void Replay() => HandleLoad(GameBootstrap.SceneNavigator.ReloadActive());
        private void ReturnToMenu() => HandleLoad(GameBootstrap.SceneNavigator.Load(FoundationScenes.MainMenu));

        private void HandleLoad(SceneLoadResult load)
        {
            if (load == SceneLoadResult.Started) resultCard.SetEnabled(false);
            else if (load != SceneLoadResult.AlreadyLoading)
            {
                if (!finished) Finish("Could not leave the arena");
                status.text = "Check that the destination is enabled in the build scene list.";
            }
        }
    }
}
