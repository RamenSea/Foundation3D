using System;
using RamenSea.Foundation.Extensions;
using UnityEngine;

namespace RamenSea.Foundation3D.Components {
    /// <summary>
    /// A serializable UUID field
    /// Partially taken from Unity's solution in OpenXR and https://github.com/Searous/Unity.SerializableGuid
    /// </summary>
    [Serializable]
    public class SerializableUuid : ISerializationCallbackReceiver, IEquatable<SerializableUuid> {
        private Guid uuid;
        [SerializeField] private ulong lowBytes;
        [SerializeField] private ulong highBytes;

        // A new instance each time, because Unity can deserialize into the instance that a field holds.
        public static SerializableUuid Empty => new SerializableUuid(Guid.Empty);
        public SerializableUuid() {
            // The bytes stay 0. If saved data lacks this field, it loads as Empty and not as a new uuid on each load.
            this.uuid = Guid.NewGuid();
            this.lowBytes = 0;
            this.highBytes = 0;
        }
        public SerializableUuid(Guid uuid) {
            this.uuid = uuid;
            // Unity can call OnAfterDeserialize without data for this field. Then the value stays.
            uuid.GetULong(out this.lowBytes, out this.highBytes);
        }
        public SerializableUuid(ulong lowBytes, ulong highBytes) {
            this.uuid = UUIDExtensions.CreateUuidFrom(lowBytes, highBytes);
            this.lowBytes = lowBytes;
            this.highBytes = highBytes;
        }

        public void OnAfterDeserialize() {
            uuid = UUIDExtensions.CreateUuidFrom(this.lowBytes, this.highBytes);
        }

        public void OnBeforeSerialize() {
            this.uuid.GetULong(out this.lowBytes, out this.highBytes);
        }

        public bool Equals(SerializableUuid other) => other is not null && this.uuid.Equals(other.uuid);
        public override bool Equals(object obj) => obj is SerializableUuid guid && this.uuid.Equals(guid.uuid);

        public override int GetHashCode() => this.uuid.GetHashCode();

        public override string ToString() => this.uuid.ToString();

        public static bool operator ==(SerializableUuid lft, SerializableUuid rgt) =>
            ReferenceEquals(lft, rgt) || (lft is not null && rgt is not null && lft.uuid == rgt.uuid);

        public static bool operator !=(SerializableUuid lft, SerializableUuid rgt) =>
            !(lft == rgt);

        public static implicit operator SerializableUuid(Guid uuid) => new(uuid);
        public static implicit operator Guid(SerializableUuid serializable) => serializable.uuid;
    }
}