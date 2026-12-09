using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class TelemetryTests
    {
        private static readonly TelemetryBuild Build = new TelemetryBuild("1.0", "483260", "android", "test");

        private static readonly string FirstDone = new PotionSnapshot(1, PotionPhase.Result, 4, "T00", 1, FirstPotion.LayoutHash, "t00-0001", "- - =AAAA+4", true, true, 4).ToJson();
        private static readonly string SecondDone = new BottleSnapshot(1, BottlePhase.Result, "T01", 1, 4, SecondPotion.LayoutHash, "t01-0001", "- - B =AAAA+4", true).ToJson();
        private static readonly string ThirdDone = new CauldronSnapshot(1, CauldronPhase.Result, "T02", 1, 4, ThirdPotion.FixtureHash, "t02-0001", "- - @ =EE+2", true, true).ToJson();

        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public string FailOnce;
            public bool FailAll;

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text)
            {
                if (FailAll || FailOnce == key)
                {
                    FailOnce = null;
                    throw new IOException("the disk is full");
                }

                Files[key] = text;
            }

            public void Delete(string key) => Files.Remove(key);
        }

        private sealed class Sink : IAnalytics
        {
            public readonly List<(string Name, Dictionary<string, string> Fields)> Events = new List<(string, Dictionary<string, string>)>();

            public IEnumerable<string> Names => Events.Select(e => e.Name);

            public void Track(string eventName, IReadOnlyDictionary<string, string> properties = null)
            {
                Events.Add((eventName, properties == null ? new Dictionary<string, string>() : new Dictionary<string, string>(properties)));
            }

            public Dictionary<string, string> Last(string name) => Events.Last(e => e.Name == name).Fields;
        }

        private static PotionCourse Course(Storage storage, PrivacyChoice choice, out Sink sink, out PrivacyService privacy)
        {
            privacy = new PrivacyService(storage);
            privacy.Choose(choice);
            sink = new Sink();
            var course = new PotionCourse(storage, true);
            course.Report(new PlayTelemetry(sink, privacy, Build));
            return course;
        }

        private static void FirstPour(FirstPotion first)
        {
            Assert.AreEqual(PotionTapKind.Selected, first.Tap(0).Kind);
            Assert.AreEqual(PotionTapKind.Poured, first.Tap(2).Kind);
            first.PourShown();
        }

        private static void SecondPour(FirstPotion first)
        {
            Assert.AreEqual(PotionTapKind.Selected, first.Tap(1).Kind);
            Assert.AreEqual(PotionTapKind.Poured, first.Tap(2).Kind);
            first.PourShown();
        }

        private static Storage AfterThird()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = FirstDone;
            storage.Files[SecondPotion.Key] = SecondDone;
            storage.Files[ThirdPotion.Key] = ThirdDone;
            return storage;
        }

        private static void SolveBrew(PotionOrder order)
        {
            var solver = new Solver(order.Field.Puzzle.State, 100000);
            Assert.AreEqual(SolveStatus.Solved, solver.Run());
            foreach (Move move in solver.Solution)
            {
                Assert.AreEqual(TapKind.Selected, order.Tap(move.From).Kind);
                Assert.AreEqual(TapKind.Poured, order.Tap(move.To).Kind);
                order.PourShown();
            }
        }

        [Test]
        public void TheChoiceIsKeptInAFileOfItsOwnAndHoldsForTheRunWhenItCannotBeWritten()
        {
            var storage = new Storage();
            var privacy = new PrivacyService(storage);
            Assert.AreEqual(PrivacyChoice.Unknown, privacy.Choice);

            var heard = new List<PrivacyChoice>();
            privacy.PrivacyChanged += changed => heard.Add(changed.Choice);
            privacy.Choose(PrivacyChoice.Unknown);
            privacy.Choose(PrivacyChoice.Allow);
            privacy.Choose(PrivacyChoice.Allow);
            Assert.AreEqual(new[] { PrivacyChoice.Allow }, heard);
            Assert.AreEqual(new[] { PrivacyService.Key }, storage.Files.Keys.ToArray());
            Assert.AreEqual(PrivacyChoice.Allow, new PrivacyService(storage).Choice);

            storage.FailAll = true;
            privacy.Choose(PrivacyChoice.Deny);
            Assert.AreEqual(PrivacyChoice.Deny, privacy.Choice);
            Assert.IsNotNull(privacy.Problem);
            storage.FailAll = false;
            Assert.AreEqual(PrivacyChoice.Allow, new PrivacyService(storage).Choice);

            storage.Files[PrivacyService.Key] = "maybe";
            Assert.AreEqual(PrivacyChoice.Unknown, new PrivacyService(storage).Choice);
        }

        [Test]
        public void UnderUnknownOrDenyNothingIsToldAndNothingWaitsToBeToldLater()
        {
            foreach (PrivacyChoice choice in new[] { PrivacyChoice.Unknown, PrivacyChoice.Deny })
            {
                PotionCourse course = Course(new Storage(), choice, out Sink sink, out PrivacyService privacy);
                course.Begin();
                course.First.Skip();
                FirstPour(course.First);
                SecondPour(course.First);
                Assert.IsEmpty(sink.Events, choice.ToString());

                privacy.Choose(PrivacyChoice.Allow);
                Assert.IsEmpty(sink.Events, "allowed later, what came before stays untold");
            }
        }

        [Test]
        public void TheFirstLessonTellsItsStartAndItsWrittenWinWithTheBuildsFields()
        {
            PotionCourse course = Course(new Storage(), PrivacyChoice.Allow, out Sink sink, out _);
            course.Begin();
            Assert.IsEmpty(sink.Events, "the story is no lesson");

            course.First.Skip();
            Assert.AreEqual(new[] { "tutorial_start" }, sink.Names);
            Dictionary<string, string> start = sink.Last("tutorial_start");
            Assert.AreEqual("T00", start["lesson_id"]);
            Assert.AreEqual("t00-0001", start["lesson_attempt"]);
            Assert.AreEqual("1.0", start["app_version"]);
            Assert.AreEqual("483260", start["build_number"]);
            Assert.AreEqual("android", start["platform"]);
            Assert.AreEqual("test", start["release_channel"]);
            Assert.AreEqual("local", start["config_revision"]);

            Assert.IsTrue(course.First.Help());
            FirstPour(course.First);
            SecondPour(course.First);
            Assert.AreEqual(new[] { "tutorial_start", "hint_delivered", "tutorial_complete" }, sink.Names);
            Dictionary<string, string> end = sink.Last("tutorial_complete");
            Assert.AreEqual(start["attempt_id"], end["attempt_id"]);
            Assert.AreEqual("false", end["resumed"]);
            Assert.AreEqual("win", end["outcome"]);
            Assert.AreEqual("2", end["moves"]);
            Assert.AreEqual("1", end["hints"]);
            Assert.AreEqual(start["attempt_id"], sink.Last("hint_delivered")["attempt_id"]);
        }

        [Test]
        public void AResultOpenedAgainIsNoNewWinAndAnotherGoIsANewAttempt()
        {
            var storage = new Storage();
            PotionCourse course = Course(storage, PrivacyChoice.Allow, out Sink sink, out _);
            course.Begin();
            course.First.Skip();
            FirstPour(course.First);
            SecondPour(course.First);
            Assert.AreEqual(PotionScreen.Result, course.First.Screen);

            course.First.Again();
            Assert.AreEqual(new[] { "tutorial_start", "tutorial_complete", "tutorial_start" }, sink.Names);
            Assert.AreNotEqual(sink.Events[0].Fields["attempt_id"], sink.Events[2].Fields["attempt_id"]);
            Assert.AreEqual("t00-0002", sink.Events[2].Fields["lesson_attempt"]);
            FirstPour(course.First);
            SecondPour(course.First);
            Assert.AreEqual(sink.Events[2].Fields["attempt_id"], sink.Last("tutorial_complete")["attempt_id"]);

            course.First.Home();
            course.First.Suspend();
            PotionCourse again = Course(storage, PrivacyChoice.Allow, out Sink later, out _);
            Assert.AreEqual(PotionScreen.Result, again.First.Screen);
            again.NextLesson();
            again.Second.BeginLesson();
            Assert.AreEqual(2, sink.Names.Count(n => n == "tutorial_complete"));
            Assert.IsFalse(later.Names.Contains("tutorial_complete"));
            Assert.AreEqual("T01", later.Last("tutorial_start")["lesson_id"]);
        }

        [Test]
        public void AWinWhoseWriteFailedIsToldOnceTheRetryWritesIt()
        {
            var storage = new Storage();
            PotionCourse course = Course(storage, PrivacyChoice.Allow, out Sink sink, out _);
            course.Begin();
            course.First.Skip();
            FirstPour(course.First);
            storage.FailOnce = FirstPotion.Key;
            Assert.AreEqual(PotionTapKind.Selected, course.First.Tap(1).Kind);
            Assert.AreEqual(PotionTapKind.Poured, course.First.Tap(2).Kind);
            Assert.IsTrue(course.First.SaveFailed);
            Assert.IsFalse(sink.Names.Contains("tutorial_complete"), "not written, not won");

            Assert.IsTrue(course.First.RetrySave());
            Assert.IsTrue(course.First.RetrySave());
            Assert.AreEqual(1, sink.Names.Count(n => n == "tutorial_complete"));
        }

        [Test]
        public void AFieldResumedFromItsSaveOrBegunBeforeAllowEndsResumed()
        {
            var storage = new Storage();
            PotionCourse first = Course(storage, PrivacyChoice.Unknown, out Sink before, out PrivacyService privacy);
            first.Begin();
            first.First.Skip();
            FirstPour(first.First);
            privacy.Choose(PrivacyChoice.Allow);
            SecondPour(first.First);
            Assert.AreEqual(new[] { "tutorial_complete" }, before.Names);
            Assert.AreEqual("true", before.Last("tutorial_complete")["resumed"]);

            var resumed = new Storage();
            PotionCourse a = Course(resumed, PrivacyChoice.Unknown, out _, out _);
            a.Begin();
            a.First.Skip();
            FirstPour(a.First);
            a.First.Home();
            PotionCourse b = Course(resumed, PrivacyChoice.Allow, out Sink after, out _);
            b.Begin();
            Assert.AreEqual(PotionScreen.Lesson, b.First.Screen);
            SecondPour(b.First);
            Assert.AreEqual(new[] { "tutorial_complete" }, after.Names);
            Assert.AreEqual("true", after.Last("tutorial_complete")["resumed"]);
        }

        [Test]
        public void RevokingStopsWhatComesNext()
        {
            PotionCourse course = Course(new Storage(), PrivacyChoice.Allow, out Sink sink, out PrivacyService privacy);
            course.Begin();
            course.First.Skip();
            privacy.Choose(PrivacyChoice.Deny);
            FirstPour(course.First);
            SecondPour(course.First);
            Assert.AreEqual(new[] { "tutorial_start" }, sink.Names);
        }

        [Test]
        public void AnOrderTellsItsAcceptanceBrewsHintRestartRitualAndWrittenSeal()
        {
            var storage = AfterThird();
            PotionCourse course = Course(storage, PrivacyChoice.Allow, out Sink sink, out _);
            course.FirstOrderAfterThird();
            PotionOrder order = course.Order;
            Assert.AreEqual(OrderScreen.Request, order.Screen);
            order.Accept();
            Assert.AreEqual(new[] { "order_start", "level_start" }, sink.Names);
            string firstAttempt = sink.Last("level_start")["attempt_id"];
            Assert.AreEqual(order.Card.OrderId, sink.Last("order_start")["order_id"]);
            Assert.AreEqual("0", sink.Last("level_start")["brew_index"]);

            Assert.AreEqual(HintAnswer.Shown, order.Hint());
            Assert.AreEqual(firstAttempt, sink.Last("hint_delivered")["attempt_id"]);
            order.RestartBrew();
            Dictionary<string, string> restart = sink.Last("level_end");
            Assert.AreEqual("restart", restart["outcome"]);
            Assert.AreEqual(firstAttempt, restart["attempt_id"]);
            Assert.AreEqual("false", restart["resumed"]);
            Assert.AreEqual("1", restart["hints"]);
            string secondAttempt = sink.Last("level_start")["attempt_id"];
            Assert.AreNotEqual(firstAttempt, secondAttempt);

            storage.FailOnce = PotionOrder.Key;
            var solver = new Solver(order.Field.Puzzle.State, 100000);
            Assert.AreEqual(SolveStatus.Solved, solver.Run());
            for (int i = 0; i < solver.Solution.Count; i++)
            {
                Move move = solver.Solution[i];
                order.Tap(move.From);
                if (i < solver.Solution.Count - 1)
                {
                    storage.FailOnce = null;
                }
                else
                {
                    storage.FailOnce = PotionOrder.Key;
                }

                order.Tap(move.To);
                order.PourShown();
            }

            Assert.IsTrue(order.SaveFailed);
            Assert.AreEqual(1, sink.Names.Count(n => n == "level_end"), "the win waits for its write");
            Assert.IsTrue(order.RetrySave());
            Dictionary<string, string> win = sink.Last("level_end");
            Assert.AreEqual("win", win["outcome"]);
            Assert.AreEqual(secondAttempt, win["attempt_id"]);
            Assert.AreEqual(solver.Solution.Count.ToString(), win["moves"]);

            order.Next();
            SolveBrew(order);
            order.Next();
            SolveBrew(order);
            order.Next();
            Assert.AreEqual("ritual_start", sink.Names.Last());
            for (int flask = 0; flask < PotionOrder.BatchCount; flask++)
            {
                Assert.IsTrue(order.PourIn(flask));
                order.PourInShown();
            }

            Assert.IsTrue(order.Seal());
            Dictionary<string, string> done = sink.Last("order_complete");
            Assert.AreEqual(order.OrderStars.ToString(), done["stars"]);
            Assert.AreEqual(order.TotalStars.ToString(), done["stars_total"]);
            Assert.AreEqual(4, sink.Names.Count(n => n == "level_start"));
            Assert.AreEqual(4, sink.Names.Count(n => n == "level_end"));
            Assert.AreEqual(1, sink.Names.Count(n => n == "order_complete"));

            order.RevealShown();
            order.Home();
            PotionCourse again = Course(storage, PrivacyChoice.Allow, out Sink later, out _);
            again.Begin();
            Assert.AreEqual(OrderScreen.Result, again.Order.Screen);
            Assert.IsFalse(later.Names.Contains("order_complete"));
        }

        [Test]
        public void ASaveThatCameBackFromItsBackupOrNotAtAllIsToldWithoutItsText()
        {
            var storage = new Storage();
            storage.Files[FirstPotion.Key] = "{ not a save";
            storage.Files[FirstPotion.BackupKey] = FirstDone;
            storage.Files[SecondPotion.Key] = "{ broken";
            Course(storage, PrivacyChoice.Allow, out Sink sink, out _);
            Assert.AreEqual(new[] { "save_recovery", "save_recovery" }, sink.Names);
            Assert.AreEqual(FirstPotion.Key, sink.Events[0].Fields["save"]);
            Assert.AreEqual("backup", sink.Events[0].Fields["outcome"]);
            Assert.AreEqual(SecondPotion.Key, sink.Events[1].Fields["save"]);
            Assert.AreEqual("refused", sink.Events[1].Fields["outcome"]);
            Assert.IsFalse(sink.Events.SelectMany(e => e.Fields.Values).Any(v => v.Contains("{")), "no save's text leaves");

            Course(new Storage(), PrivacyChoice.Allow, out Sink clean, out _);
            Assert.IsEmpty(clean.Events, "a fresh start or a save read as it was is no recovery");
        }

        [Test]
        public void AnEventsFieldsAreOneLineOfJsonWithNumbersAndFlagsAsThemselves()
        {
            var fields = new Dictionary<string, string>
            {
                ["moves"] = "12",
                ["resumed"] = "false",
                ["build_number"] = "20261202-1519-1fa1c088",
                ["code"] = "007",
                ["big"] = "12345678901",
                ["note"] = "a \"quoted\" \\ line\n",
            };
            Assert.AreEqual("{\"moves\":12,\"resumed\":false,\"build_number\":\"20261202-1519-1fa1c088\",\"code\":\"007\",\"big\":\"12345678901\","
                + "\"note\":\"a \\\"quoted\\\" \\\\ line\\u000a\"}", EventJson.Write(fields));
            Assert.AreEqual("{}", EventJson.Write(null));
        }

        [Test]
        public void TheMixesSayWhetherTheLessonAskedForThem()
        {
            var sink = new Sink();
            var privacy = new PrivacyService(new Storage());
            privacy.Choose(PrivacyChoice.Allow);
            var telemetry = new PlayTelemetry(sink, privacy, Build);
            telemetry.MixesOpened(ThirdPotion.LevelId, -1, true);
            telemetry.MixesOpened("TOBIAS-WARM", 1, false);
            Assert.AreEqual("required", sink.Events[0].Fields["kind"]);
            Assert.AreEqual("T02", sink.Events[0].Fields["lesson_id"]);
            Assert.AreEqual("voluntary", sink.Events[1].Fields["kind"]);
            Assert.AreEqual("TOBIAS-WARM", sink.Events[1].Fields["order_id"]);
            Assert.AreEqual("1", sink.Events[1].Fields["brew_index"]);
        }
    }
}
