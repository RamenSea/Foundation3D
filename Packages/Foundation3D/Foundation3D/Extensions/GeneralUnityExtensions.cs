using UnityEngine;

namespace RamenSea.Foundation3D.Extensions
{
    public static class GeneralUnityExtensions
    {
        public static void CopyToClipboard(this string s)
        {
            GUIUtility.systemCopyBuffer = s;
        }
    }
}
