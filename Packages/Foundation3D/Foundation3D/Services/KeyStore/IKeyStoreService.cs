#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using RamenSea.Foundation.General;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.KeyStore {
    /// <summary>
    /// JSON Serializer that can work with IKeyStoreService
    /// </summary>
    public interface IKeyStoreJsonSerializer {
        public bool CanSerialize(Type t);
        public string Serialize(object obj, bool prettyPrint = false);
        [return: NotNullIfNotNull(nameof(defaultValue))]
        public T? Deserialize<T>(string json, T? defaultValue);
    }

    /// <summary>
    /// Implementation of IKeyStoreJsonSerializer that works on Unity's own JSON system
    /// </summary>
    public struct UnityJsonSerializer: IKeyStoreJsonSerializer {
        /// <summary>
        /// False for enums, arrays, collections and most types in the namespace System.
        /// </summary>
        public bool CanSerialize(Type t) {
            t = Nullable.GetUnderlyingType(t) ?? t;
            return !(t.IsEnum || t.IsArray || t == typeof(System.Numerics.BigInteger) ||
                     (t.Namespace == "System" && (t.IsClass || !t.IsGenericType)) ||
                     (t.Namespace?.StartsWith("System.Collections", StringComparison.Ordinal) ?? false));
        }
        public string Serialize(object obj, bool prettyPrint = false) {
            var json = JsonUtility.ToJson(obj, prettyPrint: prettyPrint);
            if (string.IsNullOrWhiteSpace(json.Trim('{', '}')) && HasData(obj.GetType())) {
                throw new BaseFoundationException($"JsonUtility can not write any field of {obj.GetType()}. " +
                    "It writes no properties, and only public or [SerializeField] fields of a type that Unity " +
                    "serializes, such as a class with [Serializable]. For a value that needs no saving, use " +
                    "[NonSerialized], or [field: NonSerialized] on a property.");
            }
            return json;
        }
        private static bool HasData(Type? type) {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly;
            for (; type != null && type != typeof(ScriptableObject) && type != typeof(MonoBehaviour);
                 type = type.BaseType) {
                if (Array.Exists(type.GetFields(flags), field => !field.IsDefined(typeof(NonSerializedAttribute)))) {
                    return true;
                }
            }
            return false;
        }
        [return: NotNullIfNotNull(nameof(defaultValue))]
        public T? Deserialize<T>(string json, T? defaultValue) {
            var obj = JsonUtility.FromJson(json, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
            return obj == null ? defaultValue : (T) obj;
        }
    }
    /// <summary>
    /// An interface for a key store service. Keeping this class generic will allow for different key store solutions
    /// to be used at different stages of development or the life cycle of your product.
    ///
    /// Supported primitives for the KeyStoreService implementation is:
    /// - bool - stored as an int
    /// - int - stored as an int
    /// - long - stored as a string
    /// - float - stored as an float
    /// - double - stored as a string
    /// - Guid (UUID, int128) - stored as a string
    /// - string - stored as a string
    ///
    /// </summary>
    public interface IKeyStoreService {
        /// <summary>
        /// Whether Set without autoSave, Remove and DeleteAll write the values to disk at once.
        /// </summary>
        public bool defaultAutoSave { get; set; }
        /// <summary>
        /// Used as a prefix for each key. This is useful if you want to support multi-users in your game.
        /// For example User-A and User-B both play your game and each have their own accounts.
        /// You can simple set the "keyPrefix" to be "user_a" and it will prepend each key used with "user_a".
        /// </summary>
        public string? keyPrefix { get; set; }
        public IKeyStoreJsonSerializer? jsonSerializer { get; set; }
        
        /// <summary>
        /// Returns a properly prefixed key
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public string GetPrefixedKey(string key);
        
        /// <summary>
        /// Checks whether or not a key is present
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool Contains(string key);
        /// <summary>
        /// Stores obj, or removes the key if obj is null.
        /// The type of obj selects the storage, so it must match the getter: use 1f for GetFloat and 5L for GetLong.
        /// Accepts the primitives in the summary of IKeyStoreService, and the types that jsonSerializer accepts. Throws
        /// for others, and keeps the old value. UnityJsonSerializer writes only what JsonUtility can write. Other
        /// fields are lost with no error, also in nested objects. Set throws only if JsonUtility writes no field of an
        /// object that has some.
        /// </summary>
        public void Set(string key, object? obj, bool autoSave);
        public void Set(string key, object? obj);
        
        // Primitives
        public bool GetBool(string key, bool defaultValue = false);
        
        public int GetInt(string key, int defaultValue = 0);
        public long GetLong(string key, long defaultValue = 0);
        public float GetFloat(string key, float defaultValue = 0);
        public double GetDouble(string key, double defaultValue = 0);
        
        /// <summary>
        /// Throws if jsonSerializer is not set, or does not support T.
        /// With UnityJsonSerializer, T can not be a ScriptableObject or MonoBehaviour, although Set accepts them. Read
        /// those with GetString and JsonUtility.FromJsonOverwrite.
        /// </summary>
        [return: NotNullIfNotNull(nameof(defaultValue))]
        public T? GetDeserializedObject<T>(string key, T? defaultValue = default);
        
        public Guid GetUuid(string key, Guid defaultValue = default);

        [return: NotNullIfNotNull(nameof(defaultValue))]
        public string? GetString(string key, string? defaultValue = null);

        public void Remove(string key);
        public void Save();
        /// <summary>
        /// Deletes every PlayerPrefs entry, regardless of keyPrefix.
        /// </summary>
        public void DeleteAll();
    }
}