using System.Globalization;

namespace RamenSea.Foundation.Extensions
{
    public static class StringExtensions
    {
        public static long ToLong(this string s, long defaultValue = 0)
        {
            if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v))
            {
                return v;
            }
            return long.TryParse(s, NumberStyles.Integer, CultureInfo.CurrentCulture, out v) ? v : defaultValue;
        }
        public static double ToDouble(this string s, double defaultValue = 0)
        {
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
            {
                return v;
            }
            return double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out v) ? v : defaultValue;
        }
    }
}
