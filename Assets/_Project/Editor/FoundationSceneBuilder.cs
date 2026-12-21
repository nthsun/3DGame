using System.IO;
using System.Linq;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ShadowArena.Editor
{
    internal static class FoundationSceneBuilder
    {
        private const string MenuPath = "Tools/Shadow Arena/Create Foundation Scenes";

        [MenuItem(MenuPath, true)]
        private static bool CanCreate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode &&
                PrefabStageUtility.GetCurrentPrefabStage() == null;
        }

        [MenuItem(MenuPath)]
        public static void Create()
        {
            PrepareSceneWorkspace();
            GetPanelSettings();
            Material stone = GetMaterial("Foundation Stone", new Color(0.13f, 0.17f, 0.21f));
            Material ember = GetMaterial("Foundation Ember", new Color(0.42f, 0.20f, 0.11f));
            Material slate = GetMaterial("Foundation Slate", new Color(0.24f, 0.30f, 0.31f));

            CreateScene(FoundationScenes.MainMenu, () => CreateMainMenu(stone, ember));
            CreateScene(FoundationScenes.AshenVillage, () => CreateVillage(stone, slate));
            CreateScene(FoundationScenes.FallenKnightArena, () => CreateArena(stone, ember));
            RegisterScenes();
        }

        private static void PrepareSceneWorkspace()
        {
            bool hasUntitledScene = Enumerable.Range(0, SceneManager.sceneCount)
                .Any(index => string.IsNullOrEmpty(SceneManager.GetSceneAt(index).path));
            if (!hasUntitledScene)
            {
                return;
            }

            if (Application.isBatchMode)
            {
                EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
                return;
            }

            throw new System.InvalidOperationException("Save or close untitled scenes before creating the foundation scenes.");
        }

        private static void CreateScene(string path, System.Action populate)
        {
            if (File.Exists(path))
            {
                return;
            }

            Scene previousScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                populate();
                if (!EditorSceneManager.SaveScene(scene, path))
                {
                    throw new IOException($"Unable to save foundation scene at {path}.");
                }
            }
            finally
            {
                if (previousScene.IsValid() && previousScene.isLoaded)
                {
                    SceneManager.SetActiveScene(previousScene);
                }

                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void CreateMainMenu(Material stone, Material ember)
        {
            CreatePresentation(new Vector3(9f, 5f, -13f), new Vector3(0f, 2f, 2f), new Color(0.87f, 0.57f, 0.40f));
            CreateNavigation("SHADOW ARENA", "Project foundation", "Enter Ashen Village", FoundationScenes.AshenVillage, false);

            Transform stage = new GameObject("Menu Stage").transform;
            CreateBox(stage, "Stone Platform", new Vector3(0f, -0.25f, 2f), new Vector3(14f, 0.5f, 14f), stone);
            CreateBox(stage, "Plinth", new Vector3(0f, 0.5f, 2f), new Vector3(4f, 1f, 4f), stone);
            GameObject marker = CreateBox(stage, "Ember Marker", new Vector3(0f, 2.25f, 2f), new Vector3(1.4f, 2.5f, 1.4f), ember);
            marker.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }

        private static void CreateVillage(Material stone, Material slate)
        {
            CreatePresentation(new Vector3(9f, 8f, -13f), new Vector3(0f, 1f, 4f), new Color(0.82f, 0.86f, 1f));
            CreateNavigation("Ashen Village", "Village layout and player spawn", "Enter the Fallen Knight Arena", FoundationScenes.FallenKnightArena, true);

            Transform layout = new GameObject("Village Layout").transform;
            CreateBox(layout, "Ground", new Vector3(0f, -0.25f, 3f), new Vector3(25f, 0.5f, 32f), stone);
            CreateBox(layout, "Village Road", new Vector3(0f, 0.04f, 3f), new Vector3(4f, 0.08f, 24f), slate);
            CreateBox(layout, "West Building Footprint", new Vector3(-5.5f, 0.6f, 1f), new Vector3(5f, 1.2f, 6f), slate);
            CreateBox(layout, "East Building Footprint", new Vector3(5.5f, 0.85f, 6f), new Vector3(5f, 1.7f, 6f), slate);
            CreateBox(layout, "Gate Left", new Vector3(-2.3f, 1.5f, 13f), new Vector3(1f, 3f, 1f), slate);
            CreateBox(layout, "Gate Right", new Vector3(2.3f, 1.5f, 13f), new Vector3(1f, 3f, 1f), slate);

            Transform spawns = new GameObject("Spawn Points").transform;
            CreateSpawn(spawns, "Player Spawn", new Vector3(0f, 0.08f, -8f), 0f);
        }

        private static void CreateArena(Material stone, Material ember)
        {
            CreatePresentation(new Vector3(12f, 11f, -16f), Vector3.up, new Color(1f, 0.62f, 0.44f));
            CreateNavigation("The Fallen Knight Arena", "Arena layout with player and boss spawns", "", "", true);

            Transform layout = new GameObject("Arena Layout").transform;
            CreateBox(layout, "Arena Floor", new Vector3(0f, -0.25f, 0f), new Vector3(25f, 0.5f, 25f), stone);
            CreateBox(layout, "North Boundary", new Vector3(0f, 1f, 12f), new Vector3(25f, 2f, 1f), ember);
            CreateBox(layout, "West Boundary", new Vector3(-12f, 1f, 0f), new Vector3(1f, 2f, 25f), stone);
            CreateBox(layout, "East Boundary", new Vector3(12f, 1f, 0f), new Vector3(1f, 2f, 25f), stone);
            CreateBox(layout, "South Boundary", new Vector3(0f, 0.5f, -12f), new Vector3(25f, 1f, 1f), stone);
            CreateBox(layout, "Boss Dais", new Vector3(0f, 0.2f, 6f), new Vector3(8f, 0.4f, 5f), ember);

            Transform spawns = new GameObject("Spawn Points").transform;
            CreateSpawn(spawns, "Player Spawn", new Vector3(0f, 0f, -8f), 0f);
            CreateSpawn(spawns, "Boss Spawn", new Vector3(0f, 0.4f, 6f), 180f);
        }

        private static void CreatePresentation(Vector3 cameraPosition, Vector3 focus, Color lightColor)
        {
            Transform presentation = new GameObject("Presentation").transform;

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(presentation, false);
            cameraObject.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(focus - cameraPosition));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            camera.fieldOfView = 49f;

            GameObject lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.SetParent(presentation, false);
            lightObject.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = lightColor;
            light.intensity = 1.75f;
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.43f);
        }

        private static void CreateNavigation(string title, string description, string label, string path, bool allowReturn)
        {
            var navigationObject = new GameObject("Scene Navigation");
            navigationObject.AddComponent<UIDocument>().panelSettings = GetPanelSettings();
            var navigation = navigationObject.AddComponent<FoundationNavigation>();
            navigation.Configure(title, description, label, path, allowReturn);
        }

        private static PanelSettings GetPanelSettings()
        {
            const string path = "Assets/_Project/Settings/FoundationPanel.asset";
            PanelSettings settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings != null)
            {
                return settings;
            }

            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/_Project/Settings/FoundationTheme.tss");
            if (theme == null)
            {
                throw new System.InvalidOperationException("The foundation UI theme could not be imported.");
            }

            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = theme;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1280, 720);
            AssetDatabase.CreateAsset(settings, path);
            return settings;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box;
        }

        private static void CreateSpawn(Transform parent, string name, Vector3 position, float yaw)
        {
            Transform spawn = new GameObject(name).transform;
            spawn.SetParent(parent, false);
            spawn.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        private static Material GetMaterial(string name, Color color)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new System.InvalidOperationException("The URP Lit shader is required for the foundation materials.");
            }

            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void RegisterScenes()
        {
            string[] foundationPaths = { FoundationScenes.MainMenu, FoundationScenes.AshenVillage, FoundationScenes.FallenKnightArena };
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            EditorBuildSettingsScene[] desired = foundationPaths
                .Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(existing.Where(scene => !foundationPaths.Contains(scene.path)))
                .ToArray();

            if (!existing.Select(scene => (scene.path, scene.enabled)).SequenceEqual(desired.Select(scene => (scene.path, scene.enabled))))
            {
                EditorBuildSettings.scenes = desired;
            }
        }
    }
}
