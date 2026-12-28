using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tests {
    public class SampleSceneTests {
        [UnityTearDown]
        public IEnumerator TearDown() => SceneCleanup.UnloadActiveScene();

        // SampleView reads a service in its Awake. The log is correct only if the host injected it first.
        [UnityTest]
        public IEnumerator SceneLoadInjectsBeforeAwake() {
            LogAssert.Expect(LogType.Log, "SampleView high score: 0");
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return null;
        }
    }
}