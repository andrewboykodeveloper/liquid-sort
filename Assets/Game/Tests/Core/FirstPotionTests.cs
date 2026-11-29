using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class FirstPotionTests
    {
        private const string S0 = "AAA A =AAAA";
        private const string S1 = "- A =AAAA+3";
        private const string S2 = "- - =AAAA+4";

        private const string ContractAfterFirstPour = "{\"schema_version\":1,\"phase\":\"lesson\",\"intro_card\":4,\"level_id\":\"T00\",\"level_revision\":1,\"layout_hash\":\"9772d28c6134c157fc8d9c53370d3a67e42d3404ff4059ae225cc5ac02199ca1\",\"attempt_id\":\"t00-0001\",\"puzzle_encoded\":\"- A =AAAA+3\",\"t00_completed\":false,\"sound_preference\":true,\"capacity\":4}";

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

        private static FirstPotion ToLesson(Storage storage)
        {
            var potion = new FirstPotion(storage, true);
            potion.Begin();
            for (int card = 1; card <= FirstPotion.Cards; card++)
            {
                potion.Next();
            }

            return potion;
        }

        private static PotionSnapshot Saved(Storage storage) => PotionSnapshot.Parse(storage.Files[FirstPotion.Key]);

        [Test]
        public void LayoutHashAndPlacesAreTheContracts()
        {
            Assert.AreEqual("9772d28c6134c157fc8d9c53370d3a67e42d3404ff4059ae225cc5ac02199ca1", FirstPotion.LayoutHash);
            Assert.AreEqual(new[] { S0, S1, S2 }, new FirstPotion(new Storage(), true).ValidStates);
        }

        [Test]
        public void TheFreshPathGoesThroughFourCardsToTheFirstStep()
        {
            var storage = new Storage();
            var potion = new FirstPotion(storage, true);
            Assert.AreEqual(PotionScreen.Menu, potion.Screen);
            Assert.AreEqual(PotionStart.Begin, potion.StartKind);
            Assert.IsEmpty(storage.Files);

            potion.Begin();
            Assert.AreEqual(PotionScreen.Story, potion.Screen);
            Assert.AreEqual(1, potion.Card);
            for (int card = 2; card <= 4; card++)
            {
                potion.Next();
                Assert.AreEqual(card, potion.Card);
                Assert.AreEqual(PotionScreen.Story, potion.Screen);
            }

            potion.Next();
            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            Assert.AreEqual(PotionStep.T1, potion.Step);
            Assert.AreEqual(0, potion.Required);
            Assert.AreEqual(0, potion.Filled);
            Assert.IsFalse(potion.Completed);
            PotionSnapshot saved = Saved(storage);
            Assert.AreEqual(PotionPhase.Lesson, saved.Phase);
            Assert.AreEqual(S0, saved.Puzzle);
            Assert.AreEqual(storage.Files[FirstPotion.Key], storage.Files[FirstPotion.BackupKey]);
        }

        [Test]
        public void FourRightTapsMakeTwoPoursOfThreeAndOne()
        {
            var storage = new Storage();
            FirstPotion potion = ToLesson(storage);

            Assert.AreEqual(PotionTapKind.Selected, potion.Tap(0).Kind);
            Assert.AreEqual(PotionStep.T2, potion.Step);
            Assert.AreEqual(FirstPotion.Goal, potion.Required);

            PotionTap first = potion.Tap(2);
            Assert.AreEqual(PotionTapKind.Poured, first.Kind);
            Assert.AreEqual(3, first.Pour.Quantity);
            Assert.IsFalse(first.Pour.Won);

            Assert.IsTrue(potion.Moving);
            Assert.AreEqual(PotionStep.T2, potion.Step);
            Assert.AreEqual(0, potion.FilledShown);
            Assert.AreEqual(S1, Saved(storage).Puzzle);
            Assert.AreEqual(PotionTapKind.Ignored, potion.Tap(1).Kind);
            Assert.IsFalse(potion.Help());

            potion.PourShown();
            Assert.AreEqual(PotionStep.T3, potion.Step);
            Assert.AreEqual(1, potion.Required);
            Assert.AreEqual(3, potion.Filled);
            Assert.AreEqual(3, potion.FilledShown);

            Assert.AreEqual(PotionTapKind.Selected, potion.Tap(1).Kind);
            Assert.AreEqual(PotionStep.T4, potion.Step);
            PotionTap second = potion.Tap(2);
            Assert.AreEqual(1, second.Pour.Quantity);
            Assert.IsTrue(second.Pour.Won);
            Assert.AreEqual(PotionPhase.Result, potion.Phase);
            Assert.IsTrue(potion.Completed);
            PotionSnapshot saved = Saved(storage);
            Assert.AreEqual(PotionPhase.Result, saved.Phase);
            Assert.AreEqual(S2, saved.Puzzle);
            Assert.IsTrue(saved.Completed);

            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            potion.PourShown();
            Assert.AreEqual(PotionScreen.Result, potion.Screen);
            Assert.IsTrue(potion.TakeWin());
            Assert.IsFalse(potion.TakeWin());
            Assert.AreEqual(2, potion.Puzzle.Moves);
        }

        [Test]
        public void AnotherVesselChangesNothingAndTheSelectedOneLetsGo()
        {
            var storage = new Storage();
            FirstPotion potion = ToLesson(storage);
            int writes = storage.Writes;

            Assert.AreEqual(PotionTapKind.Wrong, potion.Tap(1).Kind);
            Assert.AreEqual(PotionTapKind.Wrong, potion.Tap(2).Kind);
            Assert.AreEqual(PotionCue.Wrong, potion.Cue);
            Assert.AreEqual(PotionTapKind.Ignored, potion.Tap(-1).Kind);
            Assert.AreEqual(S0, potion.Puzzle.State.Encode(4));
            Assert.AreEqual(-1, potion.Puzzle.Selected);

            potion.Tap(0);
            Assert.AreEqual(PotionCue.Step, potion.Cue);

            Assert.AreEqual(PotionTapKind.Wrong, potion.Tap(1).Kind);
            Assert.AreEqual(0, potion.Puzzle.Selected);
            Assert.AreEqual(S0, potion.Puzzle.State.Encode(4));

            Assert.AreEqual(PotionTapKind.Deselected, potion.Tap(0).Kind);
            Assert.AreEqual(PotionStep.T1, potion.Step);
            Assert.AreEqual(writes, storage.Writes);
            Assert.AreEqual(0, potion.Puzzle.Moves);
        }

        [Test]
        public void HelpIsFreeAndAsOftenAsAsked()
        {
            FirstPotion potion = ToLesson(new Storage());
            potion.Tap(0);
            Assert.IsTrue(potion.Help());
            Assert.IsTrue(potion.Help());
            Assert.AreEqual(PotionCue.Help, potion.Cue);
            Assert.AreEqual(2, potion.HelpCount);
            Assert.AreEqual(PotionStep.T2, potion.Step);
            Assert.AreEqual(0, potion.Puzzle.Moves);
            Assert.AreEqual(S0, potion.Puzzle.State.Encode(4));
        }

        [Test]
        public void SkipOpensTheLessonAndMarksNothingDone()
        {
            var storage = new Storage();
            var potion = new FirstPotion(storage, true);
            potion.Begin();
            potion.Next();
            potion.Skip();
            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            Assert.AreEqual(PotionStep.T1, potion.Step);
            Assert.IsFalse(potion.Completed);
            PotionSnapshot saved = Saved(storage);
            Assert.AreEqual(PotionPhase.Lesson, saved.Phase);
            Assert.AreEqual(2, saved.IntroCard);
            Assert.IsFalse(saved.Completed);
        }

        [Test]
        public void TheMenuGoesBackToThePlaceSaved()
        {
            var storage = new Storage();
            var potion = new FirstPotion(storage, true);
            potion.Begin();
            potion.Next();
            potion.Home();
            Assert.AreEqual(PotionStart.Continue, potion.StartKind);
            potion.Begin();
            Assert.AreEqual(PotionScreen.Story, potion.Screen);
            Assert.AreEqual(2, potion.Card);

            potion.Skip();
            potion.Tap(0);
            potion.Tap(2);
            potion.PourShown();
            potion.Tap(1);
            potion.Home();
            Assert.AreEqual(PotionScreen.Menu, potion.Screen);
            Assert.AreEqual(-1, potion.Puzzle.Selected);
            Assert.AreEqual(PotionStart.Continue, potion.StartKind);
            potion.Begin();
            Assert.AreEqual(PotionStep.T3, potion.Step);
        }

        [Test]
        public void ANewProcessComesBackToThePourMade()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = ContractAfterFirstPour;
            var potion = new FirstPotion(storage, false);
            Assert.IsNull(potion.LoadProblem);
            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            Assert.AreEqual(PotionStep.T3, potion.Step);
            Assert.AreEqual(-1, potion.Puzzle.Selected);
            Assert.AreEqual(3, potion.Filled);
            Assert.IsTrue(potion.Sound);
            Assert.AreEqual(1, potion.Puzzle.Moves);

            potion.Tap(1);
            PotionTap last = potion.Tap(2);
            Assert.IsTrue(last.Pour.Won);
            potion.PourShown();

            var again = new FirstPotion(storage, true);
            Assert.AreEqual(PotionScreen.Result, again.Screen);
            Assert.IsTrue(again.Completed);
            Assert.IsFalse(again.TakeWin());
        }

        [Test]
        public void ARepeatIsANewAttemptWithoutTheStory()
        {
            var storage = new Storage();
            FirstPotion potion = ToLesson(storage);
            potion.Tap(0);
            potion.Tap(2);
            potion.PourShown();
            potion.Tap(1);
            potion.Tap(2);
            potion.PourShown();

            potion.Again();
            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            Assert.AreEqual(PotionStep.T1, potion.Step);
            Assert.AreEqual("t00-0002", Saved(storage).AttemptId);
            Assert.IsTrue(Saved(storage).Completed);
            Assert.AreEqual(PotionStart.Continue, potion.StartKind);

            potion.Tap(0);
            potion.Tap(2);
            potion.PourShown();
            potion.Tap(1);
            potion.Tap(2);
            potion.PourShown();
            potion.Home();
            Assert.AreEqual(PotionStart.Repeat, potion.StartKind);
            potion.Begin();
            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            Assert.AreEqual(PotionStep.T1, potion.Step);
            Assert.AreEqual(3, potion.Attempt);
        }

        [Test]
        public void ADamagedSaveFallsBackToItsBackupAndIsKept()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = "{\"schema_version\":1,";
            storage.Files[FirstPotion.BackupKey] = ContractAfterFirstPour;
            var potion = new FirstPotion(storage, true);
            Assert.IsTrue(potion.UsedBackup);
            Assert.IsNotNull(potion.LoadProblem);
            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            Assert.AreEqual(3, potion.Filled);

            potion.Tap(1);
            Assert.IsFalse(storage.Files.ContainsKey(FirstPotion.DamagedKey));
            potion.Tap(2);
            Assert.AreEqual("{\"schema_version\":1,", storage.Files[FirstPotion.DamagedKey]);
            Assert.AreEqual(S2, Saved(storage).Puzzle);
        }

        [Test]
        public void NeitherSaveNorBackupIsE1WithAnExplicitRestart()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = "not a save";
            storage.Files[FirstPotion.BackupKey] = ContractAfterFirstPour.Replace("\"- A =AAAA+3\"", "\"AA AA =AAAA\"");
            var potion = new FirstPotion(storage, true);
            Assert.AreEqual(PotionScreen.LoadFailed, potion.Screen);
            Assert.AreEqual(PotionStep.None, potion.Step);
            Assert.AreEqual(PotionTapKind.Ignored, potion.Tap(0).Kind);

            potion.LeaveLoadFailure();
            Assert.AreEqual(PotionScreen.Menu, potion.Screen);
            Assert.AreEqual(PotionStart.Begin, potion.StartKind);
            Assert.AreEqual(0, storage.Writes);
            Assert.AreEqual("not a save", storage.Files[FirstPotion.Key]);

            var other = new FirstPotion(storage, true);
            other.RestartAfterLoadFailure();
            Assert.AreEqual(PotionScreen.Lesson, other.Screen);
            Assert.AreEqual(PotionStep.T1, other.Step);
            Assert.AreEqual("not a save", storage.Files[FirstPotion.DamagedKey]);
            Assert.AreEqual(S0, Saved(storage).Puzzle);
            Assert.IsFalse(Saved(storage).Completed);
        }

        [TestCase("\"schema_version\":1", "\"schema_version\":2")]
        [TestCase("\"layout_hash\":\"9772", "\"layout_hash\":\"0772")]
        [TestCase("\"level_id\":\"T00\"", "\"level_id\":\"T01\"")]
        [TestCase("\"intro_card\":4", "\"intro_card\":5")]
        [TestCase("\"attempt_id\":\"t00-0001\"", "\"attempt_id\":\"t00-1\"")]
        [TestCase("\"phase\":\"lesson\"", "\"phase\":\"result\"")]
        [TestCase("\"phase\":\"lesson\"", "\"phase\":\"done\"")]
        [TestCase("\"capacity\":4", "\"capacity\":\"4\"")]
        [TestCase(",\"capacity\":4", "")]
        [TestCase("\"t00_completed\":false", "\"t00_completed\":false,\"t00_completed\":true")]
        public void ASnapshotTheLessonCannotReachIsNotUsed(string from, string to)
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = ContractAfterFirstPour.Replace(from, to);
            var potion = new FirstPotion(storage, true);
            Assert.AreEqual(PotionScreen.LoadFailed, potion.Screen);
            Assert.IsNotNull(potion.LoadProblem);
        }

        [Test]
        public void AFailedSaveBlocksPlayUntilTheSameSnapshotIsWritten()
        {
            var storage = new Storage();
            FirstPotion potion = ToLesson(storage);
            potion.Tap(0);
            storage.FailOnce = FirstPotion.Key;
            potion.Tap(2);
            Assert.IsTrue(potion.SaveFailed);
            Assert.AreEqual(S0, Saved(storage).Puzzle);
            potion.Home();
            Assert.AreEqual(PotionScreen.Lesson, potion.Screen);
            potion.PourShown();
            Assert.AreEqual(PotionTapKind.Ignored, potion.Tap(1).Kind);
            Assert.IsFalse(potion.Help());

            Assert.IsTrue(potion.RetrySave());
            Assert.IsFalse(potion.SaveFailed);
            Assert.AreEqual(S1, Saved(storage).Puzzle);
            Assert.AreEqual(1, potion.Puzzle.Moves);
            Assert.AreEqual(PotionTapKind.Selected, potion.Tap(1).Kind);
        }

        [Test]
        public void ARunNotBegunWritesNothingWhenTheAppIsPaused()
        {
            var storage = new Storage();
            var potion = new FirstPotion(storage, true);
            potion.Suspend();
            Assert.IsEmpty(storage.Files);

            potion.Begin();
            int writes = storage.Writes;
            potion.Suspend();
            Assert.AreEqual(writes, storage.Writes);
        }

        [Test]
        public void FlatJsonReadsWhatItWrites()
        {
            string text = FlatJson.Write(new List<KeyValuePair<string, object>>
            {
                new("text", "кавычка \" и \\ и\nстрока"),
                new("number", -12),
                new("flag", true),
            });
            Dictionary<string, object> read = FlatJson.Read(text);
            Assert.AreEqual("кавычка \" и \\ и\nстрока", read["text"]);
            Assert.AreEqual(-12L, read["number"]);
            Assert.AreEqual(true, read["flag"]);
            Assert.AreEqual("é", FlatJson.Read("{\"a\":\"\\u00e9\"}")["a"]);
            Assert.Throws<FormatException>(() => FlatJson.Read("{\"a\":1} x"));
            Assert.Throws<FormatException>(() => FlatJson.Read("{\"a\":1.5}"));
            Assert.Throws<FormatException>(() => FlatJson.Read("{\"a\":null}"));
            Assert.Throws<FormatException>(() => FlatJson.Read("{\"a\":1,\"a\":2}"));
            Assert.Throws<FormatException>(() => FlatJson.Read("{\"a\":{}}"));
        }

        [Test]
        public void TheContractsExampleIsWhatTheLessonWrites()
        {
            var storage = new Storage();
            FirstPotion potion = ToLesson(storage);
            potion.Tap(0);
            potion.Tap(2);
            Dictionary<string, object> written = FlatJson.Read(storage.Files[FirstPotion.Key]);
            Dictionary<string, object> example = FlatJson.Read(ContractAfterFirstPour);
            Assert.AreEqual(example, written);
        }

        [Test]
        public void TheFieldIsLaidOutAsTheReference()
        {
            LiquidShape[] shapes = new[] { new LiquidShape(4, Vessel.Flask), new LiquidShape(4, Vessel.Pear), new LiquidShape(4, Vessel.Vial) };
            var regular = PotionLayout.Of(shapes, 360f, 753f);
            Assert.AreEqual(Math.Round(46f, 3), Math.Round(regular.Scale, 3));
            Assert.AreEqual(Math.Round(563f, 3), Math.Round(regular.Base, 3));
            Same(new BoxU(35.15467f, 417.24350f, 71.024f, 152.28850f), regular.Vessels[0]);
            Same(new BoxU(142.648f, 416.58591f, 74.704f, 152.94609f), regular.Vessels[1]);
            Same(new BoxU(251.98133f, 419.16891f, 74.704f, 150.36309f), regular.Vessels[2]);
            Same(new BoxU(31.15467f, 413.24350f, 79.024f, 160.28850f), regular.Outlines[0]);
            Same(new BoxU(20f, 411.24350f, 101.33333f, 158.75650f), regular.Hits[0]);
            Same(new BoxU(238.66667f, 413.16891f, 101.33333f, 156.83109f), regular.Hits[2]);
            Same(new BoxU(125.33333f, 576f, 109.33333f, 26f), regular.Labels[1]);
            Same(new BoxU(57.66667f, 391.24350f, 26f, 18f), regular.Pointers[0]);
            Same(new BoxU(8f, 178f, 344f, 398f), regular.Motion);

            var small = PotionLayout.Of(shapes, 320f, 640f);
            Assert.AreEqual(Math.Round((450f - 184f) / 6.1f, 3), Math.Round(small.Scale, 3));
            Same(new BoxU(8f, 178f, 304f, 285f), small.Motion);
        }

        private static void Same(BoxU expected, BoxU actual)
        {
            Assert.AreEqual(Math.Round(expected.X, 2), Math.Round(actual.X, 2));
            Assert.AreEqual(Math.Round(expected.Y, 2), Math.Round(actual.Y, 2));
            Assert.AreEqual(Math.Round(expected.Width, 2), Math.Round(actual.Width, 2));
            Assert.AreEqual(Math.Round(expected.Height, 2), Math.Round(actual.Height, 2));
        }
    }
}
