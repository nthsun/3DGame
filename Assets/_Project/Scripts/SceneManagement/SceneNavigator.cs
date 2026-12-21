using System;
using ShadowArena.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowArena.SceneManagement
{
    public enum SceneLoadResult
    {
        Started,
        AlreadyLoading,
        AlreadyActive,
        NotInBuildSettings,
        Failed
    }

    public sealed class SceneNavigator
    {
        private AsyncOperation pendingLoad;
        private bool isStarting;

        internal WorldTravelState WorldTravel { get; } = new();

        public bool IsLoading => isStarting || (pendingLoad != null && !pendingLoad.isDone);

        public SceneLoadResult Load(string scenePath)
        {
            if (IsLoading)
            {
                return SceneLoadResult.AlreadyLoading;
            }

            int buildIndex = string.IsNullOrWhiteSpace(scenePath)
                ? -1
                : SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (buildIndex < 0)
            {
                return SceneLoadResult.NotInBuildSettings;
            }

            if (SceneManager.GetActiveScene().buildIndex == buildIndex)
            {
                return SceneLoadResult.AlreadyActive;
            }

            SceneLoadResult result = BeginLoad(buildIndex);
            if (result == SceneLoadResult.Started && scenePath == FoundationScenes.MainMenu) WorldTravel.Clear();
            return result;
        }

        public SceneLoadResult ReloadActive()
        {
            if (IsLoading) return SceneLoadResult.AlreadyLoading;
            int buildIndex = SceneManager.GetActiveScene().buildIndex;
            return buildIndex < 0 ? SceneLoadResult.NotInBuildSettings : BeginLoad(buildIndex);
        }

        private SceneLoadResult BeginLoad(int buildIndex)
        {
            isStarting = true;
            try
            {
                pendingLoad = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
                return pendingLoad == null ? SceneLoadResult.Failed : SceneLoadResult.Started;
            }
            catch (ArgumentException exception)
            {
                Debug.LogException(exception);
                return SceneLoadResult.Failed;
            }
            finally
            {
                isStarting = false;
            }
        }
    }
}
