namespace RamenSea.Foundation.Contexts
{
    /// <summary>
    /// A service that updates each frame or server step. The context that owns it calls Tick.
    /// </summary>
    public interface ITickable
    {
        /// <param name="deltaTime">The time since the last Tick, in seconds</param>
        void Tick(float deltaTime);
    }
}
