using System;
using System.Buffers.Binary;

namespace RamenSea.Foundation.Extensions
{
    public static class UUIDExtensions
    {
        /// <summary>
        /// Returns the next uuid in the order of the text. After the last one comes Guid.Empty.
        /// </summary>
        public static Guid Increment(this Guid guid)
        {
            Span<byte> bytes = stackalloc byte[16];
            guid.TryWriteBytes(bytes, bigEndian: true, out _);
            var number = BinaryPrimitives.ReadUInt128BigEndian(bytes);
            BinaryPrimitives.WriteUInt128BigEndian(bytes, unchecked(number + 1));
            return new Guid(bytes, bigEndian: true);
        }

        public static bool IsEmpty(this Guid uuid)
        {
            return uuid == Guid.Empty;
        }

        public static Guid CreateUuidFrom(ulong lowBytes, ulong highBytes)
        {
            Span<byte> bytes = stackalloc byte[16];
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, lowBytes);
            BinaryPrimitives.WriteUInt64LittleEndian(bytes[8..], highBytes);
            return new Guid(bytes);
        }
        public static void GetULong(this Guid uuid, out ulong lowBytes, out ulong highBytes)
        {
            Span<byte> bytes = stackalloc byte[16];
            uuid.TryWriteBytes(bytes);
            lowBytes = BinaryPrimitives.ReadUInt64LittleEndian(bytes);
            highBytes = BinaryPrimitives.ReadUInt64LittleEndian(bytes[8..]);
        }
    }
}
