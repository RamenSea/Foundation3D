namespace RamenSea.Foundation.Contexts
{
    /// <summary>
    /// A service that updates after all Tick calls of the frame or server step,
    /// for example to follow an object that moved.
    /// The context that owns it calls LateTick.
    /// </summary>
    public interface ILateTickable
    {
        /// <param name="deltaTime">The time since the last LateTick, in seconds</param>
        void LateTick(float deltaTime);
    }
}
