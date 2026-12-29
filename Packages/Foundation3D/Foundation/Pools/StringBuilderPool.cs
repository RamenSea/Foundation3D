#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace RamenSea.Foundation.Pools
{
    /// <summary>
    /// A builder from a pool, with some members of StringBuilder. Dispose gives it back.
    /// </summary>
    public readonly struct StringBuilderScope : IDisposable
    {
        public readonly StringBuilder builder;
        private readonly StringBuilderPool? _pool;
        private readonly StrongBox<int>? _lease;
        private readonly int _leaseVersion;
        public StringBuilderScope(StringBuilder builder, StringBuilderPool? pool = null)
        {
            this.builder = builder;
            _pool = pool;
            _lease = pool?.StartLease();
            _leaseVersion = _lease?.Value ?? 0;
        }

        public int Length => builder.Length;
        public StringBuilder Append(string? value) => builder.Append(value);
        public StringBuilder Append(object? value) => builder.Append(value);
        public StringBuilder Append(char value) => builder.Append(value);
        public StringBuilder Append(int value) => builder.Append(value);
        public StringBuilder Append(char[]? value) => builder.Append(value);

        public StringBuilder Insert(int index, string? value) => builder.Insert(index, value);
        public StringBuilder Insert(int index, object? value) => builder.Insert(index, value);
        public StringBuilder Insert(int index, char value) => builder.Insert(index, value);
        public StringBuilder Insert(int index, int value) => builder.Insert(index, value);
        public StringBuilder Insert(int index, char[]? value) => builder.Insert(index, value);

        public override string ToString() => builder.ToString();
        public override int GetHashCode() => builder.GetHashCode();

        public static StringBuilderScope operator +(StringBuilderScope scope, string? str)
        {
            scope.Append(str);
            return scope;
        }
        public static StringBuilderScope operator +(StringBuilderScope scope, object? obj)
        {
            scope.Append(obj);
            return scope;
        }

        /// <summary>
        /// Gives the builder back one time, also if a copy of this scope is disposed too.
        /// </summary>
        public void Dispose()
        {
            if (_pool != null && _lease != null && _pool.TryEndLease(_lease, _leaseVersion))
            {
                _pool.Recycle(builder);
            }
        }
        public override bool Equals(object? obj)
        {
            if (obj is StringBuilderScope s)
            {
                return s.builder == builder;
            }
            return false;
        }
    }
    /// <example>
    /// using var sb = StringBuilderPool.Get();
    /// sb.Append("Some string");
    /// string s = sb.ToString();
    /// </example>
    public class StringBuilderPool
    {
        private const int MAX_POOLED_CHARS = 1024 * 1024;
        private readonly Stack<StringBuilder> _pool = new();
        private readonly Stack<StrongBox<int>> _leases = new();
        public StringBuilderScope LocalGet() => new StringBuilderScope(LocalGetRaw(), this);
        public StringBuilder LocalGetRaw()
        {
            lock (_pool)
            {
                if (_pool.Count > 0)
                {
                    return _pool.Pop();
                }
            }
            return new StringBuilder();
        }
        public void Recycle(StringBuilder b)
        {
            if (b.Capacity > MAX_POOLED_CHARS)
            {
                return;
            }
            b.Clear();
            lock (_pool)
            {
                if (!_pool.Contains(b))
                {
                    _pool.Push(b);
                }
            }
        }
        /// <summary>
        /// Returns a counter that only one open scope uses. Its value is the version of the lease.
        /// </summary>
        internal StrongBox<int> StartLease()
        {
            lock (_leases)
            {
                return _leases.Count > 0 ? _leases.Pop() : new StrongBox<int>();
            }
        }
        /// <summary>
        /// Returns true only for the first call with this version.
        /// </summary>
        internal bool TryEndLease(StrongBox<int> lease, int version)
        {
            lock (_leases)
            {
                if (lease.Value != version)
                {
                    return false;
                }
                lease.Value++;
                _leases.Push(lease);
                return true;
            }
        }

        private static readonly StringBuilderPool s_globalPool = new StringBuilderPool();

        public static StringBuilderScope Get() => s_globalPool.LocalGet();
        public static void GlobalRecycle(StringBuilderScope s)
        {
            s.Dispose();
        }
        public static void GlobalRecycle(StringBuilder s)
        {
            s_globalPool.Recycle(s);
        }
    }
}
