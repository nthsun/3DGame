using System.Collections.Generic;
using ShadowArena.CameraSystem;
using ShadowArena.Character;
using ShadowArena.Combat;
using ShadowArena.Core;
using ShadowArena.Input;
using ShadowArena.PSGameplay;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ShadowArena.Presentation
{
    [DefaultExecutionOrder(-145)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument), typeof(LevelMission))]
    public sealed class LastOathIntro : MonoBehaviour
    {
        private enum Screen { Title, Settings, Story, Chapters, Mission, Starting, Playing }

        private readonly struct Shot
        {
            public readonly Vector3 From, To, Look;
            public readonly string Caption;

            public Shot(Vector3 from, Vector3 to, Vector3 look, string caption)
            {
                From = from;
                To = to;
                Look = look;
                Caption = caption;
            }
        }

        private static readonly Shot[] Story =
        {
            new(new(-13, 15, -24), new(-5, 12, -20), new(0, 1, 1),
                "Suốt nhiều thế kỷ, Trái Tim Bình Minh gìn giữ ánh sáng và bình yên cho Aetheria."),
            new(new(-2, 3, -21), new(0, 2.3f, -13), new(0, 1.4f, -3),
                "Con người làm lễ để đoạt lấy sức mạnh ấy. Nghi lễ thất bại. Bóng tối thức tỉnh."),
            new(new(5, 2.3f, -4), new(1, 2.3f, 3), new(-5, 1.2f, 7),
                "Chiến binh hóa quái vật, làng mạc thành phế tích. Aetheria sụp đổ chỉ trong một đêm."),
            new(new(-3, 1.5f, -27), new(-1.1f, 1.25f, -26), new(0, 1.1f, -24),
                "Kael tỉnh dậy giữa tàn tích, ký ức mơ hồ. Bên anh còn thanh kiếm cổ và huy hiệu hiệp sĩ đã vỡ."),
            new(new(-2, 3.3f, -27), new(-2, 4.3f, -22), new(0, 1.4f, -8),
                "Kael giữ lời thề bảo vệ vương quốc. Hành trình tìm sự thật bắt đầu tại Ashen Village.")
        };

        private const float ShotDuration = 4.9f;
        private static LastOathIntro clockOwner;
        private static string pendingScene;
        private static Screen pendingScreen;
        private static Font displayFont, hudFont;

        [SerializeField] private Camera sceneCamera;

        private readonly List<Behaviour> heldComponents = new();
        private LevelMission mission;
        private SceneNavigator navigator;
        private VisualElement root, overlay, fade;
        private Foldout audioPanel;
        private bool originalAudioOpen;
        private StyleLength audioTop, audioLeft;
        private Label caption, notice, storyEnd;
        private Vector3 cameraPosition;
        private Quaternion cameraRotation;
        private float playScale, storyTime;
        private int shotIndex = -1;
        private string chapter;
        private Screen screen;

        internal static Texture2D Art(string name) => Resources.Load<Texture2D>("LastOath/" + name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            clockOwner = null;
            pendingScene = null;
        }

        private void Awake()
        {
            mission = GetComponent<LevelMission>();
            if (sceneCamera == null || mission.Player == null)
            {
                Debug.LogError("The Last Oath requires the scene camera and mission player.", this);
                enabled = false;
                return;
            }

            playScale = clockOwner != null ? clockOwner.playScale : Time.timeScale;
            clockOwner = this;
            Time.timeScale = 0;
            Hold(mission);
        }

        private void Start()
        {
            navigator = GameBootstrap.SceneNavigator;
            var player = mission.Player;
            Hold(player.GetComponent<KaelInput>());
            Hold(player.GetComponent<KaelMotor>());
            Hold(player.GetComponent<CombatTargeting>());
            Hold(player.GetComponent<WebcamCombatControl>());
            Hold(player.GetComponent<PsArsenal>());
            Hold(player);
            Hold(sceneCamera.GetComponent<KaelOrbitCamera>());
            cameraPosition = sceneCamera.transform.position;
            cameraRotation = sceneCamera.transform.rotation;

            root = GetComponent<UIDocument>().rootVisualElement;
            var theme = Resources.Load<StyleSheet>("LastOath/LastOath");
            if (theme != null) root.styleSheets.Add(theme);
            overlay = Element("oath-overlay");
            overlay.name = "last-oath";
            root.Add(overlay);
            hudFont ??= Font.CreateDynamicFontFromOSFont("Arial", 20);
            if (hudFont != null) root.style.unityFont = new StyleFont(hudFont);
            displayFont ??= Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 42);
            if (displayFont != null) overlay.style.unityFont = new StyleFont(displayFont);
            chapter = gameObject.scene.path;

            if (pendingScene == chapter)
            {
                pendingScene = null;
                if (pendingScreen == Screen.Story) ShowStory();
                else ShowMission();
            }
            else if (navigator.WorldTravel.HasArrivalFor(chapter))
            {
                ShowMission();
            }
            else
            {
                ShowTitle();
            }
        }

        private void Hold(Behaviour component)
        {
            if (component == null || !component.enabled) return;
            heldComponents.Add(component);
            component.enabled = false;
        }

        private void LateUpdate()
        {
            if (screen == Screen.Playing || overlay == null) return;
            if (audioPanel == null && (audioPanel = root.Q<Foldout>("scene-audio-controls")) != null)
                LocalizeAudioLabels();
            foreach (VisualElement child in root.Children())
                child.EnableInClassList("oath-hidden", child != overlay && (screen != Screen.Settings || child != audioPanel));
            bool showAudio = screen == Screen.Settings && audioPanel != null;
            int overlayIndex = root.childCount - (showAudio ? 2 : 1);
            if (root[overlayIndex] != overlay || (showAudio && root[root.childCount - 1] != audioPanel))
            {
                overlay.BringToFront();
                if (showAudio) audioPanel.BringToFront();
            }
        }

        private void Update()
        {
            if (screen == Screen.Starting && Mouse.current?.leftButton.isPressed != true &&
                Mouse.current?.rightButton.isPressed != true)
            {
                Resume();
                return;
            }
            if (screen != Screen.Story) return;

            storyTime += Mathf.Min(Time.unscaledDeltaTime, .08f);
            int index = Mathf.FloorToInt(storyTime / ShotDuration);
            if (index >= Story.Length)
            {
                ShowChapters();
                return;
            }
            float time = storyTime - index * ShotDuration;
            Shot shot = Story[index];
            if (index != shotIndex)
            {
                shotIndex = index;
                caption.text = shot.Caption;
                storyEnd.style.display = index == Story.Length - 1 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            Frame(Vector3.Lerp(shot.From, shot.To, Mathf.SmoothStep(0, 1, time / ShotDuration)), shot.Look);
            fade.style.opacity = 1 - Mathf.Clamp01(Mathf.Min(time, ShotDuration - time) / .65f);
        }

        private void Frame(Vector3 eye, Vector3 look)
        {
            sceneCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, Vector3.up));
        }

        private void FramePlayer()
        {
            Transform player = mission.Player.transform;
            Frame(player.TransformPoint(new(-2.9f, 2.2f, -4.4f)), player.TransformPoint(new(-1.1f, 1.2f, 3f)));
        }

        private void SetScreen(Screen next)
        {
            if (screen == Screen.Settings && audioPanel != null)
            {
                audioPanel.value = originalAudioOpen;
                audioPanel.style.top = audioTop;
                audioPanel.style.left = audioLeft;
                audioPanel.RemoveFromClassList("oath-audio-expanded");
            }
            screen = next;
            overlay.Clear();
            notice = null;
        }

        private void ShowTitle()
        {
            SetScreen(Screen.Title);
            FramePlayer();
            AddShade();
            var body = Element("oath-side");
            body.Add(Text("SHADOW", "oath-logo"));
            body.Add(Text("ARENA", "oath-logo"));
            body.Add(Text("LỜI THỀ CUỐI CÙNG", "oath-kicker"));
            body.Add(Element("oath-rule"));
            body.Add(Action("Trò chơi mới", "oath-new-game", NewGame, true));
            body.Add(Action("Cài đặt", "oath-settings", ShowSettings));
            body.Add(Action("Thoát", "oath-quit", Application.Quit));
            notice = Text("", "oath-notice");
            body.Add(notice);
            overlay.Add(body);
        }

        private void NewGame()
        {
            if (gameObject.scene.path == FoundationScenes.FallenVillage)
            {
                navigator.WorldTravel.Clear();
                ShowStory();
            }
            else if (Travel(FoundationScenes.FallenVillage, Screen.Story))
            {
                navigator.WorldTravel.Clear();
            }
        }

        private void ShowSettings()
        {
            SetScreen(Screen.Settings);
            AddShade();
            var body = Element("oath-side");
            body.Add(Text("Cài đặt", "oath-heading"));
            body.Add(Action("Quay lại", "oath-settings-back", ShowTitle));
            overlay.Add(body);
            if (audioPanel == null)
            {
                body.Add(Text("Bảng âm lượng chưa sẵn sàng.", "oath-copy"));
                return;
            }
            originalAudioOpen = audioPanel.value;
            audioTop = audioPanel.style.top;
            audioLeft = audioPanel.style.left;
            audioPanel.style.top = Length.Percent(42);
            audioPanel.style.left = Length.Percent(64);
            audioPanel.value = true;
            audioPanel.AddToClassList("oath-audio-expanded");
        }

        private void ShowStory()
        {
            SetScreen(Screen.Story);
            storyTime = 0;
            shotIndex = -1;
            Frame(Story[0].From, Story[0].Look);
            overlay.Add(Element("oath-letterbox-top"));
            var bottom = Element("oath-letterbox-bottom");
            caption = Text(Story[0].Caption, "oath-caption");
            bottom.Add(caption);
            storyEnd = Text("SHADOW ARENA – THE LAST OATH\nMột vương quốc đã mất. Một lời thề chưa hoàn thành. Một hành trình bắt đầu.", "oath-story-end");
            storyEnd.style.display = DisplayStyle.None;
            overlay.Add(storyEnd);
            overlay.Add(bottom);
            fade = Element("oath-fade");
            fade.pickingMode = PickingMode.Ignore;
            overlay.Add(fade);
            overlay.Add(Action("Bỏ qua đoạn phim", "oath-skip", ShowChapters));
        }

        private void ShowChapters()
        {
            SetScreen(Screen.Chapters);
            FramePlayer();
            overlay.Add(Element("oath-scrim"));
            var body = Element("oath-chapters");
            body.Add(Text("Chọn chương", "oath-heading"));
            var cards = Element("oath-cards");
            var village = ChapterCard(FoundationScenes.FallenVillage, "village", "Ashen Village", "Ngôi Làng Tro Tàn");
            var forest = ChapterCard(FoundationScenes.WhisperingForest, "forest", "Whispering Forest", "Khu Rừng Thì Thầm");
            cards.Add(village);
            cards.Add(forest);
            Select(chapter);
            body.Add(cards);
            var actions = Element("oath-actions");
            actions.Add(Action("Quay lại", "oath-chapters-back", ShowTitle));
            actions.Add(Action("Xem nhiệm vụ", "oath-view-mission", () =>
            {
                if (chapter == gameObject.scene.path) ShowMission();
                else Travel(chapter, Screen.Mission);
            }, true));
            body.Add(actions);
            notice = Text("", "oath-notice");
            body.Add(notice);
            overlay.Add(body);

            Button ChapterCard(string path, string art, string title, string subtitle)
            {
                var button = Action("", "oath-chapter-" + art, () => Select(path));
                button.AddToClassList("oath-card");
                button.Add(Picture(art, "oath-card-art"));
                button.Add(Text(title, "oath-card-title"));
                button.Add(Text(subtitle, "oath-card-subtitle"));
                return button;
            }

            void Select(string path)
            {
                chapter = path;
                string selected = chapter == FoundationScenes.FallenVillage ? "oath-chapter-village" : "oath-chapter-forest";
                foreach (VisualElement card in cards.Children())
                    card.EnableInClassList("oath-chosen", card.name == selected);
            }
        }

        private void ShowMission()
        {
            SetScreen(Screen.Mission);
            FramePlayer();
            bool village = chapter == FoundationScenes.FallenVillage;
            overlay.Add(Picture(village ? "village" : "forest", "oath-mission-art"));
            AddShade();
            var body = Element("oath-side");
            body.Add(Text(village ? "CHƯƠNG I" : "CHƯƠNG II", "oath-kicker"));
            body.Add(Text(village ? "Ashen Village" : "Whispering Forest", "oath-heading"));
            body.Add(Text(mission.MissionTitle, "oath-kicker"));
            body.Add(Element("oath-rule"));
            body.Add(Text(village
                ? "Những ngôi nhà bỏ trống. Con đường dẫn đến một cổng đá đã bị phong ấn. Hãy lần theo dấu vết lời nguyền trong làng."
                : "Lời nguyền đã lan qua Briar Gate. Hãy men theo lối mòn đến đền đổ nát và tìm dấu tích người canh gác để lại.", "oath-copy"));
            body.Add(Text("MỤC TIÊU HIỆN TẠI", "oath-kicker"));
            body.Add(Text(mission.BriefingObjective, "oath-copy"));
            body.Add(Action("Bắt đầu nhiệm vụ", "oath-start-mission", () => screen = Screen.Starting, true));
            body.Add(Action("Quay lại", "oath-mission-back", ShowChapters));
            overlay.Add(body);
        }

        private void LocalizeAudioLabels()
        {
            audioPanel.text = "Âm thanh";
            audioPanel.Query<Slider>().ForEach(slider =>
            {
                slider.label = slider.label switch
                {
                    "Master" => "Tổng", "Music" => "Nhạc", "Ambience" => "Môi trường",
                    "SFX" => "Hiệu ứng", "UI" => "Giao diện", _ => slider.label
                };
                slider.labelElement.style.minWidth = slider.labelElement.style.width = 94;
            });
        }

        private bool Travel(string destination, Screen next)
        {
            if (navigator.IsLoading) return false;
            pendingScene = destination;
            pendingScreen = next;
            SceneLoadResult result = navigator.Load(destination);
            if (result == SceneLoadResult.Started) return true;
            pendingScene = null;
            if (notice != null) notice.text = "Không thể mở chương này.";
            return false;
        }

        private void Resume()
        {
            SetScreen(Screen.Playing);
            overlay.RemoveFromHierarchy();
            foreach (VisualElement child in root.Children()) child.RemoveFromClassList("oath-hidden");
            ReleaseClock();
            sceneCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            foreach (Behaviour component in heldComponents)
                if (component != null) component.enabled = true;
            heldComponents.Clear();
        }

        private void OnDestroy() => ReleaseClock();

        private void ReleaseClock()
        {
            if (clockOwner != this) return;
            clockOwner = null;
            Time.timeScale = playScale;
        }

        private void AddShade()
        {
            var shade = Picture("shade", "oath-shade");
            overlay.Add(shade);
        }

        private static VisualElement Picture(string art, string style)
        {
            var element = Element(style);
            var texture = Art(art);
            if (texture != null) element.style.backgroundImage = new StyleBackground(texture);
            return element;
        }

        private static VisualElement Element(string style)
        {
            var element = new VisualElement();
            element.AddToClassList(style);
            return element;
        }

        private static Label Text(string content, string style)
        {
            var label = new Label(content) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }

        private static Button Action(string content, string id, System.Action action, bool primary = false)
        {
            var button = new Button(action) { text = content, name = id };
            button.AddToClassList("oath-button");
            if (primary) button.AddToClassList("oath-primary");
            return button;
        }
    }
}
