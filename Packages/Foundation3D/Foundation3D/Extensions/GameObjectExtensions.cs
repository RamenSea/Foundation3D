#nullable enable
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace RamenSea.Foundation3D.Extensions
{
    public static class GameObjectExtensions
    {
        public static void Destroy(this Object obj)
        {
            if (!Application.isPlaying)
            {
                Object.DestroyImmediate(obj);
                return;
            }
            Object.Destroy(obj);
        }

        public static T Instantiate<T>(this T t, Transform? parent = null) where T : Object
        {
#if UNITY_EDITOR
            // InstantiatePrefab returns null for an object that is not a prefab asset, and makes the whole prefab for a
            // child of one.
            if (!Application.isPlaying && PrefabUtility.IsPartOfPrefabAsset(t))
            {
                var transform = t switch
                {
                    GameObject go => go.transform,
                    Component component => component.transform,
                    _ => null,
                };
                if (transform != null && transform.parent == null)
                {
                    return (T)PrefabUtility.InstantiatePrefab(t, parent);
                }
            }
#endif
            return Object.Instantiate(t, parent);
        }
        public static T AddGetComponent<T>(this GameObject go) where T : Component
        {
            return go.TryGetComponent(out T t) ? t : go.AddComponent<T>();
        }
    }
}
