#nullable enable
using UnityEngine;

namespace RamenSea.Foundation3D.Utility
{
    public static class UnityUtility
    {
        /// <summary>
        /// True for a null reference, and false for a destroyed object.
        /// In the Editor outside play mode, it also returns true for a destroyed object, because Unity can give an
        /// unassigned field a placeholder object that is not a true null.
        /// </summary>
        public static bool ObjectIsTrueNull(Object? unityObject)
        {
#if UNITY_EDITOR
            if (IsEditor() && unityObject == null)
            {
                return true;
            }
#endif
            if (ReferenceEquals(unityObject, null))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// True in the Editor outside play mode. False in a build.
        /// </summary>
        public static bool IsEditor()
        {
#if UNITY_EDITOR
            return Application.isPlaying == false;
#else
            return false;
#endif
        }

        /// <summary>
        /// True in the play mode of the Editor. False in a build.
        /// </summary>
        public static bool IsPlayMode()
        {
#if UNITY_EDITOR
            return Application.isPlaying;
#else
            return false;
#endif
        }
    }
}
