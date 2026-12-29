#nullable enable
using System;
using RamenSea.Foundation.Extensions;
using UnityEngine;

namespace RamenSea.Foundation3D.Components
{
    /// <summary>
    /// A Guid that Unity can serialize. The constructor without arguments makes a random id.
    /// Based on Unity.SerializableGuid. The license is in Third Party Notices.md.
    /// </summary>
    [Serializable]
    public class SerializableUuid : ISerializationCallbackReceiver, IEquatable<SerializableUuid>
    {
        private Guid _uuid;
        [SerializeField] private ulong lowBytes;
        [SerializeField] private ulong highBytes;

        public static SerializableUuid Empty => new SerializableUuid(Guid.Empty);
        public SerializableUuid()
        {
            _uuid = Guid.NewGuid();
            lowBytes = 0;
            highBytes = 0;
        }
        public SerializableUuid(Guid uuid)
        {
            _uuid = uuid;
            lowBytes = 0;
            highBytes = 0;
        }
        public SerializableUuid(ulong lowBytes, ulong highBytes)
        {
            _uuid = UUIDExtensions.CreateUuidFrom(lowBytes, highBytes);
            this.lowBytes = lowBytes;
            this.highBytes = highBytes;
        }

        public void OnAfterDeserialize()
        {
            _uuid = UUIDExtensions.CreateUuidFrom(lowBytes, highBytes);
        }

        public void OnBeforeSerialize()
        {
            _uuid.GetULong(out lowBytes, out highBytes);
        }

        public bool Equals(SerializableUuid? other) => other is not null && _uuid.Equals(other._uuid);
        public override bool Equals(object? obj) => obj is SerializableUuid guid && _uuid.Equals(guid._uuid);

        public override int GetHashCode() => _uuid.GetHashCode();

        public override string ToString() => _uuid.ToString();

        public static bool operator ==(SerializableUuid? lft, SerializableUuid? rgt) =>
            ReferenceEquals(lft, rgt) || (lft is not null && rgt is not null && lft._uuid == rgt._uuid);

        public static bool operator !=(SerializableUuid? lft, SerializableUuid? rgt) =>
            !(lft == rgt);

        public static implicit operator SerializableUuid(Guid uuid) => new(uuid);
        public static implicit operator Guid(SerializableUuid serializable) => serializable._uuid;
    }
}
