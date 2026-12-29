using NaughtyAttributes;
using RamenSea.Foundation.Contexts;
using UnityEngine;

namespace Tests.Context
{
    public class SampleView : MonoBehaviour, IInject<SampleSceneContext>
    {
        private SampleSave save;
        private SampleTimer timer;

        public void Inject(SampleSceneContext context)
        {
            this.save = context.save;
            this.timer = context.timer;
        }
        private void Awake()
        {
            Debug.Log($"SampleView high score: {this.save.highScore}");
        }

        [Button("Log timer")]
        public void LogTimer()
        {
            Debug.Log(this.timer.seconds);
        }
    }
}
