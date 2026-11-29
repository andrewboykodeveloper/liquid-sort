using LiquidSort.Foundation.Unity;
using System.Collections.Generic;
using UnityEngine;

namespace LiquidSort.Unity
{
    public sealed class ArtSet
    {
        public ArtSet(Palette palette, MadeArt made, ContentCatalog content)
        {
            Cat = content.Sprite(ArtKeys.Cat);
            Potion = content.Sprite(ArtKeys.Potion);
            _portraits = new Dictionary<string, Sprite>
            {
                [TextKeys.VisitorShepherd] = content.Sprite(ArtKeys.VisitorShepherd),
                [TextKeys.VisitorBaker] = content.Sprite(ArtKeys.VisitorBaker),
                [TextKeys.VisitorHunter] = content.Sprite(ArtKeys.VisitorHunter),
                [TextKeys.VisitorStranger] = content.Sprite(ArtKeys.VisitorStranger),
            };
            Coin = content.Sprite(ArtKeys.Coin);
            Undo = content.Sprite(ArtKeys.IconUndo);
            Shuffle = content.Sprite(ArtKeys.IconShuffle);
            Add = content.Sprite(ArtKeys.IconAdd);
            Pause = content.Sprite(ArtKeys.IconPause);
            Gear = content.Sprite(ArtKeys.IconGear);
            Disc = made.Keep(Shapes.Disc(0f));
            Glow = made.Keep(Shapes.Disc(0.5f));
            Twinkle = made.Keep(Shapes.Twinkle());
            WaxSeal = Or(content.Sprite(ArtKeys.WaxSeal), made.Keep(Shapes.WaxSeal(palette)));
            Bar = made.Keep(Shapes.Bar());
            Pointer = made.Keep(Shapes.Pointer(palette));
            Backdrop = made.Keep(Shapes.Backdrop(palette));
            Plank = made.Keep(Shapes.Plank(palette));
            Symbols = new Sprite[Palette.Liquids];
            for (int i = 0; i < Symbols.Length; i++)
            {
                Symbols[i] = made.Keep(Shapes.Symbol(i, palette.Outline));
            }

            Cork = made.Keep(Shapes.Cork(palette));
            MixerBadge = Or(content.Sprite(ArtKeys.Cauldron), made.Keep(Shapes.MixerBadge(palette)));
            Herbs = content.Sprite(ArtKeys.Herbs);
            Candle = content.Sprite(ArtKeys.Candle);
            Lid = made.Keep(Shapes.WaxCap());
            LidShine = made.Keep(Shapes.WaxShine());
            Sparkle = Or(content.Sprite(ArtKeys.Sparkle), Symbols[4]);
            Sprite question = content.Sprite(ArtKeys.Question);
            QuestionIsArt = question != null;
            Question = Or(question, Symbols[0]);
            Mist = made.Keep(Shapes.Mist());
        }

        public Sprite Mist { get; }

        public Sprite LidShine { get; }

        private readonly Dictionary<string, Sprite> _portraits;

        public Sprite Cat { get; }

        public Sprite Potion { get; }

        public Sprite Coin { get; }

        public Sprite Undo { get; }

        public Sprite Shuffle { get; }

        public Sprite Add { get; }

        public Sprite Pause { get; }

        public Sprite Gear { get; }

        public Sprite Cork { get; }

        public Sprite MixerBadge { get; }

        public Sprite Herbs { get; }

        public Sprite Candle { get; }

        public Sprite Lid { get; }

        public Sprite Sparkle { get; }

        public Sprite Question { get; }

        public bool QuestionIsArt { get; }

        public Sprite Disc { get; }

        public Sprite Glow { get; }

        public Sprite Twinkle { get; }

        public Sprite WaxSeal { get; }

        public Sprite Bar { get; }

        public Sprite Pointer { get; }

        public Sprite Backdrop { get; }

        public Sprite Plank { get; }

        public Sprite[] Symbols { get; }

        public Sprite Portrait(string visitor)
        {
            return visitor != null && _portraits.TryGetValue(visitor, out Sprite portrait) && portrait != null ? portrait : Cat;
        }

        private static Sprite Or(Sprite art, Sprite drawn)
        {
            return art != null ? art : drawn;
        }
    }
}
