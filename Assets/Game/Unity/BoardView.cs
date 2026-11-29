using System;
using System.Collections.Generic;
using LiquidSort.Core;
using UnityEngine;

namespace LiquidSort.Unity
{
    public sealed class MotionTimes
    {
        public float Lift { get; set; } = 0.1f;

        public float Fly { get; set; } = 0.22f;

        public float Pour { get; set; } = 0.34f;

        public float Return { get; set; } = 0.2f;

        public float ShortScale { get; set; } = 0.35f;

        public float LiftShare { get; set; } = 0.22f;
    }

    public sealed class BoardView
    {
        private const float GapX = 0.32f;
        private const float RoomAbove = 0.5f;

        private const float RoomBelow = 0.45f;
        private const float MaxScale = 2.4f;
        private const int MovingOrder = 2000;
        private const int ShelfOrder = -60;

        private readonly Camera _camera;
        private readonly ArtSet _art;
        private readonly Palette _palette;
        private readonly Material _material;
        private readonly MotionTimes _times;
        private readonly MadeArt _made;
        private readonly Transform _board;
        private readonly Dictionary<int, BottleKind> _kinds = new Dictionary<int, BottleKind>();
        private readonly List<BottleView> _bottles = new List<BottleView>();
        private readonly List<Vector3> _homes = new List<Vector3>();
        private readonly List<float> _scales = new List<float>();
        private readonly List<float> _lift = new List<float>();
        private readonly List<float> _shake = new List<float>();
        private readonly List<float> _pulse = new List<float>();
        private readonly List<Effect> _effects = new List<Effect>();
        private readonly List<SpriteRenderer> _shelves = new List<SpriteRenderer>();
        private readonly List<Rect> _hits = new List<Rect>();
        private readonly SpriteRenderer _stream;
        private readonly SpriteRenderer _pointer;
        private readonly SpriteRenderer _backdrop;
        private PourMotion _pour;
        private bool _coverBackdrop;

        private readonly Bubbles _bubbles = new Bubbles(21);
        private readonly SpriteRenderer[] _bubbleSprites;
        private Rect _field;
        private float _scale = 1f;
        private int _selected = -1;
        private int _hint = -1;
        private float _clock;

        public BoardView(Camera camera, ArtSet art, Palette palette, Material material, MotionTimes times, MadeArt made)
        {
            _made = made;
            _camera = camera;
            _art = art;
            _palette = palette;
            _material = material;
            _times = times;
            _board = new GameObject("Board").transform;
            _backdrop = MakeSprite("Backdrop", art.Backdrop, -100);
            Sprite bubble = made.Keep(BubbleSprite());
            _bubbleSprites = new SpriteRenderer[_bubbles.Length];
            for (int i = 0; i < _bubbleSprites.Length; i++)
            {
                _bubbleSprites[i] = MakeSprite("Bubble", bubble, -99);
                _bubbleSprites[i].enabled = false;
            }

            _stream = MakeSprite("Stream", art.Bar, 0);
            _stream.enabled = false;
            _pointer = MakeSprite("Pointer", art.Pointer, 3000);
            _pointer.enabled = false;
        }

        public event Action PourFinished;

        public event Action Corked;

        public event Action Mixed;

        public bool Busy => _pour != null;

        public bool ShortMotion { get; set; }

        public bool Symbols { get; set; } = true;

        public bool RecipeGhosts { get; set; } = true;

        public Rect? MotionBounds { get; set; }

        public int Count => _bottles.Count;

        public LiquidShape ShapeOf(int bottle)
        {
            return _bottles[bottle].Kind.Shape;
        }

        public float Scale => _scale;

        public bool LidShown(int bottle)
        {
            return _bottles[bottle].LidColor >= 0;
        }

        public float Amount(int bottle)
        {
            return _bottles[bottle].Amount;
        }

        public void Show(PuzzleState state, Rect field)
        {
            FinishPour(false);
            Clear();
            for (int b = 0; b < state.BottleCount; b++)
            {
                BottleKind kind = Kind(state.Capacity(b), state.IsMixer(b), state.IsVial(b), b % 2 == 1);
                var view = new BottleView(_board, kind, _art, _palette, _material, b) { Symbols = Symbols };
                _bottles.Add(view);
                _homes.Add(Vector3.zero);
                _scales.Add(1f);
                _lift.Add(0f);
                _shake.Add(0f);
                _pulse.Add(0f);
            }

            _selected = -1;
            Layout(field);
            Sync(state, false);
        }

        public void Dispose()
        {
            foreach (BottleView bottle in _bottles)
            {
                bottle.Destroy();
            }

            _bottles.Clear();
            if (_board != null)
            {
                UnityEngine.Object.Destroy(_board.gameObject);
            }
        }

        public void Clear()
        {
            foreach (BottleView bottle in _bottles)
            {
                bottle.Destroy();
            }

            foreach (Effect effect in _effects)
            {
                UnityEngine.Object.Destroy(effect.Renderer.gameObject);
            }

            _effects.Clear();
            _bottles.Clear();
            _homes.Clear();
            _scales.Clear();
            _hits.Clear();
            MotionBounds = null;
            _lift.Clear();
            _shake.Clear();
            _pulse.Clear();
            _stream.enabled = false;
            _pointer.enabled = false;
            _pour = null;
        }

        public void Layout(Rect field)
        {
            _field = field;
            FitBackdrop();
            int n = _bottles.Count;
            if (n == 0 || field.width <= 0f || field.height <= 0f)
            {
                PlaceShelves(field, 0f, 0f, 0);
                return;
            }

            float width = 0f;
            float height = 0f;
            foreach (BottleView bottle in _bottles)
            {
                width = Mathf.Max(width, bottle.Kind.HalfWidth * 2f);
                height = Mathf.Max(height, bottle.Kind.Height);
            }

            float cellW = width + GapX;
            float cellH = height * (1f + _times.LiftShare) + RoomAbove;
            var vials = new List<int>();
            var shelf = new List<int>();
            for (int i = 0; i < n; i++)
            {
                (_bottles[i].Kind.Vial ? vials : shelf).Add(i);
            }

            int vialRow = vials.Count > 0 ? 1 : 0;
            int bestRows = 1;
            float bestScale = 0f;
            for (int rows = 1; rows <= 3; rows++)
            {
                int perRow = Mathf.Max(Mathf.CeilToInt(shelf.Count / (float)rows), vials.Count);
                float scale = Mathf.Min(field.width / (perRow * cellW), field.height / ((rows + vialRow) * cellH + RoomBelow));
                if (scale > bestScale * 1.25f)
                {
                    bestScale = scale;
                    bestRows = rows;
                }
            }

            _scale = Mathf.Min(bestScale, MaxScale);
            int columns = Mathf.Max(1, Mathf.CeilToInt(shelf.Count / (float)bestRows));
            float totalH = ((bestRows + vialRow) * cellH + RoomBelow) * _scale;
            float top = field.center.y + totalH / 2f;
            int shelfRows = shelf.Count == 0 ? 0 : Mathf.CeilToInt(shelf.Count / (float)columns);
            for (int k = 0; k < n; k++)
            {
                bool isVial = _bottles[k].Kind.Vial;
                int order = isVial ? vials.IndexOf(k) : shelf.IndexOf(k);
                int perRow = isVial ? vials.Count : columns;
                int count = isVial ? vials.Count : shelf.Count;
                int row = isVial ? shelfRows : order / perRow;
                int inRow = Mathf.Min(perRow, count - (order / perRow) * perRow);
                int column = order % perRow;
                float x = field.center.x + (column - (inRow - 1) / 2f) * cellW * _scale;
                float y = top - (row + 1) * cellH * _scale + 0.2f * _scale;
                int i = k;
                _homes[i] = new Vector3(x, y, 0f);
                _scales[i] = _scale;
                Transform root = _bottles[i].Root;
                root.localScale = Vector3.one * _scale;
                if (_pour == null || (_pour.From != i))
                {
                    root.position = Position(i);
                    root.rotation = Quaternion.identity;
                }
            }

            PlaceShelves(field, top, cellH, shelfRows + vialRow);
        }

        public void Place(IReadOnlyList<Rect> places)
        {
            for (int i = 0; i < _bottles.Count && i < places.Count; i++)
            {
                PlaceOne(i, places[i]);
            }
        }

        public void ShowOnly(IReadOnlyList<int> bottles, IReadOnlyList<Rect> places, Sprite picture)
        {
            UseBackdrop(picture);
            PlaceShelves(_field, 0f, 0f, 0);
            foreach (BottleView bottle in _bottles)
            {
                bottle.Root.gameObject.SetActive(false);
            }

            for (int k = 0; k < bottles.Count && k < places.Count; k++)
            {
                _bottles[bottles[k]].Root.gameObject.SetActive(true);
                PlaceOne(bottles[k], places[k]);
            }
        }

        public void UseHitRects(IReadOnlyList<Rect> rects)
        {
            _hits.Clear();
            if (rects != null)
            {
                _hits.AddRange(rects);
            }
        }

        public void CompletePour()
        {
            FinishPour(true);
        }

        private void PlaceOne(int i, Rect place)
        {
            BottleKind kind = _bottles[i].Kind;
            float scale = Mathf.Min(place.height / kind.Height, place.width / (kind.HalfWidth * 2f));
            _scales[i] = scale;
            _homes[i] = new Vector3(place.center.x, place.yMin + (Shapes.Wall + Shapes.Line) * scale, 0f);
            Transform root = _bottles[i].Root;
            root.localScale = Vector3.one * scale;
            if (_pour == null || _pour.From != i)
            {
                root.position = Position(i);
                root.rotation = Quaternion.identity;
            }
        }

        public void UseBackdrop(Sprite picture)
        {
            _backdrop.sprite = picture != null ? picture : _art.Backdrop;
            _coverBackdrop = picture != null;
            FitBackdrop();
        }

        private void PlaceShelves(Rect field, float top, float cellH, int rows)
        {
            while (_shelves.Count < rows)
            {
                SpriteRenderer board = MakeSprite("Shelf", _art.Plank, ShelfOrder);
                board.drawMode = SpriteDrawMode.Sliced;
                _shelves.Add(board);
            }

            for (int r = 0; r < _shelves.Count; r++)
            {
                SpriteRenderer shelf = _shelves[r];
                shelf.enabled = r < rows;
                if (!shelf.enabled)
                {
                    continue;
                }

                float y = top - (r + 1) * cellH * _scale + 0.2f * _scale - (Shapes.Wall + Shapes.Line - 0.01f) * _scale;
                shelf.transform.localScale = Vector3.one * _scale;
                shelf.size = new Vector2(field.width * 0.96f / _scale, _art.Plank.bounds.size.y);
                shelf.transform.position = new Vector3(field.center.x, y, 0f);
            }
        }

        public Rect Field => _field;

        public void Sync(PuzzleState state, bool celebrate)
        {
            for (int b = 0; b < _bottles.Count && b < state.BottleCount; b++)
            {
                SyncBottle(b, state, celebrate);
            }
        }

        public void Select(int bottle)
        {
            _selected = bottle;
        }

        public void Hint(int bottle)
        {
            _hint = bottle;
        }

        public void Shake(int bottle)
        {
            if (bottle >= 0 && bottle < _shake.Count)
            {
                _shake[bottle] = 0.32f;
            }
        }

        public int BottleAt(Vector2 world)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            if (_hits.Count == _bottles.Count && _hits.Count > 0)
            {
                for (int i = 0; i < _hits.Count; i++)
                {
                    float distance = Mathf.Abs(world.x - _hits[i].center.x);
                    if (_hits[i].Contains(world) && distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = i;
                    }
                }

                return best;
            }

            for (int i = 0; i < _bottles.Count; i++)
            {
                Vector3 home = _homes[i];
                float scale = _scales[i];
                float halfW = (_bottles[i].Kind.HalfWidth + GapX / 2f) * scale;
                float bottom = home.y - 0.35f * scale;
                float topY = home.y + _bottles[i].Kind.Height * (1f + _times.LiftShare) * scale + 0.2f * scale;
                if (world.x < home.x - halfW || world.x > home.x + halfW || world.y < bottom || world.y > topY)
                {
                    continue;
                }

                float distance = Mathf.Abs(world.x - home.x);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
        }

        public Vector3 Center(int bottle)
        {
            return _homes[bottle] + Vector3.up * (_bottles[bottle].Kind.Height * 0.45f * _scales[bottle]);
        }

        public void Pour(PourResult result, PuzzleState after)
        {
            FinishPour(true);
            BottleView from = _bottles[result.From];
            BottleView to = _bottles[result.To];
            float amount = from.Amount;
            bool toRight = _homes[result.From].x < _homes[result.To].x || (Mathf.Approximately(_homes[result.From].x, _homes[result.To].x) && result.From < result.To);
            bool safe = true;
            if (MotionBounds != null && !PosesFit(result.From, result.To, amount, result.Quantity, toRight))
            {
                safe = PosesFit(result.From, result.To, amount, result.Quantity, !toRight);
                toRight = safe ? !toRight : toRight;
            }

            if (!safe)
            {
                Debug.LogWarning($"BoardView: no side keeps pour {result.From}>{result.To} in its bounds: it is shown short");
            }

            var motion = new PourMotion
            {
                From = result.From,
                To = result.To,
                Color = result.Color,
                Quantity = result.Quantity,
                ToRight = toRight,
                After = after.Clone(),
                FromBefore = new List<Segment>(from.Segments),
                ToBefore = new List<Segment>(to.Segments),
                Start = from.Root.position,
                Short = ShortMotion || !safe,
                MixedColor = result.MixedColor,
            };

            LiquidShape shape = from.Kind.Shape;
            motion.StartAngle = shape.LipAngle(amount, motion.ToRight);
            motion.EndAngle = Mathf.Max(motion.StartAngle, shape.LipAngle(amount - result.Quantity, motion.ToRight));
            motion.PourPoint = PourPointAt(result.To, motion.ToRight);
            motion.Mouth = MouthOf(result.From, motion.ToRight);
            from.SetSorting(MovingOrder);
            _stream.color = _palette.LiquidOf(result.Color);
            _stream.sortingOrder = to.BaseOrder + 2;
            _pour = motion;
        }

        public void Celebrate()
        {
            for (int i = 0; i < _bottles.Count; i++)
            {
                if (_bottles[i].Amount > 0f)
                {
                    Sparkles(i, 5, i * 0.06f);
                }
            }
        }

        public void Update(float dt)
        {
            _clock += dt;
            FitBackdrop();
            PlaceBubbles(dt);
            for (int i = 0; i < _bottles.Count; i++)
            {
                float target = i == _selected ? 1f : 0f;
                float speed = dt / Mathf.Max(0.01f, _times.Lift * (ShortMotion ? _times.ShortScale : 1f));
                _lift[i] = Mathf.MoveTowards(_lift[i], target, speed);
                _shake[i] = Mathf.Max(0f, _shake[i] - dt);
                if (_pulse[i] > 0f)
                {
                    _pulse[i] = Mathf.Max(0f, _pulse[i] - dt);
                    float swell = Mathf.Sin((1f - _pulse[i] / 0.35f) * Mathf.PI) * 0.14f;
                    _bottles[i].Root.localScale = Vector3.one * (_scales[i] * (1f + swell));
                }
                if (_pour == null || _pour.From != i)
                {
                    _bottles[i].Root.position = Position(i);
                }

                _bottles[i].Tick(dt, _pour == null || (_pour.From != i && _pour.To != i));
            }

            if (_pour != null)
            {
                StepPour(dt);
            }

            UpdatePointer();
            UpdateEffects(dt);
        }

        private Vector3 Position(int i)
        {
            float scale = _scales[i];
            float lift = Ease(_lift[i]) * _bottles[i].Kind.Height * _times.LiftShare * scale;
            float shake = _shake[i] > 0f ? Mathf.Sin(_shake[i] * 55f) * 0.09f * scale * (_shake[i] / 0.32f) : 0f;
            return _homes[i] + new Vector3(shake, lift, 0f);
        }

        private void StepPour(float dt)
        {
            PourMotion m = _pour;
            BottleView from = _bottles[m.From];
            BottleView to = _bottles[m.To];
            m.Time += dt;
            if (m.Short)
            {
                float duration = Mathf.Max(0.05f, _times.Pour * _times.ShortScale);
                float t = Mathf.Clamp01(m.Time / duration);
                Flow(m, from, to, t);
                from.Draw(0f, true);
                to.Draw(0f, true);
                if (t >= 1f)
                {
                    FinishPour(true);
                }

                return;
            }

            float fly = _times.Fly;
            float pour = _times.Pour * Mathf.Lerp(0.8f, 1.3f, (m.Quantity - 1) / 3f);
            float back = _times.Return;
            float angle;
            Vector3 position;
            if (m.Time < fly)
            {
                float t = Ease(m.Time / fly);
                angle = Mathf.Lerp(0f, m.StartAngle, t);
                position = KeptInBounds(m.From, Vector3.Lerp(m.Start, Anchored(m, m.StartAngle), t), angle, m.ToRight);
                _stream.enabled = false;
            }
            else if (m.Time < fly + pour)
            {
                float t = (m.Time - fly) / pour;
                angle = Mathf.Lerp(m.StartAngle, m.EndAngle, t);
                position = Anchored(m, angle);
                Flow(m, from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.08f)));
                to.Draw(0f, true);
                ShowStream(m, to, t);
            }
            else if (m.Time < fly + pour + back)
            {
                if (!m.Settled)
                {
                    m.Settled = true;
                    Flow(m, from, to, 1f);
                    to.Draw(0f, true);
                    _stream.enabled = false;
                }

                float t = Ease((m.Time - fly - pour) / back);
                angle = Mathf.Lerp(m.EndAngle, 0f, t);
                position = KeptInBounds(m.From, Vector3.Lerp(Anchored(m, m.EndAngle), _homes[m.From], t), angle, m.ToRight);
            }
            else
            {
                FinishPour(true);
                return;
            }

            from.Root.position = position;
            from.Root.rotation = Quaternion.Euler(0f, 0f, m.ToRight ? -angle : angle);
            from.Draw(angle, m.ToRight);
        }

        private Vector3 Anchored(PourMotion m, float angle)
        {
            var rotation = Quaternion.Euler(0f, 0f, m.ToRight ? -angle : angle);
            return m.PourPoint - rotation * (m.Mouth * _scales[m.From]);
        }

        private Vector3 PourPointAt(int to, bool toRight)
        {
            float toScale = _scales[to];
            Vector3 aim = _homes[to] + Vector3.up * ((_bottles[to].Kind.Shape.Rim + 0.62f) * toScale);
            return aim + Vector3.right * ((toRight ? -0.1f : 0.1f) * toScale);
        }

        private Vector3 MouthOf(int from, bool toRight)
        {
            LiquidShape shape = _bottles[from].Kind.Shape;
            return new Vector3((toRight ? 1f : -1f) * (shape.NeckHalfWidth + Shapes.Wall), shape.Rim + 0.04f, 0f);
        }

        private bool PosesFit(int from, int to, float amount, int quantity, bool toRight)
        {
            const int steps = 12;
            LiquidShape shape = _bottles[from].Kind.Shape;
            float start = shape.LipAngle(amount, toRight);
            float end = Mathf.Max(start, shape.LipAngle(amount - quantity, toRight));
            Vector3 pourPoint = PourPointAt(to, toRight);
            Vector3 mouth = MouthOf(from, toRight) * _scales[from];
            Rect bounds = MotionBounds.Value;
            for (int k = 0; k <= steps; k++)
            {
                float angle = Mathf.Lerp(start, end, k / (float)steps);
                Vector3 position = pourPoint - Quaternion.Euler(0f, 0f, toRight ? -angle : angle) * mouth;
                PoseBounds(from, position, angle, toRight, out Vector2 min, out Vector2 max);
                if (min.x < bounds.xMin || max.x > bounds.xMax || min.y < bounds.yMin || max.y > bounds.yMax)
                {
                    return false;
                }
            }

            return true;
        }

        private void PoseBounds(int bottle, Vector3 position, float angle, bool toRight, out Vector2 min, out Vector2 max)
        {
            BottleKind kind = _bottles[bottle].Kind;
            float scale = _scales[bottle];
            var rotation = Quaternion.Euler(0f, 0f, toRight ? -angle : angle);
            float low = -VesselFit.Below * scale;
            float high = (kind.Shape.Rim + VesselFit.Over) * scale;
            float half = kind.HalfWidth * scale;
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = 0; end < 2; end++)
                {
                    var corner = (Vector2)(position + rotation * new Vector3(side * half, end == 0 ? low : high, 0f));
                    min = Vector2.Min(min, corner);
                    max = Vector2.Max(max, corner);
                }
            }
        }

        private Vector3 KeptInBounds(int bottle, Vector3 position, float angle, bool toRight)
        {
            if (MotionBounds == null)
            {
                return position;
            }

            Rect bounds = MotionBounds.Value;
            PoseBounds(bottle, position, angle, toRight, out Vector2 min, out Vector2 max);
            position.x += Mathf.Max(bounds.xMin - min.x, 0f) - Mathf.Max(max.x - bounds.xMax, 0f);
            position.y += Mathf.Max(bounds.yMin - min.y, 0f) - Mathf.Max(max.y - bounds.yMax, 0f);
            return position;
        }

        private static void Flow(PourMotion m, BottleView from, BottleView to, float t)
        {
            var source = new List<Segment>(m.FromBefore);
            Segment last = source[source.Count - 1];
            last.Amount -= m.Quantity * t;
            source[source.Count - 1] = last;
            from.SetSegments(source);

            var target = new List<Segment>(m.ToBefore);
            if (target.Count > 0 && target[target.Count - 1].Color == m.Color && !target[target.Count - 1].Hidden)
            {
                Segment top = target[target.Count - 1];
                top.Amount += m.Quantity * t;
                target[target.Count - 1] = top;
            }
            else
            {
                target.Add(new Segment(m.Color, false, m.Quantity * t));
            }

            to.SetSegments(target);
        }

        private void ShowStream(PourMotion m, BottleView to, float t)
        {
            float scale = _scales[m.To];
            float surface = _homes[m.To].y + to.SurfaceLevel(0f, true) * scale;
            float topY = m.PourPoint.y;
            float bottomY = Mathf.Min(surface, topY - 0.05f);
            bool visible = t > 0.04f && t < 0.97f;
            _stream.enabled = visible;
            if (!visible)
            {
                return;
            }

            float thin = t > 0.85f ? Mathf.Lerp(1f, 0.4f, (t - 0.85f) / 0.12f) : 1f;
            _stream.transform.position = new Vector3(m.PourPoint.x, (topY + bottomY) / 2f, 0f);
            _stream.transform.localScale = new Vector3(0.15f * scale * thin, topY - bottomY, 1f);
        }

        private void FinishPour(bool sync)
        {
            if (_pour == null)
            {
                return;
            }

            PourMotion m = _pour;
            _pour = null;
            _stream.enabled = false;
            BottleView from = _bottles[m.From];
            from.SetSorting(m.From * 20);
            from.Root.rotation = Quaternion.identity;
            from.Root.position = Position(m.From);
            if (sync)
            {
                Sync(m.After, true);
                if (m.MixedColor >= 0)
                {
                    _pulse[m.To] = 0.35f;
                    Sparkles(m.To, 8, 0f);
                    Mixed?.Invoke();
                }
            }

            PourFinished?.Invoke();
        }

        private void SyncBottle(int b, PuzzleState state, bool celebrate)
        {
            BottleView view = _bottles[b];
            bool wasCorked = view.Cork.enabled;
            int lidBefore = view.LidColor;
            var segments = new List<Segment>();
            int size = state.Size(b);
            for (int i = 0; i < size; i++)
            {
                int color = state.ColorAt(b, i);
                bool hidden = state.HiddenAt(b, i);
                if (segments.Count > 0 && segments[segments.Count - 1].Color == color && segments[segments.Count - 1].Hidden == hidden && !hidden)
                {
                    Segment s = segments[segments.Count - 1];
                    s.Amount += 1f;
                    segments[segments.Count - 1] = s;
                }
                else
                {
                    segments.Add(new Segment(color, hidden, 1f));
                }
            }

            view.Symbols = Symbols;
            view.SetRecipe(RecipeGhosts ? Recipe(state, b) : null);
            view.SetSegments(segments);
            bool corked = state.IsComplete(b);
            view.SetCap(corked, state.LidColor(b), state.LidOpen(b));
            view.Draw(0f, true);
            if (!celebrate)
            {
                return;
            }

            if (corked && !wasCorked)
            {
                Corked?.Invoke();
                _effects.Add(new Effect(view.Cork, EffectKind.Pop, 0.28f, 0f) { BaseScale = view.Cork.transform.localScale.x });
                Sparkles(b, 7, 0f);
            }

            if (lidBefore >= 0 && view.LidColor < 0)
            {
                SpriteRenderer[] parts = view.LidParts;
                foreach (SpriteRenderer part in parts)
                {
                    SpriteRenderer copy = MakeSprite("Wax away", part.sprite, part.sortingOrder);
                    copy.color = part.color;
                    copy.transform.position = part.transform.position;
                    copy.transform.localScale = part.transform.lossyScale;
                    _effects.Add(new Effect(copy, EffectKind.FlyAway, 0.7f, 0f) { Owned = true, Velocity = new Vector3(0.5f, 1.1f, 0f) * _scales[b] });
                }

                Vector3 neck = parts[0].transform.position;
                for (int k = 0; k < 8; k++)
                {
                    SpriteRenderer crumb = MakeSprite("Wax crumb", _art.Disc, parts[0].sortingOrder + 3);
                    crumb.color = parts[0].color;
                    crumb.transform.position = neck;
                    crumb.transform.localScale = Vector3.one * ((0.05f + 0.025f * (k % 3)) * _scales[b] / Mathf.Max(0.01f, _art.Disc.bounds.size.x));
                    float angle = Mathf.PI * (0.1f + 0.8f * k / 7f);
                    _effects.Add(new Effect(crumb, EffectKind.FlyAway, 0.6f, 0f) { Owned = true, Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (1.5f * _scales[b]) });
                }
            }
        }

        private static int[] Recipe(PuzzleState state, int bottle)
        {
            if (!state.IsVial(bottle))
            {
                return null;
            }

            int[] recipe = new int[state.Capacity(bottle)];
            for (int i = 0; i < recipe.Length; i++)
            {
                recipe[i] = state.RecipeAt(bottle, i);
            }

            return recipe;
        }

        private void Sparkles(int bottle, int count, float delay)
        {
            BottleView view = _bottles[bottle];
            float scale = _scales[bottle];
            Vector3 center = _homes[bottle] + Vector3.up * ((view.Kind.Shape.Rim + 0.1f) * scale);
            for (int k = 0; k < count; k++)
            {
                float angle = (k + 0.5f) / count * Mathf.PI * 2f + bottle;
                SpriteRenderer spark = MakeSprite("Sparkle", _art.Sparkle, 2500);
                spark.transform.position = center;
                float size = 0.32f * scale / Mathf.Max(0.01f, _art.Sparkle.bounds.size.x);
                spark.transform.localScale = Vector3.one * size;
                spark.color = new Color(1f, 1f, 1f, 0f);
                _effects.Add(new Effect(spark, EffectKind.Spark, 0.7f, delay)
                {
                    Owned = true,
                    Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.6f, 0f) * (1.6f * scale),
                    BaseScale = size,
                });
            }
        }

        private void UpdateEffects(float dt)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                Effect e = _effects[i];
                if (e.Delay > 0f)
                {
                    e.Delay -= dt;
                    continue;
                }

                e.Time += dt;
                float t = Mathf.Clamp01(e.Time / e.Duration);
                SpriteRenderer r = e.Renderer;
                switch (e.Kind)
                {
                    case EffectKind.Pop:
                        if (r != null)
                        {
                            r.transform.localScale = Vector3.one * (e.BaseScale * Mathf.Lerp(1.7f, 1f, Ease(t)));
                            r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f));
                        }

                        break;
                    case EffectKind.FlyAway:
                    case EffectKind.Spark:
                        if (r != null)
                        {
                            r.transform.position += e.Velocity * dt;
                            e.Velocity += Vector3.down * (3f * _scale * dt);
                            float fade = e.Kind == EffectKind.Spark ? Mathf.Sin(t * Mathf.PI) : 1f - t;
                            r.color = new Color(r.color.r, r.color.g, r.color.b, fade);
                            if (e.Kind == EffectKind.Spark)
                            {
                                r.transform.localScale = Vector3.one * (e.BaseScale * (0.6f + 0.6f * Mathf.Sin(t * Mathf.PI)));
                                r.transform.Rotate(0f, 0f, 220f * dt);
                            }
                        }

                        break;
                }

                if (t >= 1f)
                {
                    if (e.Owned && r != null)
                    {
                        UnityEngine.Object.Destroy(r.gameObject);
                    }
                    else if (r != null && e.Kind == EffectKind.Pop)
                    {
                        r.color = Color.white;
                        r.transform.localScale = Vector3.one * e.BaseScale;
                    }

                    _effects.RemoveAt(i);
                }
            }
        }

        private void UpdatePointer()
        {
            bool show = _hint >= 0 && _hint < _bottles.Count && _pour == null;
            _pointer.enabled = show;
            if (!show)
            {
                return;
            }

            BottleView view = _bottles[_hint];
            float scale = _scales[_hint];
            float bob = (Mathf.Sin(_clock * 6f) * 0.5f + 0.5f) * 0.18f * scale;
            float y = Position(_hint).y + (view.Kind.Height + 0.32f) * scale + bob;
            _pointer.transform.position = new Vector3(_homes[_hint].x, y, 0f);
            _pointer.transform.localScale = Vector3.one * (0.55f * scale);
        }

        private void FitBackdrop()
        {
            Vector2 half = LiquidSort.Foundation.Unity.WorldView.HalfSize(_camera);
            _backdrop.transform.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, 0f);
            Vector3 size = _backdrop.sprite != null ? _backdrop.sprite.bounds.size : Vector3.one;
            var scale = new Vector3(half.x * 2.02f / size.x, half.y * 2.02f / size.y, 1f);
            if (_coverBackdrop)
            {
                scale.x = scale.y = Mathf.Max(scale.x, scale.y);
            }

            _backdrop.transform.localScale = scale;
        }

        private BottleKind Kind(int capacity, bool mixer, bool vial, bool pear)
        {
            pear = pear && !mixer && !vial;
            int key = capacity * 8 + (mixer ? 1 : 0) + (vial ? 2 : 0) + (pear ? 4 : 0);
            if (!_kinds.TryGetValue(key, out BottleKind kind))
            {
                kind = new BottleKind(capacity, _palette, mixer, vial, pear);
                _made.Keep(kind.Back);
                _made.Keep(kind.Front);
                _kinds[key] = kind;
            }

            return kind;
        }

        private void PlaceBubbles(float dt)
        {
            _bubbles.Tick(dt, ShortMotion);
            bool shown = _coverBackdrop && _backdrop.enabled && _backdrop.sprite != null && _backdrop.gameObject.activeInHierarchy;
            Bounds picture = _backdrop.bounds;
            for (int i = 0; i < _bubbleSprites.Length; i++)
            {
                SpriteRenderer sprite = _bubbleSprites[i];
                if (!shown)
                {
                    sprite.enabled = false;
                    continue;
                }

                _bubbles.At(i, out Vector2 centre, out float radius, out Color color, out _, out float rim);
                sprite.enabled = rim > 0.001f;
                float x = picture.min.x + centre.x / Bubbles.PictureWidth * picture.size.x;
                float y = picture.max.y - centre.y / Bubbles.PictureHeight * picture.size.y;
                float diameter = radius * 2f / Bubbles.PictureWidth * picture.size.x;
                sprite.transform.position = new Vector3(x, y, 0f);
                sprite.transform.localScale = new Vector3(diameter, diameter, 1f);
                sprite.color = new Color(color.r, color.g, color.b, rim);
            }
        }

        private static Sprite BubbleSprite()
        {
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Bubble" };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f;
                    float dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float body = 0.45f * Mathf.Clamp01((0.9f - d) / 0.08f);
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d - 0.84f) / 0.1f);
                    float glint = Mathf.Clamp01(1f - Mathf.Sqrt((dx + 0.38f) * (dx + 0.38f) + (dy - 0.38f) * (dy - 0.38f)) / 0.18f);
                    float a = Mathf.Max(Mathf.Max(body, rim * rim * (3f - 2f * rim)), glint * glint * 0.95f);
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n);
        }

        private SpriteRenderer MakeSprite(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_board, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private sealed class PourMotion
        {
            public int From;
            public int To;
            public int Color;
            public int Quantity;
            public bool ToRight;
            public bool Short;
            public bool Settled;
            public int MixedColor;
            public float Time;
            public float StartAngle;
            public float EndAngle;
            public Vector3 Start;
            public Vector3 PourPoint;
            public Vector3 Mouth;
            public List<Segment> FromBefore;
            public List<Segment> ToBefore;
            public PuzzleState After;
        }

        private enum EffectKind
        {
            Pop,
            FlyAway,
            Spark,
        }

        private sealed class Effect
        {
            public Effect(SpriteRenderer renderer, EffectKind kind, float duration, float delay)
            {
                Renderer = renderer;
                Kind = kind;
                Duration = duration;
                Delay = delay;
            }

            public SpriteRenderer Renderer { get; }

            public EffectKind Kind { get; }

            public float Duration { get; }

            public float Delay { get; set; }

            public float Time { get; set; }

            public bool Owned { get; set; }

            public Vector3 Velocity { get; set; }

            public float BaseScale { get; set; } = 1f;
        }
    }
}
