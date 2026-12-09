using System.Collections;
using System.IO;
using LiquidSort.Core;
using LiquidSort.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LiquidSort.Tests
{
    public sealed class FieldTapsTest
    {
        private AppPlayer _player;

        [SetUp]
        public void Fresh()
        {
            _player = new AppPlayer(Path.Combine(Application.temporaryCachePath, "field-taps"));
        }

        [TearDown]
        public void Clean()
        {
            _player.Dispose();
        }

        [UnityTest]
        public IEnumerator ABrewsVesselsTakeTapsAfterAPause()
        {
            yield return SecondBrew();
            yield return _player.Press(UiNames.PotionOrderPause);
            yield return _player.Board(UiNames.PotionPauseBoard);
            yield return _player.Press(UiNames.PotionPauseResume);
            yield return _player.Until(() => !_player.Shown(UiNames.PotionPauseBoard), "the pause closed");
            yield return Brewed();
        }

        [UnityTest]
        public IEnumerator ABrewsVesselsTakeTapsAfterTheMainMenu()
        {
            yield return SecondBrew();
            yield return _player.Press(UiNames.PotionOrderPause);
            yield return _player.Board(UiNames.PotionPauseBoard);
            yield return _player.Press(UiNames.PotionPauseHome);
            yield return _player.Until(() => _player.Takes(UiNames.Play), "the main menu");
            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Board(UiNames.PotionOrderBoard);
            yield return Brewed();
        }

        [UnityTest]
        public IEnumerator ABrewsVesselsTakeTapsAfterTheAppWasAway()
        {
            yield return SecondBrew();
            yield return _player.SendAway();
            yield return Brewed();
        }

        private IEnumerator SecondBrew()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, PotionOrder.Key, "tobias-field-1");
            _player.Keep(_player.PathFolder, FirstMeetings.Key, "first-meetings");
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Board(UiNames.PotionOrderBoard);
            yield return _player.Field(Start().BottleCount);
        }

        private IEnumerator Brewed()
        {
            PuzzleState start = Start();
            yield return _player.Field(start.BottleCount);
            yield return _player.Until(() => _player.Covering() == null, () => "every vessel in sight, but " + _player.Covering());
            var solver = new Solver(start, 400000);
            Assert.That(solver.Run(), Is.EqualTo(SolveStatus.Solved));
            foreach (Move move in solver.Solution)
            {
                yield return _player.Pour(move.From, move.To);
            }

            yield return _player.Board(UiNames.PotionBatchBoard);
        }

        private static PuzzleState Start()
        {
            LevelInfo level = OrderBook.First.LevelOf(1);
            return PuzzleState.Decode(level.Layout, level.Capacity);
        }
    }
}
