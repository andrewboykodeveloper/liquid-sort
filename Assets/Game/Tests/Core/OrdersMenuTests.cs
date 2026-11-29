using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class OrdersMenuTests
    {
        private const string Order1Route = "0>2 0>3 0>2 1>0 1>3 0>3 1>2 1>3";
        private const string Order2Route = "0>2 0>4 1>2 1>4 1>2 0>1 0>3 1>3 3>4";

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

        private static void Play(GameModel model, string route)
        {
            foreach (Move move in LevelInfo.ParseMoves(route))
            {
                model.Tap(move.From);
                model.Tap(move.To);
            }
        }

        private static string Encoded(GameModel model) => model.Puzzle.State.Encode(model.Level.Capacity);

        private static List<string> History(GameModel model)
        {
            var history = new List<string>();
            foreach (PuzzleState past in model.Puzzle.History)
            {
                history.Add(past.Encode(model.Level.Capacity));
            }

            return history;
        }

        [Test]
        public void AFirstGameOffersTheFirstOrder()
        {
            GameModel model = Open();
            Assert.AreEqual(OrdersEntry.FirstOrder, OrdersMenu.EntryOf(model));
            Assert.AreEqual("O01", OrdersMenu.OrderOf(model).Id);
            model.Play(GameMode.Orders);
            Assert.AreEqual(GameMode.Orders, model.Level.Mode);
            Assert.AreEqual("O01", model.Level.Id);
            Assert.AreEqual(1, model.LevelNumber);
        }

        [Test]
        public void AnOrderBegunIsOfferedAgainEvenWithNoPour()
        {
            GameModel model = Open();
            model.Play(GameMode.Orders);
            model.Home();
            Assert.AreEqual(OrdersEntry.ContinueOrder, OrdersMenu.EntryOf(model));
        }

        [Test]
        public void ContinuingFromTheMenuKeepsTheSameAttempt()
        {
            GameModel model = Open();
            model.Play(GameMode.Orders);
            Play(model, "0>2");
            string state = Encoded(model);
            List<string> history = History(model);
            int moves = model.Puzzle.Moves;
            model.Home();

            Assert.AreEqual(OrdersEntry.ContinueOrder, OrdersMenu.EntryOf(model));
            model.Play(GameMode.Orders);
            Assert.AreEqual(GamePhase.Playing, model.Phase);
            Assert.AreEqual(state, Encoded(model));
            Assert.AreEqual(history, History(model));
            Assert.AreEqual(moves, model.Puzzle.Moves);
        }

        [Test]
        public void AnOrderWithAReactionComesBackThroughTheMenuAfterTheGameCloses()
        {
            new SaveStore(_storage, GameModel.SaveVersion).Save(GameModel.SaveKey, "orders.level=2\n");
            GameModel model = Open();
            model.Play(GameMode.Orders);
            Play(model, "0>2 0>4 1>2 1>4 1>2 0>1 0>3 1>3");
            string state = Encoded(model);
            List<string> history = History(model);
            Assert.AreNotEqual(model.Puzzle.Start.Encode(model.Level.Capacity), state);
            model.Home();

            GameModel again = Open();
            Assert.AreEqual(GamePhase.Home, again.Phase);
            Assert.AreEqual(OrdersEntry.ContinueOrder, OrdersMenu.EntryOf(again));
            Assert.AreEqual(2, OrdersMenu.OrderOf(again).Number);
            again.Play(GameMode.Orders);
            Assert.AreEqual(state, Encoded(again));
            Assert.AreEqual(history, History(again));
            again.UseHelper(Helper.Undo);
            Assert.AreEqual(history[^1], Encoded(again));
        }

        [Test]
        public void HelpAlreadyAppliedComesBackWithTheAttempt()
        {
            GameModel model = Open();
            model.Play(GameMode.Orders);
            model.UseHelper(Helper.AddBottle);
            string state = Encoded(model);
            int stock = model.Stock(Helper.AddBottle);
            Assert.IsTrue(model.Puzzle.BottleAdded);
            model.Home();

            GameModel again = Open();
            again.Play(GameMode.Orders);
            Assert.IsTrue(again.Puzzle.BottleAdded);
            Assert.AreEqual(state, Encoded(again));
            Assert.AreEqual(stock, again.Stock(Helper.AddBottle));
        }

        [Test]
        public void AfterAWinTheNextOrderIsOfferedAndTheRewardIsNotPaidAgain()
        {
            GameModel model = Open();
            model.Play(GameMode.Orders);
            Play(model, Order1Route);
            Assert.AreEqual(GamePhase.Won, model.Phase);
            int coins = model.Coins;
            Assert.IsTrue(coins > 0);
            Assert.AreEqual(1, model.Wins);
            model.Home();

            Assert.AreEqual(OrdersEntry.NextOrder, OrdersMenu.EntryOf(model));
            Assert.AreEqual("O02", OrdersMenu.OrderOf(model).Id);
            Assert.AreEqual(coins, model.Coins);

            GameModel again = Open();
            Assert.AreEqual(OrdersEntry.NextOrder, OrdersMenu.EntryOf(again));
            Assert.AreEqual(coins, again.Coins);
            Assert.AreEqual(1, again.Wins);
            again.Play(GameMode.Orders);
            Assert.AreEqual("O02", again.Level.Id);
            Assert.AreEqual(coins, again.Coins);
        }

        [Test]
        public void NextFromAWinGoesStraightToTheNextOrderAndPaysNothing()
        {
            GameModel model = Open();
            model.Play(GameMode.Orders);
            Play(model, Order1Route);
            int coins = model.Coins;
            model.Next();
            Assert.AreEqual(GamePhase.Playing, model.Phase);
            Assert.AreEqual("O02", model.Level.Id);
            Assert.AreEqual(coins, model.Coins);
            Assert.AreEqual(1, model.Wins);
        }

        [Test]
        public void ASecondPressStartsNothingNew()
        {
            GameModel model = Open();
            model.Play(GameMode.Orders);
            Play(model, "0>2");
            string state = Encoded(model);
            model.Play(GameMode.Orders);
            Assert.AreEqual(state, Encoded(model));

            Play(model, Order1Route.Substring(4));
            Assert.AreEqual(GamePhase.Won, model.Phase);
            int coins = model.Coins;
            model.Next();
            string started = Encoded(model);
            model.Next();
            Assert.AreEqual("O02", model.Level.Id);
            Assert.AreEqual(started, Encoded(model));
            Assert.AreEqual(coins, model.Coins);
        }

        [Test]
        public void PastTheThirdOrderTheNextIsThePilgrim()
        {
            new SaveStore(_storage, GameModel.SaveVersion).Save(GameModel.SaveKey, "orders.level=4\n");
            GameModel model = Open();
            Assert.AreEqual(OrdersEntry.NextOrder, OrdersMenu.EntryOf(model));
            Assert.AreEqual(Visit.Stranger, OrdersMenu.OrderOf(model).Visit.Visitor);
        }

        [Test]
        public void AnAttemptOfTheOtherChainIsNotOfferedAsAnOrder()
        {
            GameModel model = Open();
            model.Play(GameMode.Main);
            model.Home();
            Assert.AreEqual(OrdersEntry.FirstOrder, OrdersMenu.EntryOf(model));
            Assert.IsTrue(model.HasAttempt(GameMode.Main));
            model.Play(GameMode.Orders);
            Assert.IsFalse(model.HasAttempt(GameMode.Main));
        }

        [TestCase(1, Order1Route)]
        [TestCase(2, Order2Route)]
        public void TheRoutesUsedHereWin(int order, string route)
        {
            new SaveStore(_storage, GameModel.SaveVersion).Save(GameModel.SaveKey, $"orders.level={order}\n");
            GameModel model = Open();
            model.Play(GameMode.Orders);
            Play(model, route);
            Assert.AreEqual(GamePhase.Won, model.Phase);
        }
    }
}
