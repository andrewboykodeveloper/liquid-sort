using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace LiquidSort.Unity
{
    public sealed class Palette
    {
        public const int Liquids = 10;

        private readonly CustomStyleProperty<Color>[] LiquidTokens = Tokens("--world-liquid-", "");
        private readonly CustomStyleProperty<Color>[] ShadeTokens = Tokens("--world-liquid-", "-shade");
        private readonly CustomStyleProperty<Color> HiddenToken = new CustomStyleProperty<Color>("--world-hidden");
        private readonly CustomStyleProperty<Color> HiddenShadeToken = new CustomStyleProperty<Color>("--world-hidden-shade");
        private readonly CustomStyleProperty<Color> GlassToken = new CustomStyleProperty<Color>("--world-glass");
        private readonly CustomStyleProperty<Color> GlassShadeToken = new CustomStyleProperty<Color>("--world-glass-shade");
        private readonly CustomStyleProperty<Color> RimToken = new CustomStyleProperty<Color>("--world-rim");
        private readonly CustomStyleProperty<Color> RimShadeToken = new CustomStyleProperty<Color>("--world-rim-shade");
        private readonly CustomStyleProperty<Color> OutlineToken = new CustomStyleProperty<Color>("--world-outline");
        private readonly CustomStyleProperty<Color> HighlightToken = new CustomStyleProperty<Color>("--world-highlight");
        private readonly CustomStyleProperty<Color> FieldToken = new CustomStyleProperty<Color>("--world-field");
        private readonly CustomStyleProperty<Color> FieldDeepToken = new CustomStyleProperty<Color>("--world-field-deep");
        private readonly CustomStyleProperty<Color> GlowToken = new CustomStyleProperty<Color>("--world-glow");
        private readonly CustomStyleProperty<Color> CorkToken = new CustomStyleProperty<Color>("--world-cork");
        private readonly CustomStyleProperty<Color> MixerRimToken = new CustomStyleProperty<Color>("--world-mixer-rim");
        private readonly CustomStyleProperty<Color> VialRimToken = new CustomStyleProperty<Color>("--world-vial-rim");
        private readonly CustomStyleProperty<Color> VialRimShadeToken = new CustomStyleProperty<Color>("--world-vial-rim-shade");
        private readonly CustomStyleProperty<Color> MixerRimShadeToken = new CustomStyleProperty<Color>("--world-mixer-rim-shade");
        private readonly CustomStyleProperty<Color> CorkShadeToken = new CustomStyleProperty<Color>("--world-cork-shade");
        private readonly CustomStyleProperty<Color> CorkDotToken = new CustomStyleProperty<Color>("--world-cork-dot");
        private readonly CustomStyleProperty<Color> WoodToken = new CustomStyleProperty<Color>("--world-wood");
        private readonly CustomStyleProperty<Color> WoodShadeToken = new CustomStyleProperty<Color>("--world-wood-shade");
        private readonly CustomStyleProperty<Color> WoodLightToken = new CustomStyleProperty<Color>("--world-wood-light");
        private readonly CustomStyleProperty<Color> IronToken = new CustomStyleProperty<Color>("--world-iron");
        private readonly CustomStyleProperty<Color> IronShadeToken = new CustomStyleProperty<Color>("--world-iron-shade");
        private readonly CustomStyleProperty<Color> GuideTargetToken = new CustomStyleProperty<Color>("--world-guide-target");
        private readonly CustomStyleProperty<Color> GuideSelectedToken = new CustomStyleProperty<Color>("--world-guide-selected");
        private readonly CustomStyleProperty<Color> GuidePlateToken = new CustomStyleProperty<Color>("--world-guide-plate");
        private readonly CustomStyleProperty<Color> GuideRefusedToken = new CustomStyleProperty<Color>("--world-guide-refused");
        private readonly CustomStyleProperty<Color> RitualRingToken = new CustomStyleProperty<Color>("--world-ritual-ring");

        public Palette(VisualElement root)
        {
            root.RegisterCallback<CustomStyleResolvedEvent>(Read);
        }

        public event Action Changed;

        public bool Ready { get; private set; }

        internal System.Collections.Generic.Dictionary<string, System.Threading.Tasks.Task<Color[]>> GlassAhead { get; } = new System.Collections.Generic.Dictionary<string, System.Threading.Tasks.Task<Color[]>>();

        public Color[] Liquid { get; } = new Color[Liquids];

        public Color[] LiquidShade { get; } = new Color[Liquids];

        public Color Hidden { get; private set; }

        public Color HiddenShade { get; private set; }

        public Color Glass { get; private set; }

        public Color GlassShade { get; private set; }

        public Color Rim { get; private set; }

        public Color RimShade { get; private set; }

        public Color Outline { get; private set; }

        public Color Highlight { get; private set; }

        public Color Field { get; private set; }

        public Color FieldDeep { get; private set; }

        public Color Glow { get; private set; }

        public Color Cork { get; private set; }

        public Color MixerRim { get; private set; }

        public Color VialRim { get; private set; }

        public Color VialRimShade { get; private set; }

        public Color MixerRimShade { get; private set; }

        public Color CorkShade { get; private set; }

        public Color CorkDot { get; private set; }

        public Color Wood { get; private set; }

        public Color WoodShade { get; private set; }

        public Color WoodLight { get; private set; }

        public Color Iron { get; private set; }

        public Color IronShade { get; private set; }

        public Color GuideTarget { get; private set; }

        public Color GuideSelected { get; private set; }

        public Color GuidePlate { get; private set; }

        public Color GuideRefused { get; private set; }

        public Color RitualRing { get; private set; }

        public Color LiquidOf(int color)
        {
            return Liquid[color % Liquids];
        }

        public Color ShadeOf(int color)
        {
            return LiquidShade[color % Liquids];
        }

        private void Read(CustomStyleResolvedEvent e)
        {
            ICustomStyle style = e.customStyle;
            for (int i = 0; i < Liquids; i++)
            {
                if (!style.TryGetValue(LiquidTokens[i], out Liquid[i]) || !style.TryGetValue(ShadeTokens[i], out LiquidShade[i]))
                {
                    Debug.LogError($"Palette: the theme has no --world-liquid-{i} or its shade");
                    return;
                }
            }

            Hidden = Get(style, HiddenToken);
            HiddenShade = Get(style, HiddenShadeToken);
            Glass = Get(style, GlassToken);
            GlassShade = Get(style, GlassShadeToken);
            Rim = Get(style, RimToken);
            RimShade = Get(style, RimShadeToken);
            Outline = Get(style, OutlineToken);
            Highlight = Get(style, HighlightToken);
            Field = Get(style, FieldToken);
            FieldDeep = Get(style, FieldDeepToken);
            Glow = Get(style, GlowToken);
            Cork = Get(style, CorkToken);
            MixerRim = Get(style, MixerRimToken);
            VialRim = Get(style, VialRimToken);
            VialRimShade = Get(style, VialRimShadeToken);
            MixerRimShade = Get(style, MixerRimShadeToken);
            CorkShade = Get(style, CorkShadeToken);
            CorkDot = Get(style, CorkDotToken);
            Wood = Get(style, WoodToken);
            WoodShade = Get(style, WoodShadeToken);
            WoodLight = Get(style, WoodLightToken);
            Iron = Get(style, IronToken);
            IronShade = Get(style, IronShadeToken);
            GuideTarget = Get(style, GuideTargetToken);
            GuideSelected = Get(style, GuideSelectedToken);
            GuidePlate = Get(style, GuidePlateToken);
            GuideRefused = Get(style, GuideRefusedToken);
            RitualRing = Get(style, RitualRingToken);
            Ready = true;
            Changed?.Invoke();
        }

        private static Color Get(ICustomStyle style, CustomStyleProperty<Color> token)
        {
            if (!style.TryGetValue(token, out Color color))
            {
                Debug.LogError($"Palette: the theme has no {token.name}");
            }

            return color;
        }

        private static CustomStyleProperty<Color>[] Tokens(string prefix, string suffix)
        {
            var tokens = new CustomStyleProperty<Color>[Liquids];
            for (int i = 0; i < Liquids; i++)
            {
                tokens[i] = new CustomStyleProperty<Color>(prefix + i + suffix);
            }

            return tokens;
        }
    }
}
