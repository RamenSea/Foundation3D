#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.KeyStore
{
    /// <summary>
    /// Stores values in PlayerPrefs. For small amounts of data.
    /// It stores a bool or an int as an int, a float as a float, and all others as a string.
    /// </summary>
    public class KeyStoreService : IKeyStoreService
    {
        public bool defaultAutoSave { get; set; } = true;
        public string? keyPrefix { get; set; }
        public IKeyStoreJsonSerializer? jsonSerializer { get; set; }

        public string GetPrefixedKey(string key)
        {
            if (this.keyPrefix == null)
            {
                return key;
            }

            return this.keyPrefix + key;
        }

        public bool Contains(string key) => PlayerPrefs.HasKey(this.GetPrefixedKey(key));

        public bool GetBool(string key, bool defaultValue = false)
        {
            var i = this.GetInt(key, -1);

            if (i < 0 || i > 1)
            {
                return defaultValue;
            }

            return i == 1;
        }

        public int GetInt(string key, int defaultValue = 0) =>
            PlayerPrefs.GetInt(this.GetPrefixedKey(key), defaultValue);

        public float GetFloat(string key, float defaultValue = 0) =>
            PlayerPrefs.GetFloat(this.GetPrefixedKey(key), defaultValue);

        public long GetLong(string key, long defaultValue = 0)
        {
            return this.GetStoredText(key) is { } s ? s.ToLong(defaultValue) : defaultValue;
        }
        public double GetDouble(string key, double defaultValue = 0)
        {
            return this.GetStoredText(key) is { } s ? s.ToDouble(defaultValue) : defaultValue;
        }

        [return: NotNullIfNotNull(nameof(defaultValue))]
        public T? GetDeserializedObject<T>(string key, T? defaultValue = default)
        {
            if (this.jsonSerializer == null)
            {
                throw new BaseFoundationException($"Set jsonSerializer before you read {key}");
            }
            if (this.jsonSerializer.CanSerialize(typeof(T)) == false)
            {
                throw new BaseFoundationException($"Can not read {key} as {typeof(T)}, because jsonSerializer does " +
                    "not support it. Use a getter such as GetInt, or put a list, an array or an enum in a class.");
            }

            var jsonString = this.GetStoredText(key);
            if (string.IsNullOrEmpty(jsonString))
            {
                return defaultValue;
            }

            return this.jsonSerializer.Deserialize<T>(jsonString, defaultValue);
        }

        public Guid GetUuid(string key, Guid defaultValue = default)
        {
            var uuidString = this.GetStoredText(key);
            if (string.IsNullOrEmpty(uuidString))
            {
                return defaultValue;
            }
            return Guid.TryParse(uuidString, out var uuid) ? uuid : defaultValue;
        }
        private string? GetStoredText(string key)
        {
            if (!this.Contains(key))
            {
                return null;
            }
            const string wrongType = "wrong type";
            var text = PlayerPrefs.GetString(this.GetPrefixedKey(key), wrongType);
            if (text != wrongType)
            {
                return text;
            }
            Debug.LogError($"{key} holds a bool, an int or a float. Set it with the type that the getter reads, " +
                           "such as 5L for GetLong.");
            return null;
        }
        [return: NotNullIfNotNull(nameof(defaultValue))]
        public string? GetString(string key, string? defaultValue = null) =>
            this.Contains(key) ? PlayerPrefs.GetString(this.GetPrefixedKey(key), defaultValue) : defaultValue;
        public void Set(string key, object? obj) => this.Set(key, obj, this.defaultAutoSave);
        public void Set(string key, object? obj, bool autoSave)
        {
            key = this.GetPrefixedKey(key);
            if (obj == null)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else if (obj is bool b)
            {
                PlayerPrefs.SetInt(key, b ? 1 : 0);
            }
            else if (obj is int i)
            {
                PlayerPrefs.SetInt(key, i);
            }
            else if (obj is long l)
            {
                PlayerPrefs.SetString(key, l.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (obj is float f)
            {
                PlayerPrefs.SetFloat(key, f);
            }
            else if (obj is double d)
            {
                PlayerPrefs.SetString(key, d.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (obj is string s)
            {
                PlayerPrefs.SetString(key, s);
            }
            else if (obj is Guid uuid)
            {
                PlayerPrefs.SetString(key, uuid.ToString());
            }
            else if (this.jsonSerializer != null && this.jsonSerializer.CanSerialize(obj.GetType()))
            {
                PlayerPrefs.SetString(key, this.jsonSerializer.Serialize(obj));
            }
            else
            {
                throw new BaseFoundationException($"Can not store a {obj.GetType()} as {key}, because " +
                    "jsonSerializer is not set or does not support it");
            }

            if (autoSave)
            {
                this.Save();
            }
        }

        public void Remove(string key) => this.Set(key, null);
        public void Save() => PlayerPrefs.Save();

        public void DeleteAll()
        {
            PlayerPrefs.DeleteAll();
            if (this.defaultAutoSave)
            {
                this.Save();
            }
        }
    }
}
