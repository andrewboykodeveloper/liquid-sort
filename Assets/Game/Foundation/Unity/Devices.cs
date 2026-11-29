using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Foundation.Unity
{
    public interface ISafeArea
    {
        (float Top, float Bottom, float Left, float Right) Insets { get; }
    }

    public sealed class ScreenSafeArea : ISafeArea
    {
        public (float Top, float Bottom, float Left, float Right) Insets
        {
            get
            {
                var points = Mathf.Max(ScreenProfile.PanelWidth / Screen.width, ScreenProfile.PanelHeight / Screen.height);
                var safe = Screen.safeArea;
                return ((Screen.height - safe.yMax) * points, safe.yMin * points, safe.xMin * points, (Screen.width - safe.xMax) * points);
            }
        }
    }

    public sealed class ScreenProfile : ISafeArea
    {
        public const float PanelWidth = 1080f;
        public const float PanelHeight = 1920f;

        private static readonly string[] Names = { "9x16", "9x195", "3x4", "16x9" };

        public ScreenProfile(string name, int width, int height, float top, float bottom, float left = 0f, float right = 0f)
        {
            Name = name;
            Width = width;
            Height = height;
            Insets = (top, bottom, left, right);
        }

        public string Name { get; }

        public int Width { get; }

        public int Height { get; }

        public (float Top, float Bottom, float Left, float Right) Insets { get; }

        public static ScreenProfile ByName(string name)
        {
            switch (name)
            {
                case "9x16": return new ScreenProfile(name, 1080, 1920, 0, 0);
                case "9x195": return new ScreenProfile(name, 1080, 2340, 132, 102);
                case "3x4": return new ScreenProfile(name, 1080, 1440, 0, 0);
                case "16x9": return new ScreenProfile(name, 1920, 1080, 0, 0);
                default: throw new System.ArgumentException($"no such device profile: {name}");
            }
        }

        public static ScreenProfile Nearest(int width, int height)
        {
            ScreenProfile best = null;
            var bestDistance = float.MaxValue;
            foreach (var name in Names)
            {
                var profile = ByName(name);
                var distance = Mathf.Abs(Mathf.Log((float)width / height * profile.Height / profile.Width));
                if (distance < bestDistance)
                {
                    best = profile;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public void ApplyClass(VisualElement root)
        {
            foreach (var other in Names)
            {
                root.RemoveFromClassList("p-" + other);
            }

            root.AddToClassList("p-" + Name);
        }
    }

    public static class SafeAreas
    {
        public static void Apply(VisualElement safeElement, ISafeArea area)
        {
            var (top, bottom, left, right) = area.Insets;
            safeElement.style.top = top;
            safeElement.style.bottom = bottom;
            safeElement.style.left = left;
            safeElement.style.right = right;
        }

        public static void Keep(VisualElement root, VisualElement safeElement, ISafeArea area)
        {
            var applied = area.Insets;
            var size = (Screen.width, Screen.height);
            Apply(safeElement, area);
            Classify(root, area);
            safeElement.schedule.Execute(() =>
            {
                var insets = area.Insets;
                if (!insets.Equals(applied))
                {
                    applied = insets;
                    Apply(safeElement, area);
                }

                var now = (Screen.width, Screen.height);
                if (!now.Equals(size))
                {
                    size = now;
                    Classify(root, area);
                }
            }).Every(500);
        }

        private static void Classify(VisualElement root, ISafeArea area)
        {
            if (area is ScreenProfile profile)
            {
                profile.ApplyClass(root);
            }
            else if (Application.isMobilePlatform)
            {
                ScreenProfile.Nearest(Screen.width, Screen.height).ApplyClass(root);
            }
        }
    }

    public static class WorldToPanel
    {
        public static Vector2 Point(Camera camera, Vector3 world, VisualElement panelRoot)
        {
            var v = camera.WorldToViewportPoint(world);
            var size = panelRoot.worldBound.size;
            return new Vector2(v.x * size.x, (1f - v.y) * size.y);
        }
    }
}
