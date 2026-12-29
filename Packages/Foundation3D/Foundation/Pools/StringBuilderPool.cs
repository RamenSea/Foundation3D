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
            this._pool = pool;
            this._lease = pool?.StartLease();
            this._leaseVersion = this._lease?.Value ?? 0;
        }

        public int Length => this.builder.Length;
        public StringBuilder Append(string? value) => this.builder.Append(value);
        public StringBuilder Append(object? value) => this.builder.Append(value);
        public StringBuilder Append(char value) => this.builder.Append(value);
        public StringBuilder Append(int value) => this.builder.Append(value);
        public StringBuilder Append(char[]? value) => this.builder.Append(value);

        public StringBuilder Insert(int index, string? value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, object? value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, char value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, int value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, char[]? value) => this.builder.Insert(index, value);

        public override string ToString() => this.builder.ToString();
        public override int GetHashCode() => this.builder.GetHashCode();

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
            if (this._pool != null && this._lease != null && this._pool.TryEndLease(this._lease, this._leaseVersion))
            {
                this._pool.Recycle(this.builder);
            }
        }
        public override bool Equals(object? obj)
        {
            if (obj is StringBuilderScope s)
            {
                return s.builder == this.builder;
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
        public StringBuilderScope LocalGet() => new StringBuilderScope(this.LocalGetRaw(), this);
        public StringBuilder LocalGetRaw()
        {
            lock (this._pool)
            {
                if (this._pool.Count > 0)
                {
                    return this._pool.Pop();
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
            lock (this._pool)
            {
                if (!this._pool.Contains(b))
                {
                    this._pool.Push(b);
                }
            }
        }
        /// <summary>
        /// Returns a counter that only one open scope uses. Its value is the version of the lease.
        /// </summary>
        internal StrongBox<int> StartLease()
        {
            lock (this._leases)
            {
                return this._leases.Count > 0 ? this._leases.Pop() : new StrongBox<int>();
            }
        }
        /// <summary>
        /// Returns true only for the first call with this version.
        /// </summary>
        internal bool TryEndLease(StrongBox<int> lease, int version)
        {
            lock (this._leases)
            {
                if (lease.Value != version)
                {
                    return false;
                }
                lease.Value++;
                this._leases.Push(lease);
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
