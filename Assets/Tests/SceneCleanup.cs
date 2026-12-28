using System.Collections;
using UnityEngine.SceneManagement;

namespace Tests
{
    internal static class SceneCleanup
    {
        /// <summary>
        /// Replaces the active scene by an empty one, so that the next test does not find its objects.
        /// </summary>
        public static IEnumerator LeaveEmptyScene()
        {
            var loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty"));
            yield return SceneManager.UnloadSceneAsync(loaded);
        }
    }
}
