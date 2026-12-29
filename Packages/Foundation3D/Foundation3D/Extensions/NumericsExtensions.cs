using UnityEngine;
using Numerics = System.Numerics;

namespace RamenSea.Foundation3D.Extensions
{
    /// <summary>
    /// Converts between the vectors of shared code, System.Numerics, and those of Unity. The values stay the same.
    /// </summary>
    public static class NumericsExtensions
    {
        public static Vector2 ToUnity(this Numerics.Vector2 v) => new(v.X, v.Y);
        public static Vector3 ToUnity(this Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
        public static Vector4 ToUnity(this Numerics.Vector4 v) => new(v.X, v.Y, v.Z, v.W);
        public static Quaternion ToUnity(this Numerics.Quaternion q) => new(q.X, q.Y, q.Z, q.W);

        public static Numerics.Vector2 ToNumerics(this Vector2 v) => new(v.x, v.y);
        public static Numerics.Vector3 ToNumerics(this Vector3 v) => new(v.x, v.y, v.z);
        public static Numerics.Vector4 ToNumerics(this Vector4 v) => new(v.x, v.y, v.z, v.w);
        public static Numerics.Quaternion ToNumerics(this Quaternion q) => new(q.x, q.y, q.z, q.w);
    }
}
