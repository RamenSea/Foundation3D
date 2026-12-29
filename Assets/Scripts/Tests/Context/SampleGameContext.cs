using System;
using RamenSea.Foundation.Contexts;

namespace Tests.Context
{
    public class SampleSave : IDisposable
    {
        public int highScore;

        public void Dispose() { }
    }

    public class SampleTimer : ITickable
    {
        public float seconds { get; private set; }

        public void Tick(float deltaTime)
        {
            this.seconds += deltaTime;
        }
    }

    // Lives as long as the application.
    public class SampleGameContext : BaseContext
    {
        public SampleSave save { get; }

        public SampleGameContext()
        {
            this.save = this.Own(new SampleSave());
        }
    }

    // Lives as long as the scene.
    public class SampleSceneContext : BaseContext
    {
        public SampleSave save { get; }
        public SampleTimer timer { get; }

        public SampleSceneContext(SampleGameContext game) : base(game)
        {
            this.save = game.save;
            this.timer = this.Own(new SampleTimer());
        }
    }
}
