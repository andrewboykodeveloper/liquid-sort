using System.Collections;
using LiquidSort.Core;
using LiquidSort.Unity;
using NUnit.Framework;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LiquidSort.Tests
{
    public sealed class GameFlowTest
    {
        [SetUp]
        public void FreshSave()
        {
            AppStart.Levels = true;
            new FileSaveStorage(GameRoot.EditorSaveFolder).Delete(GameModel.SaveKey);
        }

        [TearDown]
        public void NoSaveLeft()
        {
            new FileSaveStorage(GameRoot.EditorSaveFolder).Delete(GameModel.SaveKey);
            AppStart.Levels = false;
        }

        [UnityTest]
        public IEnumerator TheSceneStartsAtHome()
        {
            var root = default(GameRoot);
            yield return Load(r => root = r);
            Assert.That(root.Model.Phase, Is.EqualTo(GamePhase.Home));
            Assert.That(root.Screens.CurrentScreen, Is.EqualTo(UiNames.Home));
            Assert.That(Object.FindFirstObjectByType<AudioListener>(), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator TheFirstLevelPlaysFromThePlayButtonToTheNextLevel()
        {
            var root = default(GameRoot);
            yield return Load(r => root = r);
            Press(root, UiNames.Play);
            yield return null;
            Assert.That(root.Model.Phase, Is.EqualTo(GamePhase.Playing));
            Assert.That(root.Board.Count, Is.EqualTo(2));

            root.Model.Tap(0);
            root.Model.Tap(1);
            Assert.That(root.Model.Phase, Is.EqualTo(GamePhase.Won));
            Assert.That(root.Board.Busy, Is.True);
            yield return WaitFor(() => root.Screens.CurrentDialog == UiNames.Won, 5f);

            Press(root, UiNames.Next);
            yield return null;
            Assert.That(root.Model.Phase, Is.EqualTo(GamePhase.Playing));
            Assert.That(root.Model.Level.Number, Is.EqualTo(2));
            Assert.That(root.Board.Count, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator AfterAPourTheBottlesDrawnAreTheModels()
        {
            var root = default(GameRoot);
            yield return Load(r => root = r);
            root.Model.StartAt(4);
            Press(root, UiNames.Play);
            yield return null;
            Move move = Solver.OrderedMoves(root.Model.Puzzle.State)[0];
            root.Model.Tap(move.From);
            root.Model.Tap(move.To);
            yield return WaitFor(() => !root.Board.Busy, 5f);
            PuzzleState state = root.Model.Puzzle.State;
            for (int b = 0; b < state.BottleCount; b++)
            {
                Assert.That(root.Board.Amount(b), Is.EqualTo(state.Size(b)).Within(0.001f), $"bottle {b}");
            }
        }

        [UnityTest]
        public IEnumerator AfterEveryPourTheLidsDrawnAreTheModels()
        {
            var root = default(GameRoot);
            yield return Load(r => root = r);
            root.Model.StartAt(18);
            Press(root, UiNames.Play);
            yield return null;
            var solver = new Solver(root.Model.Puzzle.State, 400000);
            Assert.That(solver.Run(), Is.EqualTo(SolveStatus.Solved));
            bool opened = false;
            Time.timeScale = 6f;
            try
            {
                foreach (Move move in solver.Solution)
                {
                    int closedBefore = Closed(root.Model.Puzzle.State);
                    root.Model.Tap(move.From);
                    root.Model.Tap(move.To);
                    yield return WaitFor(() => !root.Board.Busy, 10f);
                    PuzzleState state = root.Model.Puzzle.State;
                    for (int b = 0; b < state.BottleCount; b++)
                    {
                        Assert.That(root.Board.LidShown(b), Is.EqualTo(state.IsClosed(b)), $"bottle {b} after {move}");
                    }

                    opened |= Closed(state) < closedBefore;
                }
            }
            finally
            {
                Time.timeScale = 1f;
            }

            Assert.That(opened, Is.True, "no lid opened on the way to the win");
            Assert.That(root.Model.Phase, Is.EqualTo(GamePhase.Won));
        }

        [UnityTest]
        public IEnumerator TheFirstOrderIsBrewedFromTheOrdersButton()
        {
            var root = default(GameRoot);
            yield return Load(r => root = r);
            Press(root, UiNames.Orders);
            yield return null;
            Assert.That(root.Model.Level.Mode, Is.EqualTo(GameMode.Orders));
            Assert.That(root.Model.Level.Id, Is.EqualTo("O01"));
            VisualElement card = Object.FindFirstObjectByType<UIDocument>().rootVisualElement.Q(UiNames.OrderCard);
            Assert.That(card.ClassListContains(ScreenHost.HiddenClass), Is.False, "the order card is hidden");
            Assert.That(root.Model.Puzzle.State.HasVials, Is.True);
            var solver = new Solver(root.Model.Puzzle.State, 400000);
            Assert.That(solver.Run(), Is.EqualTo(SolveStatus.Solved));
            Time.timeScale = 6f;
            try
            {
                foreach (Move move in solver.Solution)
                {
                    root.Model.Tap(move.From);
                    root.Model.Tap(move.To);
                    yield return WaitFor(() => !root.Board.Busy, 10f);
                }
            }
            finally
            {
                Time.timeScale = 1f;
            }

            Assert.That(root.Model.Phase, Is.EqualTo(GamePhase.Won));
            Assert.That(root.Model.OrdersNumber, Is.EqualTo(2));
            Assert.That(root.Model.LevelNumber, Is.EqualTo(1));
            yield return WaitFor(() => root.Screens.CurrentDialog == UiNames.Won, 10f);
        }

        private static int Closed(PuzzleState state)
        {
            int closed = 0;
            for (int b = 0; b < state.BottleCount; b++)
            {
                closed += state.IsClosed(b) ? 1 : 0;
            }

            return closed;
        }

        private static IEnumerator Load(System.Action<GameRoot> found)
        {
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/Bootstrap.unity");
            GameRoot root = null;
            for (int i = 0; i < 120 && (root == null || !root.Ready); i++)
            {
                root = Object.FindFirstObjectByType<GameRoot>();
                yield return null;
            }

            Assert.That(root, Is.Not.Null);
            Assert.That(root.Ready, Is.True, "the theme's colors never arrived");
            found(root);
        }

        private static void Press(GameRoot root, string button)
        {
            Button element = Object.FindFirstObjectByType<UIDocument>().rootVisualElement.Q<Button>(button);
            using (var e = NavigationSubmitEvent.GetPooled())
            {
                e.target = element;
                element.SendEvent(e);
            }
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, "timed out");
        }
    }
}
