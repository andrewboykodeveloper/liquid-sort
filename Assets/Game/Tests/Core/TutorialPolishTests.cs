using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class TutorialPolishTests
    {
        private const string FirstDone = "{\"schema_version\":1,\"phase\":\"result\",\"intro_card\":4,\"level_id\":\"T00\",\"level_revision\":1,\"layout_hash\":\"9772d28c6134c157fc8d9c53370d3a67e42d3404ff4059ae225cc5ac02199ca1\",\"attempt_id\":\"t00-0001\",\"puzzle_encoded\":\"- - =AAAA+4\",\"t00_completed\":true,\"sound_preference\":true,\"capacity\":4}";

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new();

            public string FailOnce;

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text)
            {
                if (FailOnce == key)
                {
                    FailOnce = null;
                    throw new IOException("the disk is full");
                }

                Files[key] = text;
            }

            public void Delete(string key) => Files.Remove(key);
        }

        private static FirstPotion FirstLesson(Storage storage)
        {
            var first = new FirstPotion(storage, true);
            first.Begin();
            first.Skip();
            return first;
        }

        private static SecondPotion SecondLesson(Storage storage)
        {
            storage.Files[FirstPotion.Key] = FirstDone;
            var course = new PotionCourse(storage, true);
            course.NextLesson();
            course.Second.BeginLesson();
            return course.Second;
        }

        [Test]
        public void TheMixesAreTheCoresAndThePackages()
        {
            IReadOnlyList<MixRecipe> recipes = MixTable.Recipes;
            Assert.AreEqual(3, recipes.Count);
            Assert.AreEqual((0, 1, 4), (recipes[0].First, recipes[0].Second, recipes[0].Result));
            Assert.AreEqual((0, 2, 5), (recipes[1].First, recipes[1].Second, recipes[1].Result));
            Assert.AreEqual((1, 2, 3), (recipes[2].First, recipes[2].Second, recipes[2].Result));
            Assert.AreEqual(1, MixTable.PortionsIn);
            Assert.AreEqual(2, MixTable.PortionsOut);

            foreach (MixRecipe recipe in recipes)
            {
                foreach ((int a, int b) in new[] { (recipe.First, recipe.Second), (recipe.Second, recipe.First) })
                {
                    var state = PuzzleState.Decode($"{(char)('A' + a)} {(char)('A' + b)} @", 4);
                    Assert.AreEqual(1, state.Pour(0, 2).Quantity);
                    Assert.AreEqual(recipe.Result, state.Pour(1, 2).MixedColor);
                    Assert.AreEqual(MixTable.PortionsOut, state.Size(2));
                    Assert.AreEqual(recipe.Result, state.ColorAt(2, 0));
                    Assert.AreEqual(recipe.Result, state.ColorAt(2, 1));
                }
            }

            var same = PuzzleState.Decode("A A @", 4);
            same.Pour(0, 2);
            same.Pour(1, 2);
            Assert.AreEqual(2, same.CountOf(PuzzleState.Red));
        }

        [Test]
        public void TheFirstLessonShowsItsTwoNewActionsOnce()
        {
            FirstPotion first = FirstLesson(new Storage());
            LessonHand hand = first.Lesson.Hand;
            int shows = hand.Shows;
            Assert.IsTrue(shows >= 1);
            Assert.AreEqual(0, hand.Target);
            Assert.AreEqual(HandReason.Teach, hand.Reason);

            first.Tap(0);
            Assert.AreEqual(shows + 1, hand.Shows);
            Assert.AreEqual(FirstPotion.Goal, hand.Target);

            first.Tap(0);
            first.Tap(0);
            Assert.AreEqual(shows + 1, hand.Shows);

            first.Tap(FirstPotion.Goal);
            first.PourShown();
            Assert.AreEqual(3, first.Lesson.Step);
            Assert.AreEqual(shows + 1, hand.Shows);
        }

        [Test]
        public void AWrongTapOrSixSecondsShowOncePerStepAndHelpAlways()
        {
            FirstPotion first = FirstLesson(new Storage());
            first.Tap(0);
            first.Tap(FirstPotion.Goal);
            first.PourShown();
            LessonHand hand = first.Lesson.Hand;
            int shows = hand.Shows;

            first.Wait(5.9f);
            Assert.AreEqual(shows, hand.Shows);
            first.Wait(0.2f);
            Assert.AreEqual(shows + 1, hand.Shows);
            Assert.AreEqual(HandReason.Idle, hand.Reason);
            Assert.AreEqual(1, hand.Target);

            first.Wait(10f);
            Assert.AreEqual(PotionTapKind.Wrong, first.Tap(0).Kind);
            Assert.AreEqual(shows + 1, hand.Shows);

            Assert.IsTrue(first.Help());
            Assert.AreEqual(shows + 2, hand.Shows);
            Assert.AreEqual(HandReason.Help, hand.Reason);
            Assert.IsTrue(first.Help());
            Assert.AreEqual(shows + 3, hand.Shows);

            first.Tap(1);
            Assert.AreEqual(PotionTapKind.Wrong, first.Tap(0).Kind);
            Assert.AreEqual(shows + 4, hand.Shows);
            Assert.AreEqual(HandReason.Wrong, hand.Reason);
            Assert.AreEqual(FirstPotion.Goal, hand.Target);
            first.Tap(0);
            Assert.AreEqual(shows + 4, hand.Shows);
        }

        [Test]
        public void NoWaitCountsWhileAPourIsDrawnOrASaveWaits()
        {
            var storage = new Storage();
            FirstPotion first = FirstLesson(storage);
            first.Tap(0);
            storage.FailOnce = FirstPotion.Key;
            first.Tap(FirstPotion.Goal);
            LessonHand hand = first.Lesson.Hand;
            int shows = hand.Shows;
            first.Wait(30f);
            Assert.AreEqual(shows, hand.Shows);
            first.PourShown();
            first.Wait(30f);
            Assert.AreEqual(shows, hand.Shows);

            Assert.IsTrue(first.RetrySave());
            first.Wait(6f);
            Assert.AreEqual(shows + 1, hand.Shows);
        }

        [Test]
        public void ANewAttemptTeachesAgain()
        {
            FirstPotion first = FirstLesson(new Storage());
            first.Tap(0);
            first.Tap(FirstPotion.Goal);
            first.PourShown();
            first.Tap(1);
            first.Tap(FirstPotion.Goal);
            first.PourShown();
            Assert.AreEqual(PotionScreen.Result, first.Screen);
            int shows = first.Lesson.Hand.Shows;

            first.Again();
            Assert.AreEqual(shows + 1, first.Lesson.Hand.Shows);
            Assert.AreEqual(HandReason.Teach, first.Lesson.Hand.Reason);
            Assert.AreEqual(0, first.Lesson.Hand.Target);
        }

        [Test]
        public void TheSecondLessonShowsTheEmptyFlaskOnceTheBlueTopIsChosen()
        {
            SecondPotion second = SecondLesson(new Storage());
            LessonHand hand = second.Lesson.Hand;
            int shows = hand.Shows;

            second.Tap(0);
            Assert.AreEqual(shows + 1, hand.Shows);
            Assert.AreEqual(SecondPotion.Spare, hand.Target);
            Assert.AreEqual(HandReason.Teach, hand.Reason);

            second.Tap(SecondPotion.Spare);
            second.PourShown();
            second.Tap(0);
            Assert.AreEqual(shows + 1, hand.Shows);
            Assert.AreEqual(PotionTapKind.Wrong, second.Tap(1).Kind);
            Assert.AreEqual(shows + 2, hand.Shows);
            Assert.AreEqual(SecondPotion.Goal, hand.Target);
        }

        [Test]
        public void TheMixesWaitForThePourAndForTheSave()
        {
            var storage = new Storage();
            SecondPotion second = SecondLesson(storage);
            Assert.IsTrue(second.CanShowMixes);
            second.Tap(0);
            Assert.IsTrue(second.CanShowMixes);
            storage.FailOnce = SecondPotion.Key;
            second.Tap(SecondPotion.Spare);
            Assert.IsFalse(second.CanShowMixes);
            second.PourShown();
            Assert.IsFalse(second.CanShowMixes);
            Assert.IsTrue(second.RetrySave());
            Assert.IsTrue(second.CanShowMixes);
            second.Home();
            Assert.IsFalse(second.CanShowMixes);
        }
    }
}
