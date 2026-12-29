#nullable enable
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers
{
    public class RecyclableObject : MonoBehaviour, IRecyclableObject
    {
        public IRecycler? recycler { get; set; }
        public void Recycle() => RecyclerErrors.NeedRecycler(recycler, this).Recycle(this);
    }
}
