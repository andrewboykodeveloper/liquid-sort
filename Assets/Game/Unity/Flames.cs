using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class Flames
    {
        private static readonly Vector4[] Tongues =
        {
            new Vector4(-0.78f, 0.3f, 0.7f, 1.27f),
            new Vector4(0.8f, 0.3f, 0.65f, 1.13f),
            new Vector4(-0.5f, 0.36f, 0.95f, 0.97f),
            new Vector4(0.52f, 0.36f, 1f, 1.19f),
            new Vector4(-0.22f, 0.42f, 1.18f, 1.07f),
            new Vector4(0.24f, 0.42f, 1.15f, 0.89f),
            new Vector4(0f, 0.46f, 1.25f, 1f),
        };

        private static readonly Color[] Colors =
        {
            new Color(1f, 0.36f, 0.08f, 0.75f),
            new Color(1f, 0.62f, 0.18f, 0.85f),
            new Color(1f, 0.92f, 0.62f, 0.9f),
        };

        private static readonly Vector2[] Sizes =
        {
            new Vector2(1f, 1f),
            new Vector2(0.75f, 0.72f),
            new Vector2(0.5f, 0.45f),
        };

        private const float Reach = 1.3f;

        private readonly VisualElement _heat;
        private readonly VisualElement _core;
        private readonly VisualElement[] _tongues;
        private readonly VisualElement _cover;
        private Rect _area;
        private float _time;

        public Flames(VisualElement stage, Texture2D flame, Texture2D dot, Sprite heat, Sprite cover)
        {
            _heat = Layer(stage, new StyleBackground(heat), Color.white);
            _core = Layer(stage, new StyleBackground(dot), new Color(1f, 0.72f, 0.3f, 1f));
            _tongues = new VisualElement[Tongues.Length * Colors.Length];
            for (int layer = 0; layer < Colors.Length; layer++)
            {
                for (int i = 0; i < Tongues.Length; i++)
                {
                    VisualElement tongue = Layer(stage, new StyleBackground(flame), Colors[layer]);
                    tongue.style.transformOrigin = new TransformOrigin(Length.Percent(50f), Length.Percent(100f), 0f);
                    _tongues[layer * Tongues.Length + i] = tongue;
                }
            }

            _cover = Layer(stage, new StyleBackground(cover), Color.white);
        }

        public void Place(Rect picture, Rect area)
        {
            _area = area;
            Set(_heat, picture.position, picture.width, picture.height);
            Set(_cover, picture.position, picture.width, picture.height);
        }

        public void Tick(float dt, float power)
        {
            if (_area.width < 1f || _area.height < 1f)
            {
                return;
            }

            _time += dt;
            float breath = 0.84f + 0.09f * Mathf.Sin(_time * 2.3f) + 0.05f * Mathf.Sin(_time * 5.9f) + 0.02f * Mathf.Sin(_time * 13.1f);
            float strength = Mathf.Clamp(0.8f + 0.2f * power, 0.8f, 1.3f);
            _heat.style.opacity = Mathf.Clamp01(0.75f * breath * strength);

            float foot = _area.yMax;
            var core = new Vector2(_area.width * 1.1f * strength, _area.height * 0.7f * strength);
            Set(_core, new Vector2(_area.center.x - core.x / 2f, foot - _area.height * 0.08f - core.y / 2f), core.x, core.y);
            _core.style.opacity = Mathf.Clamp01(0.55f * breath);

            for (int layer = 0; layer < Colors.Length; layer++)
            {
                for (int i = 0; i < Tongues.Length; i++)
                {
                    Vector4 tongue = Tongues[i];
                    float pace = tongue.w;
                    float rise = 0.8f + 0.12f * Mathf.Sin(_time * 3.1f * pace + i * 1.7f) + 0.05f * Mathf.Sin(_time * 7.3f * pace + i * 0.6f)
                               + 0.08f * Mathf.Max(0f, Mathf.Sin(_time * 0.9f * pace + i * 2.9f));
                    float height = Mathf.Min(_area.height * tongue.z * Sizes[layer].y * rise * strength, _area.height * Reach);
                    float width = _area.width * tongue.y * Sizes[layer].x * (0.95f + 0.05f * strength);
                    float x = _area.center.x + tongue.x * _area.width * 0.5f;
                    VisualElement element = _tongues[layer * Tongues.Length + i];
                    Set(element, new Vector2(x - width / 2f, foot - height), width, height);

                    float lean = 7f * Mathf.Sin(_time * 1.7f * pace + i * 2.3f) + 3f * Mathf.Sin(_time * 4.3f * pace + i);
                    element.style.rotate = new Rotate(new Angle(lean, AngleUnit.Degree));
                    element.style.opacity = Mathf.Clamp01((0.85f + 0.15f * Mathf.Sin(_time * 6.1f * pace + i * 1.3f + layer)) * breath);
                }
            }
        }

        private static void Set(VisualElement element, Vector2 at, float width, float height)
        {
            element.style.left = at.x;
            element.style.top = at.y;
            element.style.width = width;
            element.style.height = height;
        }

        private static VisualElement Layer(VisualElement stage, StyleBackground picture, Color tint)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.backgroundImage = picture;
            element.style.unityBackgroundImageTintColor = tint;
            stage.Add(element);
            return element;
        }
    }
}
