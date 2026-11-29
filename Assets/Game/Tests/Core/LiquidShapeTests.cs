using System;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;

namespace LiquidSort.Core.Tests
{
    public class LiquidShapeTests
    {
        [TestCase(4, 0f, Vessel.Flask)]
        [TestCase(4, 35f, Vessel.Flask)]
        [TestCase(4, 80f, Vessel.Flask)]
        [TestCase(2, 50f, Vessel.Flask)]
        [TestCase(4, 60f, Vessel.Vial)]
        [TestCase(4, 70f, Vessel.Pear)]
        [TestCase(2, 30f, Vessel.Pear)]
        [TestCase(2, 40f, Vessel.Cauldron)]
        public void EachPortionIsTheSameAreaAtAnyTilt(int capacity, float degrees, Vessel vessel)
        {
            var shape = new LiquidShape(capacity, vessel);
            foreach (bool toRight in new[] { true, false })
            {
                P2 up = LiquidShape.Up(degrees, toRight);
                float low = shape.LevelFor(0, up);
                for (int k = 1; k <= capacity; k++)
                {
                    float high = shape.LevelFor(k, up);
                    Assert.IsTrue(high > low);
                    Assert.AreEqual(Math.Round(shape.PortionArea, 3), Math.Round(LiquidShape.Area(shape.Band(low, high, up)), 3));
                    low = high;
                }
            }
        }

        [TestCase(Vessel.Flask)]
        [TestCase(Vessel.Vial)]
        [TestCase(Vessel.Cauldron)]
        [TestCase(Vessel.Pear)]
        public void AFullVesselStandsInItsBodyUnderTheRim(Vessel vessel)
        {
            var shape = new LiquidShape(4, vessel);
            P2 up = LiquidShape.Up(0f, true);
            Assert.AreEqual(Math.Round(shape.FullHeight, 3), Math.Round(shape.LevelFor(4, up), 3));
            Assert.IsTrue(shape.Top > shape.FullHeight);
            Assert.IsTrue(shape.Rim >= shape.Top);
            Assert.IsTrue(shape.LevelFor(1, up) > shape.LevelFor(2, up) - shape.LevelFor(1, up));
        }

        [Test]
        public void AFlaskAndAVialHaveANarrowNeckAndACauldronHasNone()
        {
            var flask = new LiquidShape(4);
            var vial = new LiquidShape(4, Vessel.Vial);
            var cauldron = new LiquidShape(2, Vessel.Cauldron);
            Assert.AreEqual(2, flask.Parts.Count);
            Assert.IsTrue(flask.NeckHalfWidth < flask.HalfWidth / 2f);
            Assert.IsTrue(vial.NeckHalfWidth < vial.HalfWidth / 2f);
            Assert.AreEqual(1, cauldron.Parts.Count());
            Assert.AreEqual(Math.Round(cauldron.Top, 4), Math.Round(cauldron.Rim, 4));
            Assert.IsTrue(cauldron.Rim < flask.Rim);
        }

        [Test]
        public void TheLessLiquidTheFurtherTheVesselLeansToPour()
        {
            var shape = new LiquidShape(4);
            float full = shape.LipAngle(4, true);
            float half = shape.LipAngle(2, true);
            float one = shape.LipAngle(1, true);
            Assert.That(full, Is.InRange(1f, 75f));
            Assert.IsTrue(full < half && half < one);
            Assert.AreEqual(115f, shape.LipAngle(0, true));
            Assert.AreEqual(Math.Round(half, 2), Math.Round(shape.LipAngle(2, false), 2));
        }

        [Test]
        public void AtTheLipAngleTheSurfaceTouchesTheMouth()
        {
            var shape = new LiquidShape(4);
            float angle = shape.LipAngle(3, true);
            P2 up = LiquidShape.Up(angle, true);
            Assert.AreEqual(Math.Round(P2.Dot(shape.MouthRight, up), 2), Math.Round(shape.LevelFor(3, up), 2));
        }

        [Test]
        public void ABandsCentreIsInsideTheGlass()
        {
            var shape = new LiquidShape(4);
            P2 up = LiquidShape.Up(60f, false);
            P2 c = LiquidShape.Centroid(shape.Band(shape.LevelFor(1, up), shape.LevelFor(2, up), up));
            Assert.That(c.X, Is.InRange(-shape.HalfWidth, shape.HalfWidth));
            Assert.That(c.Y, Is.InRange(0f, shape.Rim));
        }
    }
}
