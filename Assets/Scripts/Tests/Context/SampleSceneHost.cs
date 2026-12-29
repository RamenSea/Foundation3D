using RamenSea.Foundation3D.Services.Context;

namespace Tests.Context
{
    public class SampleSceneHost : BaseSceneHost<SampleSceneContext, SampleGameContext>
    {
        protected override SampleSceneContext Create(SampleGameContext app) => new(app);
    }
}
