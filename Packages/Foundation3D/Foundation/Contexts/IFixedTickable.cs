namespace RamenSea.Foundation.Contexts
{
    /// <summary>
    /// A service that updates at a fixed rate, for example for physics. The context that owns it calls FixedTick.
    /// </summary>
    public interface IFixedTickable
    {
        /// <param name="deltaTime">The fixed time between two calls, in seconds</param>
        void FixedTick(float deltaTime);
    }
}
