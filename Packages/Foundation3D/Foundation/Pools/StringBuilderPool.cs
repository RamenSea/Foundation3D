using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace RamenSea.Foundation.Pools {
    public readonly struct StringBuilderScope: IDisposable {
        public readonly StringBuilder builder;
        private readonly StringBuilderPool pool;
        private readonly StrongBox<int> disposeCount;
        public StringBuilderScope(StringBuilder builder, StringBuilderPool pool = null) {
            this.builder = builder;
            this.pool = pool;
            this.disposeCount = new StrongBox<int>();
        }

        /**
         * Attempt to mimic String Builder so you can drop it in
         */
        /// <summary>
        /// </summary>
        public int Length => this.builder.Length; //break convention here to match StringBuilder's api
        public StringBuilder Append(string value) => this.builder.Append(value);
        public StringBuilder Append(object value) => this.builder.Append(value);
        public StringBuilder Append(char value) => this.builder.Append(value);
        public StringBuilder Append(int value) => this.builder.Append(value);
        public StringBuilder Append(char[] value) => this.builder.Append(value);

        public StringBuilder Insert(int index, string value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, object value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, char value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, int value) => this.builder.Insert(index, value);
        public StringBuilder Insert(int index, char[] value) => this.builder.Insert(index, value);
        
        public override string ToString() => this.builder.ToString();
        public override int GetHashCode() => this.builder.GetHashCode();

        public static StringBuilderScope operator +(StringBuilderScope scope, string str) { 
            scope.Append(str);
            return scope;
        }
        public static StringBuilderScope operator +(StringBuilderScope scope, object obj) { 
            scope.Append(obj);
            return scope;
        }
        
        /// <summary>
        /// Gives the builder back one time, also if a copy of this scope is disposed too.
        /// </summary>
        public void Dispose() {
            if (this.pool != null && Interlocked.Increment(ref this.disposeCount.Value) == 1) {
                this.pool.Recycle(this.builder);
            }
        }
        public override bool Equals(object obj) {
            if (obj is StringBuilderScope s) {
                return s.builder == this.builder;
            }
            return false;
        }
    }
    /// <summary>
    /// A string builder pool
    /// </summary>
    /// <example>
    /// using var sb = StringBuilderPool.Get();
    /// sb.Append("Some string");
    /// string s = sb.ToString();
    /// </example>
    public class StringBuilderPool {
        // In chars. Clear keeps the capacity, so a larger builder in the pool would hold its memory forever.
        private const int MAX_POOLED_CAPACITY = 1024 * 1024;
        private readonly Stack<StringBuilder> pool = new();
        public StringBuilderScope LocalGet() => new StringBuilderScope(this.LocalGetRaw(), this);
        public StringBuilder LocalGetRaw() {
            lock (this.pool) {
                if (this.pool.Count > 0) {
                    return this.pool.Pop();
                }
            }
            return new StringBuilder();
        }
        public void Recycle(StringBuilder b) {
            if (b.Capacity > MAX_POOLED_CAPACITY) {
                return;
            }
            b.Clear();
            lock (this.pool) {
                if (!this.pool.Contains(b)) {
                    this.pool.Push(b);
                }
            }
        }
        
        /**
         * The global pool
         */
        private static readonly StringBuilderPool GlobalPool = new StringBuilderPool();

        /// <summary>
        /// </summary>
        /// <example>
        /// using var sb = StringBuilderPool.Get();
        /// sb.Append("Some string");
        /// string s = sb.ToString();
        /// </example>
        /// <returns></returns>
        public static StringBuilderScope Get() => GlobalPool.LocalGet();
        public static void GlobalRecycle(StringBuilderScope s) {
            s.Dispose();
        }
        public static void GlobalRecycle(StringBuilder s) {
            GlobalPool.Recycle(s);
        }
    }
}