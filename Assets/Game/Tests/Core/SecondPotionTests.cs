using System;
using System.Collections.Generic;
using System.IO;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class SecondPotionTests
    {
        private const string S0 = "AAAB A - =AAAA";
        private const string S1 = "AAA A B =AAAA";
        private const string S2 = "- A B =AAAA+3";
        private const string S3 = "- - B =AAAA+4";

        private const string FirstDone = "{\"schema_version\":1,\"phase\":\"result\",\"intro_card\":4,\"level_id\":\"T00\",\"level_revision\":1,\"layout_hash\":\"9772d28c6134c157fc8d9c53370d3a67e42d3404ff4059ae225cc5ac02199ca1\",\"attempt_id\":\"t00-0001\",\"puzzle_encoded\":\"- - =AAAA+4\",\"t00_completed\":true,\"sound_preference\":true,\"capacity\":4}";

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

        private static Storage AfterFirst()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = FirstDone;
            return storage;
        }

        private static BottleSnapshot Saved(Storage storage) => BottleSnapshot.Parse(storage.Files[SecondPotion.Key]);

        private static PotionCourse ToLesson(Storage storage)
        {
            var course = new PotionCourse(storage, true);
            course.NextLesson();
            course.Second.BeginLesson();
            return course;
        }

        private static void Pour(SecondPotion second, int from, int to)
        {
            Assert.AreEqual(PotionTapKind.Selected, second.Tap(from).Kind);
            Assert.AreEqual(PotionTapKind.Poured, second.Tap(to).Kind);
            second.PourShown();
        }

        [Test]
        public void TheLevelsPlacesAndHashAreThePackages()
        {
            Assert.AreEqual(new[] { S0, S1, S2, S3 }, new SecondPotion(new Storage()).Lesson.States);
            Assert.AreEqual(PotionSnapshot.Hash("AAAB A - =AAAA"), SecondPotion.LayoutHash);
            Assert.AreEqual(S1, SecondPotion.AfterFirstPour);
        }

        [Test]
        public void AFreshInstallStartsWithTheFirstLesson()
        {
            var storage = new Storage();
            var course = new PotionCourse(storage, true);
            Assert.IsFalse(course.OnSecond);
            Assert.AreEqual(CourseStart.Begin, course.StartKind);
            course.Begin();
            Assert.AreEqual(PotionScreen.Story, course.First.Screen);
            Assert.IsFalse(storage.Files.ContainsKey(SecondPotion.Key));
        }

        [Test]
        public void TheAcceptedFirstResultLeadsToTheBrief()
        {
            Storage storage = AfterFirst();
            var course = new PotionCourse(storage, true);
            Assert.AreEqual(PotionScreen.Result, course.First.Screen);
            Assert.IsFalse(course.OnSecond);
            Assert.AreEqual(CourseStart.Next, course.StartKind);

            course.NextLesson();
            Assert.IsTrue(course.OnSecond);
            Assert.AreEqual(BottleScreen.Brief, course.Second.Screen);
            Assert.AreEqual(PotionScreen.Menu, course.First.Screen);
            Assert.AreEqual(BottlePhase.Intro, Saved(storage).Phase);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);

            course.Second.BeginLesson();
            Assert.AreEqual(BottleScreen.Lesson, course.Second.Screen);
            Assert.AreEqual(1, course.Second.Lesson.Step);
            Assert.AreEqual(0, course.Second.Lesson.Required);
            Assert.AreEqual(S0, Saved(storage).Puzzle);
        }

        [Test]
        public void TheMenuAfterTheFirstResultOffersTheNextLesson()
        {
            Storage storage = AfterFirst();
            var course = new PotionCourse(storage, true);
            course.Home();
            Assert.AreEqual(PotionScreen.Menu, course.First.Screen);
            Assert.AreEqual(CourseStart.Next, course.StartKind);
            course.Begin();
            Assert.AreEqual(BottleScreen.Brief, course.Second.Screen);
        }

        [Test]
        public void SixRightTapsMakeThreePoursOfOneThreeAndOne()
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            GuidedLesson lesson = second.Lesson;

            Assert.AreEqual(PotionTapKind.Selected, second.Tap(0).Kind);
            Assert.AreEqual(2, lesson.Step);
            Assert.AreEqual(SecondPotion.Spare, lesson.Required);
            PotionTap blue = second.Tap(SecondPotion.Spare);
            Assert.AreEqual(PotionTapKind.Poured, blue.Kind);
            Assert.AreEqual(1, blue.Pour.Quantity);
            Assert.IsTrue(lesson.Moving);
            Assert.AreEqual(2, lesson.Step);
            Assert.AreEqual(S1, Saved(storage).Puzzle);
            Assert.AreEqual(PotionTapKind.Ignored, second.Tap(0).Kind);
            Assert.IsTrue(second.SpareUsed);
            Assert.IsFalse(second.SpareShown);
            second.PourShown();
            Assert.IsTrue(second.SpareShown);
            Assert.AreEqual(0, lesson.FilledShown);

            Assert.AreEqual(3, lesson.Step);
            Assert.AreEqual(0, lesson.Required);
            Assert.AreEqual(PotionTapKind.Selected, second.Tap(0).Kind);
            Assert.AreEqual(4, lesson.Step);
            Assert.AreEqual(SecondPotion.Goal, lesson.Required);
            PotionTap base3 = second.Tap(SecondPotion.Goal);
            Assert.AreEqual(3, base3.Pour.Quantity);
            second.PourShown();
            Assert.AreEqual(3, lesson.FilledShown);

            Assert.AreEqual(5, lesson.Step);
            Assert.AreEqual(1, lesson.Required);
            Assert.AreEqual(PotionTapKind.Selected, second.Tap(1).Kind);
            Assert.AreEqual(6, lesson.Step);
            PotionTap last = second.Tap(SecondPotion.Goal);
            Assert.AreEqual(1, last.Pour.Quantity);
            Assert.IsTrue(last.Pour.Won);
            Assert.AreEqual(BottlePhase.Result, second.Phase);
            Assert.IsTrue(second.Completed);
            Assert.AreEqual(S3, Saved(storage).Puzzle);
            Assert.IsTrue(Saved(storage).Completed);

            second.PourShown();
            Assert.AreEqual(BottleScreen.Result, second.Screen);
            Assert.IsTrue(second.TakeWin());
            Assert.IsFalse(second.TakeWin());
            Assert.AreEqual(3, lesson.Puzzle.Moves);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
        }

        [Test]
        public void AnotherVesselChangesNothingAndTheSelectedOneLetsGo()
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            int writes = storage.Writes;

            Assert.AreEqual(PotionTapKind.Wrong, second.Tap(3).Kind);
            Assert.AreEqual(PotionCue.Wrong, second.Lesson.Cue);
            second.Tap(0);
            Assert.AreEqual(PotionTapKind.Wrong, second.Tap(1).Kind);
            Assert.AreEqual(PotionTapKind.Wrong, second.Tap(3).Kind);
            Assert.AreEqual(0, second.Lesson.Puzzle.Selected);
            Assert.AreEqual(PotionTapKind.Deselected, second.Tap(0).Kind);
            Assert.AreEqual(1, second.Lesson.Step);
            Assert.AreEqual(S0, second.Lesson.Puzzle.State.Encode(4));
            Assert.AreEqual(writes, storage.Writes);
        }

        [Test]
        public void HelpIsFreeOnEverySix()
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            (int, int)[] moves = new[] { (0, SecondPotion.Spare), (0, SecondPotion.Goal), (1, SecondPotion.Goal) };
            int helps = 0;
            foreach ((int from, int to) in moves)
            {
                Assert.IsTrue(second.Help());
                Assert.AreEqual(PotionCue.Help, second.Lesson.Cue);
                Assert.AreEqual(++helps, second.Lesson.HelpCount);
                second.Tap(from);
                Assert.IsTrue(second.Help());
                Assert.AreEqual(++helps, second.Lesson.HelpCount);
                second.Tap(to);
                Assert.IsFalse(second.Help());
                second.PourShown();
            }

            Assert.AreEqual(6, helps);
            Assert.AreEqual(3, second.Lesson.Puzzle.Moves);
        }

        [Test]
        public void ANewProcessComesBackToEachPlace()
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            int[] steps = new[] { 3, 5 };
            (int, int)[] moves = new[] { (0, SecondPotion.Spare), (0, SecondPotion.Goal) };
            for (int i = 0; i < moves.Length; i++)
            {
                Pour(second, moves[i].Item1, moves[i].Item2);
                var again = new PotionCourse(storage, true);
                Assert.IsTrue(again.OnSecond);
                Assert.AreEqual(PotionScreen.Menu, again.First.Screen);
                Assert.AreEqual(BottleScreen.Lesson, again.Second.Screen);
                Assert.AreEqual(steps[i], again.Second.Lesson.Step);
                Assert.AreEqual(-1, again.Second.Lesson.Puzzle.Selected);
            }

            Pour(second, 1, SecondPotion.Goal);
            var done = new PotionCourse(storage, true);
            Assert.AreEqual(BottleScreen.Result, done.Second.Screen);
            Assert.IsFalse(done.Second.TakeWin());
        }

        [Test]
        public void TheBriefAndTheMenuGoBackToThePlaceSaved()
        {
            Storage storage = AfterFirst();
            var course = new PotionCourse(storage, true);
            course.NextLesson();
            course.Home();
            Assert.IsFalse(course.OnSecond);
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            Assert.AreEqual(BottleScreen.Brief, new PotionCourse(storage, true).Second.Screen);

            course.Begin();
            Assert.AreEqual(BottleScreen.Brief, course.Second.Screen);
            course.Second.BeginLesson();
            course.Second.Tap(0);
            course.Home();
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.AreEqual(BottleScreen.Lesson, course.Second.Screen);
            Assert.AreEqual(1, course.Second.Lesson.Step);
        }

        [Test]
        public void ARepeatIsANewAttemptWithoutTheBrief()
        {
            Storage storage = AfterFirst();
            PotionCourse course = ToLesson(storage);
            SecondPotion second = course.Second;
            Pour(second, 0, SecondPotion.Spare);
            Pour(second, 0, SecondPotion.Goal);
            Pour(second, 1, SecondPotion.Goal);

            second.Repeat();
            Assert.AreEqual(BottleScreen.Lesson, second.Screen);
            Assert.AreEqual(1, second.Lesson.Step);
            Assert.AreEqual("t01-0002", Saved(storage).AttemptId);
            Assert.IsTrue(Saved(storage).Completed);

            Pour(second, 0, SecondPotion.Spare);
            Pour(second, 0, SecondPotion.Goal);
            Pour(second, 1, SecondPotion.Goal);
            Assert.AreEqual(BottleScreen.Result, second.Screen);
            second.Repeat();
            Assert.AreEqual(BottleScreen.Lesson, second.Screen);
            Assert.AreEqual(3, second.Attempt);

            Pour(second, 0, SecondPotion.Spare);
            Pour(second, 0, SecondPotion.Goal);
            Pour(second, 1, SecondPotion.Goal);
            course.Home();
            Assert.AreEqual(CourseStart.Next, course.StartKind);
            course.Begin();
            Assert.AreEqual(CauldronScreen.Brief, course.Third.Screen);
            Assert.AreEqual(3, second.Attempt);
        }

        [Test]
        public void ADamagedSaveFallsBackToItsBackup()
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            Pour(second, 0, SecondPotion.Spare);
            storage.Files[SecondPotion.Key] = "not a save";

            var again = new PotionCourse(storage, true);
            Assert.IsTrue(again.Second.UsedBackup);
            Assert.AreEqual(3, again.Second.Lesson.Step);
            Pour(again.Second, 0, SecondPotion.Goal);
            Assert.AreEqual("not a save", storage.Files[SecondPotion.Key + "-damaged"]);
            Assert.AreEqual(S2, Saved(storage).Puzzle);
        }

        [Test]
        public void NeitherSaveNorBackupIsE1AndTheFirstLessonStays()
        {
            Storage storage = AfterFirst();
            storage.Files[SecondPotion.Key] = "not a save";
            storage.Files[SecondPotion.Key + "-backup"] = "nor this";
            var course = new PotionCourse(storage, true);
            Assert.IsTrue(course.OnSecond);
            Assert.AreEqual(BottleScreen.LoadFailed, course.Second.Screen);
            Assert.AreEqual(PotionTapKind.Ignored, course.Second.Tap(0).Kind);

            course.Home();
            Assert.IsFalse(course.OnSecond);
            Assert.AreEqual(CourseStart.Continue, course.StartKind);
            course.Begin();
            Assert.AreEqual(BottleScreen.LoadFailed, course.Second.Screen);
            Assert.AreEqual("not a save", storage.Files[SecondPotion.Key]);

            course.Second.RestartAfterLoadFailure();
            Assert.AreEqual(BottleScreen.Lesson, course.Second.Screen);
            Assert.AreEqual(1, course.Second.Lesson.Step);
            Assert.AreEqual("not a save", storage.Files[SecondPotion.Key + "-damaged"]);
            Assert.AreEqual("nor this", storage.Files[SecondPotion.Key + "-backup-damaged"]);
            Assert.AreEqual(S0, Saved(storage).Puzzle);
            Assert.AreEqual(FirstDone, storage.Files[FirstPotion.Key]);
        }

        [Test]
        public void E1KeepsABrokenBackupWhenTheSaveIsMissing()
        {
            Storage storage = AfterFirst();
            storage.Files[SecondPotion.Key + "-backup"] = "not a backup";
            var course = new PotionCourse(storage, true);
            Assert.AreEqual(BottleScreen.LoadFailed, course.Second.Screen);

            course.Second.RestartAfterLoadFailure();
            Assert.AreEqual("not a backup", storage.Files[SecondPotion.Key + "-backup-damaged"]);
            Assert.IsFalse(storage.Files.ContainsKey(SecondPotion.Key + "-damaged"));
            Assert.AreEqual(S0, Saved(storage).Puzzle);
            Assert.AreEqual(storage.Files[SecondPotion.Key], storage.Files[SecondPotion.Key + "-backup"]);
        }

        [Test]
        public void NoMenuWhileAFailedSaveWaits()
        {
            Storage storage = AfterFirst();
            PotionCourse course = ToLesson(storage);
            SecondPotion second = course.Second;
            second.Tap(0);
            storage.FailOnce = SecondPotion.Key;
            second.Tap(SecondPotion.Spare);
            course.Home();
            Assert.AreEqual(BottleScreen.Lesson, second.Screen);
            Assert.IsTrue(course.OnSecond);
            second.PourShown();
            course.Home();
            Assert.AreEqual(BottleScreen.Lesson, second.Screen);

            Assert.IsTrue(second.RetrySave());
            Assert.AreEqual(BottleScreen.Lesson, second.Screen);
            Assert.AreEqual(3, second.Lesson.Step);
            Assert.AreEqual(S1, Saved(storage).Puzzle);
        }

        [Test]
        public void AFailedSaveOfTheWinStillShowsTheResult()
        {
            Storage storage = AfterFirst();
            PotionCourse course = ToLesson(storage);
            SecondPotion second = course.Second;
            Pour(second, 0, SecondPotion.Spare);
            Pour(second, 0, SecondPotion.Goal);
            second.Tap(1);
            storage.FailOnce = SecondPotion.Key;
            second.Tap(SecondPotion.Goal);
            course.Home();
            second.PourShown();
            Assert.AreEqual(BottleScreen.Result, second.Screen);
            Assert.IsFalse(Saved(storage).Completed);

            Assert.IsTrue(second.RetrySave());
            Assert.IsTrue(Saved(storage).Completed);
            Assert.AreEqual(S3, Saved(storage).Puzzle);
            Assert.IsTrue(second.TakeWin());
        }

        [Test]
        public void AFailedSaveBlocksPlayUntilTheSameSnapshotIsWritten()
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            second.Tap(0);
            storage.FailOnce = SecondPotion.Key;
            second.Tap(SecondPotion.Spare);
            Assert.IsTrue(second.SaveFailed);
            Assert.AreEqual(S0, Saved(storage).Puzzle);
            second.PourShown();
            Assert.AreEqual(PotionTapKind.Ignored, second.Tap(0).Kind);
            Assert.IsFalse(second.Help());

            Assert.IsTrue(second.RetrySave());
            Assert.IsFalse(second.SaveFailed);
            Assert.AreEqual(S1, Saved(storage).Puzzle);
            Assert.AreEqual(1, second.Lesson.Puzzle.Moves);
            Assert.AreEqual(PotionTapKind.Selected, second.Tap(0).Kind);
        }

        [Test]
        public void TheSnapshotHoldsTheFlowsFields()
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            Pour(second, 0, SecondPotion.Spare);
            Dictionary<string, object> fields = FlatJson.Read(storage.Files[SecondPotion.Key]);
            Assert.AreEqual(1L, fields["schema_version"]);
            Assert.AreEqual("lesson", fields["phase"]);
            Assert.AreEqual("T01", fields["level_id"]);
            Assert.AreEqual(1L, fields["level_revision"]);
            Assert.AreEqual(4L, fields["capacity"]);
            Assert.AreEqual(SecondPotion.LayoutHash, fields["layout_hash"]);
            Assert.AreEqual("t01-0001", fields["attempt_id"]);
            Assert.AreEqual(S1, fields["puzzle_encoded"]);
            Assert.AreEqual(false, fields["t01_completed"]);
            Assert.AreEqual(storage.Files[SecondPotion.Key], storage.Files[SecondPotion.Key + "-backup"]);
        }

        [TestCase("\"phase\":\"lesson\"", "\"phase\":\"result\"")]
        [TestCase("\"phase\":\"lesson\"", "\"phase\":\"none\"")]
        [TestCase("\"level_id\":\"T01\"", "\"level_id\":\"T00\"")]
        [TestCase("\"attempt_id\":\"t01-0001\"", "\"attempt_id\":\"t00-0001\"")]
        [TestCase("\"puzzle_encoded\":\"AAA A B =AAAA\"", "\"puzzle_encoded\":\"AAA A - =AAAA\"")]
        [TestCase("\"schema_version\":1", "\"schema_version\":2")]
        public void ASnapshotTheLessonCannotReachIsE1(string from, string to)
        {
            Storage storage = AfterFirst();
            SecondPotion second = ToLesson(storage).Second;
            Pour(second, 0, SecondPotion.Spare);
            string text = storage.Files[SecondPotion.Key].Replace("\n", string.Empty).Replace("  ", string.Empty).Replace(": ", ":");
            storage.Files[SecondPotion.Key] = text.Replace(from, to);
            storage.Files[SecondPotion.Key + "-backup"] = text.Replace(from, to);
            Assert.AreEqual(BottleScreen.LoadFailed, new SecondPotion(storage).Screen);
        }

        [Test]
        public void TheFieldIsLaidOutAsTheReference()
        {
            LiquidShape[] shapes = new[] { new LiquidShape(4, Vessel.Flask), new LiquidShape(4, Vessel.Pear), new LiquidShape(4, Vessel.Flask), new LiquidShape(4, Vessel.Vial) };
            var regular = PotionLayout.Of(shapes, 360f, 753f, PotionLayoutSpec.Second);
            Assert.AreEqual(Math.Round(39f, 3), Math.Round(regular.Scale, 3));
            Assert.AreEqual(Math.Round(563f, 3), Math.Round(regular.Base, 3));
            Same(new BoxU(26.89f, 439.42f, 60.22f, 129.11f), regular.Vessels[0]);
            Same(new BoxU(107.33f, 438.87f, 63.34f, 129.67f), regular.Vessels[1]);
            Same(new BoxU(271.33f, 441.06f, 63.34f, 127.48f), regular.Vessels[3]);
            Same(new BoxU(22.89f, 435.42f, 68.22f, 137.11f), regular.Outlines[0]);
            Same(new BoxU(19f, 434.42f, 76f, 136.58f), regular.Hits[0]);
            Same(new BoxU(265f, 436.06f, 76f, 134.94f), regular.Hits[3]);
            Same(new BoxU(16f, 576f, 82f, 26f), regular.Labels[0]);
            Same(new BoxU(44f, 413.42f, 26f, 18f), regular.Pointers[0]);
            Same(new BoxU(8f, 178f, 344f, 398f), regular.Motion);

            var small = PotionLayout.Of(shapes, 320f, 640f, PotionLayoutSpec.Second);
            Assert.AreEqual(Math.Round((72f - 14f) / (2f * 0.812f), 1), Math.Round(small.Scale, 1));
            Same(new BoxU(8f, 178f, 304f, 285f), small.Motion);
        }

        private static void Same(BoxU expected, BoxU actual)
        {
            Assert.AreEqual(Math.Round(expected.X, 1), Math.Round(actual.X, 1));
            Assert.AreEqual(Math.Round(expected.Y, 1), Math.Round(actual.Y, 1));
            Assert.AreEqual(Math.Round(expected.Width, 1), Math.Round(actual.Width, 1));
            Assert.AreEqual(Math.Round(expected.Height, 1), Math.Round(actual.Height, 1));
        }
    }
}
