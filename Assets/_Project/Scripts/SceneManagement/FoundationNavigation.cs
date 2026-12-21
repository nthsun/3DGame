using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShadowArena.SceneManagement
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class FoundationNavigation : MonoBehaviour
    {
        [SerializeField] private string title;
        [SerializeField] private string description;
        [SerializeField] private string forwardLabel;
        [SerializeField] private string forwardScene;
        [SerializeField] private bool showMainMenu;
        [SerializeField] private bool acceptCancelShortcut = true;

        private SceneNavigationInput navigationInput;
        private VisualElement root;
        private VisualElement panel;
        private Label status;
        private string message;

        public void Configure(string sceneTitle, string sceneDescription, string label, string destination, bool allowReturn)
        {
            title = sceneTitle;
            description = sceneDescription;
            forwardLabel = label;
            forwardScene = destination;
            showMainMenu = allowReturn;
        }

        private void Start()
        {
            navigationInput = new SceneNavigationInput();
            root = GetComponent<UIDocument>().rootVisualElement;
            panel = new VisualElement { name = "foundation-navigation" };
            panel.style.alignSelf = showMainMenu ? Align.FlexStart : Align.Center;
            panel.style.marginTop = 24f;
            panel.style.marginLeft = 24f;
            panel.style.marginRight = 24f;
            panel.style.width = 340f;
            panel.style.maxWidth = Length.Percent(90f);
            panel.style.paddingLeft = 18f;
            panel.style.paddingRight = 18f;
            panel.style.paddingTop = 14f;
            panel.style.paddingBottom = 12f;
            panel.style.backgroundColor = new Color(0.06f, 0.075f, 0.10f, 0.96f);
            panel.style.color = new Color(0.92f, 0.91f, 0.86f);

            var heading = new Label(title);
            heading.style.fontSize = 23f;
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(heading);

            var detail = new Label(description);
            detail.style.whiteSpace = WhiteSpace.Normal;
            detail.style.marginBottom = 12f;
            panel.Add(detail);

            if (!string.IsNullOrEmpty(forwardScene))
            {
                AddButton("continue", forwardLabel, forwardScene);
            }

            if (showMainMenu)
            {
                AddButton("main-menu", "Return to Main Menu", FoundationScenes.MainMenu);
            }

            status = new Label();
            status.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(status);
            root.Add(panel);
        }

        private void Update()
        {
            bool isLoading = GameBootstrap.SceneNavigator.IsLoading;
            panel.SetEnabled(!isLoading);
            status.text = isLoading ? "Loading…" : message;

            if (isLoading)
            {
                return;
            }

            if (showMainMenu && acceptCancelShortcut && navigationInput.CancelPressed)
            {
                Navigate(FoundationScenes.MainMenu);
            }
            else if (navigationInput.SubmitPressed && !(root.focusController?.focusedElement is Button))
            {
                Navigate(string.IsNullOrEmpty(forwardScene) ? FoundationScenes.MainMenu : forwardScene);
            }
        }

        private void AddButton(string name, string label, string destination)
        {
            var button = new Button(() => Navigate(destination)) { name = name, text = label };
            button.style.minHeight = 32f;
            button.style.marginBottom = 6f;
            panel.Add(button);
        }

        private void Navigate(string destination)
        {
            message = GameBootstrap.SceneNavigator.Load(destination) switch
            {
                SceneLoadResult.NotInBuildSettings => "This scene is disabled or missing from the build scene list.",
                SceneLoadResult.Failed => "Unable to load the scene.",
                _ => null
            };
        }
    }
}
