using System.Collections;
using NUnit.Framework;
using RamenSea.Foundation3D.Testing;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tests {
    public class PlayScenesTests {
        [UnityTearDown]
        public IEnumerator TearDown() => SceneCleanup.UnloadActiveScene();

        [UnityTest]
        public IEnumerator LoadsASceneThatIsNotInTheSceneList() {
            const string path = "Assets/Scenes/SampleScene 1.unity";
            Assert.AreEqual(-1, SceneUtility.GetBuildIndexByScenePath(path));
            yield return PlayScenes.Load(path);
            Assert.AreEqual(path, SceneManager.GetActiveScene().path);
        }
    }
}
