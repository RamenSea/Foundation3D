using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;
using UnityEngine;

namespace RamenSea.Foundation3D.Extensions
{
    public static class Vector2Extensions
    {
        /// <summary>The angle is clockwise from up (+Y).</summary>
        public static Vector2 RadianToDirection(this float radian)
        {
            return new Vector2(Mathf.Sin(radian), Mathf.Cos(radian));
        }

        /// <summary>The angle is clockwise from up (+Y).</summary>
        public static Vector2 DegreeToDirection(this float degree)
        {
            return (degree * Mathf.Deg2Rad).RadianToDirection();
        }

        public static Vector2 Multiply(this Vector2 vec2, Vector2 target) =>
            new Vector2(vec2.x * target.x, vec2.y * target.y);
        public static Vector2 Divide(this Vector2 vec2, Vector2 target) =>
            new Vector2(vec2.x / target.x, vec2.y / target.y);
        public static Vector2 Abs(this Vector2 vector2)
        {
            return new Vector2(vector2.x.Abs(), vector2.y.Abs());
        }
        public static Vector3 ToVector3(this Vector2 vector2, float z = 0f)
        {
            return new Vector3(vector2.x, vector2.y, z);
        }
        public static float AspectRatio(this Vector2 vector2)
        {
            return vector2.x / vector2.y;
        }

        public static float AspectRatio(this Vector2Int vector2)
        {
            return vector2.x / (float)vector2.y;
        }

        public static bool HasNaN(this Vector2 v)
        {
            return float.IsNaN(v.x) || float.IsNaN(v.y);
        }

        /// <summary>
        /// The factor that scales the size to the container. It is 1 for Fill, which has a factor for each axis.
        /// Use ScaleTo there.
        /// </summary>
        public static float ScaleAspect(this Vector2 vec, Vector2 container, ScalingMode scaleMode)
        {
            switch (scaleMode)
            {
                case ScalingMode.None:
                    return 1f;
                case ScalingMode.AspectFill:
                    return vec.AspectFill(container);
                case ScalingMode.AspectFit:
                    return vec.AspectFit(container);
            }

            return 1f;
        }

        public static Vector2 ScaleTo(this Vector2 vec, Vector2 container, ScalingMode scaleMode)
        {
            return scaleMode == ScalingMode.Fill ? container : vec * vec.ScaleAspect(container, scaleMode);
        }

        /// <summary>The largest factor with which the size fits in the container.</summary>
        public static float AspectFit(this Vector2 vector2, Vector2 container)
        {
            if (container.x / container.y > vector2.x / vector2.y)
            {
                return container.y / vector2.y;
            }

            return container.x / vector2.x;
        }

        /// <summary>The smallest factor with which the size covers the container.</summary>
        public static float AspectFill(this Vector2 vector2, Vector2 container)
        {
            if (container.x / container.y > vector2.x / vector2.y)
            {
                return container.x / vector2.x;
            }

            return container.y / vector2.y;
        }

        /// <summary>The angle clockwise from up (+Y), from 0 to a full turn. In degrees by default.</summary>
        public static float Angle(this Vector2 vector2, bool inRadian = false)
        {
            if (inRadian)
            {
                return vector2.AngleRadian();
            }
            return vector2.AngleDegree();
        }
        /// <summary>The angle clockwise from up (+Y), from 0 to 2 PI.</summary>
        public static float AngleRadian(this Vector2 vector2)
        {
            var angle = Mathf.Atan2(vector2.x, vector2.y);
            return angle < 0f ? angle + Mathf.PI * 2f : angle;
        }
        /// <summary>The angle clockwise from up (+Y), from 0 to 360.</summary>
        public static float AngleDegree(this Vector2 vector2)
        {
            var angle = Mathf.Atan2(vector2.x, vector2.y) * Mathf.Rad2Deg;
            return angle < 0f ? angle + 360f : angle;
        }
        /// <summary>Turns counter-clockwise, opposite to AngleRadian. Use -radian to turn clockwise.</summary>
        public static Vector2 Rotate(this Vector2 vector2, float radian)
        {
            return new Vector2(
                vector2.x * Mathf.Cos(radian) - vector2.y * Mathf.Sin(radian),
                vector2.x * Mathf.Sin(radian) + vector2.y * Mathf.Cos(radian)
                );
        }

        public static Vector2 Direction(this Vector2 vec2, Vector2 target)
        {
            return (target - vec2).normalized;
        }

        public static float Distance(this Vector2 vec2, Vector2 target)
        {
            return Vector2.Distance(vec2, target);
        }
    }
}
