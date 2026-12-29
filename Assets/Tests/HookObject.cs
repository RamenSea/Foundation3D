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
            this.gets++;
            this.onGet?.Invoke();
        }
        public override void OnRecycle() => this.recycles++;
    }
}
