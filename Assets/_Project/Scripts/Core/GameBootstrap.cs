using ShadowArena.SceneManagement;
using UnityEngine;

namespace ShadowArena.Core
{
    public static class GameBootstrap
    {
        public static SceneNavigator SceneNavigator { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            SceneNavigator = new SceneNavigator();
        }
    }
}
