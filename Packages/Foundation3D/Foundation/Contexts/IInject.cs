namespace RamenSea.Foundation.Contexts
{
    /// <summary>
    /// Marks an object that a context can inject. Implement IInject&lt;TContext&gt;, not this interface.
    /// </summary>
    public interface IInjectable { }

    /// <summary>
    /// An object that gets its dependencies from a context.
    /// TContext can be a context class, a base class or an interface that the context implements.
    /// A class can implement this for more than one context.
    /// </summary>
    public interface IInject<TContext> : IInjectable where TContext : class
    {
        void Inject(TContext context);
    }
}
