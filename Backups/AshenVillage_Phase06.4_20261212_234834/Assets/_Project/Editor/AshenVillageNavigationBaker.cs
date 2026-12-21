using System.Collections.Generic;
using System.Linq;
using ShadowArena.Settings;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ShadowArena.Editor
{
    internal static class AshenVillageNavigationBaker
    {
        private const string AssetPath = "Assets/_Project/Settings/Enemies/AshenVillage_NavMesh.asset";
        private const string MenuPath = "Tools/Shadow Arena/Bake AshenVillage Navigation";

        [MenuItem(MenuPath, true)]
        private static bool CanBake() =>
            !EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path == FoundationScenes.AshenVillage;

        [MenuItem(MenuPath)]
        private static void BakeFromMenu() => Bake(SceneManager.GetActiveScene());

        public static NavMeshData Bake(Scene scene)
        {
            GameObject layout = scene.GetRootGameObjects().Single(root => root.name == "Village Layout");
            var sources = new List<NavMeshBuildSource>();
            Bounds bounds = default;
            foreach (BoxCollider box in layout.GetComponentsInChildren<BoxCollider>())
            {
                if (!box.enabled || box.isTrigger) continue;
                Vector3 s = box.transform.lossyScale;
                Vector3 size = Vector3.Scale(box.size, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                Vector3 center = box.transform.TransformPoint(box.center);
                bounds.Encapsulate(box.bounds);
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(center, box.transform.rotation, Vector3.one),
                    size = size,
                    area = box.name is "Ground" or "Village Road" ? 0 : 1
                });
            }

            if (sources.Count == 0) throw new System.InvalidOperationException("The village layout has no bakeable colliders.");
            bounds.Expand(new Vector3(1f, 6f, 1f));
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            NavMeshData data = AssetDatabase.LoadAssetAtPath<NavMeshData>(AssetPath);
            if (data == null)
            {
                data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (data == null) throw new System.InvalidOperationException("AshenVillage NavMesh bake produced no data.");
                AssetDatabase.CreateAsset(data, AssetPath);
            }
            else
            {
                if (!NavMeshBuilder.UpdateNavMeshData(data, settings, sources, bounds))
                    throw new System.InvalidOperationException("AshenVillage NavMesh could not be updated.");
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
            }
            return data;
        }
    }
}
