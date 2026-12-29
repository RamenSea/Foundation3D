#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;

namespace RamenSea.Foundation3DTests.Contexts
{
    public class BaseContextTests
    {
        private interface IHasLog
        {
            public List<string> log { get; }
        }
        private class Service : ITickable, IFixedTickable, ILateTickable, IDisposable
        {
            private readonly string _name;
            private readonly List<string> _log;
            public Service(string name, List<string> log)
            {
                this._name = name;
                this._log = log;
            }
            public void Tick(float deltaTime) => this._log.Add($"tick {this._name}");
            public void FixedTick(float deltaTime) => this._log.Add($"fixed {this._name}");
            public void LateTick(float deltaTime) => this._log.Add($"late {this._name}");
            public void Dispose() => this._log.Add($"dispose {this._name}");
        }
        private class GameContext : BaseContext, IHasLog
        {
            public List<string> log { get; } = new();
            public GameContext()
            {
                this.Own(new Service("a", this.log));
                this.Own(new Service("b", this.log));
            }
        }
        private class MatchContext : BaseContext
        {
            public GameContext game { get; }
            public MatchContext(GameContext game, string name = "match") : base(game)
            {
                this.game = game;
                this.Own(new Service(name, game.log));
            }
        }
        // The pattern in the package README for a constructor that can throw.
        private class FailingContext : BaseContext
        {
            public FailingContext(GameContext game) : base(game)
            {
                try
                {
                    this.Own(new Service("failing", game.log));
                    throw new InvalidOperationException("bad");
                }
                catch
                {
                    this.Dispose();
                    throw;
                }
            }
        }
        private class ActionContext : BaseContext
        {
            private class OnDispose : IDisposable
            {
                private readonly Action _action;
                public OnDispose(Action action)
                {
                    this._action = action;
                }
                public void Dispose() => this._action();
            }
            public ActionContext(BaseContext? parent = null, params Action[] actions) : base(parent)
            {
                foreach (var action in actions)
                {
                    this.Own(new OnDispose(action));
                }
            }
            public void OwnLate(object service) => this.Own(service);
        }
        private class Target<T> : IInject<T> where T : class
        {
            public T? context;
            public int count;
            public void Inject(T context)
            {
                this.context = context;
                this.count++;
            }
        }
        private class TwoContexts : IInject<MatchContext>, IInject<GameContext>
        {
            public MatchContext? match;
            public GameContext? game;
            public void Inject(MatchContext context) => this.match = context;
            public void Inject(GameContext context) => this.game = context;
        }
        private class NoContext : IInjectable { }
        private class GroupContext : BaseContext
        {
            public GroupContext(BaseContext parent, List<string> log) : base(parent)
            {
                this.Own(new Service("group", log));
            }
        }
        private class OtherGroupContext : GroupContext
        {
            public OtherGroupContext(BaseContext parent, List<string> log) : base(parent, log) { }
        }
        private class GroupedContext : BaseContext
        {
            public List<string> log { get; } = new();
            public GroupContext group { get; }
            public GroupedContext(BaseContext? parent = null) : base(parent)
            {
                this.Own(new Service("before", this.log));
                this.group = this.Own(new GroupContext(this, this.log));
                this.Own(new Service("after", this.log));
            }
            public GroupContext AddGroup() => this.Own(new GroupContext(this, this.log));
            public void AddOtherGroup() => this.Own(new OtherGroupContext(this, this.log));
        }

        [Test]
        public void InjectsFromItself()
        {
            var match = new MatchContext(new GameContext());
            var target = new Target<MatchContext>();
            match.Inject(target);
            Assert.AreSame(match, target.context);
            Assert.AreEqual(1, target.count);
        }
        [Test]
        public void InjectsFromParent()
        {
            var game = new GameContext();
            var target = new Target<GameContext>();
            new MatchContext(game).Inject(target);
            Assert.AreSame(game, target.context);
        }
        [Test]
        public void InjectsByInterface()
        {
            var game = new GameContext();
            var target = new Target<IHasLog>();
            new MatchContext(game).Inject(target);
            Assert.AreSame(game, target.context);
        }
        [Test]
        public void InjectsEachContextOfOneTarget()
        {
            var game = new GameContext();
            var match = new MatchContext(game);
            var target = new TwoContexts();
            match.Inject(target);
            Assert.AreSame(match, target.match);
            Assert.AreSame(game, target.game);
        }
        [Test]
        public void ThrowsWhenTargetHasNoContext()
        {
            Assert.Throws<InvalidOperationException>(() => new GameContext().Inject(new NoContext()));
        }
        [Test]
        public void ThrowsWhenNoContextFits()
        {
            Assert.Throws<InvalidOperationException>(() => new GameContext().Inject(new Target<MatchContext>()));
        }
        [Test]
        public void TicksInOrder()
        {
            var game = new GameContext();
            game.FixedTick(0.02f);
            game.Tick(0.1f);
            game.LateTick(0.1f);
            CollectionAssert.AreEqual(
                new[] { "fixed a", "fixed b", "tick a", "tick b", "late a", "late b" }, game.log);
        }
        [Test]
        public void DisposesInReverseOrderOnce()
        {
            var game = new GameContext();
            game.Dispose();
            game.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void DisposesChildrenFirst()
        {
            var game = new GameContext();
            var match1 = new MatchContext(game, "match1");
            var match2 = new MatchContext(game, "match2");
            game.Dispose();
            match1.Dispose();
            match2.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose match2", "dispose match1", "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void ChildDisposeKeepsParent()
        {
            var game = new GameContext();
            new MatchContext(game, "match1").Dispose();
            var match2 = new MatchContext(game, "match2");
            CollectionAssert.AreEqual(new[] { "dispose match1" }, game.log);
            match2.Tick(0.1f);
            Assert.AreEqual("tick match2", game.log[^1]);
        }
        [Test]
        public void ParentSpansChildContexts()
        {
            var game = new GameContext();
            var match = new MatchContext(game);
            for (var i = 0; i < 2; i++)
            {
                var level = new ActionContext(match);
                var target = new TwoContexts();
                level.Inject(target);
                Assert.AreSame(match, target.match);
                level.Dispose();
            }
            Assert.IsEmpty(game.log);
            game.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose match", "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void DisposedContextCannotBeParent()
        {
            var game = new GameContext();
            game.Dispose();
            Assert.Throws<ObjectDisposedException>(() => new MatchContext(game));
        }
        [Test]
        public void DisposeContinuesAfterErrors()
        {
            var game = new GameContext();
            new MatchContext(game, "match");
            var bad = new ActionContext(game, () => game.log.Add("dispose first"), () => throw new Exception("bad"));
            var error = Assert.Throws<AggregateException>(() => game.Dispose());
            Assert.AreEqual("bad", error!.Flatten().InnerException!.Message);
            CollectionAssert.AreEqual(
                new[] { "dispose first", "dispose match", "dispose b", "dispose a" }, game.log);
            bad.Dispose();
        }
        [Test, Timeout(10000)]
        public void ParentDisposesAfterChildError()
        {
            var game = new GameContext();
            var bad = new ActionContext(game, () => throw new Exception("bad"));
            Assert.Throws<AggregateException>(() => bad.Dispose());
            game.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose b", "dispose a" }, game.log);
        }
        [Test, Timeout(10000)]
        public void ChildServiceCanDisposeParent()
        {
            var game = new GameContext();
            var child = new ActionContext(game, () => game.Dispose());
            child.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void ThrowsAfterDispose()
        {
            var context = new ActionContext();
            context.Dispose();
            Assert.Throws<ObjectDisposedException>(() => context.OwnLate(new object()));
            Assert.Throws<ObjectDisposedException>(() => context.Inject(new Target<ActionContext>()));
        }
        [Test]
        public void ConstructorCanDisposeItsServicesAfterAnError()
        {
            var game = new GameContext();
            Assert.Throws<InvalidOperationException>(() => new FailingContext(game));
            CollectionAssert.AreEqual(new[] { "dispose failing" }, game.log);
            game.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose failing", "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void GroupTicksInOrder()
        {
            var match = new GroupedContext();
            match.FixedTick(0.02f);
            match.Tick(0.1f);
            match.LateTick(0.1f);
            CollectionAssert.AreEqual(new[] {
                "fixed before", "fixed group", "fixed after", "tick before", "tick group", "tick after",
                "late before", "late group", "late after",
            }, match.log);
        }
        [Test]
        public void GroupIsDisposedInOrderAndAfterOtherChildren()
        {
            var match = new GroupedContext();
            new ActionContext(match, () => match.log.Add("dispose level"));
            match.Dispose();
            CollectionAssert.AreEqual(
                new[] { "dispose level", "dispose after", "dispose group", "dispose before" }, match.log);
        }
        [Test]
        public void InjectsFromGroup()
        {
            var match = new GroupedContext();
            var target = new Target<GroupContext>();
            match.Inject(target);
            Assert.AreSame(match.group, target.context);
        }
        [Test]
        public void InjectsFromGroupOfParent()
        {
            var match = new GroupedContext();
            var target = new Target<GroupContext>();
            new ActionContext(match).Inject(target);
            Assert.AreSame(match.group, target.context);
        }
        [Test]
        public void InjectsFromNestedGroup()
        {
            var root = new ActionContext();
            var match = new GroupedContext(root);
            root.OwnLate(match);
            var target = new Target<GroupContext>();
            root.Inject(target);
            Assert.AreSame(match.group, target.context);
        }
        [Test]
        public void GroupInjectsFromItsParent()
        {
            var match = new GroupedContext();
            var target = new Target<GroupedContext>();
            match.group.Inject(target);
            Assert.AreSame(match, target.context);
        }
        [Test]
        public void NearestContextWinsOverGroupOfParent()
        {
            var match = new GroupedContext();
            match.AddOtherGroup();
            var target = new Target<GroupContext>();
            match.group.Inject(target);
            Assert.AreSame(match.group, target.context);
        }
        [Test]
        public void ThrowsWhenTwoGroupsFit()
        {
            var match = new GroupedContext();
            match.AddOtherGroup();
            var error = Assert.Throws<InvalidOperationException>(() => match.Inject(new Target<GroupContext>()));
            StringAssert.Contains("more than one group", error!.Message);
            match.Inject(new Target<OtherGroupContext>());
        }
        [Test]
        public void OwnRejectsContextOfOtherParent()
        {
            var match = new GroupedContext();
            var other = new ActionContext(match);
            Assert.Throws<InvalidOperationException>(() => other.OwnLate(new ActionContext(match)));
        }
        [Test]
        public void DoesNotInjectChildThatIsNotOwned()
        {
            var game = new GameContext();
            new MatchContext(game);
            Assert.Throws<InvalidOperationException>(() => game.Inject(new Target<MatchContext>()));
        }
        [Test]
        public void NewGroupReplacesDisposedGroup()
        {
            var match = new GroupedContext();
            match.group.Dispose();
            Assert.Throws<InvalidOperationException>(() => match.Inject(new Target<GroupContext>()));
            var group = match.AddGroup();
            var target = new Target<GroupContext>();
            match.Inject(target);
            Assert.AreSame(group, target.context);
        }
        private class GroupTick : ITickable
        {
            private readonly Action _action;
            public GroupTick(Action action)
            {
                this._action = action;
            }
            public void Tick(float deltaTime) => this._action();
        }
        [Test]
        public void ServiceThatDisposesAGroupInTickSkipsNoOther()
        {
            var context = new ActionContext();
            var log = new List<string>();
            var group = new GroupContext(context, log);
            context.OwnLate(group);
            context.OwnLate(new GroupTick(group.Dispose));
            context.OwnLate(new Service("last", log));
            context.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { "tick group", "dispose group", "tick last" }, log);
        }
        [Test]
        public void GroupDisposedAfterANestedTickSkipsNoOther()
        {
            var context = new ActionContext();
            var log = new List<string>();
            var group = new GroupContext(context, log);
            context.OwnLate(group);
            context.OwnLate(new GroupTick(() =>
            {
                context.LateTick(0.1f);
                group.Dispose();
            }));
            context.OwnLate(new Service("last", log));
            context.Tick(0.1f);
            CollectionAssert.AreEqual(
                new[] { "tick group", "late group", "late last", "dispose group", "tick last" }, log);
        }
        [Test]
        public void ServiceThatIsAddedInATickAlsoTicks()
        {
            var context = new ActionContext();
            var log = new List<string>();
            context.OwnLate(new GroupTick(() => context.OwnLate(new Service("new", log))));
            context.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { "tick new" }, log);
        }
        [Test]
        public void ServiceThatDisposesAnEarlierGroupIsDisposedOnce()
        {
            var log = new List<string>();
            var context = new ActionContext();
            var group = new GroupContext(context, log);
            context.OwnLate(group);
            context.OwnLate(new ActionContext(context, () => log.Add("dispose middle"), group.Dispose));
            context.OwnLate(new Service("last", log));
            context.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose last", "dispose group", "dispose middle" }, log);
        }
        [Test]
        public void ContextReleasesADisposedGroupAndChild()
        {
            var context = new ActionContext();
            var references = AddAndDispose(context);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assert.AreEqual(0, references.FindAll(reference => reference.IsAlive).Count);
            GC.KeepAlive(context);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static List<WeakReference> AddAndDispose(ActionContext context)
        {
            var references = new List<WeakReference>();
            for (var i = 0; i < 100; i++)
            {
                var group = new ActionContext(context);
                context.OwnLate(group);
                group.Dispose();
                references.Add(new WeakReference(group));
                var child = new ActionContext(context);
                child.Dispose();
                references.Add(new WeakReference(child));
                var groupWithoutParent = new ActionContext();
                context.OwnLate(groupWithoutParent);
                groupWithoutParent.Dispose();
                references.Add(new WeakReference(groupWithoutParent));
            }
            return references;
        }
        [Test]
        public void ContextReleasesAGroupThatIsDisposedInAFailedTick()
        {
            var context = new ActionContext();
            var reference = DisposeAGroupInAFailedTick(context);
            GC.Collect();
            Assert.IsFalse(reference.IsAlive);
            GC.KeepAlive(context);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference DisposeAGroupInAFailedTick(ActionContext context)
        {
            var group = new ActionContext(context);
            var reference = new WeakReference(group);
            context.OwnLate(group);
            context.OwnLate(new GroupTick(() =>
            {
                (reference.Target as ActionContext)?.Dispose();
                throw new InvalidOperationException();
            }));
            Assert.Throws<InvalidOperationException>(() => context.Tick(0.1f));
            return reference;
        }
        private class DeltaTimes : ITickable, IFixedTickable, ILateTickable
        {
            public readonly List<float> values = new();
            public void Tick(float deltaTime) => this.values.Add(deltaTime);
            public void FixedTick(float deltaTime) => this.values.Add(deltaTime);
            public void LateTick(float deltaTime) => this.values.Add(deltaTime);
        }
        [Test]
        public void ServicesGetTheDeltaTimeOfTheCall()
        {
            var context = new ActionContext();
            var service = new DeltaTimes();
            context.OwnLate(service);
            context.FixedTick(0.25f);
            context.Tick(0.5f);
            context.LateTick(0.75f);
            CollectionAssert.AreEqual(new[] { 0.25f, 0.5f, 0.75f }, service.values);
        }
        [Test]
        public void OwnRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => new ActionContext().OwnLate(null!));
        }
        [Test, Timeout(30000)]
        public void ChildrenCanRunOnManyThreads()
        {
            var root = new ActionContext();
            Parallel.For(0, 20000, i =>
            {
                var child = new ActionContext(root);
                child.Inject(new Target<ActionContext>());
                child.Dispose();
            });
            root.Dispose();
        }
        [Test, Timeout(30000)]
        public void ChildFindsAGroupWhileItsParentReleasesOthers()
        {
            for (var round = 0; round < 100; round++)
            {
                InjectWhileGroupsAreDisposed(groupCount: 100, servicesInEach: 0);
            }
        }
        [Test, Timeout(30000)]
        public void ChildFindsAGroupWhileAnotherOneIsDisposed()
        {
            for (var round = 0; round < 3000; round++)
            {
                InjectWhileGroupsAreDisposed(groupCount: 1, servicesInEach: 200);
            }
        }
        private static void InjectWhileGroupsAreDisposed(int groupCount, int servicesInEach)
        {
            var root = new ActionContext();
            var groups = new List<ActionContext>();
            for (var i = 0; i < groupCount; i++)
            {
                var group = new ActionContext(root);
                for (var j = 0; j < servicesInEach; j++)
                {
                    group.OwnLate(new object());
                }
                groups.Add(group);
                root.OwnLate(group);
            }
            root.OwnLate(new GroupContext(root, new List<string>()));
            var child = new ActionContext(root);
            using var isInjecting = new ManualResetEventSlim();
            var isDone = 0;
            Parallel.Invoke(() =>
            {
                try
                {
                    while (Volatile.Read(ref isDone) == 0)
                    {
                        child.Inject(new Target<GroupContext>());
                        isInjecting.Set();
                    }
                }
                finally
                {
                    isInjecting.Set();
                }
            }, () =>
            {
                isInjecting.Wait();
                foreach (var group in groups)
                {
                    group.Dispose();
                }
                Volatile.Write(ref isDone, 1);
            });
            root.Dispose();
        }
    }
}
