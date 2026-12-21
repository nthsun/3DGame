using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

internal static class PlayerCreator
{
    private const string MenuPath = "Tools/Game Setup/Create 3D Player";
    private const string UndoName = "Create 3D Player";

    [MenuItem(MenuPath, true)]
    private static bool CanCreatePlayer()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode &&
            PrefabStageUtility.GetCurrentPrefabStage() == null &&
            SceneManager.GetActiveScene().isLoaded;
    }

    [MenuItem(MenuPath)]
    private static void SetUpScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);

        GameObject player = SetUpPlayer(scene);
        SetUpCamera(scene, player.transform);
        SetUpEnvironment(scene);
        Selection.activeGameObject = player;

        Undo.CollapseUndoOperations(undoGroup);
    }

    private static GameObject SetUpPlayer(Scene scene)
    {
        GameObject player = scene.GetRootGameObjects().FirstOrDefault(item => item.CompareTag("Player"));
        if (player == null)
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = Vector3.up;
            ApplyDefaultMaterial(player);
            Undo.RegisterCreatedObjectUndo(player, UndoName);
        }

        CapsuleCollider capsuleCollider = player.GetComponent<CapsuleCollider>();
        if (capsuleCollider != null)
        {
            Undo.DestroyObjectImmediate(capsuleCollider);
        }

        if (!player.TryGetComponent<CharacterController>(out _))
        {
            CharacterController controller = Undo.AddComponent<CharacterController>(player);
            Undo.RecordObject(controller, UndoName);
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = Vector3.zero;
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.08f;
            controller.minMoveDistance = 0f;
        }

        if (!player.TryGetComponent<PlayerMovement>(out _))
        {
            Undo.AddComponent<PlayerMovement>(player);
        }

        return player;
    }

    private static void SetUpCamera(Scene scene, Transform player)
    {
        Camera camera = Object.FindObjectsByType<Camera>()
            .FirstOrDefault(item => item.gameObject.scene == scene && item.CompareTag("MainCamera"));
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            camera = cameraObject.GetComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(cameraObject, UndoName);
        }

        if (!camera.TryGetComponent(out ThirdPersonCamera follow))
        {
            follow = Undo.AddComponent<ThirdPersonCamera>(camera.gameObject);
        }

        Undo.RecordObjects(new Object[] { follow, camera.transform }, UndoName);
        follow.SetTarget(player);
    }

    private static void SetUpEnvironment(Scene scene)
    {
        GameObject environment = scene.GetRootGameObjects().FirstOrDefault(item => item.name == "Test Environment");
        if (environment == null)
        {
            environment = new GameObject("Test Environment");
            Undo.RegisterCreatedObjectUndo(environment, UndoName);
        }

        Transform root = environment.transform;
        CreateTestBox(root, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(60f, 0.5f, 60f));
        CreateTestBox(root, "Low Barrier", new Vector3(0f, 0.25f, 5f), new Vector3(2f, 0.5f, 0.75f));
        CreateTestBox(root, "Tall Block", new Vector3(-4f, 0.75f, 8f), new Vector3(2f, 1.5f, 2f));
        CreateTestBox(root, "Wide Block", new Vector3(4f, 0.5f, 10f), new Vector3(3f, 1f, 2f));

        bool hasDirectionalLight = Object.FindObjectsByType<Light>()
            .Any(item => item.gameObject.scene == scene && item.enabled && item.type == LightType.Directional);
        if (!hasDirectionalLight)
        {
            GameObject lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 2f;
            light.shadows = LightShadows.Soft;
            Undo.RegisterCreatedObjectUndo(lightObject, UndoName);
        }
    }

    private static void CreateTestBox(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        if (parent.Find(name) != null)
        {
            return;
        }

        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        ApplyDefaultMaterial(box);
        Undo.RegisterCreatedObjectUndo(box, UndoName);
    }

    private static void ApplyDefaultMaterial(GameObject primitive)
    {
        Material defaultMaterial = GraphicsSettings.currentRenderPipeline?.defaultMaterial;
        if (defaultMaterial != null)
        {
            primitive.GetComponent<MeshRenderer>().sharedMaterial = defaultMaterial;
        }
    }
}
