using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace Tests.Context
{
    public class SampleAppHost : BaseAppHost<SampleGameContext>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnLoad() => Boot<SampleAppHost>();

        protected override SampleGameContext Create() => new();
    }
}
