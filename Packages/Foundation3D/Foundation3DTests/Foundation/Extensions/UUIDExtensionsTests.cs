using System;
using NUnit.Framework;
using RamenSea.Foundation.Extensions;

namespace RamenSea.Foundation3DTests.Extensions
{
    public class UUIDExtensionsTests
    {
        // The scenes and prefabs of games hold these two numbers, so the order of the bytes can never change.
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
    }
}
