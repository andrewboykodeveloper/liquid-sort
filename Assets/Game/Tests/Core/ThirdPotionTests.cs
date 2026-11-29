using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class ThirdPotionTests
    {
        private const string S0 = "A B @ =EE";
        private const string S1Red = "- B @A =EE";
        private const string S1Blue = "A - @B =EE";
        private const string S2 = "- - @EE =EE";
        private const string S3 = "- - @ =EE+2";
        private const int Purple = 4;

        private static readonly string FirstDone = new PotionSnapshot(1, PotionPhase.Result, 4, "T00", 1, FirstPotion.LayoutHash, "t00-0001", "- - =AAAA+4", true, true, 4).ToJson();

        private static readonly string SecondDone = new BottleSnapshot(1, BottlePhase.Result, "T01", 1, 4, SecondPotion.LayoutHash, "t01-0001", "- - B =AAAA+4", true).ToJson();

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new();

            public int Writes;

            public string FailOnce;

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text)
            {
                if (FailOnce == key)
                {
                    FailOnce = null;
                    throw new IOException("the disk is full");
                }

                Writes++;
                Files[key] = text;
            }

            public void Delete(string key) => Files.Remove(key);
        }

        private static Storage AfterSecond()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = FirstDone;
            storage.Files[SecondPotion.Key] = SecondDone;
            storage.Files[SecondPotion.Key + "-backup"] = SecondDone;
            return storage;
        }

        private static CauldronSnapshot Saved(Storage storage) => CauldronSnapshot.Parse(storage.Files[ThirdPotion.Key]);

        private static string Save(CauldronPhase phase, string state, bool seen, bool completed, string attempt = "t02-0001") =>
            new CauldronSnapshot(1, phase, "T02", 1, 4, ThirdPotion.FixtureHash, attempt, state, seen, completed).ToJson();

        private static PotionCourse ToField(Storage storage)
        {
            var course = new PotionCourse(storage, true);
            course.NextAfterSecond();
            course.Third.BeginLesson();
            return course;
        }

        private static PotionCourse ToRecipe(Storage storage)
        {
            PotionCourse course = ToField(storage);
            course.Third.ShowMixes();
            course.Third.CloseMixes();
            return course;
        }

        private static void Pour(ThirdPotion third, int from, int to)
        {
            Assert.AreEqual(PotionTapKind.Selected, third.Tap(from).Kind);
            Assert.AreEqual(PotionTapKind.Poured, third.Tap(to).Kind);
            third.PourShown();
        }

        [Test]
        public void TheLevelsPlacesAndHashAreThePackages()
        {
            var third = new ThirdPotion(new Storage());
            Assert.AreEqual(new[] { S0, S1Red, S2, S3, S1Blue }, third.Lesson.Places);
            Assert.AreEqual(new[] { S0, S1Red, S2, S3 }, third.Lesson.States);
            Assert.AreEqual(PotionSnapshot.Hash("A B @ =EE"), ThirdPotion.FixtureHash);
            Assert.AreEqual(S1Red, ThirdPotion.AfterFirstPour);
            Assert.AreEqual(6, third.Lesson.Steps);
            Assert.AreEqual(ThirdPotion.Goal, third.Lesson.Goal);
        }

        [Test]
        public void TheVesselsAreAFlaskAPearTheCauldronAndAVialOfTwo()
        {
            PuzzleState state = new ThirdPotion(new Storage()).Lesson.Puzzle.State;
            Assert.AreEqual(4, state.BottleCount);
            Assert.AreEqual(new[] { 4, 4, 2, 2 }, Enumerable.Range(0, 4).Select(state.Capacity).ToArray());
            Assert.IsTrue(state.IsMixer(ThirdPotion.Cauldron));
            Assert.IsTrue(state.IsVial(ThirdPotion.Goal));
        }

        [Test]
        public void TheSecondResultLeadsToTheBriefSavedOnce()
        {
            Storage storage = AfterSecond();
            var course = new PotionCourse(storage, true);
            Assert.IsTrue(course.OnSecond);
            Assert.AreEqual(BottleScreen.Result, course.Second.Screen);
            Assert.AreEqual(CourseStart.Next, course.StartKind);
            Assert.IsFalse(storage.Files.ContainsKey(ThirdPotion.Key));

            course.NextAfterSecond();
            Assert.IsTrue(course.OnThird);
            Assert.IsFalse(course.OnSecond);
            Assert.AreEqual(CauldronScreen.Brief, course.Third.Screen);
            Assert.AreEqual(CauldronPhase.Brief, Saved(storage).Phase);
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key]);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);

            course.Home();
            Assert.IsFalse(course.OnThird);
            Assert.AreEqual(PotionScreen.Menu, course.First.Screen);
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.AreEqual(CauldronScreen.Brief, course.Third.Screen);
        }

        [Test]
        public void TheMenuAfterTheSecondResultOffersTheCauldron()
        {
            Storage storage = AfterSecond();
            var course = new PotionCourse(storage, true);
            course.Home();
            Assert.AreEqual(PotionScreen.Menu, course.First.Screen);
            Assert.IsFalse(course.OnSecond);
            Assert.AreEqual(CourseStart.Next, course.StartKind);
            course.Begin();
            Assert.AreEqual(CauldronScreen.Brief, course.Third.Screen);
            Assert.AreEqual(CauldronPhase.Brief, Saved(storage).Phase);
        }

        [Test]
        public void TheSecondResultCanStillBeRepeated()
        {
            Storage storage = AfterSecond();
            var course = new PotionCourse(storage, true);
            course.Second.Repeat();
            Assert.AreEqual(BottleScreen.Lesson, course.Second.Screen);
            Assert.AreEqual(2, course.Second.Attempt);
            Assert.IsFalse(storage.Files.ContainsKey(ThirdPotion.Key));
        }

        [Test]
        public void TheFieldWaitsForTheRecipeAndTheHandAnswersEveryTapWithMixes()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToField(storage).Third;
            Assert.AreEqual(CauldronScreen.Lesson, third.Screen);
            Assert.IsTrue(third.Discovering);
            Assert.AreEqual(S0, Saved(storage).State);
            Assert.IsFalse(Saved(storage).RecipeSeen);
            Assert.AreEqual(1, third.RecipeHand.Shows);
            Assert.AreEqual(HandReason.Teach, third.RecipeHand.Reason);
            Assert.AreEqual(0, third.Lesson.Hand.Shows);

            int writes = storage.Writes;
            for (int b = 0; b < 4; b++)
            {
                Assert.AreEqual(PotionTapKind.Wrong, third.Tap(b).Kind);
                Assert.AreEqual(2 + b, third.RecipeHand.Shows);
                Assert.AreEqual(HandReason.Wrong, third.RecipeHand.Reason);
            }

            Assert.AreEqual(PotionTapKind.Ignored, third.Tap(-1).Kind);
            Assert.AreEqual(5, third.RecipeHand.Shows);
            Assert.AreEqual(-1, third.Lesson.Puzzle.Selected);
            Assert.AreEqual(S0, third.Lesson.Puzzle.State.Encode(4));
            Assert.AreEqual(writes, storage.Writes);

            Assert.IsTrue(third.Help());
            Assert.IsTrue(third.Help());
            Assert.AreEqual(7, third.RecipeHand.Shows);
            Assert.AreEqual(HandReason.Help, third.RecipeHand.Reason);
            Assert.AreEqual(0, third.Lesson.Hand.Shows);
            Assert.IsFalse(third.Preview(out _));
        }

        [Test]
        public void ANewProcessShowsMixesAgainAndAPauseShowsItOnceMore()
        {
            Storage storage = AfterSecond();
            storage.Files[ThirdPotion.Key] = Save(CauldronPhase.Lesson, S0, false, false);
            ThirdPotion third = new PotionCourse(storage, true).Third;
            Assert.IsTrue(third.Discovering);
            Assert.AreEqual(1, third.RecipeHand.Shows);
            Assert.AreEqual(HandReason.Teach, third.RecipeHand.Reason);

            third.Wait(LessonHand.IdleSeconds - 1f);
            Assert.AreEqual(1, third.RecipeHand.Shows);
            third.Wait(1f);
            Assert.AreEqual(2, third.RecipeHand.Shows);
            Assert.AreEqual(HandReason.Idle, third.RecipeHand.Reason);
            third.Wait(LessonHand.IdleSeconds);
            Assert.AreEqual(2, third.RecipeHand.Shows);
            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Red).Kind);
            Assert.AreEqual(3, third.RecipeHand.Shows);
        }

        [Test]
        public void TheMarkedLineIsTheOneThatMakesTheEssence()
        {
            var third = new ThirdPotion(new Storage());
            MixRecipe recipe = MixTable.Recipes[third.RecipeRow];
            Assert.AreEqual(PuzzleState.Red, recipe.First);
            Assert.AreEqual(PuzzleState.Blue, recipe.Second);
            Assert.AreEqual(Purple, recipe.Result);
            Assert.AreEqual(Purple, third.Lesson.Puzzle.State.RecipeAt(ThirdPotion.Goal, 0));
        }

        [Test]
        public void AFirstSheetPutAwayWithoutClosingLeavesTheRecipeToFind()
        {
            Storage storage = AfterSecond();
            PotionCourse course = ToField(storage);
            ThirdPotion third = course.Third;
            third.ShowMixes();
            third.LeaveMixes();
            Assert.IsFalse(third.MixesOpen);
            Assert.IsFalse(third.RecipeOpen);
            Assert.IsTrue(third.Discovering);
            Assert.IsFalse(Saved(storage).RecipeSeen);

            third.ShowMixes();
            course.Home();
            Assert.IsFalse(Saved(storage).RecipeSeen);
            course.Begin();
            Assert.IsTrue(third.Discovering);
            Assert.IsFalse(third.MixesOpen);
            Assert.IsFalse(third.RecipeOpen);
        }

        [Test]
        public void ClosingTheSheetStartsTheWaitForAPauseAnew()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            LessonHand hand = third.Lesson.Hand;
            int shows = hand.Shows;
            third.Wait(5f);
            third.ShowMixes();
            third.Wait(5f);
            third.CloseMixes();
            third.Wait(5f);
            Assert.AreEqual(shows, hand.Shows);
            third.Wait(1f);
            Assert.AreEqual(shows + 1, hand.Shows);
            Assert.AreEqual(HandReason.Idle, hand.Reason);
        }

        [Test]
        public void TheSheetDoesNotOpenWhileAPourIsDrawn()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            third.Tap(ThirdPotion.Red);
            third.Tap(ThirdPotion.Cauldron);
            Assert.IsTrue(third.Lesson.Moving);
            Assert.IsFalse(third.CanShowMixes);
            third.ShowMixes();
            Assert.IsFalse(third.MixesOpen);
            third.PourShown();
            Assert.IsTrue(third.CanShowMixes);
        }

        [Test]
        public void ANewProcessOpensASavedBrief()
        {
            Storage storage = AfterSecond();
            storage.Files[ThirdPotion.Key] = Save(CauldronPhase.Brief, S0, false, false);
            var course = new PotionCourse(storage, true);
            Assert.IsTrue(course.OnThird);
            Assert.AreEqual(CauldronScreen.Brief, course.Third.Screen);
            Assert.IsNull(course.Lesson);
            course.Third.BeginLesson();
            Assert.IsTrue(course.Third.Discovering);
        }

        [Test]
        public void AfterAFailedWriteOfTheRecipeTheExampleComesWithTheRetry()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToField(storage).Third;
            third.ShowMixes();
            storage.FailOnce = ThirdPotion.Key;
            third.CloseMixes();
            Assert.IsTrue(third.SaveFailed);
            Assert.AreEqual(0, third.Lesson.Hand.Shows);

            Assert.IsTrue(third.RetrySave());
            Assert.AreEqual(1, third.Lesson.Hand.Shows);
            Assert.AreEqual(HandReason.Teach, third.Lesson.Hand.Reason);
            Assert.AreEqual(ThirdPotion.Red, third.Lesson.Hand.Target);
        }

        [Test]
        public void OnlyThePlayersTapOnMixesOpensTheFirstSheetAndClosingItSavesTheRecipe()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToField(storage).Third;
            third.Wait(60f);
            Assert.IsFalse(third.RecipeOpen);
            Assert.IsTrue(third.Discovering);

            third.ShowMixes();
            Assert.IsTrue(third.RecipeOpen);
            Assert.IsFalse(Saved(storage).RecipeSeen);

            Assert.AreEqual(PotionTapKind.Ignored, third.Tap(ThirdPotion.Red).Kind);
            Assert.IsFalse(third.Help());

            third.CloseMixes();
            Assert.IsFalse(third.RecipeOpen);
            Assert.IsFalse(third.Discovering);
            Assert.IsTrue(Saved(storage).RecipeSeen);
            Assert.AreEqual(S0, Saved(storage).State);
            Assert.AreEqual(1, third.Lesson.Step);

            Assert.AreEqual(1, third.Lesson.Hand.Shows);
            Assert.AreEqual(ThirdPotion.Red, third.Lesson.Hand.Target);
            Assert.AreEqual(HandReason.Teach, third.Lesson.Hand.Reason);
        }

        [Test]
        public void AProcessEndedWithTheFirstSheetOpenAsksForTheRecipeAgain()
        {
            Storage storage = AfterSecond();
            PotionCourse course = ToField(storage);
            course.Third.ShowMixes();
            course.Suspend();

            var again = new PotionCourse(storage, true);
            Assert.IsTrue(again.OnThird);
            Assert.IsTrue(again.Third.Discovering);
            Assert.IsFalse(again.Third.RecipeOpen);
            Assert.AreEqual(1, again.Third.RecipeHand.Shows);
        }

        [Test]
        public void TheRedFirstRouteMixesOnTheSecondPortionAndFillsTheEssence()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            GuidedLesson lesson = third.Lesson;

            Assert.AreEqual(PotionTapKind.Selected, third.Tap(ThirdPotion.Red).Kind);
            Assert.AreEqual(2, lesson.Step);
            Assert.AreEqual(ThirdPotion.Cauldron, lesson.Required);
            Assert.IsFalse(third.Preview(out _));
            PotionTap first = third.Tap(ThirdPotion.Cauldron);
            Assert.AreEqual(PotionTapKind.Poured, first.Kind);
            Assert.AreEqual(1, first.Pour.Quantity);
            Assert.AreEqual(-1, first.Pour.MixedColor);
            Assert.AreEqual(S1Red, Saved(storage).State);
            third.PourShown();

            Assert.AreEqual(3, lesson.Step);
            Assert.AreEqual(ThirdPotion.Blue, lesson.Required);
            Assert.AreEqual(PotionTapKind.Selected, third.Tap(ThirdPotion.Blue).Kind);
            Assert.AreEqual(4, lesson.Step);
            Assert.AreEqual(ThirdPotion.Cauldron, lesson.Required);
            PotionTap mix = third.Tap(ThirdPotion.Cauldron);
            Assert.AreEqual(PotionTapKind.Poured, mix.Kind);
            Assert.AreEqual(1, mix.Pour.Quantity);
            Assert.AreEqual(Purple, mix.Pour.MixedColor);
            Assert.AreEqual(S2, Saved(storage).State);
            third.PourShown();

            Assert.AreEqual(5, lesson.Step);
            Assert.AreEqual(ThirdPotion.Cauldron, lesson.Required);
            Pour(third, ThirdPotion.Cauldron, ThirdPotion.Goal);
            Assert.AreEqual(CauldronScreen.Result, third.Screen);
            Assert.IsTrue(third.TakeWin());
            Assert.IsFalse(third.TakeWin());
            CauldronSnapshot saved = Saved(storage);
            Assert.AreEqual(CauldronPhase.Result, saved.Phase);
            Assert.AreEqual(S3, saved.State);
            Assert.IsTrue(saved.Completed);
            Assert.IsTrue(saved.RecipeSeen);
            Assert.AreEqual(0, third.Lesson.Puzzle.State.Size(ThirdPotion.Cauldron));
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key]);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
        }

        [Test]
        public void TheBlueFirstRouteIsTakenAsWell()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            Pour(third, ThirdPotion.Blue, ThirdPotion.Cauldron);
            Assert.AreEqual(S1Blue, Saved(storage).State);
            Assert.AreEqual(3, third.Lesson.Step);
            Assert.AreEqual(ThirdPotion.Red, third.Lesson.Required);

            Assert.AreEqual(PotionTapKind.Selected, third.Tap(ThirdPotion.Red).Kind);
            PotionTap mix = third.Tap(ThirdPotion.Cauldron);
            Assert.AreEqual(Purple, mix.Pour.MixedColor);
            third.PourShown();
            Assert.AreEqual(S2, Saved(storage).State);
            Pour(third, ThirdPotion.Cauldron, ThirdPotion.Goal);
            Assert.AreEqual(CauldronScreen.Result, third.Screen);
            Assert.AreEqual(S3, Saved(storage).State);
        }

        [Test]
        public void ThePreviewShowsTheCoresMixInOneOrderForBothRoutesAndChangesNothing()
        {
            foreach ((int first, int second) in new[] { (ThirdPotion.Red, ThirdPotion.Blue), (ThirdPotion.Blue, ThirdPotion.Red) })
            {
                Storage storage = AfterSecond();
                ThirdPotion third = ToRecipe(storage).Third;
                Pour(third, first, ThirdPotion.Cauldron);
                Assert.IsFalse(third.Preview(out _));

                third.Tap(second);
                string before = third.Lesson.Puzzle.State.Encode(4);
                int writes = storage.Writes;
                Assert.IsTrue(third.Preview(out MixPreview preview));
                Assert.AreEqual(PuzzleState.Red, preview.Recipe.First);
                Assert.AreEqual(PuzzleState.Blue, preview.Recipe.Second);
                Assert.AreEqual(Purple, preview.Recipe.Result);
                Assert.AreEqual(2, preview.Portions);
                Assert.AreEqual(before, third.Lesson.Puzzle.State.Encode(4));
                Assert.AreEqual(second, third.Lesson.Puzzle.Selected);
                Assert.AreEqual(writes, storage.Writes);

                third.Tap(second);
                Assert.IsFalse(third.Preview(out _));
                third.Tap(second);
                Assert.IsTrue(third.Preview(out _));
                third.ShowMixes();
                Assert.IsFalse(third.Preview(out _));
                third.CloseMixes();
                Assert.IsTrue(third.Preview(out _));
                Assert.AreEqual(second, third.Lesson.Puzzle.Selected);
                Assert.AreEqual(PotionTapKind.Poured, third.Tap(ThirdPotion.Cauldron).Kind);
                Assert.IsFalse(third.Preview(out _));
                third.PourShown();
                Assert.IsFalse(third.Preview(out _));
            }
        }

        [Test]
        public void TheFreeSheetAfterTheRecipeKeepsTheChoiceAndWritesNothing()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            third.Tap(ThirdPotion.Blue);
            int writes = storage.Writes;
            string saved = storage.Files[ThirdPotion.Key];

            third.ShowMixes();
            Assert.IsFalse(third.RecipeOpen);
            third.CloseMixes();
            Assert.AreEqual(ThirdPotion.Blue, third.Lesson.Puzzle.Selected);
            Assert.AreEqual(4, third.Lesson.Step);
            Assert.AreEqual(writes, storage.Writes);
            Assert.AreEqual(saved, storage.Files[ThirdPotion.Key]);
        }

        [Test]
        public void ATapOffTheRouteChangesNothingAndTheHandExplainsTheStep()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            GuidedLesson lesson = third.Lesson;

            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Goal).Kind);
            Assert.AreEqual(PotionCue.Wrong, lesson.Cue);
            Assert.AreEqual(ThirdPotion.Red, lesson.Required);
            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Cauldron).Kind);
            Assert.AreEqual(S0, lesson.Puzzle.State.Encode(4));

            third.Tap(ThirdPotion.Red);
            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Blue).Kind);
            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Goal).Kind);
            Assert.AreEqual(ThirdPotion.Red, lesson.Puzzle.Selected);
            Assert.AreEqual(PotionTapKind.Deselected, third.Tap(ThirdPotion.Red).Kind);
            Assert.AreEqual(1, lesson.Step);

            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Red).Kind);
            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Cauldron).Kind);
            Assert.AreEqual(ThirdPotion.Blue, lesson.Hand.Target);
            Assert.AreEqual(S1Red, lesson.Puzzle.State.Encode(4));
        }

        [Test]
        public void ASecondTapWhileThePourIsDrawnIsIgnored()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            third.Tap(ThirdPotion.Red);
            third.Tap(ThirdPotion.Cauldron);
            Assert.IsTrue(third.Lesson.Moving);
            Assert.AreEqual(PotionTapKind.Ignored, third.Tap(ThirdPotion.Blue).Kind);
            Assert.AreEqual(PotionTapKind.Ignored, third.Tap(ThirdPotion.Cauldron).Kind);
            Assert.IsFalse(third.Help());
            third.PourShown();
            Assert.AreEqual(S1Red, third.Lesson.Puzzle.State.Encode(4));
        }

        [Test]
        public void TheHandTeachesOnlyTheFirstChoiceThenWaitsForAMissOrAPause()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            LessonHand hand = third.Lesson.Hand;
            Assert.AreEqual(1, hand.Shows);

            third.Tap(ThirdPotion.Red);
            Assert.AreEqual(1, hand.Shows);
            third.Wait(LessonHand.IdleSeconds);
            Assert.AreEqual(2, hand.Shows);
            Assert.AreEqual(HandReason.Idle, hand.Reason);
            Assert.AreEqual(ThirdPotion.Cauldron, hand.Target);
            third.Tap(ThirdPotion.Cauldron);
            third.PourShown();

            Assert.AreEqual(PotionTapKind.Wrong, third.Tap(ThirdPotion.Goal).Kind);
            Assert.AreEqual(3, hand.Shows);
            Assert.AreEqual(ThirdPotion.Blue, hand.Target);
            third.Wait(LessonHand.IdleSeconds);
            Assert.AreEqual(3, hand.Shows);
            Assert.IsTrue(third.Help());
            Assert.AreEqual(4, hand.Shows);
            Assert.AreEqual(HandReason.Help, hand.Reason);
        }

        [TestCase(S1Red, 3, ThirdPotion.Blue)]
        [TestCase(S1Blue, 3, ThirdPotion.Red)]
        [TestCase(S2, 5, ThirdPotion.Cauldron)]
        public void ANewProcessOpensEachPositionWithNothingChosen(string state, int step, int required)
        {
            Storage storage = AfterSecond();
            storage.Files[ThirdPotion.Key] = Save(CauldronPhase.Lesson, state, true, false);
            var course = new PotionCourse(storage, true);
            Assert.IsTrue(course.OnThird);
            Assert.IsFalse(course.OnSecond);
            Assert.AreEqual(PotionScreen.Menu, course.First.Screen);
            Assert.AreEqual(BottleScreen.None, course.Second.Screen);
            ThirdPotion third = course.Third;
            Assert.AreEqual(CauldronScreen.Lesson, third.Screen);
            Assert.IsFalse(third.Discovering);
            Assert.AreEqual(step, third.Lesson.Step);
            Assert.AreEqual(required, third.Lesson.Required);
            Assert.AreEqual(-1, third.Lesson.Puzzle.Selected);
            Assert.AreEqual(0, third.Lesson.Hand.Shows);
            Assert.AreSame(third, course.Lesson);
        }

        [Test]
        public void ANewProcessOnTheFirstChoiceShowsItsExampleAgain()
        {
            Storage storage = AfterSecond();
            storage.Files[ThirdPotion.Key] = Save(CauldronPhase.Lesson, S0, true, false);
            ThirdPotion third = new PotionCourse(storage, true).Third;
            Assert.IsFalse(third.Discovering);
            Assert.AreEqual(1, third.Lesson.Hand.Shows);
            Assert.AreEqual(ThirdPotion.Red, third.Lesson.Hand.Target);
        }

        [Test]
        public void ANewProcessOpensTheResultWithoutItsSounds()
        {
            Storage storage = AfterSecond();
            storage.Files[ThirdPotion.Key] = Save(CauldronPhase.Result, S3, true, true);
            var course = new PotionCourse(storage, true);
            Assert.AreEqual(CauldronScreen.Result, course.Third.Screen);
            Assert.IsFalse(course.Third.TakeWin());
            Assert.IsNull(course.Lesson);

            course.Home();
            Assert.AreEqual(CourseStart.Order, course.StartKind);
        }

        [Test]
        public void ARepeatStartsFromTheLayoutWithTheRecipeKnown()
        {
            Storage storage = AfterSecond();
            PotionCourse course = ToRecipe(storage);
            ThirdPotion third = course.Third;
            Pour(third, ThirdPotion.Blue, ThirdPotion.Cauldron);
            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            Pour(third, ThirdPotion.Cauldron, ThirdPotion.Goal);

            third.Repeat();
            Assert.AreEqual(CauldronScreen.Lesson, third.Screen);
            Assert.IsFalse(third.Discovering);
            Assert.AreEqual(1, third.Lesson.Step);
            CauldronSnapshot saved = Saved(storage);
            Assert.AreEqual("t02-0002", saved.AttemptId);
            Assert.AreEqual(S0, saved.State);
            Assert.IsTrue(saved.RecipeSeen);
            Assert.IsTrue(saved.Completed);
            Assert.AreEqual(2, third.Lesson.Hand.Shows);
            Assert.AreEqual(HandReason.Teach, third.Lesson.Hand.Reason);
            Assert.AreEqual(ThirdPotion.Red, third.Lesson.Hand.Target);

            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            Pour(third, ThirdPotion.Blue, ThirdPotion.Cauldron);
            Pour(third, ThirdPotion.Cauldron, ThirdPotion.Goal);
            Assert.AreEqual(CauldronScreen.Result, third.Screen);
            third.Repeat();
            Assert.AreEqual(CauldronScreen.Lesson, third.Screen);
            Assert.AreEqual(3, third.Attempt);

            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            Pour(third, ThirdPotion.Blue, ThirdPotion.Cauldron);
            Pour(third, ThirdPotion.Cauldron, ThirdPotion.Goal);
            course.Home();
            Assert.AreEqual(CourseStart.Order, course.StartKind);
            course.Begin();
            Assert.AreEqual(OrderScreen.Request, course.Order.Screen);
        }

        [Test]
        public void HomeKeepsThePlaceAndContinueComesBackWithoutANewShow()
        {
            Storage storage = AfterSecond();
            PotionCourse course = ToField(storage);
            ThirdPotion third = course.Third;
            course.Home();
            Assert.IsFalse(course.OnThird);
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.IsTrue(third.Discovering);
            Assert.AreEqual(1, third.RecipeHand.Shows);

            third.ShowMixes();
            third.CloseMixes();
            third.Tap(ThirdPotion.Blue);
            course.Home();
            Assert.AreEqual(S0, Saved(storage).State);
            course.Begin();
            Assert.AreEqual(-1, third.Lesson.Puzzle.Selected);
            Assert.AreEqual(1, third.Lesson.Step);
            Assert.AreEqual(1, third.Lesson.Hand.Shows);
        }

        [Test]
        public void ADamagedSaveFallsBackToItsBackup()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            storage.Files[ThirdPotion.Key] = "not a save";

            var again = new PotionCourse(storage, true);
            Assert.IsTrue(again.Third.UsedBackup);
            Assert.AreEqual(S1Red, again.Third.Lesson.Puzzle.State.Encode(4));
            Assert.AreEqual(3, again.Third.Lesson.Step);
        }

        [Test]
        public void WithBothCopiesDamagedE1StartsTheLessonAnewAndAsksForTheRecipeAgain()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToRecipe(storage).Third;
            Pour(third, ThirdPotion.Red, ThirdPotion.Cauldron);
            storage.Files[ThirdPotion.Key] = "not a save";
            storage.Files[ThirdPotion.Key + "-backup"] = "{}";

            var course = new PotionCourse(storage, true);
            Assert.IsTrue(course.OnThird);
            Assert.AreEqual(CauldronScreen.LoadFailed, course.Third.Screen);
            Assert.IsNotNull(course.Third.LoadProblem);

            course.Home();
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.AreEqual(CauldronScreen.LoadFailed, course.Third.Screen);

            course.Third.RestartAfterLoadFailure();
            Assert.AreEqual(CauldronScreen.Lesson, course.Third.Screen);
            Assert.IsTrue(course.Third.Discovering);
            CauldronSnapshot saved = Saved(storage);
            Assert.AreEqual(S0, saved.State);
            Assert.IsFalse(saved.RecipeSeen);
            Assert.AreEqual("t02-0001", saved.AttemptId);
            Assert.AreEqual("not a save", storage.Files[ThirdPotion.Key + "-damaged"]);
            Assert.AreEqual("{}", storage.Files[ThirdPotion.Key + "-backup-damaged"]);
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key]);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
        }

        [TestCase(CauldronPhase.Lesson, S1Red, false, false)]
        [TestCase(CauldronPhase.Lesson, S2, false, false)]
        [TestCase(CauldronPhase.Result, S3, false, true)]
        [TestCase(CauldronPhase.Brief, S2, true, false)]
        [TestCase(CauldronPhase.Result, S2, true, true)]
        [TestCase(CauldronPhase.Lesson, "A B @ =AA", true, false)]
        public void ASaveAgainstTheInvariantsIsNoPlaceToGoBackTo(CauldronPhase phase, string state, bool seen, bool completed)
        {
            Storage storage = AfterSecond();
            storage.Files[ThirdPotion.Key] = Save(phase, state, seen, completed);
            ThirdPotion third = new PotionCourse(storage, true).Third;
            Assert.AreEqual(CauldronScreen.LoadFailed, third.Screen);
        }

        [Test]
        public void ASaveOfAnotherLevelOrSchemaIsNoPlaceToGoBackTo()
        {
            foreach (string text in new[]
            {
                new CauldronSnapshot(1, CauldronPhase.Lesson, "T01", 1, 4, ThirdPotion.FixtureHash, "t02-0001", S0, false, false).ToJson(),
                new CauldronSnapshot(2, CauldronPhase.Lesson, "T02", 1, 4, ThirdPotion.FixtureHash, "t02-0001", S0, false, false).ToJson(),
                new CauldronSnapshot(1, CauldronPhase.Lesson, "T02", 2, 4, ThirdPotion.FixtureHash, "t02-0001", S0, false, false).ToJson(),
                new CauldronSnapshot(1, CauldronPhase.Lesson, "T02", 1, 4, PotionSnapshot.Hash("A B @ =EE "), "t02-0001", S0, false, false).ToJson(),
                new CauldronSnapshot(1, CauldronPhase.Lesson, "T02", 1, 4, ThirdPotion.FixtureHash, "t01-0001", S0, false, false).ToJson(),
                Save(CauldronPhase.Lesson, S0, false, false).Replace("encoded_state", "puzzle_encoded"),
            })
            {
                Storage storage = AfterSecond();
                storage.Files[ThirdPotion.Key] = text;
                Assert.AreEqual(CauldronScreen.LoadFailed, new PotionCourse(storage, true).Third.Screen);
            }
        }

        [Test]
        public void TheSnapshotHasTheFlowsFieldsAndTheSchemasVersion()
        {
            Storage storage = AfterSecond();
            ToField(storage);
            Dictionary<string, object> fields = FlatJson.Read(storage.Files[ThirdPotion.Key]);
            Assert.AreEqual(
                new[] { "schema_version", "phase", "attempt_id", "level_id", "level_revision", "capacity", "fixture_hash", "encoded_state", "recipe_seen", "t02_completed" }.OrderBy(k => k),
                fields.Keys.OrderBy(k => k));
            Assert.AreEqual(storage.Files[ThirdPotion.Key], storage.Files[ThirdPotion.Key + "-backup"]);
        }

        [Test]
        public void AFailedWriteOfTheRecipeWaitsAsE2AndIsWrittenAgainAsItWas()
        {
            Storage storage = AfterSecond();
            ThirdPotion third = ToField(storage).Third;
            third.ShowMixes();
            storage.FailOnce = ThirdPotion.Key;
            third.CloseMixes();
            Assert.IsTrue(third.SaveFailed);
            Assert.IsFalse(Saved(storage).RecipeSeen);

            Assert.AreEqual(PotionTapKind.Ignored, third.Tap(ThirdPotion.Red).Kind);
            Assert.IsFalse(third.Help());
            Assert.IsFalse(third.CanShowMixes);
            var course = new PotionCourse(storage, true);
            Assert.IsTrue(course.Third.Discovering);

            Assert.IsTrue(third.RetrySave());
            Assert.IsFalse(third.SaveFailed);
            Assert.IsTrue(Saved(storage).RecipeSeen);
            Assert.AreEqual(S0, Saved(storage).State);
            Assert.AreEqual(PotionTapKind.Selected, third.Tap(ThirdPotion.Red).Kind);
        }

        [Test]
        public void AFailedWriteOfThePourKeepsThePourMadeOnce()
        {
            Storage storage = AfterSecond();
            PotionCourse course = ToRecipe(storage);
            ThirdPotion third = course.Third;
            third.Tap(ThirdPotion.Red);
            storage.FailOnce = ThirdPotion.Key;
            Assert.AreEqual(PotionTapKind.Poured, third.Tap(ThirdPotion.Cauldron).Kind);
            Assert.IsTrue(third.SaveFailed);
            third.PourShown();
            Assert.AreEqual(S0, Saved(storage).State);

            course.Home();
            Assert.IsTrue(course.OnThird);
            Assert.IsTrue(third.RetrySave());
            Assert.AreEqual(S1Red, Saved(storage).State);
            Assert.AreEqual(3, third.Lesson.Step);
        }

        [Test]
        public void ANewProcessAtTheMixShowsItWithNoPourToDraw()
        {
            Storage storage = AfterSecond();
            storage.Files[ThirdPotion.Key] = Save(CauldronPhase.Lesson, S2, true, false);
            ThirdPotion third = new PotionCourse(storage, true).Third;
            Assert.AreEqual(new[] { Purple, Purple }, new[] { third.Lesson.Puzzle.State.ColorAt(ThirdPotion.Cauldron, 0), third.Lesson.Puzzle.State.ColorAt(ThirdPotion.Cauldron, 1) });
            Assert.IsFalse(third.Lesson.Moving);
            Assert.IsFalse(third.TakeWin());
        }

        [Test]
        public void TheFirstTwoLessonsKeepTheirSavesThroughTheThird()
        {
            Storage storage = AfterSecond();
            PotionCourse course = ToRecipe(storage);
            Pour(course.Third, ThirdPotion.Red, ThirdPotion.Cauldron);
            course.Suspend();
            Pour(course.Third, ThirdPotion.Blue, ThirdPotion.Cauldron);
            Pour(course.Third, ThirdPotion.Cauldron, ThirdPotion.Goal);
            course.Suspend();
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key]);
            Assert.AreEqual(SecondDone, storage.Files[SecondPotion.Key + "-backup"]);
        }

        [TestCase(360f, 753f, 563f, 34f, 30.752f, 455.267f, 52.496f, 112.561f, 187.272f, 520.284f, 67.456f, 47.544f, 444.439f, 575f)]
        [TestCase(320f, 640f, 450f, 28.852f, 29.726f, 358.578f, 44.548f, 95.520f, 167.378f, 413.751f, 57.243f, 40.346f, 348.414f, 462f)]
        public void TheFieldIsLaidOutAsThePackages(float width, float height, float baseLine, float scale, float x0, float y0, float w0, float h0, float x2, float y2, float w2, float h2, float hitTop0, float motionBottom)
        {
            LiquidShape[] shapes = new[] { new LiquidShape(4, Vessel.Flask), new LiquidShape(4, Vessel.Pear), new LiquidShape(2, Vessel.Cauldron), new LiquidShape(2, Vessel.Vial) };
            var layout = PotionLayout.Of(shapes, width, height, PotionLayoutSpec.Third);
            const float near = 0.01f;
            Assert.AreEqual(baseLine, layout.Base, near);
            Assert.AreEqual(scale, layout.Scale, near);
            Assert.AreEqual(x0, layout.Vessels[0].X, near);
            Assert.AreEqual(y0, layout.Vessels[0].Y, near);
            Assert.AreEqual(w0, layout.Vessels[0].Width, near);
            Assert.AreEqual(h0, layout.Vessels[0].Height, near);
            Assert.AreEqual(x2, layout.Vessels[2].X, near);
            Assert.AreEqual(y2, layout.Vessels[2].Y, near);
            Assert.AreEqual(w2, layout.Vessels[2].Width, near);
            Assert.AreEqual(h2, layout.Vessels[2].Height, near);
            Assert.AreEqual(x0 - 3f, layout.Outlines[0].X, near);
            Assert.AreEqual(h0 + 6f, layout.Outlines[0].Height, near);
            Assert.AreEqual(19f, layout.Hits[0].X, near);
            Assert.AreEqual((width - 32f) / 4f - 6f, layout.Hits[0].Width, near);
            Assert.AreEqual(hitTop0, layout.Hits[0].Y, 0.75f);
            Assert.AreEqual(baseLine + 8f, layout.Hits[2].Y + layout.Hits[2].Height, near);
            Assert.AreEqual(265f, layout.Motion.Y, near);
            Assert.AreEqual(motionBottom, layout.Motion.Y + layout.Motion.Height, near);
            Assert.AreEqual(8f, layout.Motion.X, near);
        }

        [Test]
        public void TheFirstTwoFieldsAreLaidOutAsBefore()
        {
            var first = PotionLayout.Of(new[] { new LiquidShape(4, Vessel.Flask), new LiquidShape(4, Vessel.Pear), new LiquidShape(4, Vessel.Vial) }, 360f, 753f, PotionLayoutSpec.First);
            Assert.AreEqual(178f, first.Motion.Y);
            Assert.AreEqual(first.Vessels[0].X - 4f, first.Outlines[0].X, 0.001f);
            var second = PotionLayout.Of(new[] { new LiquidShape(4, Vessel.Flask), new LiquidShape(4, Vessel.Pear), new LiquidShape(4, Vessel.Flask), new LiquidShape(4, Vessel.Vial) }, 360f, 753f, PotionLayoutSpec.Second);
            Assert.AreEqual(178f, second.Motion.Y);
            Assert.AreEqual(753f - 177f, second.Motion.Y + second.Motion.Height, 0.001f);
            Assert.AreEqual(second.Vessels[3].Y - 4f, second.Outlines[3].Y, 0.001f);
        }

        [Test]
        public void AFreshInstallStillBeginsWithTheFirstLesson()
        {
            var storage = new Storage();
            var course = new PotionCourse(storage, true);
            Assert.IsFalse(course.OnThird);
            Assert.AreEqual(CourseStart.Begin, course.StartKind);
            Assert.IsFalse(storage.Files.ContainsKey(ThirdPotion.Key));
        }
    }
}
