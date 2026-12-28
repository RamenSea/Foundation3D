using System.Globalization;
using NUnit.Framework;
using RamenSea.Foundation.Extensions;

namespace RamenSea.Foundation3DTests.Extensions
{
    public class StringExtensionsTests
    {
        // In German, the point separates thousands. So "1.5" could become 15, or the default value.
        [Test]
        public void ToDoubleReadsAPointInEachCulture()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.AreEqual(1.5, "1.5".ToDouble());
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
