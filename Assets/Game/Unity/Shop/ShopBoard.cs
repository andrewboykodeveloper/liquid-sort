using LiquidSort.Foundation.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    internal sealed class ShopBoard
    {
        private const string LineHeight = "<line-height=1.3em>";
        private const string Unseen = "<alpha=#00>";
        private const int TypeSteps = 24;
        private const string ChipLeftClass = "shop-chip-left";
        private const string ChipMiddleClass = "shop-chip-middle";
        private const string WoodClass = "shop-say-name-wood";
        private const string PortraitClass = "shop-say-portrait";

        private const float SayInset = 36f;
        private const float TailHalf = 27f;
        private const float TailEdge = 78f;
        private const float NameGap = 30f;

        private const float ReplyWidth = 570f;
        private const float ReplyEdge = 24f;
        private const float ReplyAbove = 48f;
        private const float ReplyTailEdge = 36f;

        private readonly VisualElement _board;
        private readonly VisualElement _scrim;
        private readonly Button _beat;
        private readonly Label _chip;
        private readonly VisualElement _letter;
        private readonly Label[] _letterLines;
        private readonly VisualElement _say;
        private readonly Label _sayText;
        private readonly Label _sayName;
        private readonly VisualElement _sayTail;
        private readonly VisualElement _sayWho;
        private readonly VisualElement _reply;
        private readonly Label _replyText;
        private readonly VisualElement _replyTail;
        private readonly VisualElement _result;
        private readonly VisualElement _resultFlask;
        private readonly VisualElement _resultStar;
        private readonly Label _resultTitle;
        private readonly Label _resultScore;
        private readonly VisualElement _card;
        private readonly VisualElement _alert;
        private readonly Label _alertText;
        private readonly Label _alertRetry;
        private readonly VisualElement[] _parts;
        private readonly string[] _typed = new string[TypeSteps + 1];
        private int _typedShown = -1;
        private float _x;
        private float _y;
        private float _scale = 1f;
        private float _height = 1f;

        public ShopBoard(VisualElement root)
        {
            _board = root.Q(UiNames.ShopBoard);
            _scrim = root.Q(UiNames.ShopScrim);
            _beat = root.Q<Button>(UiNames.ShopBeat);
            _chip = root.Q<Label>(UiNames.ShopChip);
            _letter = root.Q(UiNames.ShopLetter);
            _letterLines = new[] { root.Q<Label>(UiNames.ShopLetterTitle), root.Q<Label>(UiNames.ShopLetter0), root.Q<Label>(UiNames.ShopLetter1), root.Q<Label>(UiNames.ShopLetter2) };
            _say = root.Q(UiNames.ShopSay);
            _sayText = root.Q<Label>(UiNames.ShopSayText);
            _sayName = root.Q<Label>(UiNames.ShopSayName);
            _sayTail = root.Q(UiNames.ShopSayTail);
            _sayWho = root.Q(UiNames.ShopSayWho);
            _reply = root.Q(UiNames.ShopReply);
            _replyText = root.Q<Label>(UiNames.ShopReplyText);
            _replyTail = root.Q(UiNames.ShopReplyTail);
            _result = root.Q(UiNames.ShopResult);
            _resultFlask = root.Q(UiNames.ShopResultFlask);
            _resultStar = root.Q(UiNames.ShopResultStar);
            _resultTitle = root.Q<Label>(UiNames.ShopResultTitle);
            _resultScore = root.Q<Label>(UiNames.ShopResultScore);
            _card = root.Q(UiNames.ShopCard);
            _alert = root.Q(UiNames.ShopAlert);
            _alertText = root.Q<Label>(UiNames.ShopAlertText);
            _alertRetry = root.Q<Label>(UiNames.ShopAlertRetryLabel);
            Left = root.Q<Button>(UiNames.ShopLeft);
            Right = root.Q<Button>(UiNames.ShopRight);
            Main = root.Q<Button>(UiNames.ShopMain);
            Second = root.Q<Button>(UiNames.ShopSecond);
            First = root.Q<Button>(UiNames.ShopFirst);
            LeftLabel = root.Q<Label>(UiNames.ShopLeftLabel);
            RightLabel = root.Q<Label>(UiNames.ShopRightLabel);
            MainLabel = root.Q<Label>(UiNames.ShopMainLabel);
            SecondLabel = root.Q<Label>(UiNames.ShopSecondLabel);
            FirstLabel = root.Q<Label>(UiNames.ShopFirstLabel);
            Retry = root.Q<Button>(UiNames.ShopAlertRetry);
            Beat = _beat;
            _parts = new VisualElement[] { _scrim, _beat, _chip, _letter, _say, _reply, _result, _card, _alert, Left, Right, Main, Second, First };
        }

        public Button Left { get; }

        public Button Right { get; }

        public Button Main { get; }

        public Button Second { get; }

        public Button First { get; }

        public Button Retry { get; }

        public Button Beat { get; }

        public Label LeftLabel { get; }

        public Label RightLabel { get; }

        public Label MainLabel { get; }

        public Label SecondLabel { get; }

        public Label FirstLabel { get; }

        public ShopKeys LetterIn { get; } = new ShopKeys();

        public ShopKeys ChipIn { get; } = new ShopKeys();

        public ShopKeys SayIn { get; } = new ShopKeys();

        public ShopKeys SayTyped { get; } = new ShopKeys();

        public ShopKeys ReplyIn { get; } = new ShopKeys();

        public ShopKeys ResultIn { get; } = new ShopKeys();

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

        public Vector2 OnBoard(Vector2 stage)
        {
            return new Vector2((stage.x - _x) / _scale, (stage.y - _y) / _scale);
        }

        public void Reset()
        {
            foreach (VisualElement element in _parts)
            {
                Show(element, false);
            }

            LetterIn.Hold(1f);
            ChipIn.Hold(1f);
            SayIn.Hold(1f);
            SayTyped.Hold(1f);
            ReplyIn.Hold(1f);
            ResultIn.Hold(1f);
            _typedShown = -1;
            Show(_sayWho, false);
            _say.RemoveFromClassList(PortraitClass);
        }

        public static void Button(Button button, Label label, string text)
        {
            Show(button, true);
            label.text = text;
        }

        public void Scrim(bool shown)
        {
            Show(_scrim, shown);
        }

        public void ShowBeat()
        {
            Show(_beat, true);
        }

        public void Chip(string text, bool left)
        {
            Show(_chip, true);
            _chip.text = text;
            _chip.EnableInClassList(ChipLeftClass, left);
            _chip.EnableInClassList(ChipMiddleClass, !left);
        }

        public void Letter(string title, string first, string second, string third)
        {
            Show(_letter, true);
            _letterLines[0].text = title;
            _letterLines[1].text = LineHeight + first;
            _letterLines[2].text = LineHeight + second;
            _letterLines[3].text = LineHeight + third;
        }

        public void Say(string name, bool wood, string text)
        {
            Show(_say, true);
            _sayName.text = name;
            _sayName.EnableInClassList(WoodClass, wood);
            for (int i = 0; i <= TypeSteps; i++)
            {
                int shown = (text.Length * i + TypeSteps - 1) / TypeSteps;
                _typed[i] = shown >= text.Length ? text : text.Substring(0, shown) + Unseen + text.Substring(shown);
            }

            _typedShown = -1;
        }

        public void Portrait(Sprite who)
        {
            Show(_sayWho, true);
            _say.AddToClassList(PortraitClass);
            OrderPresenter.Picture(_sayWho, who);
        }

        public void Reply(string text)
        {
            Show(_reply, true);
            _replyText.text = text;
        }

        public void Result(Sprite flask, string title, Sprite star, string score)
        {
            Show(_result, true);
            OrderPresenter.Picture(_resultFlask, flask);
            OrderPresenter.Picture(_resultStar, star);
            _resultTitle.text = title;
            _resultScore.text = score;
        }

        public VisualElement Card()
        {
            Show(_card, true);
            return _card;
        }

        public void Alert(string text, string retry)
        {
            Show(_alert, true);
            _alertText.text = text;
            _alertRetry.text = retry;
        }

        public void Animate(float time, Vector2? speaker, Vector2? hero)
        {
            _letter.style.opacity = LetterIn.At(time);
            _chip.style.opacity = ChipIn.At(time);
            _say.style.opacity = SayIn.At(time);
            _reply.style.opacity = ReplyIn.At(time);
            _result.style.opacity = ResultIn.At(time);
            if (!_say.ClassListContains(ScreenHost.HiddenClass))
            {
                int step = Mathf.Clamp(Mathf.FloorToInt(SayTyped.At(time) * TypeSteps + 0.001f), 0, TypeSteps);
                if (step != _typedShown && _typed[step] != null)
                {
                    _typedShown = step;
                    _sayText.text = _typed[step];
                }

                Tail(speaker);
            }

            if (!_reply.ClassListContains(ScreenHost.HiddenClass) && hero.HasValue)
            {
                Above(hero.Value);
            }
        }

        private void Tail(Vector2? speaker)
        {
            float width = _say.layout.width;
            if (float.IsNaN(width) || width < 1f)
            {
                return;
            }

            Show(_sayTail, speaker.HasValue);
            if (!speaker.HasValue)
            {
                return;
            }

            float at = speaker.Value.x - SayInset;
            bool left = at < width / 2f;
            float plate = float.IsNaN(_sayName.layout.width) ? 0f : _sayName.layout.width;
            float low = TailEdge;
            float high = width - TailEdge;
            if (left)
            {
                _sayName.style.left = 48f;
                _sayName.style.right = StyleKeyword.Auto;
                low = Mathf.Max(low, 48f + plate + NameGap + TailHalf);
            }
            else
            {
                _sayName.style.left = StyleKeyword.Auto;
                _sayName.style.right = 48f;
                high = Mathf.Min(high, width - 48f - plate - NameGap - TailHalf);
            }

            _sayTail.style.left = Mathf.Clamp(at, low, Mathf.Max(low, high)) - TailHalf;
        }

        private void Above(Vector2 head)
        {
            float boardWidth = _board.layout.width;
            if (float.IsNaN(boardWidth) || boardWidth < 1f)
            {
                return;
            }

            float left = Mathf.Clamp(head.x - ReplyWidth / 2f, ReplyEdge, boardWidth - ReplyEdge - ReplyWidth);
            _reply.style.left = left;
            _reply.style.bottom = _height - (head.y - ReplyAbove);
            _replyTail.style.left = Mathf.Clamp(head.x - left, ReplyTailEdge + TailHalf, ReplyWidth - ReplyTailEdge - TailHalf) - TailHalf;
        }

        private static void Show(VisualElement element, bool shown)
        {
            element.EnableInClassList(ScreenHost.HiddenClass, !shown);
        }
    }
}
