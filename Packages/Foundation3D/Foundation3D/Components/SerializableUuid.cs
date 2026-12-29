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
            this._uuid = Guid.NewGuid();
            this.lowBytes = 0;
            this.highBytes = 0;
        }
        public SerializableUuid(Guid uuid)
        {
            this._uuid = uuid;
            this.lowBytes = 0;
            this.highBytes = 0;
        }
        public SerializableUuid(ulong lowBytes, ulong highBytes)
        {
            this._uuid = UUIDExtensions.CreateUuidFrom(lowBytes, highBytes);
            this.lowBytes = lowBytes;
            this.highBytes = highBytes;
        }

        public void OnAfterDeserialize()
        {
            _uuid = UUIDExtensions.CreateUuidFrom(this.lowBytes, this.highBytes);
        }

        public void OnBeforeSerialize()
        {
            this._uuid.GetULong(out this.lowBytes, out this.highBytes);
        }

        public bool Equals(SerializableUuid? other) => other is not null && this._uuid.Equals(other._uuid);
        public override bool Equals(object? obj) => obj is SerializableUuid guid && this._uuid.Equals(guid._uuid);

        public override int GetHashCode() => this._uuid.GetHashCode();

        public override string ToString() => this._uuid.ToString();

        public static bool operator ==(SerializableUuid? lft, SerializableUuid? rgt) =>
            ReferenceEquals(lft, rgt) || (lft is not null && rgt is not null && lft._uuid == rgt._uuid);

        public static bool operator !=(SerializableUuid? lft, SerializableUuid? rgt) =>
            !(lft == rgt);

        public static implicit operator SerializableUuid(Guid uuid) => new(uuid);
        public static implicit operator Guid(SerializableUuid serializable) => serializable._uuid;
    }
}
