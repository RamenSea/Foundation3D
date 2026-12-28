using System.Collections;
using UnityEngine.SceneManagement;

namespace Tests
{
    /// <summary>
    /// Unloads the scene that a test loaded, so that its objects do not run in the next test.
    /// </summary>
    public static class SceneCleanup
    {
        public static IEnumerator UnloadActiveScene()
        {
            var loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("After " + loaded.name));
            yield return SceneManager.UnloadSceneAsync(loaded);
        }
    }
}
