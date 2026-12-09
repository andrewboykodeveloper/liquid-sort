using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiquidSort.Core;
using LiquidSort.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LiquidSort.Tests
{
    public sealed class ShippedPathTest
    {
        private AppPlayer _player;

        [SetUp]
        public void Fresh()
        {
            _player = new AppPlayer(Path.Combine(Application.temporaryCachePath, "shipped-path"));
        }

        [TearDown]
        public void Clean()
        {
            _player.Dispose();
            AnalyticsBackends.Native = null;
            AnalyticsBackends.Key = null;
        }

        [UnityTest]
        public IEnumerator TheWholePathToTobiasResultTellsItsEventsOnceAllowed()
        {
            var trace = new TraceBackend();
            AnalyticsBackends.Native = () => trace;
            AnalyticsBackends.Key = "test-key";
            yield return _player.Open();
            yield return _player.Until(() => _player.Root.Screens.CurrentDialog == UiNames.PrivacyDialog, "the privacy question");
            yield return _player.Press(UiNames.PrivacyAllow);
            Assert.That(trace.Started, Is.True);

            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopRight);
            yield return FirstLesson();
            yield return Card(TextKeys.PotionResultTitle, TextKeys.PotionNextLesson);
            yield return _player.Press(UiNames.PotionCardMain);

            yield return Card(TextKeys.EntryJasper, TextKeys.BottleBegin);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return _player.Board(UiNames.PotionBottleBoard);
            yield return _player.Field(4);
            yield return _player.Tap(0);
            yield return _player.Spotlight(TextKeys.BottleB2);
            yield return Poured(SecondPotion.Spare);
            yield return _player.Pour(0, SecondPotion.Goal);
            yield return _player.Pour(1, SecondPotion.Goal);
            yield return Card(TextKeys.BottleWinTitle, TextKeys.PotionNextLesson);
            yield return _player.Press(UiNames.PotionCardMain);

            yield return Card(TextKeys.EntryJasper, TextKeys.CauldronBegin);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return _player.Board(UiNames.PotionCauldronBoard);
            yield return _player.Field(4);
            yield return _player.Spotlight(TextKeys.CauldronFind);
            yield return _player.Press(UiNames.PotionCauldronMixes);
            yield return _player.Press(UiNames.PotionCauldronSheetLearned);
            yield return _player.Spotlight(TextKeys.CauldronC1);
            yield return _player.Pour(ThirdPotion.Red, ThirdPotion.Cauldron);
            yield return _player.Pour(ThirdPotion.Blue, ThirdPotion.Cauldron);
            yield return _player.Pour(ThirdPotion.Cauldron, ThirdPotion.Goal);
            yield return Card(TextKeys.CauldronWinTitle, TextKeys.OrderFirst);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return Card(OrderBook.First.Title, TextKeys.OrderAccept);
            yield return Visit();

            yield return _player.Board(UiNames.PotionOrderBoard);
            yield return _player.Until(() => _player.Spotlit, "the first meeting with the hints");
            for (int batch = 0; batch < PotionOrder.BatchCount; batch++)
            {
                yield return Brew(OrderBook.First, batch);
                yield return _player.Board(UiNames.PotionBatchBoard);
                yield return _player.Press(UiNames.PotionBatchMain);
            }

            yield return Ritual();
            yield return Spell();

            foreach ((string name, Dictionary<string, string> fields) in trace.Events)
            {
                Debug.Log("analytics trace: " + name + " " + EventJson.Write(fields));
            }

            Assert.That(trace.Events.Select(e => e.Name), Is.EqualTo(new[]
            {
                "tutorial_start", "tutorial_complete", "tutorial_start", "tutorial_complete", "tutorial_start", "mix_recipe_open", "tutorial_complete",
                "order_start", "level_start", "level_end", "level_start", "level_end", "level_start", "level_end", "ritual_start", "order_complete",
            }));
            Assert.That(trace.Events.Where(e => e.Fields.ContainsKey("resumed")).Select(e => e.Fields["resumed"]), Is.All.EqualTo("false"));
            Assert.That(trace.Events[5].Fields["kind"], Is.EqualTo("required"));
            for (int i = 0; i < trace.Events.Count; i++)
            {
                if (trace.Events[i].Name == "level_end" || trace.Events[i].Name == "tutorial_complete")
                {
                    string start = trace.Events[i].Name == "level_end" ? "level_start" : "tutorial_start";
                    var opened = trace.Events.Take(i).Last(e => e.Name == start);
                    Assert.That(trace.Events[i].Fields["attempt_id"], Is.EqualTo(opened.Fields["attempt_id"]), trace.Events[i].Name + " pairs with its start");
                }
            }

            Assert.That(trace.Events.Select(e => e.Fields["platform"]).Distinct(), Is.EqualTo(new[] { "editor" }));
        }

        private sealed class TraceBackend : IAnalyticsBackend
        {
            public readonly List<(string Name, Dictionary<string, string> Fields)> Events = new List<(string, Dictionary<string, string>)>();

            public bool Started { get; private set; }

            public string Name => "the test's trace";

            public void Activate(string key, TelemetryBuild build) => Started = true;

            public void SetSending(bool on)
            {
            }

            public void Report(string name, IReadOnlyDictionary<string, string> fields) => Events.Add((name, new Dictionary<string, string>(fields)));
        }

        [UnityTest]
        public IEnumerator TheAppOpensOnTheMainMenuWithOneMainButtonOverTheStory()
        {
            yield return _player.Open();
            Assert.That(_player.Shown(UiNames.Home), Is.True);
            Assert.That(_player.Takes(UiNames.Play), Is.True);
            Assert.That(_player.Shown(UiNames.Orders), Is.False, "the whole app has one main button");
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Text(TextKeys.PathStory)));
        }

        [UnityTest]
        public IEnumerator PlayOpensTheArrivalAndJaspersWordsLeadToTheFirstLesson()
        {
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return _player.Until(() => _player.Shown(UiNames.ShopLetter), "Elian's letter over the street");
            Assert.That(_player.Words(UiNames.ShopLetterTitle), Is.EqualTo(_player.Text(TextKeys.PotionLetterTitle)));
            Assert.That(_player.Words(UiNames.ShopMainLabel), Is.EqualTo(_player.Text(TextKeys.PotionNext)));
            yield return _player.Press(UiNames.ShopMain);
            string atDoor = _player.Text(TextKeys.PotionSpeech2) + " " + _player.Text(TextKeys.PotionSpeech3);
            yield return _player.Until(() => _player.Shown(UiNames.ShopSay) && Said() == atDoor, "wet Jasper's two lines at the door");
            Assert.That(_player.Words(UiNames.ShopMainLabel), Is.EqualTo(_player.Text(TextKeys.PotionEnter)));
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Until(() => Said() == _player.Text(TextKeys.PotionSpeech4), "Jasper's ask inside the shop");
            Assert.That(_player.Words(UiNames.ShopMainLabel), Is.EqualTo(_player.Text(TextKeys.PotionHelpJasper)));
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Board(UiNames.PotionLessonBoard);
            yield return _player.Field(3);
            Assert.That(_player.Shown(UiNames.Shop), Is.False, "the lesson is the path's own screen");
        }

        [UnityTest]
        public IEnumerator TheFirstLessonIsBrewedByTwoPoursIntoTheRecipeVessel()
        {
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopRight);
            yield return FirstLesson();
            Assert.That(_player.Spotlights, Is.EqualTo(Texts(TextKeys.PotionT1, TextKeys.PotionT2, TextKeys.CoachRecipeChecks)));
            Assert.That(_player.Words(UiNames.PotionCardTitle), Is.EqualTo(_player.Text(TextKeys.PotionResultTitle)));
            Assert.That(_player.Words(UiNames.PotionCardMainLabel), Is.EqualTo(_player.Text(TextKeys.PotionNextLesson)));
            Assert.That(_player.Takes(UiNames.PotionCardHome), Is.True);

            yield return _player.Press(UiNames.PotionCardAgain);
            yield return _player.Board(UiNames.PotionLessonBoard);
            yield return _player.Until(() => AsDrawn(PuzzleState.Decode(FirstPotion.Layout, FirstPotion.Capacity)), "the first lesson laid out anew");
        }

        [UnityTest]
        public IEnumerator TheFirstPotionIsKeptAcrossARestart()
        {
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopRight);
            yield return FirstLesson();

            yield return _player.Open();
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Format(TextKeys.PathLesson, 2, 3)));
            yield return _player.Press(UiNames.Play);
            yield return Card(TextKeys.PotionResultTitle, TextKeys.PotionNextLesson);
        }

        [UnityTest]
        public IEnumerator TheSecondLessonFreesTheRecipeByTheSpareVessel()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return Card(TextKeys.PotionResultTitle, TextKeys.PotionNextLesson);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return Card(TextKeys.EntryJasper, TextKeys.BottleBegin);
            Assert.That(_player.Words(UiNames.PotionCardText), Is.EqualTo(_player.Text(TextKeys.BottleBrief)));
            yield return _player.Press(UiNames.PotionCardMain);
            yield return _player.Board(UiNames.PotionBottleBoard);
            yield return _player.Field(4);
            yield return _player.Tap(0);
            yield return _player.Spotlight(TextKeys.BottleB2);
            yield return Poured(SecondPotion.Spare);
            yield return _player.Pour(0, SecondPotion.Goal);
            yield return _player.Spotlight(TextKeys.CoachRecipeChecks);
            yield return _player.Pour(1, SecondPotion.Goal);
            yield return Card(TextKeys.BottleWinTitle, TextKeys.PotionNextLesson);
            Assert.That(_player.Spotlights, Is.EqualTo(Texts(TextKeys.BottleB2, TextKeys.CoachRecipeChecks)));
        }

        [UnityTest]
        public IEnumerator TheThirdLessonMixesTheEssenceInTheCauldronOnceTheRecipeIsSeen()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            yield return _player.Open();
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Format(TextKeys.PathLesson, 3, 3)));
            yield return _player.Press(UiNames.Play);
            yield return Card(TextKeys.BottleWinTitle, TextKeys.PotionNextLesson);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return Card(TextKeys.EntryJasper, TextKeys.CauldronBegin);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return _player.Board(UiNames.PotionCauldronBoard);
            yield return _player.Field(4);
            yield return _player.Spotlight(TextKeys.CauldronFind);
            yield return _player.Press(UiNames.PotionCauldronMixes);
            yield return _player.Press(UiNames.PotionCauldronSheetLearned);
            yield return _player.Spotlight(TextKeys.CauldronC1);
            yield return _player.Pour(ThirdPotion.Red, ThirdPotion.Cauldron);
            yield return _player.Pour(ThirdPotion.Blue, ThirdPotion.Cauldron);
            yield return _player.Pour(ThirdPotion.Cauldron, ThirdPotion.Goal);
            yield return Card(TextKeys.CauldronWinTitle, TextKeys.OrderFirst);
            Assert.That(_player.Spotlights, Is.EqualTo(Texts(TextKeys.CauldronFind, TextKeys.CauldronC1)));
            yield return _player.Press(UiNames.PotionCardMain);
            yield return Card(OrderBook.First.Title, TextKeys.OrderAccept);
            Assert.That(_player.Words(UiNames.PotionCardText), Is.EqualTo(_player.Text(OrderBook.First.Request)));
        }

        [UnityTest]
        public IEnumerator TobiasOrderIsBrewedFromItsFieldsThroughTheRitualAndTheSpell()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            yield return _player.Open();
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Text(OrderBook.First.Heading)));
            yield return _player.Press(UiNames.Play);
            yield return Card(TextKeys.CauldronWinTitle, TextKeys.OrderFirst);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return Card(OrderBook.First.Title, TextKeys.OrderAccept);
            yield return Visit();
            yield return _player.Board(UiNames.PotionOrderBoard);
            yield return _player.Until(() => _player.Spotlit, "the first meeting with the hints");
            Assert.That(_player.Spotlights, Is.EqualTo(Texts(TextKeys.CoachHints)));
            for (int batch = 0; batch < PotionOrder.BatchCount; batch++)
            {
                yield return Brew(OrderBook.First, batch);
                yield return _player.Board(UiNames.PotionBatchBoard);
                Assert.That(_player.Words(UiNames.PotionBatchStage), Is.EqualTo(_player.Format(TextKeys.OrderStageDone, batch + 1, PotionOrder.BatchCount)));
                Assert.That(_player.Words(UiNames.PotionBatchNote), Is.EqualTo(_player.Text(TextKeys.OrderNotePerfect)), "the shortest brew is perfect");
                yield return _player.Until(() => Lit() == PotionOrder.MaxStars, "three stars lit");
                bool last = batch == PotionOrder.BatchCount - 1;
                Assert.That(_player.Words(UiNames.PotionBatchMainLabel), Is.EqualTo(_player.Text(last ? TextKeys.OrderToBowl : TextKeys.OrderNext)));
                yield return _player.Press(UiNames.PotionBatchMain);
            }

            yield return Ritual();
            yield return Spell();
            Assert.That(_player.Spotlights, Is.EqualTo(Texts(TextKeys.CoachHints, TextKeys.CoachRecipeChecks)));
            yield return HandedOver();
            Assert.That(_player.Words(UiNames.ShopResultScore), Is.EqualTo(_player.Format(TextKeys.ShopScore, 9, 9)), "the score written, the shortest brews' 9 of 9");
            Assert.That(_player.Takes(UiNames.ShopFirst), Is.True, "to the next guest");
            Assert.That(_player.Takes(UiNames.ShopSecond), Is.True, "the map");
            Assert.That(_player.Takes(UiNames.ShopRight), Is.True, "brew again");
            Assert.That(_player.Takes(UiNames.ShopLeft), Is.True, "the menu");
        }

        [UnityTest]
        public IEnumerator TheSpellIsCastFromASaveWithTheThreeFlasksIn()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, PotionOrder.Key, "tobias-ritual-3");
            _player.Keep(_player.PathFolder, FirstMeetings.Key, "first-meetings");
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Board(UiNames.PotionRitualBoard);
            Assert.That(_player.Words(UiNames.PotionRitualCount), Is.EqualTo(_player.Format(TextKeys.OrderInBowl, PotionOrder.BatchCount, PotionOrder.BatchCount)));
            yield return Spell();
        }

        [UnityTest]
        public IEnumerator AnOrderDoneLeadsToTheNextVisitor()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, PotionOrder.Key, "tobias-result");
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return HandedOver();
            yield return _player.Press(UiNames.ShopFirst);
            OrderCard next = OrderBook.At(1);
            yield return Card(next.Title, TextKeys.OrderAccept);
            Assert.That(_player.Words(UiNames.PotionCardText), Is.EqualTo(_player.Text(next.Request)));
            yield return PastTheDoor();
            yield return _player.Until(() => Said() == _player.Text(next.Request), "Greta's own request in the shop");
        }

        [UnityTest]
        public IEnumerator AnOrderDoneIsBrewedAgainFromItsRequest()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, PotionOrder.Key, "tobias-result");
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return HandedOver();
            yield return _player.Press(UiNames.ShopRight);
            yield return Card(OrderBook.First.Title, TextKeys.OrderAccept);
            yield return _player.Until(() => _player.Takes(UiNames.ShopFirst), "his request in the shop again, with no knock");
        }

        [UnityTest]
        public IEnumerator TheFifthOrdersFirstFieldIsBrewedThroughItsFog()
        {
            OrderCard card = OrderBook.At(OrderBook.Handmade);
            Assert.That(Start(card, 0).HasHidden, Is.True, "fog on the first field");
            yield return Request(card);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return _player.Board(UiNames.PotionOrderBoard);
            yield return _player.Until(() => _player.Spotlit, "the first meeting with the fog");
            Assert.That(_player.Spotlights, Is.EqualTo(Texts(TextKeys.CoachFog)));
            yield return Brew(card, 0);
            yield return _player.Board(UiNames.PotionBatchBoard);
        }

        [UnityTest]
        public IEnumerator TheSeventhOrdersSealIsBrokenOnItsField()
        {
            OrderCard card = OrderBook.At(OrderBook.Handmade + 2);
            int sealedBrew = Start(card, 1).HasLids ? 1 : 2;
            Assert.That(Start(card, sealedBrew).HasLids, Is.True, "a seal on the second field or the third");
            yield return Request(card);
            yield return _player.Press(UiNames.PotionCardMain);
            for (int batch = 0; batch <= sealedBrew; batch++)
            {
                yield return Brew(card, batch);
                yield return _player.Board(UiNames.PotionBatchBoard);
                if (batch < sealedBrew)
                {
                    yield return _player.Press(UiNames.PotionBatchMain);
                }
            }

            Assert.That(_player.Spotlights, Does.Contain(_player.Text(TextKeys.CoachSeal)));
        }

        private IEnumerator Request(OrderCard card)
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, FirstMeetings.Key, "first-meetings");
            var request = new OrderSnapshot(OrderSnapshot.Version, card.OrderId, card.Revision, OrderPhase.Request, 0, card.Brews[0].LayoutHash, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
            _player.Write(_player.PathFolder, PotionOrder.Key, request.ToJson());
            yield return _player.Open();
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Text(card.Heading)));
            yield return _player.Press(UiNames.Play);
            yield return Card(card.Title, TextKeys.OrderAccept);
            Assert.That(_player.Words(UiNames.PotionCardText), Is.EqualTo(_player.Text(card.Request)));
        }

        [UnityTest]
        public IEnumerator TheFieldsHintAndUndoWorkAndTheHintCostsAStar()
        {
            yield return FirstField();
            OrderBrew brew = OrderBook.First.Brews[0];
            PuzzleState start = Start(0);
            Assert.That(_player.Words(UiNames.PotionOrderHintCount), Is.EqualTo(PotionOrder.HintBudget.ToString()));
            yield return _player.Press(UiNames.PotionOrderHint);
            yield return _player.Until(() => _player.Words(UiNames.PotionOrderHintCount) == (PotionOrder.HintBudget - 1).ToString(), "a hint spent");

            IReadOnlyList<Move> solution = Solution(start);
            yield return _player.Pour(solution[0].From, solution[0].To);
            Assert.That(AsDrawn(start), Is.False, "the pour is drawn");
            yield return _player.Press(UiNames.PotionOrderUndo);
            yield return _player.Until(() => AsDrawn(start), "the pour taken back");

            foreach (Move move in solution)
            {
                yield return _player.Pour(move.From, move.To);
            }

            yield return _player.Board(UiNames.PotionBatchBoard);
            Assert.That(_player.Words(UiNames.PotionBatchNote), Is.EqualTo(_player.Text(TextKeys.OrderNoteHint)));
            int stars = brew.StarsFor(solution.Count, 1);
            yield return _player.Until(() => Lit() == stars, stars + " stars lit");
            yield return Wait(2f);
            Assert.That(Lit(), Is.EqualTo(stars), "the stars lit stay so");
        }

        [UnityTest]
        public IEnumerator ThePauseOnABrewResumesAndLaysTheBrewOutAnew()
        {
            yield return FirstField();
            PuzzleState start = Start(0);
            Move first = Solution(start)[0];
            yield return _player.Pour(first.From, first.To);
            yield return _player.Press(UiNames.PotionOrderPause);
            yield return _player.Board(UiNames.PotionPauseBoard);
            Assert.That(_player.Takes(UiNames.PotionPauseRestart), Is.True, "a brew can be laid out anew");
            yield return _player.Press(UiNames.PotionPauseResume);
            yield return _player.Until(() => !_player.Shown(UiNames.PotionPauseBoard), "the pause closed");
            Assert.That(AsDrawn(start), Is.False, "the pour stays");

            yield return _player.Press(UiNames.PotionOrderPause);
            yield return _player.Board(UiNames.PotionPauseBoard);
            yield return _player.Press(UiNames.PotionPauseRestart);
            yield return _player.Until(() => !_player.Shown(UiNames.PotionPauseBoard) && AsDrawn(start), "the brew laid out anew");
        }

        private IEnumerator FirstField()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, FirstMeetings.Key, "first-meetings");
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return Card(TextKeys.CauldronWinTitle, TextKeys.OrderFirst);
            yield return _player.Press(UiNames.PotionCardMain);
            yield return Card(OrderBook.First.Title, TextKeys.OrderAccept);
            yield return Visit();
            yield return _player.Board(UiNames.PotionOrderBoard);
            yield return _player.Field(Start(0).BottleCount);
        }

        private static PuzzleState Start(int batch)
        {
            return Start(OrderBook.First, batch);
        }

        private static PuzzleState Start(OrderCard card, int batch)
        {
            LevelInfo level = card.LevelOf(batch);
            return PuzzleState.Decode(level.Layout, level.Capacity);
        }

        private string[] Texts(params string[] keys)
        {
            string[] texts = new string[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                texts[i] = _player.Text(keys[i]);
            }

            return texts;
        }

        private static System.Collections.Generic.IReadOnlyList<Move> Solution(PuzzleState start)
        {
            var solver = new Solver(start, 400000);
            Assert.That(solver.Run(), Is.EqualTo(SolveStatus.Solved));
            return solver.Solution;
        }

        [UnityTest]
        public IEnumerator ABrewIsLeftAndTakenUpWhereItStood()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, PotionOrder.Key, "tobias-field-1");
            _player.Keep(_player.PathFolder, FirstMeetings.Key, "first-meetings");
            yield return _player.Open();
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Text(OrderBook.First.Heading)));
            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Board(UiNames.PotionOrderBoard);
            LevelInfo level = OrderBook.First.LevelOf(1);
            yield return _player.Field(PuzzleState.Decode(level.Layout, level.Capacity).BottleCount);
            yield return Wait(1.5f);
            Assert.That(_player.Spotlit, Is.False, "the hints were met before");

            yield return _player.Press(UiNames.PotionOrderMixes);
            yield return _player.Until(() => _player.Shown(UiNames.PotionOrderSheet), "the sheet of mixes");
            yield return _player.Press(UiNames.PotionOrderSheetClose);
            yield return _player.Until(() => !_player.Shown(UiNames.PotionOrderSheet), "the sheet put away");
            yield return Brew(OrderBook.First, 1);
            yield return _player.Board(UiNames.PotionBatchBoard);
            yield return _player.Press(UiNames.PotionBatchMain);
            yield return _player.Board(UiNames.PotionOrderBoard);
            yield return _player.Press(UiNames.PotionOrderPause);
            yield return _player.Board(UiNames.PotionPauseBoard);
            yield return _player.Press(UiNames.PotionPauseHome);
            yield return _player.Until(() => _player.Takes(UiNames.Play), "the main menu");
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Text(OrderBook.First.Heading)));
        }

        [UnityTest]
        public IEnumerator TheBackKeyPausesALessonAndLeavesAResult()
        {
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return _player.Press(UiNames.ShopRight);
            yield return _player.Board(UiNames.PotionLessonBoard);
            yield return _player.Field(3);
            yield return _player.Back();
            yield return _player.Board(UiNames.PotionPauseBoard);
            yield return _player.Back();
            yield return _player.Until(() => !_player.Shown(UiNames.PotionPauseBoard), "the pause closed");
            yield return _player.Pour(0, FirstPotion.Goal);
            yield return _player.Pour(1, FirstPotion.Goal);
            yield return Card(TextKeys.PotionResultTitle, TextKeys.PotionNextLesson);
            yield return _player.Back();
            yield return _player.Until(() => _player.Takes(UiNames.Play), "the main menu");
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Format(TextKeys.PathLesson, 2, 3)));
        }

        private IEnumerator FirstLesson()
        {
            yield return _player.Board(UiNames.PotionLessonBoard);
            yield return _player.Field(3);
            yield return _player.Spotlight(TextKeys.PotionT1);
            yield return _player.Tap(0);
            yield return _player.Spotlight(TextKeys.PotionT2);
            yield return Poured(FirstPotion.Goal);
            yield return _player.Spotlight(TextKeys.CoachRecipeChecks);
            yield return _player.Pour(1, FirstPotion.Goal);
            yield return _player.Board(UiNames.PotionCardBoard);
        }

        private IEnumerator Poured(int into)
        {
            yield return _player.Tap(into);
            yield return _player.Until(() => _player.Root.Board.Busy, "a pour into " + into);
            yield return _player.Until(() => !_player.Root.Board.Busy, "the pour into " + into + " drawn");
        }

        private IEnumerator Visit()
        {
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Press(UiNames.ShopBeat);
            yield return _player.Press(UiNames.ShopFirst);
        }

        private IEnumerator HandedOver()
        {
            yield return _player.Until(() => _player.Takes(UiNames.ShopBeat) || _player.Takes(UiNames.ShopFirst), "the hand-over in the shop");
            if (_player.Takes(UiNames.ShopBeat))
            {
                yield return _player.Press(UiNames.ShopBeat);
            }

            yield return _player.Until(() => _player.Takes(UiNames.ShopFirst), "the result in the shop");
        }

        private IEnumerator PastTheDoor()
        {
            yield return _player.Until(() => _player.Takes(UiNames.ShopBeat) || _player.Takes(UiNames.ShopFirst), "Greta's door or her request");
            if (_player.Takes(UiNames.ShopBeat))
            {
                yield return _player.Press(UiNames.ShopBeat);
            }
        }

        private string Said()
        {
            return _player.Ui.Q<Label>(UiNames.ShopSayText).text;
        }

        private IEnumerator Card(string title, string main)
        {
            yield return _player.Board(UiNames.PotionCardBoard);
            yield return _player.Until(() => _player.Words(UiNames.PotionCardTitle) == _player.Text(title), "the card " + title);
            Assert.That(_player.Words(UiNames.PotionCardMainLabel), Is.EqualTo(_player.Text(main)));
        }

        private IEnumerator Brew(OrderCard card, int batch)
        {
            yield return _player.Board(UiNames.PotionOrderBoard);
            LevelInfo level = card.LevelOf(batch);
            var start = PuzzleState.Decode(level.Layout, level.Capacity);
            yield return _player.Field(start.BottleCount);
            var solver = new Solver(start, 400000);
            Assert.That(solver.Run(), Is.EqualTo(SolveStatus.Solved), "brew " + batch);
            foreach (Move move in solver.Solution)
            {
                yield return _player.Pour(move.From, move.To);
            }
        }

        private IEnumerator Ritual()
        {
            string[] vials = { UiNames.PotionRitualVial0, UiNames.PotionRitualVial1, UiNames.PotionRitualVial2 };
            yield return _player.Board(UiNames.PotionRitualBoard);
            for (int i = 0; i < vials.Length; i++)
            {
                string vial = vials[i];
                int poured = i + 1;
                yield return _player.PressUntil(vial, () => _player.Ui.Q(vial).ClassListContains(PickedClass), "flask " + i + " taken");
                yield return _player.Press(UiNames.PotionRitualBowl);
                yield return _player.Until(() => _player.Words(UiNames.PotionRitualCount) == _player.Format(TextKeys.OrderInBowl, poured, PotionOrder.BatchCount), "flask " + i + " in the cauldron");
            }
        }

        private IEnumerator Spell()
        {
            VisualElement board = _player.Ui.Q(UiNames.PotionRitualBoard);
            VisualElement touch = _player.Ui.Q(UiNames.PotionRitualSpellTouch);
            yield return _player.Until(() => AppPlayer.Shown(touch) && _player.Words(UiNames.PotionRitualSpellTitle) == _player.Text(TextKeys.SpellSignTitle), "the spell's signs");
            for (int sweep = 0; sweep < 12 && _player.Words(UiNames.PotionRitualSpellTitle) == _player.Text(TextKeys.SpellSignTitle); sweep++)
            {
                yield return Wait(1.2f);
                Assert.That(_player.OnTop(touch, board.LocalToWorld(SignArea.center)), Is.True, "a finger over the signs meets the spell first");
                _player.Sweep(touch, board, SignArea, 34f);
            }

            yield return _player.Until(() => _player.Words(UiNames.PotionRitualSpellTitle) == _player.Text(TextKeys.SpellFinaleTitle), "the spell's finale");
            for (int tap = 0; tap < 200 && !_player.Shown(UiNames.PotionResultBoard); tap++)
            {
                if (AppPlayer.Shown(touch))
                {
                    _player.TapOn(touch, board, SignArea.center);
                }

                yield return null;
                yield return null;
            }

            yield return _player.Board(UiNames.PotionResultBoard, 40f);
        }

        private bool AsDrawn(PuzzleState state)
        {
            BoardView board = _player.Root.Board;
            if (board.Busy || board.Count != state.BottleCount)
            {
                return false;
            }

            for (int b = 0; b < state.BottleCount; b++)
            {
                if (Mathf.Abs(board.Amount(b) - state.Size(b)) > 0.001f)
                {
                    return false;
                }
            }

            return true;
        }

        private int Lit()
        {
            int lit = 0;
            foreach (string medal in new[] { UiNames.PotionBatchStar0, UiNames.PotionBatchStar1, UiNames.PotionBatchStar2 })
            {
                lit += _player.Ui.Q(medal).ClassListContains(MedalOnClass) ? 1 : 0;
            }

            return lit;
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        private static readonly Rect SignArea = Rect.MinMaxRect(60f, 480f, 1020f, 1900f);

        private const string PickedClass = "potion-ritual-picked";
        private const string MedalOnClass = "ov-medal-on";
    }
}
