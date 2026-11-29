using System.Collections.Generic;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class GameModelTests
    {
        private FakeSaveStorage _storage;
        private List<object> _seen;

        private const string Book = LevelBook.Header + "\n" +
            "L01,1,1,normal,2,pour,0>1,1.00,A A\n" +
            "L02,1,2,hard,2,match,0>2 1>0 1>2,0.40,BA AB -\n" +
            "L03,1,3,normal,4,,,1.00,ABAB BABA\n" +
            "L04,1,4,normal,4,,,1.00,BCBC CBCB A A\n" +
            "L05,1,5,normal,4,hidden,,1.00,aB AB -\n" +
            "L06,1,6,very_hard,3,,,1.00,ABC CBA BCA - -\n";

        [SetUp]
        public void Fresh()
        {
            _storage = new FakeSaveStorage();
            _seen = new List<object>();
        }

        private GameModel Model(GameRules rules = null)
        {
            var model = new GameModel(rules ?? new GameRules(), new LevelBook(Book), _storage);
            model.TipShown += e => _seen.Add(e);
            model.SpendAsked += e => _seen.Add(e);
            model.HelperRefused += e => _seen.Add(e);
            model.StuckFound += e => _seen.Add(e);
            model.LevelWon += e => _seen.Add(e);
            model.AttemptLost += e => _seen.Add(e);
            model.TapRefused += e => _seen.Add(e);
            return model;
        }

        private static void Pour(GameModel model, int from, int to)
        {
            model.Tap(from);
            model.Tap(to);
        }

        private static void ThinkToTheEnd(GameModel model)
        {
            for (int i = 0; i < 1000 && model.Analysing; i++)
            {
                model.Think(100);
            }
        }

        private static void Reach(GameModel model, int number)
        {
            model.Play();
            if (number >= 2)
            {
                Pour(model, 0, 1);
                model.Next();
            }

            if (number >= 3)
            {
                Pour(model, 0, 2);
                Pour(model, 1, 0);
                Pour(model, 1, 2);
                model.Next();
            }
        }

        [Test]
        public void ANewGameIsAtHomeOnLevelOneWithTheStartingStocks()
        {
            GameModel model = Model();
            Assert.AreEqual(GamePhase.Home, model.Phase);
            Assert.AreEqual(1, model.LevelNumber);
            Assert.AreEqual(0, model.Coins);
            Assert.AreEqual((5, 2, 2), (model.Stock(Helper.Undo), model.Stock(Helper.Shuffle), model.Stock(Helper.AddBottle)));
            Assert.IsNull(model.SaveProblem);
        }

        [Test]
        public void PlayOpensTheLevelWithItsTip()
        {
            GameModel model = Model();
            model.Play();
            Assert.AreEqual(GamePhase.Playing, model.Phase);
            Assert.AreEqual("L01", model.Level.Id);
            CollectionAssert.Contains(_seen.OfType<TipShown>(), new TipShown(TipKind.Pour));
        }

        [Test]
        public void AWinPaysByTheLabelAndOpensTheNextLevel()
        {
            GameModel model = Model();
            model.Play();
            Pour(model, 0, 1);
            Assert.AreEqual(GamePhase.Won, model.Phase);
            Assert.AreEqual(20, model.Coins);
            Assert.AreEqual(2, model.LevelNumber);
            Assert.AreEqual(20, _seen.OfType<LevelWon>().Single().Reward);
            model.Next();
            Assert.AreEqual("L02", model.Level.Id);
            Pour(model, 0, 2);
            Pour(model, 1, 0);
            Pour(model, 1, 2);
            Assert.AreEqual(50, model.Coins);
            Assert.AreEqual(2, model.Wins);
        }

        [Test]
        public void AHelperInStockIsSpentAtOnce()
        {
            GameModel model = Model();
            Reach(model, 2);
            Pour(model, 0, 2);
            model.UseHelper(Helper.Undo);
            Assert.AreEqual(4, model.Stock(Helper.Undo));
            Assert.AreEqual("BA AB -", model.Puzzle.State.Encode(2));
            Assert.IsEmpty(_seen.OfType<SpendAsked>());
        }

        [Test]
        public void AHelperThatCannotWorkSpendsNothingAndSaysWhy()
        {
            GameModel model = Model();
            Reach(model, 2);
            model.UseHelper(Helper.Undo);
            Assert.AreEqual(5, model.Stock(Helper.Undo));
            Assert.AreEqual(HelperRefusal.NoHistory, _seen.OfType<HelperRefused>().Single().Reason);
            Assert.AreEqual(GamePhase.Playing, model.Phase);
        }

        [Test]
        public void WithNoStockAHelperAsksBeforeSpendingCoinsAndShowsTheBalance()
        {
            GameModel model = Model(new GameRules { StartUndo = 0 });
            Reach(model, 2);
            Pour(model, 0, 2);
            model.UseHelper(Helper.Undo);
            SpendAsked ask = _seen.OfType<SpendAsked>().Single();
            Assert.AreEqual((10, 20, 10), (ask.Price, ask.Before, ask.After));
            Assert.AreEqual(Helper.Undo, model.PendingSpend);
            model.Tap(1);
            Assert.AreEqual(-1, model.Puzzle.Selected);

            model.CancelSpend();
            Assert.AreEqual(20, model.Coins);
            Assert.AreEqual(1, model.Puzzle.Moves);

            model.UseHelper(Helper.Undo);
            model.ConfirmSpend();
            Assert.AreEqual(10, model.Coins);
            Assert.AreEqual("BA AB -", model.Puzzle.State.Encode(2));
        }

        [Test]
        public void NotEnoughCoinsIsSaidAndNothingIsAsked()
        {
            GameModel model = Model(new GameRules { StartAddBottle = 0 });
            model.Play();
            model.UseHelper(Helper.AddBottle);
            HelperRefused refused = _seen.OfType<HelperRefused>().Single();
            Assert.AreEqual((HelperRefusal.NotEnoughCoins, 60, 0), (refused.Reason, refused.Price, refused.Coins));
            Assert.IsNull(model.PendingSpend);
        }

        [Test]
        public void AddBottleWorksOncePerAttempt()
        {
            GameModel model = Model();
            model.Play();
            model.UseHelper(Helper.AddBottle);
            model.UseHelper(Helper.AddBottle);
            Assert.AreEqual(1, model.Stock(Helper.AddBottle));
            Assert.AreEqual(3, model.Puzzle.State.BottleCount);
            Assert.AreEqual(HelperRefusal.AlreadyAdded, _seen.OfType<HelperRefused>().Single().Reason);
        }

        [Test]
        public void NoPourLeftIsStuckAtOnceAndTryAgainLosesTheAttempt()
        {
            GameModel model = Model();
            Reach(model, 3);
            Assert.AreEqual(GamePhase.Stuck, model.Phase);
            Assert.AreEqual(StuckReason.NoMoves, model.LastStuck);
            model.Tap(0);
            Assert.AreEqual(-1, model.Puzzle.Selected);

            model.TryAgain();
            Assert.AreEqual(1, model.Losses);
            Assert.AreEqual(1, _seen.OfType<AttemptLost>().Count());
            Assert.AreEqual("ABAB BABA", model.Puzzle.State.Encode(4));
            Assert.AreEqual(GamePhase.Stuck, model.Phase);
        }

        [Test]
        public void AHelperFromTheStuckDialogGoesBackToPlaying()
        {
            GameModel model = Model();
            Reach(model, 3);
            model.UseHelper(Helper.AddBottle);
            Assert.AreEqual(GamePhase.Playing, model.Phase);
            Assert.AreEqual(1, model.Stock(Helper.AddBottle));
        }

        [Test]
        public void ADeadEndWithPoursLeftIsFoundByThinking()
        {
            GameModel model = Model();
            Reach(model, 3);
            model.Home();
            string save = _storage.Read(GameModel.SaveKey)!.Replace("level=3", "level=4");
            _storage.Write(GameModel.SaveKey, save);
            GameModel again = Model();
            again.Play();
            Assert.AreEqual("L04", again.Level.Id);
            Assert.AreEqual(GamePhase.Playing, again.Phase);
            Assert.IsTrue(again.Analysing);
            ThinkToTheEnd(again);
            Assert.AreEqual(GamePhase.Stuck, again.Phase);
            Assert.AreEqual(StuckReason.NoWin, again.LastStuck);
        }

        [Test]
        public void ASolvableLevelIsNeverCalledStuck()
        {
            GameModel model = Model();
            Reach(model, 2);
            ThinkToTheEnd(model);
            Assert.AreEqual(GamePhase.Playing, model.Phase);
            Assert.IsEmpty(_seen.OfType<StuckFound>());
        }

        [Test]
        public void RestartBeforeAPourIsFreeAndAfterOneIsALoss()
        {
            GameModel model = Model();
            Reach(model, 2);
            model.Restart();
            Assert.AreEqual(0, model.Losses);
            Pour(model, 0, 2);
            model.Restart();
            Assert.AreEqual(1, model.Losses);
            Assert.AreEqual("BA AB -", model.Puzzle.State.Encode(2));
            Assert.AreEqual(0, model.Puzzle.Moves);
        }

        [Test]
        public void ShuffleIsOnlyForPlainLevels()
        {
            GameModel model = Model();
            Reach(model, 3);
            model.Home();
            _storage.Write(GameModel.SaveKey, _storage.Read(GameModel.SaveKey)!.Replace("level=3", "level=5"));
            GameModel hidden = Model();
            hidden.Play();
            hidden.UseHelper(Helper.Shuffle);
            Assert.AreEqual(HelperRefusal.NotOnThisLevel, _seen.OfType<HelperRefused>().Last().Reason);
            Assert.AreEqual(2, hidden.Stock(Helper.Shuffle));
        }

        [Test]
        public void TheGameOpensOnTheSameMove()
        {
            GameModel model = Model();
            Reach(model, 2);
            Pour(model, 0, 2);
            model.UseHelper(Helper.AddBottle);
            Pour(model, 1, 3);

            var again = new GameModel(new GameRules(), new LevelBook(Book), _storage);
            Assert.AreEqual(GamePhase.Home, again.Phase);
            Assert.AreEqual(2, again.LevelNumber);
            again.Play();
            Assert.AreEqual(model.Puzzle.State, again.Puzzle.State);
            Assert.AreEqual(model.Puzzle.Start, again.Puzzle.Start);
            Assert.AreEqual(2, again.Puzzle.Moves);
            Assert.IsTrue(again.Puzzle.BottleAdded);
            Assert.AreEqual(2, again.Puzzle.History.Count);
            Assert.AreEqual(1, again.Stock(Helper.AddBottle));
            Assert.AreEqual(20, again.Coins);
            again.UseHelper(Helper.Undo);
            again.UseHelper(Helper.Undo);
            Assert.AreEqual("BA AB - -", again.Puzzle.State.Encode(2));
        }

        [Test]
        public void AWonLevelIsNotResumed()
        {
            GameModel model = Model();
            model.Play();
            Pour(model, 0, 1);
            var again = new GameModel(new GameRules(), new LevelBook(Book), _storage);
            Assert.AreEqual(2, again.LevelNumber);
            Assert.IsNull(again.Puzzle);
        }

        [Test]
        public void AnUnreadableSaveStartsAFreshGameAndSaysWhy()
        {
            _storage.Write(GameModel.SaveKey, "v1\nlevel=banana\n");
            GameModel model = Model();
            Assert.AreEqual(1, model.LevelNumber);
            Assert.IsNotNull(model.SaveProblem);

            _storage.Write(GameModel.SaveKey, "garbage");
            Assert.IsNotNull(Model().SaveProblem);
        }

        [Test]
        public void PreferencesAreKept()
        {
            GameModel model = Model();
            model.SetPreferences(false, false, true, "ru");
            GameModel again = Model();
            Assert.AreEqual((false, false, true, "ru"), (again.Preferences.Sound, again.Preferences.Symbols, again.Preferences.ShortMotion, again.Preferences.Language));
        }

        [Test]
        public void TheFirstCorkOfTheGameGetsItsTipOnce()
        {
            GameModel model = Model();
            Reach(model, 2);
            Pour(model, 0, 2);
            Pour(model, 1, 0);
            Assert.AreEqual(1, _seen.OfType<TipShown>().Count(t => t.Tip == TipKind.Corked));
            model.UseHelper(Helper.Undo);
            Pour(model, 1, 0);
            Assert.AreEqual(1, _seen.OfType<TipShown>().Count(t => t.Tip == TipKind.Corked));
        }

        [Test]
        public void ALevelPastTheChainIsMadeTheSameEveryTimeAndIsSolvable()
        {
            var rules = new GameRules { EndlessColors = 5 };
            LevelInfo a = Model(rules).LevelAt(7);
            LevelInfo b = new GameModel(rules, new LevelBook(Book), new FakeSaveStorage()).LevelAt(7);
            Assert.AreEqual(a.Layout, b.Layout);
            Assert.AreEqual(7, a.Number);
            Assert.AreEqual(SolveStatus.Solved, Solver.Solve(a.CreateState(), 200000));
        }

        private void Seed(int level, int coins, int stock, string extra = "")
        {
            new SaveStore(_storage, GameModel.SaveVersion).Save(GameModel.SaveKey, SaveData.Seeded(level, coins, stock) + extra);
        }

        [Test]
        public void AShuffleSpendsOneOnlyWhenItFindsALayout()
        {
            Seed(6, 0, 2);
            GameModel model = Model();
            model.Play();
            PuzzleState before = model.Puzzle.State.Clone();
            model.UseHelper(Helper.Shuffle);
            Assert.AreEqual(1, model.Stock(Helper.Shuffle));
            Assert.AreNotEqual(before, model.Puzzle.State);
            Assert.AreEqual(before.ColorCounts(), model.Puzzle.State.ColorCounts());

            Seed(6, 0, 2);
            GameModel stingy = Model(new GameRules { ShuffleBudget = 1, ShuffleTries = 1 });
            stingy.Play();
            PuzzleState start = stingy.Puzzle.State.Clone();
            stingy.UseHelper(Helper.Shuffle);
            Assert.AreEqual(2, stingy.Stock(Helper.Shuffle));
            Assert.AreEqual(start, stingy.Puzzle.State);
            Assert.AreEqual(HelperRefusal.NoLayoutFound, _seen.OfType<HelperRefused>().Last().Reason);
        }

        [Test]
        public void AShuffleBoughtWithCoinsCostsNothingWhenItFails()
        {
            Seed(6, 100, 0);
            GameModel model = Model(new GameRules { ShuffleBudget = 1, ShuffleTries = 1 });
            model.Play();
            model.UseHelper(Helper.Shuffle);
            model.ConfirmSpend();
            Assert.AreEqual(100, model.Coins);
            Assert.AreEqual(HelperRefusal.NoLayoutFound, _seen.OfType<HelperRefused>().Last().Reason);
        }

        [Test]
        public void AnAttemptSavedUnderAnotherRevisionStartsAgain()
        {
            GameModel model = Model();
            Reach(model, 2);
            Pour(model, 0, 2);
            string revised = Book.Replace("L02,1,2,", "L02,2,2,");
            var again = new GameModel(new GameRules(), new LevelBook(revised), _storage);
            Assert.AreEqual(2, again.LevelNumber);
            Assert.IsNull(again.Puzzle);
            again.Play();
            Assert.AreEqual(0, again.Puzzle!.Moves);
            Assert.AreEqual(2, again.Puzzle!.Level.Revision);
        }

        [Test]
        public void NoDeadEndIsDeclaredWhileASpendWaitsForItsAnswer()
        {
            Seed(4, 100, 0);
            GameModel model = Model();
            model.Play();
            Pour(model, 2, 3);
            model.UseHelper(Helper.Undo);
            Assert.AreEqual(Helper.Undo, model.PendingSpend);
            for (int i = 0; i < 200; i++)
            {
                model.Think(100);
            }

            Assert.AreEqual(GamePhase.Playing, model.Phase);
            model.CancelSpend();
            ThinkToTheEnd(model);
            Assert.AreEqual(GamePhase.Stuck, model.Phase);
            Assert.AreEqual(StuckReason.NoWin, model.LastStuck);
        }

        [Test]
        public void ABrokenAttemptCostsTheAttemptAndKeepsTheProgress()
        {
            Seed(2, 70, 3, "attempt.level=2\nattempt.id=L02\nattempt.revision=1\nattempt.start=BA AB -\nattempt.state=BA#\n");
            GameModel model = Model();
            Assert.AreEqual(2, model.LevelNumber);
            Assert.AreEqual(70, model.Coins);
            Assert.AreEqual(3, model.Stock(Helper.Undo));
            Assert.IsNull(model.Puzzle);
            StringAssert.Contains("attempt", model.SaveProblem);
        }

        [Test]
        public void ADeadEndFoundWhileABottleIsLiftedPutsItDown()
        {
            Seed(4, 0, 5);
            GameModel model = Model();
            var selections = new List<int>();
            model.SelectionChanged += e => selections.Add(e.Bottle);
            model.Play();
            model.Tap(2);
            ThinkToTheEnd(model);
            Assert.AreEqual(GamePhase.Stuck, model.Phase);
            Assert.AreEqual(-1, model.Puzzle.Selected);
            Assert.AreEqual(-1, selections.Last());
        }

        [Test]
        public void TheModelSaysWhatHappenedInItsOwnOrder()
        {
            GameModel model = Model(new GameRules { StartUndo = 0, StartAddBottle = 0 });
            List<string> said = Record(model);
            model.Play();
            model.Tap(0);
            model.Tap(0);
            model.Tap(0);
            model.Tap(1);
            model.Next();
            model.Tap(2);
            Pour(model, 0, 2);
            model.UseHelper(Helper.Undo);
            model.ConfirmSpend();
            model.UseHelper(Helper.AddBottle);
            Pour(model, 0, 2);
            Pour(model, 1, 0);
            Pour(model, 1, 2);
            model.Next();
            model.TryAgain();
            Assert.AreEqual(new[]
            {
                "board Started", "phase Playing", "tip Pour",
                "selection 0", "selection -1", "selection 0", "selection -1", "pour 0>1", "wallet", "won 1", "phase Won",
                "board Started", "phase Playing", "tip Match", "refused EmptySource",
                "selection 0", "selection -1", "pour 0>2", "spend Undo", "helper Undo", "wallet", "board Undone", "helper refused NotEnoughCoins",
                "selection 0", "selection -1", "pour 0>2", "selection 1", "selection -1", "pour 1>0", "tip Corked", "selection 1", "selection -1", "pour 1>2", "wallet", "won 2", "phase Won",
                "board Started", "phase Playing", "stuck NoMoves", "phase Stuck", "lost 3", "board Restarted", "phase Playing", "stuck NoMoves", "phase Stuck",
            }, said);
        }

        private static List<string> Record(GameModel model)
        {
            var said = new List<string>();
            model.PhaseChanged += e => said.Add("phase " + e.Phase);
            model.BoardReset += e => said.Add("board " + e.Change);
            model.SelectionChanged += e => said.Add("selection " + e.Bottle);
            model.PourDone += e => said.Add("pour " + e.Result.From + ">" + e.Result.To);
            model.TapRefused += e => said.Add("refused " + e.Reason);
            model.LevelWon += e => said.Add("won " + e.Number);
            model.StuckFound += e => said.Add("stuck " + e.Reason);
            model.WalletChanged += e => said.Add("wallet");
            model.SpendAsked += e => said.Add("spend " + e.Helper);
            model.HelperRefused += e => said.Add("helper refused " + e.Reason);
            model.HelperUsed += e => said.Add("helper " + e.Helper);
            model.TipShown += e => said.Add("tip " + e.Tip);
            model.AttemptLost += e => said.Add("lost " + e.Number);
            return said;
        }

        [Test]
        public void TapsOutsidePlayingDoNothing()
        {
            GameModel model = Model();
            model.Tap(0);
            Assert.IsNull(model.Puzzle);
            model.Play();
            Pour(model, 0, 1);
            model.Tap(0);
            Assert.AreEqual(GamePhase.Won, model.Phase);
        }
    }
}
