using System;
using LiquidSort.Core;
using LiquidSort.Foundation;
using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    internal sealed class MapPresenter
    {
        private const string DoneClass = "map-node-done";
        private const string NowClass = "map-node-now";
        private const string LockedClass = "map-node-locked";
        private const string UnscoredClass = "map-node-unscored";
        private const string DotDoneClass = "map-dot-done";
        private const string DotNowClass = "map-dot-now";
        private const string DotLockedClass = "map-dot-locked";
        private const string OffClass = "map-record-mini-off";
        private const string TailUpClass = "shop-tail-up";
        private const string TailDownClass = "shop-tail-down";

        private const float ShopX = 212f;
        private const float ShopY = 1046f;
        private const float ChapterX = 440f;
        private const float ChapterY = 228f;

        private const float NoteWidth = 540f;
        private const float NoteEdge = 24f;
        private const float NoteAbove = 120f;
        private const float NoteBelow = 330f;
        private const float NoteTop = 228f;
        private const float NoteGuess = 220f;
        private const float TailHalf = 27f;
        private const float ChapterLineBelow = 60f;

        private const float StripBottom = 336f;
        private const float StripHeight = 126f;
        private const float SignClear = 60f;
        private const float PulseSeconds = 2.4f;

        private static readonly float[] NodeX = { 452f, 560f, 515f, 300f };
        private static readonly float[] NodeY = { 1000f, 768f, 495f, 330f };
        private static readonly string[] Afters = { null, TextKeys.MapAfter0, TextKeys.MapAfter1, TextKeys.MapAfter2 };
        private static ShopFigure Picture => new ShopFigure(ArtKeys.VillageMap, 752f, 1392f, 376f, 1392f);

        private readonly PathPresenter _path;
        private readonly ShopFlow _flow;
        private readonly VisualElement _layer;
        private readonly VisualElement _board;
        private readonly ShopStage _stage;
        private readonly VisualElement _dim;
        private readonly Label _chapter;
        private readonly VisualElement _chapterLine;
        private readonly Button _shop;
        private readonly Label _shopLabel;
        private readonly Node[] _nodes = new Node[OrderTrail.Stretch];
        private readonly Label _count;
        private readonly VisualElement[] _dots = new VisualElement[OrderTrail.Stretch];
        private readonly Button _main;
        private readonly Label _mainLabel;
        private readonly Label _closeLabel;
        private readonly VisualElement _note;
        private readonly Label _noteTitle;
        private readonly Label _noteText;
        private readonly VisualElement _noteTail;
        private readonly VisualElement _record;
        private readonly VisualElement _recordWho;
        private readonly Label _recordTitle;
        private readonly Label _recordPotion;
        private readonly VisualElement _recordScored;
        private readonly VisualElement _recordStar;
        private readonly Label _recordScore;
        private readonly VisualElement[] _recordEssences = new VisualElement[PotionOrder.BatchCount];
        private readonly Label[] _recordBrews = new Label[PotionOrder.BatchCount];
        private readonly VisualElement[,] _recordMinis = new VisualElement[PotionOrder.BatchCount, PotionOrder.MaxStars];
        private readonly VisualElement _recordUnscored;
        private readonly Label _recordUnscoredText;
        private readonly Button _recordClose;
        private readonly Label _recordCloseLabel;
        private readonly Sprite _star;
        private readonly Sprite _soft;
        private float _x;
        private float _y;
        private float _scale = 1f;
        private float _height = 1f;
        private float _time;
        private bool _open;

        public MapPresenter(PathPresenter path, ShopFlow flow, VisualElement root, Sprite soft)
        {
            _path = path;
            _flow = flow;
            _soft = soft;
            _star = path._content.Sprite(ArtKeys.RatingStar);
            _layer = root.Q(UiNames.Map);
            _board = root.Q(UiNames.MapBoard);
            VisualElement stage = root.Q(UiNames.MapStage);
            _stage = new ShopStage(stage, ShopStage.Slots(stage), path._content.Sprite, soft);
            _dim = root.Q(UiNames.MapDim);
            _chapter = root.Q<Label>(UiNames.MapChapter);
            _chapterLine = root.Q(UiNames.MapChapterLine);
            _shop = root.Q<Button>(UiNames.MapShop);
            _shopLabel = root.Q<Label>(UiNames.MapShopLabel);
            string[][] names =
            {
                new[] { UiNames.MapNode0, UiNames.MapNode0Glow, UiNames.MapNode0Disc, UiNames.MapNode0Face, UiNames.MapNode0Shade, UiNames.MapNode0Lock, UiNames.MapNode0Check, UiNames.MapNode0Name, UiNames.MapNode0Star, UiNames.MapNode0State },
                new[] { UiNames.MapNode1, UiNames.MapNode1Glow, UiNames.MapNode1Disc, UiNames.MapNode1Face, UiNames.MapNode1Shade, UiNames.MapNode1Lock, UiNames.MapNode1Check, UiNames.MapNode1Name, UiNames.MapNode1Star, UiNames.MapNode1State },
                new[] { UiNames.MapNode2, UiNames.MapNode2Glow, UiNames.MapNode2Disc, UiNames.MapNode2Face, UiNames.MapNode2Shade, UiNames.MapNode2Lock, UiNames.MapNode2Check, UiNames.MapNode2Name, UiNames.MapNode2Star, UiNames.MapNode2State },
                new[] { UiNames.MapNode3, UiNames.MapNode3Glow, UiNames.MapNode3Disc, UiNames.MapNode3Face, UiNames.MapNode3Shade, UiNames.MapNode3Lock, UiNames.MapNode3Check, UiNames.MapNode3Name, UiNames.MapNode3Star, UiNames.MapNode3State },
            };
            Sprite disc = path._content.Sprite(ArtKeys.SkinWoodDisc);

            Sprite light = path._made.Keep(Shapes.Disc(0.2f));
            for (int i = 0; i < _nodes.Length; i++)
            {
                _nodes[i] = new Node(root, names[i]);
                OrderPresenter.Picture(_nodes[i].Disc, disc);
                OrderPresenter.Picture(_nodes[i].Star, _star);
                _nodes[i].Glow.style.backgroundImage = new StyleBackground(light);
                OrderPresenter.Picture(_nodes[i].Face, path._orders.VisitorArt(OrderBook.At(i).Visitor));
            }

            _count = root.Q<Label>(UiNames.MapStripCount);
            _dots[0] = root.Q(UiNames.MapDot0);
            _dots[1] = root.Q(UiNames.MapDot1);
            _dots[2] = root.Q(UiNames.MapDot2);
            _dots[3] = root.Q(UiNames.MapDot3);
            _main = root.Q<Button>(UiNames.MapMain);
            _mainLabel = root.Q<Label>(UiNames.MapMainLabel);
            _closeLabel = root.Q<Label>(UiNames.MapCloseLabel);
            _note = root.Q(UiNames.MapNote);
            _noteTitle = root.Q<Label>(UiNames.MapNoteTitle);
            _noteText = root.Q<Label>(UiNames.MapNoteText);
            _noteTail = root.Q(UiNames.MapNoteTail);
            _record = root.Q(UiNames.MapRecord);
            _recordWho = root.Q(UiNames.MapRecordWho);
            _recordTitle = root.Q<Label>(UiNames.MapRecordTitle);
            _recordPotion = root.Q<Label>(UiNames.MapRecordPotion);
            _recordScored = root.Q(UiNames.MapRecordScored);
            _recordStar = root.Q(UiNames.MapRecordStar);
            _recordScore = root.Q<Label>(UiNames.MapRecordScore);
            string[] essences = { UiNames.MapRecordEssence0, UiNames.MapRecordEssence1, UiNames.MapRecordEssence2 };
            string[] brews = { UiNames.MapRecordBrew0, UiNames.MapRecordBrew1, UiNames.MapRecordBrew2 };
            string[,] minis =
            {
                { UiNames.MapRecordMini00, UiNames.MapRecordMini01, UiNames.MapRecordMini02 },
                { UiNames.MapRecordMini10, UiNames.MapRecordMini11, UiNames.MapRecordMini12 },
                { UiNames.MapRecordMini20, UiNames.MapRecordMini21, UiNames.MapRecordMini22 },
            };
            for (int i = 0; i < PotionOrder.BatchCount; i++)
            {
                _recordEssences[i] = root.Q(essences[i]);
                _recordBrews[i] = root.Q<Label>(brews[i]);
                for (int s = 0; s < PotionOrder.MaxStars; s++)
                {
                    _recordMinis[i, s] = root.Q(minis[i, s]);
                    OrderPresenter.Picture(_recordMinis[i, s], _star);
                }
            }

            OrderPresenter.Picture(_recordStar, _star);
            _recordUnscored = root.Q(UiNames.MapRecordUnscored);
            _recordUnscoredText = root.Q<Label>(UiNames.MapRecordUnscoredText);
            _recordClose = root.Q<Button>(UiNames.MapRecordClose);
            _recordCloseLabel = root.Q<Label>(UiNames.MapRecordCloseLabel);
        }

        public void Wire(Action<string, Func<bool>> click)
        {
            click(UiNames.MapClose, _flow.TryLeaveMap);
            click(UiNames.MapShop, _flow.TryLeaveMap);
            click(UiNames.MapRecordClose, _flow.TryCloseMap);
            click(UiNames.MapMain, _flow.TryMapGoal);
            click(UiNames.MapNode0, () => _flow.TryNode(0));
            click(UiNames.MapNode1, () => _flow.TryNode(1));
            click(UiNames.MapNode2, () => _flow.TryNode(2));
            click(UiNames.MapNode3, () => _flow.TryNode(3));
        }

        public void Fit(float x, float y, float width, float height, float scale)
        {
            _x = x;
            _y = y;
            _scale = scale / PathPresenter.PointsPerUnit;
            _height = height * PathPresenter.PointsPerUnit;
            _board.style.left = x;
            _board.style.top = y;
            _board.style.width = width * PathPresenter.PointsPerUnit;
            _board.style.height = _height;
            _board.style.scale = new Scale(new Vector3(_scale, _scale, 1f));
        }

        public void Show()
        {
            _open = _flow.MapOpen;
            _layer.EnableInClassList(ScreenHost.HiddenClass, !_open);
            if (!_open)
            {
                return;
            }

            _stage.Clear();
            _stage.Camera(0f, ShopStage.WorldWidth, 720f);
            _stage.Add(Picture, ShopStage.WorldWidth / 2f, ShopStage.WorldHeight, 1f);
            Localization text = _path._ui.Text;
            _chapter.text = text.Get(TextKeys.MapChapter);
            _shopLabel.text = text.Get(TextKeys.MapShop);
            _closeLabel.text = text.Get(TextKeys.ShopToShop);
            _recordCloseLabel.text = text.Get(TextKeys.PotionMixesClose);
            OrderTrail trail = _flow.Trail;
            for (int i = 0; i < _nodes.Length; i++)
            {
                ShowNode(_nodes[i], trail.Nodes[i], text);
                TrailState state = trail.Nodes[i].State;
                _dots[i].EnableInClassList(DotDoneClass, state == TrailState.Done || state == TrailState.Unscored);
                _dots[i].EnableInClassList(DotNowClass, state == TrailState.Now || state == TrailState.Underway);
                _dots[i].EnableInClassList(DotLockedClass, state == TrailState.Locked);
            }

            _count.text = text.Format(TextKeys.MapCount, trail.DoneCount);
            _mainLabel.text = Goal(trail, text);
            bool record = _flow.RecordNode >= 0;
            _dim.EnableInClassList(ScreenHost.HiddenClass, !record);
            Shown(_chapter, !record);
            Shown(_chapterLine, !record);
            _record.EnableInClassList(ScreenHost.HiddenClass, !record);
            _recordClose.EnableInClassList(ScreenHost.HiddenClass, !record);
            _main.EnableInClassList(ScreenHost.HiddenClass, record);
            if (record)
            {
                ShowRecord(trail.Nodes[_flow.RecordNode], text);
            }

            bool note = _flow.NoteNode > 0;
            _note.EnableInClassList(ScreenHost.HiddenClass, !note);
            if (note)
            {
                TrailNode node = trail.Nodes[_flow.NoteNode];
                _noteTitle.text = text.Get(node.State == TrailState.Locked ? TextKeys.MapLocked : TextKeys.MapNext);
                _noteText.text = text.Get(Afters[node.Number]);
            }
        }

        public void Tick(float dt, bool shortMotion)
        {
            if (!_open || !_stage.Place(0f))
            {
                return;
            }

            _time += dt;
            float pulse = shortMotion ? 0.5f : 0.5f - 0.5f * Mathf.Cos(_time * Mathf.PI * 2f / PulseSeconds);
            for (int i = 0; i < _nodes.Length; i++)
            {
                Vector2 at = OnBoard(new Vector2(NodeX[i], NodeY[i]));
                Node node = _nodes[i];
                node.Button.style.left = at.x;
                node.Button.style.top = at.y;
                node.Glow.style.opacity = 0.6f + 0.3f * pulse;
                node.Glow.style.scale = new Scale(new Vector3(1f + 0.15f * pulse, 1f + 0.15f * pulse, 1f));
            }

            Vector2 shop = OnBoard(new Vector2(ShopX, ShopY));
            _shop.style.left = shop.x;
            _shop.style.top = Mathf.Min(shop.y, _height - StripBottom - StripHeight - SignClear);
            Vector2 chapter = OnBoard(new Vector2(ChapterX, ChapterY));
            _chapter.style.left = chapter.x;
            _chapter.style.top = chapter.y;
            _chapterLine.style.top = chapter.y + ChapterLineBelow;
            if (_flow.NoteNode > 0)
            {
                PlaceNote(OnBoard(new Vector2(NodeX[_flow.NoteNode], NodeY[_flow.NoteNode])));
            }
        }

        private Vector2 OnBoard(Vector2 world)
        {
            Vector2 stage = _stage.ToStage(world);
            return new Vector2((stage.x - _x) / _scale, (stage.y - _y) / _scale);
        }

        private void PlaceNote(Vector2 node)
        {
            float width = _board.layout.width;
            float height = _note.layout.height;
            if (float.IsNaN(width) || width < 1f)
            {
                return;
            }

            if (float.IsNaN(height) || height < 1f)
            {
                height = NoteGuess;
            }

            float lean = node.x < width / 2f ? 0.8f : 0.2f;
            float left = Mathf.Clamp(node.x - NoteWidth * lean, NoteEdge, width - NoteEdge - NoteWidth);
            bool below = node.y - NoteAbove - height < NoteTop;
            _note.style.left = left;
            _note.style.top = below ? node.y + NoteBelow : node.y - NoteAbove - height;
            _noteTail.EnableInClassList(TailUpClass, below);
            _noteTail.EnableInClassList(TailDownClass, !below);
            _noteTail.style.left = Mathf.Clamp(node.x - left, 2f * TailHalf, NoteWidth - 2f * TailHalf) - TailHalf;
        }

        private void ShowNode(Node node, TrailNode trail, Localization text)
        {
            TrailState state = trail.State;
            bool done = state == TrailState.Done;
            bool now = state == TrailState.Now || state == TrailState.Underway;
            bool locked = state == TrailState.Locked;
            node.Button.EnableInClassList(DoneClass, done);
            node.Button.EnableInClassList(NowClass, now);
            node.Button.EnableInClassList(LockedClass, locked);
            node.Button.EnableInClassList(UnscoredClass, state == TrailState.Unscored);
            Shown(node.Glow, now);
            Shown(node.Shade, locked);
            Shown(node.Lock, locked);
            Shown(node.Check, done || state == TrailState.Unscored);
            Shown(node.Star, done);
            node.Name.text = text.Get(OrderBook.WhoAt(trail.Number));
            node.State.text = State(trail, text);
        }

        private static string State(TrailNode node, Localization text)
        {
            switch (node.State)
            {
                case TrailState.Done:
                    return text.Format(TextKeys.ShopScore, node.Total, PotionOrder.MaxStars * PotionOrder.BatchCount);
                case TrailState.Unscored:
                    return text.Get(TextKeys.MapUnscored);
                case TrailState.Now:
                    return text.Get(TextKeys.MapNow);
                case TrailState.Underway:
                    return text.Format(TextKeys.MapBrew, node.Brew);
                case TrailState.Next:
                    return text.Get(TextKeys.MapNext);
                default:
                    return text.Get(TextKeys.MapLocked);
            }
        }

        private string Goal(OrderTrail trail, Localization text)
        {
            ShopScene source = _flow.Scene;
            TrailNode current = trail.Current >= 0 ? trail.Nodes[trail.Current] : null;
            if (source == ShopScene.Underway || (current != null && current.State == TrailState.Underway))
            {
                return text.Get(TextKeys.ShopContinue);
            }

            if (current != null)
            {
                string who = OrderBook.WhoAt(current.Number);
                string name = text.Get(who);
                return current.Number == 0 ? text.Format(TextKeys.MapFirst, name) : text.Format(ShopPresenter.Feminine(who) ? TextKeys.MapNextF : TextKeys.MapNextM, name);
            }

            switch (source)
            {
                case ShopScene.Result:
                    return text.Get(ShopPresenter.Feminine(OrderBook.WhoAt(_path._course.Order.Card.Number + 1)) ? TextKeys.ShopNextGuestF : TextKeys.ShopNextGuestM);
                case ShopScene.Waiting:
                    return text.Get(TextKeys.ShopBackToRequest);
                default:
                    return text.Get(TextKeys.ShopTalk);
            }
        }

        private void ShowRecord(TrailNode node, Localization text)
        {
            OrderCard card = OrderBook.At(node.Number);
            OrderPresenter.Picture(_recordWho, _path._orders.VisitorArt(card.Visitor));
            _recordTitle.text = text.Get(card.Heading);
            _recordPotion.text = text.Get(ShopPresenter.PotionName(card.Potion));
            bool scored = node.State == TrailState.Done && node.Stars != null;
            Shown(_recordScored, scored);
            Shown(_recordUnscored, !scored);
            _recordUnscoredText.text = text.Get(TextKeys.MapRecordUnscored);
            if (!scored)
            {
                return;
            }

            _recordScore.text = text.Format(TextKeys.ShopScore, node.Total, PotionOrder.MaxStars * PotionOrder.BatchCount);
            for (int i = 0; i < PotionOrder.BatchCount; i++)
            {
                OrderPresenter.Picture(_recordEssences[i], _path._orders.EssenceArt(card.Brews[i].Essence));
                _recordBrews[i].text = text.Get(card.Brews[i].Name);
                int stars = i < node.Stars.Count ? node.Stars[i] : 0;
                for (int s = 0; s < PotionOrder.MaxStars; s++)
                {
                    _recordMinis[i, s].EnableInClassList(OffClass, s >= stars);
                }
            }
        }

        private static void Shown(VisualElement element, bool shown)
        {
            element.EnableInClassList(ScreenHost.HiddenClass, !shown);
        }

        private sealed class Node
        {
            public Node(VisualElement root, string[] names)
            {
                Button = root.Q<Button>(names[0]);
                Glow = root.Q(names[1]);
                Disc = root.Q(names[2]);
                Face = root.Q(names[3]);
                Shade = root.Q(names[4]);
                Lock = root.Q(names[5]);
                Check = root.Q(names[6]);
                Name = root.Q<Label>(names[7]);
                Star = root.Q(names[8]);
                State = root.Q<Label>(names[9]);
            }

            public Button Button { get; }

            public VisualElement Glow { get; }

            public VisualElement Disc { get; }

            public VisualElement Face { get; }

            public VisualElement Shade { get; }

            public VisualElement Lock { get; }

            public VisualElement Check { get; }

            public Label Name { get; }

            public VisualElement Star { get; }

            public Label State { get; }
        }
    }
}
