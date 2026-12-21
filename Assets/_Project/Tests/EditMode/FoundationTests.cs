using System.Linq;
using NUnit.Framework;
using ShadowArena.SceneManagement;
using ShadowArena.Settings;
using UnityEditor;

namespace ShadowArena.Tests
{
    public sealed class FoundationTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("Assets/_Project/Scenes/Unregistered.unity")]
        public void LoadingAnUnavailableSceneIsRejected(string path)
        {
            var navigator = new SceneNavigator();

            Assert.That(navigator.Load(path), Is.EqualTo(SceneLoadResult.NotInBuildSettings));
            Assert.That(navigator.IsLoading, Is.False);
        }

        [Test]
        public void BuildListStartsWithMainMenuAndKeepsSampleScene()
        {
            string[] enabledPaths = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            CollectionAssert.AreEqual(
                new[] { FoundationScenes.MainMenu, FoundationScenes.AshenVillage, FoundationScenes.FallenKnightArena },
                enabledPaths.Take(3));
            CollectionAssert.Contains(enabledPaths, "Assets/Scenes/SampleScene.unity");
        }
    }
}
