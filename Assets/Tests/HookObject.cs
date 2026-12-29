using System;
using RamenSea.Foundation3D.Components.Recyclers;

namespace Tests
{
    public class HookObject : AddressableRecyclerObject
    {
        [NonSerialized] public int gets;
        [NonSerialized] public int recycles;
        public Action onGet;
        public override void OnGet()
        {
            gets++;
            onGet?.Invoke();
        }
        public override void OnRecycle() => recycles++;
    }
}
