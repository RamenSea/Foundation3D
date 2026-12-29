using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RamenSea.Foundation3D.Testing
{
    /// <summary>
    /// Loads a scene for a test, also one that is not in the scene list of the project.
    /// </summary>
    public static class PlayScenes
    {
        /// <summary>
        /// Loads a scene in place of the current one, by its path from Assets to .unity. In the Editor it can be any
        /// scene. A build must contain the scene.
        /// </summary>
        public static AsyncOperation Load(string path)
        {
#if UNITY_EDITOR
            var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            var loading = SceneManager.LoadSceneAsync(path);
#endif
            return loading ?? throw new ArgumentException($"There is no scene {path}.", nameof(path));
        }
    }
}
