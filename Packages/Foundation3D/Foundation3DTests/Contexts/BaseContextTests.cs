using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;

namespace RamenSea.Foundation3DTests.Contexts {
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    public class BaseContextTests {
        private interface IHasLog {
            public List<string> log { get; }
        }
        private class Service: ITickable, IFixedTickable, ILateTickable, IDisposable {
            private readonly string name;
            private readonly List<string> log;
            public Service(string name, List<string> log) {
                this.name = name;
                this.log = log;
            }
            public void Tick(float deltaTime) => this.log.Add($"tick {this.name}");
            public void FixedTick(float deltaTime) => this.log.Add($"fixed {this.name}");
            public void LateTick(float deltaTime) => this.log.Add($"late {this.name}");
            public void Dispose() => this.log.Add($"dispose {this.name}");
        }
        private class GameContext: BaseContext, IHasLog {
            public List<string> log { get; } = new();
            public GameContext() {
                this.Own(new Service("a", this.log));
                this.Own(new Service("b", this.log));
            }
        }
        private class MatchContext: BaseContext {
            public GameContext game { get; }
            public MatchContext(GameContext game, string name = "match"): base(game) {
                this.game = game;
                this.Own(new Service(name, game.log));
            }
        }
        // The pattern in the package README for a constructor that can throw.
        private class FailingContext: BaseContext {
            public FailingContext(GameContext game): base(game) {
                try {
                    this.Own(new Service("failing", game.log));
                    throw new InvalidOperationException("bad");
                } catch {
                    this.Dispose();
                    throw;
                }
            }
        }
        private class ActionContext: BaseContext {
            private class OnDispose: IDisposable {
                private readonly Action action;
                public OnDispose(Action action) {
                    this.action = action;
                }
                public void Dispose() => this.action();
            }
            public ActionContext(BaseContext parent = null, params Action[] actions): base(parent) {
                foreach (var action in actions) {
                    this.Own(new OnDispose(action));
                }
            }
            public void OwnLate(object service) => this.Own(service);
        }
        private class Target<T>: IInject<T> where T: class {
            public T context;
            public int count;
            public void Inject(T context) {
                this.context = context;
                this.count++;
            }
        }
        private class TwoContexts: IInject<MatchContext>, IInject<GameContext> {
            public MatchContext match;
            public GameContext game;
            public void Inject(MatchContext context) => this.match = context;
            public void Inject(GameContext context) => this.game = context;
        }
        private class NoContext: IInjectable { }

        [Test]
        public void InjectsFromItself() {
            var match = new MatchContext(new GameContext());
            var target = new Target<MatchContext>();
            match.Inject(target);
            Assert.AreSame(match, target.context);
            Assert.AreEqual(1, target.count);
        }
        [Test]
        public void InjectsFromParent() {
            var game = new GameContext();
            var target = new Target<GameContext>();
            new MatchContext(game).Inject(target);
            Assert.AreSame(game, target.context);
        }
        [Test]
        public void InjectsByInterface() {
            var game = new GameContext();
            var target = new Target<IHasLog>();
            new MatchContext(game).Inject(target);
            Assert.AreSame(game, target.context);
        }
        [Test]
        public void InjectsEachContextOfOneTarget() {
            var game = new GameContext();
            var match = new MatchContext(game);
            var target = new TwoContexts();
            match.Inject(target);
            Assert.AreSame(match, target.match);
            Assert.AreSame(game, target.game);
        }
        [Test]
        public void ThrowsWhenTargetHasNoContext() {
            Assert.Throws<InvalidOperationException>(() => new GameContext().Inject(new NoContext()));
        }
        [Test]
        public void ThrowsWhenNoContextFits() {
            Assert.Throws<InvalidOperationException>(() => new GameContext().Inject(new Target<MatchContext>()));
        }
        [Test]
        public void TicksInOrder() {
            var game = new GameContext();
            game.FixedTick(0.02f);
            game.Tick(0.1f);
            game.LateTick(0.1f);
            CollectionAssert.AreEqual(
                new[] { "fixed a", "fixed b", "tick a", "tick b", "late a", "late b" }, game.log);
        }
        [Test]
        public void DisposesInReverseOrderOnce() {
            var game = new GameContext();
            game.Dispose();
            game.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void DisposesChildrenFirst() {
            var game = new GameContext();
            var match1 = new MatchContext(game, "match1");
            var match2 = new MatchContext(game, "match2");
            game.Dispose();
            match1.Dispose();
            match2.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose match2", "dispose match1", "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void ChildDisposeKeepsParent() {
            var game = new GameContext();
            new MatchContext(game, "match1").Dispose();
            var match2 = new MatchContext(game, "match2");
            CollectionAssert.AreEqual(new[] { "dispose match1" }, game.log);
            match2.Tick(0.1f);
            Assert.AreEqual("tick match2", game.log[^1]);
        }
        [Test]
        public void ParentSpansChildContexts() {
            var game = new GameContext();
            var match = new MatchContext(game);
            for (var i = 0; i < 2; i++) {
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
        public void DisposedContextCannotBeParent() {
            var game = new GameContext();
            game.Dispose();
            Assert.Throws<ObjectDisposedException>(() => new MatchContext(game));
        }
        [Test]
        public void DisposeContinuesAfterErrors() {
            var game = new GameContext();
            new MatchContext(game, "match");
            var bad = new ActionContext(game, () => game.log.Add("dispose first"), () => throw new Exception("bad"));
            Assert.Throws<AggregateException>(() => game.Dispose());
            CollectionAssert.AreEqual(
                new[] { "dispose first", "dispose match", "dispose b", "dispose a" }, game.log);
            bad.Dispose();
        }
        [Test, Timeout(10000)]
        public void ParentDisposesAfterChildError() {
            var game = new GameContext();
            var bad = new ActionContext(game, () => throw new Exception("bad"));
            Assert.Throws<AggregateException>(() => bad.Dispose());
            game.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose b", "dispose a" }, game.log);
        }
        [Test, Timeout(10000)]
        public void ChildServiceCanDisposeParent() {
            var game = new GameContext();
            var child = new ActionContext(game, () => game.Dispose());
            child.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void ThrowsAfterDispose() {
            var context = new ActionContext();
            context.Dispose();
            Assert.Throws<ObjectDisposedException>(() => context.OwnLate(new object()));
            Assert.Throws<ObjectDisposedException>(() => context.Inject(new Target<ActionContext>()));
        }
        [Test]
        public void ConstructorCanDisposeItsServicesAfterAnError() {
            var game = new GameContext();
            Assert.Throws<InvalidOperationException>(() => new FailingContext(game));
            CollectionAssert.AreEqual(new[] { "dispose failing" }, game.log);
            game.Dispose();
            CollectionAssert.AreEqual(new[] { "dispose failing", "dispose b", "dispose a" }, game.log);
        }
        [Test]
        public void OwnRejectsNull() {
            Assert.Throws<ArgumentNullException>(() => new ActionContext().OwnLate(null));
        }
        [Test, Timeout(30000)]
        public void ChildrenCanRunOnManyThreads() {
            var root = new ActionContext();
            Parallel.For(0, 20000, i => {
                var child = new ActionContext(root);
                child.Inject(new Target<ActionContext>());
                child.Dispose();
            });
            root.Dispose();
        }
    }
}