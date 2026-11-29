using System.Collections.Generic;
using LiquidSort.Core;
using UnityEngine;

namespace LiquidSort.Unity
{
    public struct Segment
    {
        public Segment(int color, bool hidden, float amount)
        {
            Color = color;
            Hidden = hidden;
            Amount = amount;
        }

        public int Color;
        public bool Hidden;
        public float Amount;
    }

    public sealed class BottleKind
    {
        public BottleKind(int capacity, Palette palette, bool mixer = false, bool vial = false, bool pear = false)
        {
            Mixer = mixer;
            Vial = vial;
            Shape = new LiquidShape(capacity, mixer ? Vessel.Cauldron : vial ? Vessel.Vial : pear ? Vessel.Pear : Vessel.Flask);
            Back = Shapes.GlassBack(Shape, palette, mixer);
            Front = Shapes.GlassFront(Shape, palette, mixer, vial);
        }

        public bool Mixer { get; }

        public bool Vial { get; }

        public LiquidShape Shape { get; }

        public Sprite Back { get; }

        public Sprite Front { get; }

        public float Height => Shape.Rim + Shapes.RimHalfHeight + Shapes.Line + 0.05f;

        public float HalfWidth => Shapes.HalfWidthOf(Shape);
    }

    public sealed class BottleView
    {
        private const int Bubbles = 3;
        private const int Back = 0;
        private const int LiquidOrder = 1;
        private const int SymbolOrder = 3;
        private const int Front = 4;
        private const int Cap = 5;

        private readonly ArtSet _art;
        private readonly Palette _palette;
        private readonly SpriteRenderer _back;
        private readonly SpriteRenderer _front;
        private readonly MeshFilter _liquidFilter;
        private readonly MeshRenderer _liquidRenderer;
        private readonly Mesh _mesh;
        private readonly SpriteRenderer _cork;
        private readonly SpriteRenderer _seal;
        private readonly SpriteRenderer _lid;
        private readonly SpriteRenderer _lidBadge;
        private readonly SpriteRenderer _lidSymbol;
        private readonly SpriteRenderer _mixerBadge;
        private readonly List<SpriteRenderer> _marks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _puffs = new List<SpriteRenderer>();
        private readonly List<Vector4> _puffAt = new List<Vector4>();
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private readonly List<Segment> _segments = new List<Segment>();
        private readonly SpriteRenderer _glow;
        private readonly SpriteRenderer _twinkle;
        private readonly SpriteRenderer[] _bubbles = new SpriteRenderer[Bubbles];
        private readonly Vector3[] _bubble = new Vector3[Bubbles];
        private readonly float[] _bubbleWait = new float[Bubbles];
        private readonly System.Random _random;
        private readonly float _corkWidth;
        private int[] _recipe;
        private int _baseOrder;
        private float _clock;
        private float _twinkleTime;
        private float _twinkleWait;

        public BottleView(Transform parent, BottleKind kind, ArtSet art, Palette palette, Material material, int index)
        {
            Kind = kind;
            _art = art;
            _palette = palette;
            Root = new GameObject("Bottle " + index).transform;
            Root.SetParent(parent, false);
            _random = new System.Random(index * 7919 + 17);
            _clock = (float)_random.NextDouble() * 10f;
            _glow = Sprite("Glow", art.Glow, material);
            _glow.transform.localPosition = new Vector3(0f, kind.Shape.Top * 0.48f, 0f);
            _glow.transform.localScale = new Vector3(kind.HalfWidth * 3f, kind.Shape.Top * 1.35f, 1f);
            _glow.enabled = false;
            _back = Sprite("Glass back", kind.Back, material);
            _front = Sprite("Glass front", kind.Front, material);

            var liquid = new GameObject("Liquid");
            liquid.transform.SetParent(Root, false);
            _liquidFilter = liquid.AddComponent<MeshFilter>();
            _liquidRenderer = liquid.AddComponent<MeshRenderer>();
            _liquidRenderer.sharedMaterial = material;
            _mesh = new Mesh { name = "Liquid" };
            _mesh.MarkDynamic();
            _liquidFilter.sharedMesh = _mesh;

            float capY = kind.Shape.Rim + 0.01f;
            _corkWidth = 2f * (kind.Shape.NeckHalfWidth + Shapes.Wall) + 0.06f;
            _cork = Sprite("Cork", art.Cork, material);
            Place(_cork, new Vector3(0f, capY + 0.07f, 0f), _corkWidth);
            _cork.enabled = false;
            _seal = Sprite("Wax seal", art.WaxSeal, material);
            Place(_seal, new Vector3(0f, capY + 0.1f, 0f), _corkWidth * 1.3f);
            _seal.enabled = false;
            float wax = (kind.Shape.NeckHalfWidth + Shapes.Wall + Shapes.Line) / 0.5f * 1.18f;
            _lid = Sprite("Lid", art.Lid, material);
            Place(_lid, new Vector3(0f, capY, 0f), 1.32f * wax);
            _lid.enabled = false;
            _lidBadge = Sprite("Lid shine", art.LidShine, material);
            Place(_lidBadge, new Vector3(0f, capY, 0f), 1.32f * wax);
            _lidBadge.enabled = false;
            _lidSymbol = Sprite("Lid symbol", art.Symbols[0], material);
            _lidSymbol.transform.localPosition = new Vector3(0f, capY - 0.16f * wax, 0f);
            _lidSymbol.transform.localScale = Vector3.one * 0.56f * wax;
            _lidSymbol.enabled = false;
            _mixerBadge = Sprite("Mixer badge", art.MixerBadge, material);
            _mixerBadge.transform.localPosition = new Vector3(0f, capY + 0.55f, 0f);
            _mixerBadge.transform.localScale = Vector3.one * (0.85f / Mathf.Max(0.01f, art.MixerBadge.bounds.size.x));
            _mixerBadge.enabled = false;
            for (int i = 0; i < Bubbles; i++)
            {
                _bubbles[i] = Sprite("Bubble", art.Disc, material);
                _bubbles[i].enabled = false;
                _bubbleWait[i] = (float)_random.NextDouble() * 1.5f;
            }

            _twinkle = Sprite("Twinkle", art.Twinkle, material);
            _twinkle.enabled = false;
            _twinkleWait = 0.3f + (float)_random.NextDouble() * 2f;
            SetSorting(index * 20);
        }

        public BottleKind Kind { get; }

        public Transform Root { get; }

        public bool Symbols { get; set; } = true;

        public int LidColor { get; private set; } = -1;

        public IReadOnlyList<Segment> Segments => _segments;

        public void Destroy()
        {
            Object.Destroy(_mesh);
            if (Root != null)
            {
                Object.Destroy(Root.gameObject);
            }
        }

        public void SetSorting(int baseOrder)
        {
            _baseOrder = baseOrder;
            _glow.sortingOrder = baseOrder + Back - 1;
            _back.sortingOrder = baseOrder + Back;
            _twinkle.sortingOrder = baseOrder + LiquidOrder + 1;
            foreach (SpriteRenderer bubble in _bubbles)
            {
                bubble.sortingOrder = baseOrder + LiquidOrder + 1;
            }

            _liquidRenderer.sortingOrder = baseOrder + LiquidOrder;
            _front.sortingOrder = baseOrder + Front;
            _cork.sortingOrder = baseOrder + Cap;
            _seal.sortingOrder = baseOrder + Cap + 1;
            _lid.sortingOrder = baseOrder + Cap;
            _lidBadge.sortingOrder = baseOrder + Cap + 1;
            _lidSymbol.sortingOrder = baseOrder + Cap + 2;
            _mixerBadge.sortingOrder = baseOrder + Cap;
            foreach (SpriteRenderer mark in _marks)
            {
                mark.sortingOrder = baseOrder + SymbolOrder;
            }

            foreach (SpriteRenderer puff in _puffs)
            {
                puff.sortingOrder = baseOrder + SymbolOrder;
            }
        }

        public int BaseOrder => _baseOrder;

        public void SetRecipe(int[] recipe)
        {
            _recipe = recipe;
        }

        public void SetSegments(IReadOnlyList<Segment> segments)
        {
            _segments.Clear();
            foreach (Segment s in segments)
            {
                if (s.Amount > 0.0005f)
                {
                    _segments.Add(s);
                }
            }
        }

        public void SetCap(bool corked, int lidColor, bool lidOpen)
        {
            _cork.enabled = corked;
            _cork.transform.localScale = Vector3.one * CorkScale;
            _cork.color = Color.white;
            _seal.enabled = corked && Kind.Vial;
            LidColor = lidOpen ? -1 : lidColor;
            bool closed = LidColor >= 0;
            _lid.enabled = closed;
            _lid.color = Color.white;
            _lidBadge.enabled = closed;
            _lidSymbol.enabled = closed;
            if (closed)
            {
                _lid.color = Color.Lerp(_palette.LiquidOf(LidColor), Color.black, 0.1f);
                _lidBadge.color = new Color(1f, 1f, 1f, 0.9f);
                _lidSymbol.sprite = _art.Symbols[LidColor % _art.Symbols.Length];
                _lidSymbol.color = Color.white;
            }
        }

        public float CorkScale => _corkWidth / Mathf.Max(0.01f, _art.Cork.bounds.size.x);

        public SpriteRenderer Cork => _cork;

        public SpriteRenderer[] LidParts => new[] { _lid, _lidBadge, _lidSymbol };

        public void Draw(float degrees, bool toRight)
        {
            LiquidShape shape = Kind.Shape;
            P2 up = LiquidShape.Up(degrees, toRight);
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            float low = shape.LevelFor(0f, up);
            float total = 0f;
            int markIndex = 0;
            int puffIndex = 0;
            for (int i = 0; i < _segments.Count; i++)
            {
                Segment s = _segments[i];
                float start = total;
                total += s.Amount;
                float high = shape.LevelFor(Mathf.Min(total, shape.Capacity), up);
                Color color = s.Hidden ? _palette.Hidden : _palette.LiquidOf(s.Color);
                Color shade = s.Hidden ? _palette.HiddenShade : _palette.ShadeOf(s.Color);
                AddLayer(shape.Band(low, high, up), color, shade, low, high, up);

                int portions = Mathf.RoundToInt(s.Amount);
                if (s.Hidden && s.Amount > 0.6f && portions > 0)
                {
                    for (int k = 0; k < portions; k++)
                    {
                        float a = shape.LevelFor(start + k, up);
                        float b = shape.LevelFor(Mathf.Min(start + k + 1, total), up);
                        if (b - a < 0.18f)
                        {
                            continue;
                        }

                        P2 c = LiquidShape.Centroid(shape.Band(a, b, up));
                        float size = Mathf.Min((b - a) * 1.3f, shape.HalfWidth * 0.9f);
                        Puff(puffIndex++, new Vector4(c.X - shape.HalfWidth * 0.24f, c.Y, size, k * 2.1f + i));
                        Puff(puffIndex++, new Vector4(c.X, c.Y + (b - a) * 0.06f, size * 1.1f, k * 2.1f + i + 3.7f));
                        Puff(puffIndex++, new Vector4(c.X + shape.HalfWidth * 0.24f, c.Y - (b - a) * 0.04f, size, k * 2.1f + i + 1.9f));
                    }
                }
                else if (Symbols && s.Amount > 0.6f && portions > 0)
                {
                    for (int k = 0; k < portions; k++)
                    {
                        float a = shape.LevelFor(start + k, up);
                        float b = shape.LevelFor(Mathf.Min(start + k + 1, total), up);
                        if (b - a < 0.18f)
                        {
                            continue;
                        }

                        P2 c = LiquidShape.Centroid(shape.Band(a, b, up));
                        SpriteRenderer mark = Mark(markIndex++);
                        mark.sprite = s.Hidden ? _art.Question : _art.Symbols[s.Color % _art.Symbols.Length];
                        mark.transform.localPosition = new Vector3(c.X, c.Y, 0f);
                        mark.transform.localRotation = Quaternion.Euler(0f, 0f, toRight ? degrees : -degrees);
                        mark.transform.localScale = Vector3.one * (s.Hidden ? QuestionScale : 0.34f);
                        mark.color = new Color(1f, 1f, 1f, Mathf.Clamp01((b - a) / 0.3f));
                        mark.enabled = true;
                    }
                }

                low = high;
            }

            if (_recipe != null && Mathf.Approximately(degrees, 0f))
            {
                for (int k = Mathf.CeilToInt(total - 0.01f); k < _recipe.Length; k++)
                {
                    float a = shape.LevelFor(k, up);
                    float b = shape.LevelFor(k + 1, up);
                    List<List<P2>> ghost = shape.Band(a, b, up);
                    Color color = _palette.LiquidOf(_recipe[k]);
                    foreach (List<P2> part in ghost)
                    {
                        AddPolygon(part, new Color(color.r, color.g, color.b, 0.58f));
                    }

                    SpriteRenderer mark = Mark(markIndex++);
                    P2 c = LiquidShape.Centroid(ghost);
                    mark.sprite = _art.Symbols[_recipe[k] % _art.Symbols.Length];
                    mark.transform.localPosition = new Vector3(c.X, c.Y, 0f);
                    mark.transform.localRotation = Quaternion.identity;
                    mark.transform.localScale = Vector3.one * 0.3f;
                    mark.color = new Color(1f, 1f, 1f, 0.85f);
                    mark.enabled = true;
                }
            }

            for (int i = markIndex; i < _marks.Count; i++)
            {
                _marks[i].enabled = false;
            }

            for (int i = puffIndex; i < _puffs.Count; i++)
            {
                _puffs[i].enabled = false;
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
        }

        private float QuestionScale => _art.QuestionIsArt ? 0.42f / Mathf.Max(0.01f, _art.Question.bounds.size.y) : 0.34f;

        public float SurfaceLevel(float degrees, bool toRight)
        {
            float total = 0f;
            foreach (Segment s in _segments)
            {
                total += s.Amount;
            }

            return Kind.Shape.LevelFor(Mathf.Min(total, Kind.Shape.Capacity), LiquidShape.Up(degrees, toRight));
        }

        public float Amount
        {
            get
            {
                float total = 0f;
                foreach (Segment s in _segments)
                {
                    total += s.Amount;
                }

                return total;
            }
        }

        private void Puff(int index, Vector4 at)
        {
            while (_puffs.Count <= index)
            {
                SpriteRenderer puff = Sprite("Mist", _art.Mist, _back.sharedMaterial);
                puff.sortingOrder = _baseOrder + SymbolOrder;
                _puffs.Add(puff);
                _puffAt.Add(Vector4.zero);
            }

            _puffAt[index] = at;
            _puffs[index].enabled = true;
            PlacePuff(index);
        }

        private void PlacePuff(int index)
        {
            Vector4 at = _puffAt[index];
            float phase = at.w;
            SpriteRenderer puff = _puffs[index];
            puff.transform.localPosition = new Vector3(at.x + 0.06f * Mathf.Sin(_clock * 0.6f + phase), at.y + 0.015f * Mathf.Sin(_clock * 0.47f + phase * 1.3f), 0f);
            float breath = 1f + 0.08f * Mathf.Sin(_clock * 0.9f + phase);
            puff.transform.localScale = new Vector3(at.z * 1.2f * breath, at.z * breath, 1f);
            puff.color = new Color(0.92f, 0.89f, 1f, 0.42f + 0.12f * Mathf.Sin(_clock * 0.8f + phase * 0.7f));
        }

        private SpriteRenderer Mark(int index)
        {
            while (_marks.Count <= index)
            {
                SpriteRenderer mark = Sprite("Mark", null, _back.sharedMaterial);
                mark.sortingOrder = _baseOrder + SymbolOrder;
                _marks.Add(mark);
            }

            return _marks[index];
        }

        public void Tick(float dt, bool still)
        {
            _clock += dt;
            for (int i = 0; i < _puffs.Count; i++)
            {
                if (_puffs[i].enabled)
                {
                    PlacePuff(i);
                }
            }

            float amount = Amount;
            _glow.enabled = amount > 0.05f;
            if (_glow.enabled)
            {
                Segment top = _segments[_segments.Count - 1];
                Color tint = top.Hidden ? _palette.Hidden : _palette.LiquidOf(top.Color);
                _glow.color = new Color(tint.r, tint.g, tint.b, 0.2f + 0.08f * Mathf.Sin(_clock * 2.1f));
            }

            bool show = still && amount > 0.3f;
            float surface = show ? SurfaceLevel(0f, true) - 0.07f : 0f;
            float a = Kind.Shape.HalfWidth;
            for (int i = 0; i < Bubbles; i++)
            {
                SpriteRenderer bubble = _bubbles[i];
                if (!show || _bubbleWait[i] > 0f)
                {
                    _bubbleWait[i] = Mathf.Max(0f, _bubbleWait[i] - dt);
                    bubble.enabled = false;
                    continue;
                }

                if (!bubble.enabled)
                {
                    float start = 0.14f;
                    float half = Mathf.Sqrt(Mathf.Max(0f, a * a - (a - start) * (a - start)));
                    _bubble[i] = new Vector3(((float)_random.NextDouble() * 2f - 1f) * half * 0.7f, start, 0.035f + (float)_random.NextDouble() * 0.035f);
                    bubble.enabled = true;
                }

                Vector3 p = _bubble[i];
                p.y += (0.32f + p.z * 3f) * dt;
                _bubble[i] = p;
                if (p.y > surface)
                {
                    bubble.enabled = false;
                    _bubbleWait[i] = 0.2f + (float)_random.NextDouble() * 1.2f;
                    continue;
                }

                bubble.transform.localPosition = new Vector3(p.x + Mathf.Sin(_clock * 5f + i * 2.1f) * 0.025f, p.y, 0f);
                bubble.transform.localScale = Vector3.one * (p.z * 2f);
                bubble.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Clamp01((surface - p.y) / 0.12f));
            }

            if (!show || surface < 0.35f)
            {
                _twinkle.enabled = false;
                return;
            }

            if (_twinkleWait > 0f)
            {
                _twinkleWait -= dt;
                _twinkle.enabled = false;
                if (_twinkleWait <= 0f)
                {
                    float y = 0.2f + (float)_random.NextDouble() * (surface - 0.3f);
                    float side = _random.NextDouble() < 0.5 ? -1f : 1f;
                    _twinkle.transform.localPosition = new Vector3(side * a * (0.3f + 0.22f * (float)_random.NextDouble()), y, 0f);
                    _twinkleTime = 0f;
                }

                return;
            }

            const float life = 0.75f;
            _twinkleTime += dt;
            if (_twinkleTime >= life)
            {
                _twinkle.enabled = false;
                _twinkleWait = 0.5f + (float)_random.NextDouble() * 2.2f;
                return;
            }

            float k = Mathf.Sin(Mathf.PI * _twinkleTime / life);
            _twinkle.transform.localScale = Vector3.one * (0.26f * k);
            _twinkle.transform.localRotation = Quaternion.Euler(0f, 0f, _twinkleTime * 70f);
            _twinkle.color = new Color(1f, 1f, 0.92f, 0.95f);
            _twinkle.enabled = true;
        }

        private void AddLayer(List<List<P2>> parts, Color color, Color shade, float low, float high, P2 up)
        {
            float span = Mathf.Max(0.0001f, high - low);
            var deep = Color.Lerp(color, shade, 0.7f);
            var glow = Color.Lerp(color, Color.white, 0.22f);
            var surface = Color.Lerp(color, Color.white, 0.45f);
            foreach (List<P2> part in parts)
            {
                if (part.Count < 3)
                {
                    continue;
                }

                P2 c = LiquidShape.Centroid(part);
                int first = _vertices.Count;
                _vertices.Add(new Vector3(c.X, c.Y, 0f));
                _colors.Add(Vertex(glow));
                foreach (P2 p in part)
                {
                    float t = (P2.Dot(p, up) - low) / span;
                    _vertices.Add(new Vector3(p.X, p.Y, 0f));
                    _colors.Add(Vertex(t > 0.985f ? surface : Color.Lerp(deep, color, Mathf.Clamp01(t * 0.85f))));
                }

                int n = part.Count;
                for (int i = 0; i < n; i++)
                {
                    _triangles.Add(first);
                    _triangles.Add(first + 1 + (i + 1) % n);
                    _triangles.Add(first + 1 + i);
                }
            }
        }

        private static Color Vertex(Color color)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        private void AddPolygon(List<P2> polygon, Color color)
        {
            if (polygon.Count < 3)
            {
                return;
            }

            Color vertexColor = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            int first = _vertices.Count;
            foreach (P2 p in polygon)
            {
                _vertices.Add(new Vector3(p.X, p.Y, 0f));
                _colors.Add(vertexColor);
            }

            for (int i = 1; i < polygon.Count - 1; i++)
            {
                _triangles.Add(first);
                _triangles.Add(first + i + 1);
                _triangles.Add(first + i);
            }
        }

        private SpriteRenderer Sprite(string name, Sprite sprite, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void Place(SpriteRenderer renderer, Vector3 position, float width)
        {
            renderer.transform.localPosition = position;
            if (renderer.sprite != null)
            {
                renderer.transform.localScale = Vector3.one * (width / Mathf.Max(0.01f, renderer.sprite.bounds.size.x));
            }
        }
    }
}
