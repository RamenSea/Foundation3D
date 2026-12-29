#nullable enable
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks.Triggers;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers
{
    /// <summary>
    /// Gives out the objects of one recycler and keeps them for reuse. While Get or Add changes the state of an
    /// object, a Recycle of that object does nothing: in its OnGet and OnDisable, in the OnRecycle hook, and in the
    /// OnEnable of a reused object. Get takes a new object out again that went into the pool while it was made.
    /// </summary>
    internal sealed class RecyclerPool<T> where T : MonoBehaviour
    {
        private readonly List<T> pooled = new();
        private readonly HashSet<T> members = new();
        private readonly HashSet<T> changing = new();
        // Unity destroys an object at the end of the frame, so until then it is not null.
        private readonly HashSet<T> destroyed = new();
        private int making;
        private bool clearAfterMaking;
        private int clears;

        public bool Contains(T t) => this.members.Contains(t);
        /// <summary>
        /// True if a Recycle of the object does nothing.
        /// </summary>
        public bool Holds(T t) =>
            this.members.Contains(t) || this.changing.Contains(t) ||
            (t != null && this.destroyed.Contains(t));

        /// <summary>
        /// Returns an active object. It makes one if none waits for reuse.
        /// </summary>
        public T Get<TPrefab>(TPrefab prefab, Transform? parent, Func<TPrefab, T> make) where TPrefab : Component
        {
            var reused = this.Take();
            var t = reused != null ? reused : this.Make(prefab, make);
            this.changing.Add(t);
            try
            {
                if (reused != null)
                {
                    ResetTransform(t.transform, prefab.transform, parent);
                }
                t.gameObject.SetActive(true); // the prefab can be inactive
            }
            finally
            {
                this.changing.Remove(t);
            }
            return t;
        }
        /// <summary>
        /// Runs the last step of a Get.
        /// </summary>
        public void RunInGet(T t, Action<T> step)
        {
            this.changing.Add(t);
            try
            {
                step(t);
            }
            finally
            {
                this.changing.Remove(t);
            }
        }
        public void Add(T t, Action<T>? beforeDeactivate = null)
        {
            if (this.Holds(t))
            {
                return;
            }
            var gameObject = t.gameObject; // throws for a destroyed object, before the pool changes
            var clearsBefore = this.clears;
            this.changing.Add(t);
            try
            {
                beforeDeactivate?.Invoke(t);
                gameObject.SetActive(false);
            }
            finally
            {
                this.changing.Remove(t);
            }
            if (this.clears != clearsBefore)
            {
                this.Destroy(t);
                return;
            }
            this.members.Add(t);
            this.pooled.Add(t);
        }
        /// <summary>
        /// Destroys the objects that wait for reuse, and an object that Add deactivates now. During the Awake of a new
        /// object, it waits until the object is made.
        /// </summary>
        public void Clear()
        {
            if (this.making > 0)
            {
                this.clearAfterMaking = true;
                return;
            }
            this.clears++;
            this.destroyed.RemoveWhere(static t => t == null);
            var cleared = this.pooled.ToArray();
            this.pooled.Clear();
            this.members.Clear();
            foreach (var t in cleared)
            {
                if (t != null)
                {
                    this.Destroy(t);
                }
            }
        }
        private void Destroy(T t)
        {
            this.destroyed.Add(t);
            t.gameObject.Destroy();
        }

        private T? Take()
        {
            while (this.making == 0 && this.pooled.Count > 0)
            {
                var last = this.pooled[^1];
                this.pooled.RemoveAt(this.pooled.Count - 1);
                this.members.Remove(last);
                if (last != null)
                {
                    return last;
                }
            }
            return null;
        }
        /// <summary>
        /// The Awake of a new object can call Recycle before make returns it. So Take gives out nothing during make,
        /// and the new object leaves the pool at the end.
        /// </summary>
        private T Make<TPrefab>(TPrefab prefab, Func<TPrefab, T> make)
        {
            this.making++;
            try
            {
                var made = make(prefab);
                if (this.members.Remove(made))
                {
                    this.pooled.Remove(made);
                }
                return made;
            }
            finally
            {
                this.making--;
                if (this.making == 0 && this.clearAfterMaking)
                {
                    this.clearAfterMaking = false;
                    this.Clear();
                }
            }
        }
        // Gives a reused object the same parent and local transform as a new one.
        private static void ResetTransform(Transform t, Transform prefab, Transform? parent)
        {
            if (t.parent != parent)
            {
                t.SetParent(parent, false);
            }
            if (t is RectTransform)
            {
                // The order in the hierarchy is the order in a layout group and the draw order.
                t.SetAsLastSibling();
            }
            if (t is RectTransform rect && prefab is RectTransform prefabRect)
            {
                rect.anchorMin = prefabRect.anchorMin;
                rect.anchorMax = prefabRect.anchorMax;
                rect.pivot = prefabRect.pivot;
                rect.sizeDelta = prefabRect.sizeDelta;
                rect.anchoredPosition3D = prefabRect.anchoredPosition3D;
                rect.localRotation = prefabRect.localRotation;
            }
            else
            {
                t.SetLocalPositionAndRotation(prefab.localPosition, prefab.localRotation);
            }
            t.localScale = prefab.localScale;
        }
    }

    internal static class NeverActive
    {
        /// <summary>
        /// Runs the action after the destroy of an inactive owner, up to one frame later and only in play mode. If the
        /// owner became active, its OnDestroy also runs. Code that can run earlier must also compare the owner with
        /// null.
        /// Unity does not call OnDestroy on an object that was never active, but the trigger of UniTask works for it:
        /// https://docs.unity.com/en-us/engine/7000.0/script-reference/unityengine/monobehaviour/ondestroy
        /// Remove this class if Unity calls OnDestroy on such an object.
        /// </summary>
        public static void OnDestroy(MonoBehaviour owner, Action action)
        {
            // In edit mode, the trigger component could be saved in the scene.
            if (Application.isPlaying && !owner.gameObject.activeInHierarchy)
            {
                owner.GetAsyncDestroyTrigger().CancellationToken.Register(action);
            }
        }
    }

    internal static class RecyclerErrors
    {
        public static TRecycler NeedRecycler<TRecycler>(TRecycler? recycler, object target) where TRecycler : class
        {
            return recycler ?? throw new BaseFoundationException(
                $"{target.GetType().Name} has no recycler. A recycler component sets it at the end of Get, after " +
                "the Awake and OnEnable of the object. Give the object to the Recycle of a recycler, or destroy it.");
        }
    }
}
