using System;
using System.Collections.Generic;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;

namespace RamenSea.Foundation3DTests.Contexts {
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    public class BaseContextTests {
        private interface IHasLog {
            public List<string> log { get; }
        }
        private class Service: ITickable, IDisposable {
            private readonly string name;
            private readonly List<string> log;
            public Service(string name, List<string> log) {
                this.name = name;
                this.log = log;
            }
            public void Tick(float deltaTime) => this.log.Add($"tick {this.name}");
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
            game.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { "tick a", "tick b" }, game.log);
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
        public void DisposedContextCannotBeParent() {
            var game = new GameContext();
            game.Dispose();
            Assert.Throws<ObjectDisposedException>(() => new MatchContext(game));
        }
    }
}