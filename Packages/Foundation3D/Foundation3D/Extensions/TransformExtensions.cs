using UnityEngine;

namespace RamenSea.Foundation3D.Extensions
{
    public static class TransformExtensions
    {
        /// <summary>
        /// Looks in the opposite direction of the target.
        /// </summary>
        public static void LookAway(this Transform t, Transform lookAwayTransform)
        {
            t.LookAway(lookAwayTransform.position);
        }
        public static void LookAway(this Transform t, Vector3 position)
        {
            t.rotation = Quaternion.LookRotation(t.position - position);
        }
        public static void SetPositionAndRotation(this Transform t, Transform copy)
        {
            t.SetPositionAndRotation(copy.position, copy.rotation);
        }
        public static void SetLocalPositionAndRotation(this Transform t, Transform copy)
        {
            t.SetLocalPositionAndRotation(copy.localPosition, copy.localRotation);
        }
    }
}
