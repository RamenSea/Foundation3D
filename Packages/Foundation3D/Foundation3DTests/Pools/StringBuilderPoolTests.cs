using System;
using System.Text;
using NUnit.Framework;
using RamenSea.Foundation.Pools;

namespace RamenSea.Foundation3DTests.Pools {
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    public class StringBuilderPoolTests {
        [Test]
        public void ReusesABuilderButNotAVeryLargeOne() {
            var pool = new StringBuilderPool();
            var small = pool.LocalGetRaw();
            small.Append("text");
            pool.Recycle(small);
            var reused = pool.LocalGetRaw();
            Assert.AreSame(small, reused);
            Assert.AreEqual(0, reused.Length);

            reused.Append('a', 2 * 1024 * 1024);
            pool.Recycle(reused);
            Assert.AreNotSame(reused, pool.LocalGetRaw());
        }
        [Test]
        public void SecondDisposeDoesNotTakeTheBuilderOfTheNextOwner() {
            var pool = new StringBuilderPool();
            var first = pool.LocalGet();
            var copy = first;
            first.Dispose();
            using var second = pool.LocalGet();
            Assert.AreSame(first.builder, second.builder);
            second.Append("text");
            copy.Dispose();
            using var third = pool.LocalGet();
            Assert.AreNotSame(second.builder, third.builder);
            Assert.AreEqual("text", second.ToString());
        }
        [Test]
        public void DisposeWithoutAPoolKeepsTheText() {
            var scope = new StringBuilderScope(new StringBuilder("text"));
            scope.Dispose();
            Assert.AreEqual("text", scope.ToString());
            default(StringBuilderScope).Dispose();
        }
        [Test]
        public void UseOfAWarmPoolMakesNoGarbage() {
            var pool = new StringBuilderPool();
            UseScopes(pool);
            var before = GC.GetAllocatedBytesForCurrentThread();
            UseScopes(pool);
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
        }
        private static void UseScopes(StringBuilderPool pool) {
            for (var i = 0; i < 1000; i++) {
                using var outer = pool.LocalGet();
                using var inner = pool.LocalGet();
                outer.Append('a');
                inner.Append('b');
                var raw = pool.LocalGetRaw();
                raw.Append('c');
                pool.Recycle(raw);
            }
        }
        [Test]
        public void SecondRecycleDoesNotGiveOneBuilderToTwoOwners() {
            var pool = new StringBuilderPool();
            var builder = pool.LocalGetRaw();
            pool.Recycle(builder);
            pool.Recycle(builder);
            Assert.AreNotSame(pool.LocalGetRaw(), pool.LocalGetRaw());
        }
        [Test]
        public void ScopeWritesCharsAndNumbersAsStringBuilderDoes() {
            using var scope = new StringBuilderPool().LocalGet();
            scope.Append(new[] { 'a', 'b' });
            scope.Append('c');
            scope.Append(5);
            scope.Insert(0, new[] { 'x', 'y' });
            scope.Insert(0, 'z');
            scope.Insert(0, 7);
            Assert.AreEqual("7zxyabc5", scope.ToString());
        }
    }
}
