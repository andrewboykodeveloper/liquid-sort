using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class ReactionSaveTests
    {
        private const string Orders2Route = "0>2 1>2 0>4 1>4 0>3 0>3";

        private static string Data(string file, [CallerFilePath] string here = "") =>
            File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "..", "..", "Data", file));

        private static readonly LevelBook Levels = new(Data("Levels.csv"));
        private static readonly LevelBook Orders = new(Data("Orders.csv"), GameMode.Orders);

        private FakeSaveStorage _storage;

        [SetUp]
        public void Fresh()
        {
            _storage = new FakeSaveStorage();
        }

        private GameModel Open() => new(new GameRules(), Levels, _storage, Orders);

        private void Seed(string text)
        {
            new SaveStore(_storage, GameModel.SaveVersion).Save(GameModel.SaveKey, text);
        }

        private GameModel PlayOrder(int order)
        {
            Seed($"orders.level={order}\n");
            GameModel model = Open();
            model.Play(GameMode.Orders);
            return model;
        }

        private static void Pour(GameModel model, int from, int to)
        {
            model.Tap(from);
            model.Tap(to);
        }

        private static void Play(GameModel model, string route)
        {
            foreach (Move move in LevelInfo.ParseMoves(route))
            {
                Pour(model, move.From, move.To);
            }
        }

        private static bool Follows(string state, string start) =>
            PuzzleState.Decode(state, 4).ColorsFollowFrom(PuzzleState.Decode(start, 4));

        [TestCase("ACB - @", "ACB - @")]
        [TestCase("- - @EE", "AB - @")]
        [TestCase("- - @FF", "AC - @")]
        [TestCase("- - @DD", "BC - @")]
        [TestCase("EE EE @", "ABAB - @")]
        [TestCase("D - @EE", "ABD - @")]
        public void ColorsFollowThroughReactions(string state, string start)
        {
            Assert.IsTrue(Follows(state, start));
        }

        [TestCase("A - @", "AB - @")]
        [TestCase("AB C @", "AB - @")]
        [TestCase("BB - @", "AB - @")]
        [TestCase("- - @EE", "AC - @")]
        [TestCase("- E @", "AB - @")]
        [TestCase("AB - @", "EE - @")]
        public void ColorsDoNotFollowFromAnythingElse(string state, string start)
        {
            Assert.IsFalse(Follows(state, start));
        }

        [TestCase(2, Orders2Route)]
        [TestCase(2, "0>3 0>3")]
        [TestCase(2, "0>3 1>3")]
        [TestCase(3, "1>6 1>4 1>5 1>5 5>7 2>5 2>6 2>7 0>5 0>6")]
        public void AnAttemptComesBackAfterEveryPourAndUndoesFromThere(int order, string route)
        {
            GameModel model = PlayOrder(order);
            foreach (Move move in LevelInfo.ParseMoves(route))
            {
                Pour(model, move.From, move.To);
                GameModel again = Open();
                Assert.IsNull(again.SaveProblem);
                Assert.IsNotNull(again.Puzzle);
                Assert.AreEqual(model.Puzzle.State, again.Puzzle.State);
                Assert.AreEqual(model.Puzzle.History, again.Puzzle.History);
                Assert.AreEqual(model.Puzzle.Moves, again.Puzzle.Moves);

                again.Play(GameMode.Orders);
                again.UseHelper(Helper.Undo);
                Assert.AreEqual(model.Puzzle.History[model.Puzzle.History.Count - 1], again.Puzzle.State);
            }
        }

        [Test]
        public void AnAttemptResumedAfterAReactionGoesOnToItsWin()
        {
            GameModel model = PlayOrder(2);
            Play(model, Orders2Route);
            Assert.AreEqual("- CC CC @EE =AAEE+2", model.Puzzle.State.Encode(4));

            GameModel again = Open();
            again.Play(GameMode.Orders);
            Assert.AreEqual("- CC CC @EE =AAEE+2", again.Puzzle.State.Encode(4));
            Assert.AreEqual(6, again.Puzzle.Moves);

            again.UseHelper(Helper.Undo);
            Assert.AreEqual("A CC CC @B =AAEE+2", again.Puzzle.State.Encode(4));
            Pour(again, 0, 3);
            Assert.AreEqual("- CC CC @EE =AAEE+2", again.Puzzle.State.Encode(4));
            Pour(again, 3, 4);
            Assert.AreEqual(GamePhase.Won, again.Phase);
            Assert.AreEqual(20, again.Coins);
            Assert.AreEqual(3, again.OrdersNumber);
        }

        [TestCase("- CC CC @FF =AAEE+2", "ABAC CCAC - @ =AAEE")]
        [TestCase("ABA CCAC C @EE =AAEE", "ABAC CCAC - @ =AAEE")]
        [TestCase("ABAC CCA - @ =AAEE", "ABAC CCAC - @ =AAEE")]
        [TestCase("- CC CC @EE =AAEE+2", "ABAC CCAC - @FF =AAEE")]
        public void ASaveWhoseColorsCannotComeFromItsStartIsRefused(string state, string history)
        {
            Seed("orders.level=2\ncoins=70\nattempt.mode=orders\nattempt.level=2\nattempt.id=O02\nattempt.revision=1\n"
                + "attempt.start=ABAC CCAC - @ =AAEE\n"
                + $"attempt.state={state}\nattempt.moves=6\nattempt.added=0\nattempt.history={history}\n");
            GameModel model = Open();
            Assert.IsNull(model.Puzzle);
            StringAssert.Contains("attempt", model.SaveProblem);
            Assert.AreEqual(70, model.Coins);
            Assert.AreEqual(2, model.OrdersNumber);
        }
    }
}
