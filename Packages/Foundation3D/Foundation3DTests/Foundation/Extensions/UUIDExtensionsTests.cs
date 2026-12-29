using System;
using NUnit.Framework;
using RamenSea.Foundation.Extensions;

namespace RamenSea.Foundation3DTests.Extensions
{
    public class UUIDExtensionsTests
    {
        [Test]
        public void TheSavedNumbersOfAUuidDoNotChange()
        {
            var uuid = new Guid("00112233-4455-6677-8899-aabbccddeeff");
            const ulong SavedLow = 0x6677445500112233;
            const ulong SavedHigh = 0xffeeddccbbaa9988;

            uuid.GetULong(out ulong low, out ulong high);
            Assert.AreEqual(SavedLow, low);
            Assert.AreEqual(SavedHigh, high);
            Assert.AreEqual(uuid, UUIDExtensions.CreateUuidFrom(SavedLow, SavedHigh));
        }

        [TestCase("00000000-0000-0000-0000-000000000000", "00000000-0000-0000-0000-000000000001")]
        [TestCase("00112233-4455-6677-8899-aabbccddeeff", "00112233-4455-6677-8899-aabbccddef00")]
        [TestCase("00112233-4455-6677-ffff-ffffffffffff", "00112233-4455-6678-0000-000000000000")]
        [TestCase("00112233-44ff-ffff-ffff-ffffffffffff", "00112233-4500-0000-0000-000000000000")]
        [TestCase("001122ff-ffff-ffff-ffff-ffffffffffff", "00112300-0000-0000-0000-000000000000")]
        [TestCase("ffffffff-ffff-ffff-ffff-ffffffffffff", "00000000-0000-0000-0000-000000000000")]
        public void IncrementGivesTheNextUuidInTheOrderOfTheText(string uuid, string next)
        {
            Assert.AreEqual(new Guid(next), new Guid(uuid).Increment());
        }
    }
}
