using System.Collections;
using System.IO;
using LiquidSort.Core;
using LiquidSort.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LiquidSort.Tests
{
    public sealed class ShopRouteTest
    {
        private AppPlayer _player;

        [SetUp]
        public void Fresh()
        {
            _player = new AppPlayer(Path.Combine(Application.temporaryCachePath, "shop-route"));
        }

        [TearDown]
        public void Clean()
        {
            _player.Dispose();
        }

        [UnityTest]
        public IEnumerator TheMapAfterTobiasShowsHisStarsAndGoesBackWhereItWasOpened()
        {
            Lessons();
            OrderCard tobias = OrderBook.First;
            var result = new OrderSnapshot(OrderSnapshot.Version, tobias.OrderId, tobias.Revision, OrderPhase.Result, 2, tobias.Brews[2].LayoutHash, string.Empty, string.Empty,
                "base,spark,binder", "base,spark,binder", tobias.ReceiptKey, "3,2,2", "0,0,0");
            _player.Write(_player.PathFolder, PotionOrder.Key, result.ToJson());
            yield return _player.Open();
            yield return _player.Press(UiNames.Play);
            yield return HandedOver();
            string seven = _player.Format(TextKeys.ShopScore, 7, 9);
            Assert.That(_player.Words(UiNames.ShopResultScore), Is.EqualTo(seven), "the score as written, not an example");

            yield return _player.Press(UiNames.ShopSecond);
            yield return _player.Until(() => _player.Takes(UiNames.MapMain), "the map");
            Assert.That(_player.Words(UiNames.MapNode0State), Is.EqualTo(seven));
            Assert.That(_player.Words(UiNames.MapNode1State), Is.EqualTo(_player.Text(TextKeys.MapNow)));
            Assert.That(_player.Words(UiNames.MapNode2State), Is.EqualTo(_player.Text(TextKeys.MapNext)));
            Assert.That(_player.Words(UiNames.MapNode3State), Is.EqualTo(_player.Text(TextKeys.MapLocked)));
            Assert.That(_player.Words(UiNames.MapStripCount), Is.EqualTo(_player.Format(TextKeys.MapCount, 1)));

            yield return _player.Press(UiNames.MapNode3);
            yield return _player.Until(() => _player.Shown(UiNames.MapNote), "the pilgrim says when he opens");
            Assert.That(_player.Words(UiNames.MapNoteText), Is.EqualTo(_player.Text(TextKeys.MapAfter2)));
            yield return _player.Press(UiNames.MapNode0);
            yield return _player.Until(() => _player.Shown(UiNames.MapRecord), "Tobias's record");
            Assert.That(_player.Words(UiNames.MapRecordScore), Is.EqualTo(seven));
            yield return _player.Press(UiNames.MapRecordClose);
            yield return _player.Press(UiNames.MapClose);
            yield return _player.Until(() => !_player.Shown(UiNames.Map) && _player.Takes(UiNames.ShopFirst), "back on his result");

            yield return _player.Press(UiNames.ShopSecond);
            yield return _player.Press(UiNames.MapMain);
            yield return _player.Until(() => _player.Takes(UiNames.ShopBeat) || _player.Takes(UiNames.ShopFirst), "Greta's door or her request");
            if (_player.Takes(UiNames.ShopBeat))
            {
                yield return _player.Press(UiNames.ShopBeat);
            }

            OrderCard greta = OrderBook.At(1);
            yield return _player.Until(() => Said() == _player.Text(greta.Request), "Greta's own request");
            yield return _player.Press(UiNames.ShopLeft);
            yield return _player.Until(() => _player.Shown(UiNames.ShopChip), "Greta waiting at the counter");
            Assert.That(_player.Words(UiNames.ShopChip), Is.EqualTo(_player.Format(TextKeys.ShopWaits, _player.Text(greta.Who))));
            yield return _player.Press(UiNames.ShopRight);
            yield return _player.Press(UiNames.MapClose);
            yield return _player.Until(() => !_player.Shown(UiNames.Map) && _player.Shown(UiNames.ShopChip), "back to Greta waiting, not to Tobias's result");
            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Press(UiNames.ShopFirst);
            yield return _player.Board(UiNames.PotionOrderBoard);
            LevelInfo level = greta.LevelOf(0);
            yield return _player.Field(PuzzleState.Decode(level.Layout, level.Capacity).BottleCount);
            Assert.That(_player.Shown(UiNames.Shop), Is.False, "her first brew's field, the path's own screen");
        }

        [UnityTest]
        public IEnumerator AnOldSaveGoesOnAtGretasSecondBrewFromTheShop()
        {
            Lessons();
            OrderCard greta = OrderBook.At(1);
            OrderBrew second = greta.Brews[1];
            var field = new OrderSnapshot(OrderSnapshot.Version, greta.OrderId, greta.Revision, OrderPhase.Field, 1, second.LayoutHash, second.Layout, string.Empty,
                greta.Brews[0].Id, string.Empty, string.Empty, "3", "0,0");
            _player.Write(_player.PathFolder, PotionOrder.Key, field.ToJson());
            yield return _player.Open();
            Assert.That(_player.Words(UiNames.HomeLevel), Is.EqualTo(_player.Text(greta.Heading)));
            yield return _player.Press(UiNames.Play);
            yield return _player.Until(() => _player.Takes(UiNames.ShopMain), "the shop with Greta's order under way");
            Assert.That(_player.Words(UiNames.ShopChip), Is.EqualTo(_player.Format(TextKeys.ShopBrewChip, _player.Text(greta.Heading), 2)));

            yield return _player.Press(UiNames.ShopRight);
            yield return _player.Until(() => _player.Takes(UiNames.MapMain), "the map");
            Assert.That(_player.Words(UiNames.MapNode0State), Is.EqualTo(_player.Text(TextKeys.MapUnscored)), "Tobias done before stars were kept: no score, not a zero");
            Assert.That(_player.Words(UiNames.MapNode1State), Is.EqualTo(_player.Format(TextKeys.MapBrew, 2)));
            Assert.That(_player.Words(UiNames.MapMainLabel), Is.EqualTo(_player.Text(TextKeys.ShopContinue)));
            yield return _player.Press(UiNames.MapClose);
            yield return _player.Until(() => !_player.Shown(UiNames.Map) && _player.Takes(UiNames.ShopMain), "back to the shop with her order");

            yield return _player.Press(UiNames.ShopMain);
            yield return _player.Board(UiNames.PotionOrderBoard);
            LevelInfo level = greta.LevelOf(1);
            yield return _player.Field(PuzzleState.Decode(level.Layout, level.Capacity).BottleCount);
            Assert.That(_player.Shown(UiNames.Shop), Is.False, "her field, the path's own screen");
        }

        private void Lessons()
        {
            _player.Keep(_player.PathFolder, FirstPotion.Key, "t00-result");
            _player.Keep(_player.PathFolder, SecondPotion.Key, "t01-result");
            _player.Keep(_player.PathFolder, ThirdPotion.Key, "t02-result");
            _player.Keep(_player.PathFolder, FirstMeetings.Key, "first-meetings");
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

        private string Said()
        {
            return _player.Ui.Q<Label>(UiNames.ShopSayText).text;
        }
    }
}
