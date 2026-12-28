using System.Globalization;
using NUnit.Framework;
using RamenSea.Foundation.Extensions;

namespace RamenSea.Foundation3DTests.Extensions
{
    public class StringExtensionsTests
    {
        [TestCase("1.5", 1.5)]
        [TestCase("1E+20", 1E+20)]
        [TestCase("1,5", 1.5)]
        public void ToDoubleReadsAPointBeforeTheCommaOfThePlayer(string text, double expected)
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                // As in German. A CultureInfo("de-DE") does not exist on a server without ICU.
                var comma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
                comma.NumberFormat.NumberDecimalSeparator = ",";
                comma.NumberFormat.NumberGroupSeparator = ".";
                CultureInfo.CurrentCulture = comma;
                Assert.AreEqual(expected, text.ToDouble());
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
