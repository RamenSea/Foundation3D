#nullable enable
using RamenSea.Foundation3D.Utility;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace RamenSea.Foundation3D.Extensions {
    public static class GameObjectExtensions {
        public static void Destroy(this Object obj) {
#if UNITY_EDITOR
            if (UnityUtility.IsPlayMode() == false) {
                Object.DestroyImmediate(obj);
                return;
            }
#endif
            Object.Destroy(obj);
        }

        public static T Instantiate<T>(this T t, Transform? parent = null) where T : Object {
#if UNITY_EDITOR
            // InstantiatePrefab returns null for an object that is not a prefab asset, and makes the whole prefab for a
            // child of one.
            if (UnityUtility.IsPlayMode() == false && PrefabUtility.IsPartOfPrefabAsset(t)) {
                var transform = t is GameObject go ? go.transform : (t as Component)?.transform;
                if (transform != null && transform.parent == null) {
                    return (T)PrefabUtility.InstantiatePrefab(t, parent);
                }
            }
#endif
            return Object.Instantiate(t, parent);
        }
        public static T AddGetComponent<T>(this GameObject go) where T : Component {
            T t = go.GetComponent<T>();
            if (t != null) {
                return t;
            }

            return go.AddComponent<T>();
        }
    }
}