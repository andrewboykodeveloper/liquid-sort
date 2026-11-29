using System;
using System.Collections.Generic;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;
using LiquidSort.Foundation.Ports;

namespace LiquidSort.Core.Tests
{
    public class SpellTests
    {
        private sealed class Storage : ISaveStorage
        {
            public readonly Dictionary<string, string> Files = new();

            public string Read(string key) => Files.TryGetValue(key, out string text) ? text : null;

            public void Write(string key, string text) => Files[key] = text;

            public void Delete(string key) => Files.Remove(key);
        }

        private static Spell Boiled(params int[] colors)
        {
            var spell = new Spell(colors);
            spell.Tick(Spell.BoilSeconds + 0.01f);
            return spell;
        }

        private static void TraceSign(Spell spell)
        {
            foreach (SignPoint point in spell.Points.ToList())
            {
                Assert.IsTrue(spell.Trace(point.X, point.Y));
            }
        }

        [Test]
        public void It_boils_before_the_signs()
        {
            var spell = new Spell(new[] { PuzzleState.Red, PuzzleState.Blue, PuzzleState.Yellow });
            Assert.AreEqual(SpellPhase.Boil, spell.Phase);
            Assert.IsFalse(spell.Trace(0f, 0f));
            spell.Tick(Spell.BoilSeconds / 2f);
            Assert.AreEqual(SpellPhase.Boil, spell.Phase);
            spell.Tick(Spell.BoilSeconds);
            Assert.AreEqual(SpellPhase.Signs, spell.Phase);
            Assert.AreEqual(0, spell.SignIndex);
            Assert.AreEqual(PuzzleState.Red, spell.ColorOf(0));
        }

        [TestCase(PuzzleState.Red)]
        [TestCase(PuzzleState.Blue)]
        [TestCase(PuzzleState.Yellow)]
        [TestCase(PuzzleState.Green)]
        [TestCase(PuzzleState.Purple)]
        [TestCase(PuzzleState.Orange)]
        public void Every_color_has_a_sign_of_points_apart(int color)
        {
            IReadOnlyList<SignPoint> points = Spell.SignOf(color).Points;
            Assert.IsTrue(points.Count >= 8, color.ToString());
            for (int i = 0; i < points.Count; i++)
            {
                Assert.That(points[i].X, Is.InRange(-1f, 1f));
                Assert.That(points[i].Y, Is.InRange(-1f, 1f));
                for (int j = i + 1; j < points.Count; j++)
                {
                    double d = Math.Sqrt(Math.Pow(points[i].X - points[j].X, 2) + Math.Pow(points[i].Y - points[j].Y, 2));
                    Assert.IsTrue(d > Spell.Reach, $"color {color}: points {i} and {j} too close for one touch each");
                }
            }
        }

        [TestCase(PuzzleState.Red)]
        [TestCase(PuzzleState.Blue)]
        [TestCase(PuzzleState.Yellow)]
        [TestCase(PuzzleState.Green)]
        [TestCase(PuzzleState.Purple)]
        [TestCase(PuzzleState.Orange)]
        public void Every_sign_s_strokes_run_through_all_its_points(int color)
        {
            Sign sign = Spell.SignOf(color);
            bool[] reached = new bool[sign.Points.Count];
            foreach (SignStroke stroke in sign.Strokes)
            {
                Assert.IsTrue(stroke.Points.Count >= 2);
                foreach (int place in stroke.Points)
                {
                    Assert.That(place, Is.InRange(0, sign.Points.Count - 1));
                    reached[place] = true;
                }
            }

            foreach (bool item in reached)
            {
                Assert.IsTrue(item);
            }

            if (color == PuzzleState.Green)
            {
                Assert.AreEqual(9, sign.Points.Count);
                Assert.AreEqual(2, sign.Strokes.Count);
            }
        }

        [Test]
        public void A_touch_lights_the_nearest_point_within_reach_once()
        {
            Spell spell = Boiled(PuzzleState.Red);
            SignPoint first = spell.Points[0];
            Assert.IsFalse(spell.Trace(first.X + Spell.Reach * 1.5f, first.Y + Spell.Reach * 1.5f));
            Assert.IsTrue(spell.Trace(first.X + Spell.Reach * 0.5f, first.Y));
            Assert.IsTrue(spell.IsLit(0));
            Assert.AreEqual(0, spell.LastLit);
            Assert.AreEqual(1, spell.LitCount);
            Assert.IsFalse(spell.Trace(first.X, first.Y) && spell.LitCount == 1 && !spell.IsLit(1));
        }

        [Test]
        public void Of_two_points_in_reach_the_nearer_lights()
        {
            Spell spell = Boiled(PuzzleState.Red);
            SignPoint first = spell.Points[0];
            SignPoint second = spell.Points[1];
            float x = first.X + (second.X - first.X) * 0.6f;
            float y = first.Y + (second.Y - first.Y) * 0.6f;
            Assert.IsTrue(Math.Sqrt(Math.Pow(x - first.X, 2) + Math.Pow(y - first.Y, 2)) < Spell.Reach);
            Assert.IsTrue(spell.Trace(x, y));
            Assert.AreEqual(1, spell.LastLit);
            Assert.IsFalse(spell.IsLit(0));
        }

        [Test]
        public void The_signs_come_in_pour_order_and_lead_to_the_finale()
        {
            Spell spell = Boiled(PuzzleState.Yellow, PuzzleState.Orange, PuzzleState.Blue);
            for (int sign = 0; sign < 3; sign++)
            {
                Assert.AreEqual(SpellPhase.Signs, spell.Phase);
                Assert.AreEqual(sign, spell.SignIndex);
                Assert.AreEqual(Spell.SignOf(spell.ColorOf(sign)).Points.Count, spell.Points.Count);
                TraceSign(spell);
            }

            Assert.AreEqual(SpellPhase.Finale, spell.Phase);
            Assert.That(spell.Drive, Is.InRange(Spell.FinaleStart, Spell.SignsTop));
        }

        [Test]
        public void The_gauge_rises_with_points_up_to_its_part_and_sinks_with_time()
        {
            Spell spell = Boiled(PuzzleState.Red, PuzzleState.Red, PuzzleState.Red);
            TraceSign(spell);
            float after = spell.Drive;
            Assert.IsTrue(after > 0f);
            Assert.IsTrue(after <= Spell.SignsTop);
            spell.Tick(2f);
            Assert.IsTrue(spell.Drive < after);
            spell.Tick(1000f);
            Assert.AreEqual(0f, spell.Drive);
        }

        [Test]
        public void Slow_taps_still_fill_the_gauge_and_fast_ones_sooner()
        {
            int TapsAt(float perSecond)
            {
                Spell spell = Boiled(PuzzleState.Red);
                TraceSign(spell);
                Assert.AreEqual(SpellPhase.Finale, spell.Phase);
                int guard = 0;
                while (spell.Phase != SpellPhase.Done && guard++ < 10000)
                {
                    spell.Tick(1f / perSecond);
                    spell.Tap();
                }

                Assert.AreEqual(SpellPhase.Done, spell.Phase);
                Assert.AreEqual(1f, spell.Drive);
                return spell.Taps;
            }

            int slow = TapsAt(2f);
            int fast = TapsAt(8f);
            Assert.IsTrue(fast < slow, $"fast {fast} slow {slow}");
            Assert.IsTrue(slow < 100, slow.ToString());
        }

        [Test]
        public void Even_a_tap_a_second_fills_the_gauge_in_the_end()
        {
            Spell spell = Boiled(PuzzleState.Red);
            TraceSign(spell);
            int guard = 0;
            while (spell.Phase != SpellPhase.Done && guard++ < 1000)
            {
                spell.Tick(1f);
                spell.Tap();
            }

            Assert.AreEqual(SpellPhase.Done, spell.Phase);
            Assert.IsTrue(spell.Taps < 60, spell.Taps.ToString());
        }

        [Test]
        public void No_tap_counts_before_the_finale()
        {
            Spell spell = Boiled(PuzzleState.Red);
            Assert.IsFalse(spell.Tap());
            Assert.AreEqual(0, spell.Taps);
        }

        [Test]
        public void The_order_begins_its_spell_with_the_flasks_in_and_seals_only_once_it_is_done()
        {
            var storage = new Storage();
            PotionOrder order = InRitual(storage);
            Assert.IsNull(order.BeginSpell());
            Assert.IsFalse(order.SealBySpell());
            int[] pour = new[] { 2, 0, 1 };
            foreach (int index in pour)
            {
                Assert.IsTrue(order.PourIn(index));
                order.PourInShown();
            }

            Spell spell = order.BeginSpell()!;
            Assert.IsNotNull(spell);
            Assert.AreSame(spell, order.BeginSpell());
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(order.Card.Brews[pour[i]].Essence, spell.ColorOf(i));
            }

            Assert.IsFalse(order.SealBySpell());
            spell.Tick(Spell.BoilSeconds + 0.01f);
            for (int sign = 0; sign < spell.SignCount; sign++)
            {
                TraceSign(spell);
            }

            Assert.AreEqual(SpellPhase.Finale, spell.Phase);
            Assert.IsFalse(order.SealBySpell());
            while (spell.Phase != SpellPhase.Done)
            {
                Assert.IsTrue(spell.Tap());
            }

            Assert.IsTrue(order.SealBySpell());
            Assert.AreEqual(OrderPhase.Result, order.Phase);
            Assert.IsNull(order.Spell);
            Assert.IsNull(order.BeginSpell());
            Assert.IsFalse(order.SealBySpell());
        }

        private static PotionOrder InRitual(Storage storage)
        {
            storage.Files[FirstPotion.Key] = new PotionSnapshot(1, PotionPhase.Result, 4, "T00", 1, FirstPotion.LayoutHash, "t00-0001", "- - =AAAA+4", true, true, 4).ToJson();
            storage.Files[SecondPotion.Key] = new BottleSnapshot(1, BottlePhase.Result, "T01", 1, 4, SecondPotion.LayoutHash, "t01-0001", "- - B =AAAA+4", true).ToJson();
            storage.Files[ThirdPotion.Key] = new CauldronSnapshot(1, CauldronPhase.Result, "T02", 1, 4, ThirdPotion.FixtureHash, "t02-0001", "- - @ =EE+2", true, true).ToJson();
            var order = new PotionOrder(storage);
            order.StartRequest();
            order.Accept();
            for (int batch = 0; batch < PotionOrder.BatchCount; batch++)
            {
                var solver = new Solver(order.Field!.Puzzle.State, 200000);
                Assert.AreEqual(SolveStatus.Solved, solver.Run());
                foreach (Move move in solver.Solution)
                {
                    Assert.AreEqual(TapKind.Selected, order.Tap(move.From).Kind);
                    Assert.AreEqual(TapKind.Poured, order.Tap(move.To).Kind);
                    order.PourShown();
                }

                order.Next();
            }

            Assert.AreEqual(OrderScreen.Ritual, order.Screen);
            return order;
        }
    }
}
