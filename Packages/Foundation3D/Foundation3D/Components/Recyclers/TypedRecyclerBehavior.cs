#nullable enable
using System;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers
{
    public class TypedRecyclerObject : MonoBehaviour, IKeyedRecyclableObject<Type>
    {
        public Type recyclerKey => GetType();
        public IKeyedRecycler<Type>? recycler { get; set; }
        public void Recycle() => RecyclerErrors.NeedRecycler(recycler, this).Recycle(recyclerKey, this);
    }
    /// <summary>
    /// Reuses the instances of several prefabs. The key is the type of the component, so each prefab needs its own type.
    /// </summary>
    public class TypedRecyclerBehavior<T> : KeyedRecyclerBehavior<Type, T> where T : MonoBehaviour, IKeyedRecyclableObject<Type> { }
}
