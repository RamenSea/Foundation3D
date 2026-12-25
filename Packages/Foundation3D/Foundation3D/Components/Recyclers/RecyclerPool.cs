#nullable enable
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks.Triggers;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers {
    /// <summary>
    /// The objects that wait for reuse. All recyclers share it.
    /// </summary>
    internal class RecyclerPool<T> where T: MonoBehaviour {
        private readonly Stack<T> stack = new();
        // Also holds an object while it deactivates, so that a Recycle from its OnDisable does not add it again.
        private readonly HashSet<T> members = new();

        public bool Contains(T t) => this.members.Contains(t);

        public T? Take(Transform prefab, Transform? parent) {
            while (this.stack.Count > 0) {
                var pooled = this.stack.Pop();
                this.members.Remove(pooled);
                if (pooled == null) {
                    continue; // destroyed while it was in the pool
                }
                ResetTransform(pooled.transform, prefab, parent);
                pooled.gameObject.SetActive(true);
                return pooled;
            }
            return null;
        }
        public void Add(T t) {
            if (this.members.Contains(t)) {
                return;
            }
            var gameObject = t.gameObject; // throws for a destroyed object, before the pool changes
            this.members.Add(t);
            gameObject.SetActive(false);
            this.stack.Push(t);
        }
        public void Clear() {
            var pooled = this.stack.ToArray();
            this.stack.Clear();
            this.members.Clear();
            foreach (var t in pooled) {
                if (t != null) {
                    t.gameObject.Destroy();
                }
            }
        }

        // Gives a reused object the same parent and local transform as a new one.
        private static void ResetTransform(Transform t, Transform prefab, Transform? parent) {
            if (t.parent != parent) {
                t.SetParent(parent, false);
            }
            if (t is RectTransform) {
                // The order in the hierarchy is the order in a layout group and the draw order.
                t.SetAsLastSibling();
            }
            if (t is RectTransform rect && prefab is RectTransform prefabRect) {
                rect.anchorMin = prefabRect.anchorMin;
                rect.anchorMax = prefabRect.anchorMax;
                rect.pivot = prefabRect.pivot;
                rect.sizeDelta = prefabRect.sizeDelta;
                rect.anchoredPosition3D = prefabRect.anchoredPosition3D;
                rect.localRotation = prefabRect.localRotation;
            } else {
                t.SetLocalPositionAndRotation(prefab.localPosition, prefab.localRotation);
            }
            t.localScale = prefab.localScale;
        }
    }

    internal static class NeverActive {
        /// <summary>
        /// Runs the action after the destroy of an inactive owner. Unity does not call OnDestroy on an object that was
        /// never active, but the trigger of UniTask also works for it. If the owner became active, both run.
        /// </summary>
        public static void OnDestroy(MonoBehaviour owner, Action action) {
            // In edit mode, the trigger component could be saved in the scene.
            if (Application.isPlaying && !owner.gameObject.activeInHierarchy) {
                owner.GetAsyncDestroyTrigger().CancellationToken.Register(action);
            }
        }
    }

    internal static class RecyclerErrors {
        public static TRecycler NeedRecycler<TRecycler>(TRecycler? recycler, object target) where TRecycler: class {
            return recycler ?? throw new BaseFoundationException(
                $"{target.GetType().Name} has no recycler. Only the Get of a recycler component sets it, " +
                "after the Awake and OnEnable of the object. Call Recycle on the pool that made the object, or destroy it.");
        }
    }
}
