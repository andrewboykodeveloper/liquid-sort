using System.Collections.Generic;
using System.Linq;
using LiquidSort.Core;
using NUnit.Framework;

namespace LiquidSort.Core.Tests
{
    public class FieldLayoutTests
    {
        private static List<VesselFit> Fits(params Vessel[] vessels)
        {
            var fits = new List<VesselFit>();
            foreach (Vessel v in vessels)
            {
                fits.Add(VesselFit.Of(new LiquidShape(4, v)));
            }

            return fits;
        }

        private static List<VesselFit> Order1(bool extra)
        {
            var v = new List<Vessel> { Vessel.Flask, Vessel.Pear, Vessel.Flask, Vessel.Vial };
            if (extra)
            {
                v.Add(Vessel.Flask);
            }

            return Fits(v.ToArray());
        }

        private static List<VesselFit> Order3(bool extra)
        {
            var v = new List<Vessel> { Vessel.Flask, Vessel.Pear, Vessel.Flask, Vessel.Pear, Vessel.Flask, Vessel.Cauldron, Vessel.Vial, Vessel.Vial };
            if (extra)
            {
                v.Add(Vessel.Flask);
            }

            return Fits(v.ToArray());
        }

        private static void Near(float expected, float actual)
        {
            Assert.That(actual, Is.InRange(expected - 0.02f, expected + 0.02f));
        }

        [TestCase(360, 780, false, 44.5124f, 552f, 22.64f, 412.16f, 68.73f, 139.84f)]
        [TestCase(360, 780, true, 37.6263f, 552f, 19.75f, 433.79f, 58.09f, 118.21f)]
        public void TheFirstOrderStandsWhereTheReferencePutsIt(int width, int height, bool extra, float scale, float shelf, float x, float y, float w, float h)
        {
            FieldLayout layout = FieldLayout.Of(Order1(extra), width, height, extra)!;
            Near(scale, layout.Scale);
            Near(shelf, layout.Shelves[0]);
            BoxU place = layout.Places[0].Place;
            Near(x, place.X);
            Near(y, place.Y);
            Near(w, place.Width);
            Near(h, place.Height);
        }

        [Test]
        public void TheMixingOrderHasItsCauldronOnTheLowerShelf()
        {
            FieldLayout layout = FieldLayout.Of(Fits(Vessel.Flask, Vessel.Pear, Vessel.Flask, Vessel.Cauldron, Vessel.Vial), 360, 780, false)!;
            Near(36.0911f, layout.Scale);
            Assert.AreEqual(new[] { 472f, 614f }, layout.Shelves);
            Assert.AreEqual(1, layout.Places[3].Row);
            Assert.AreEqual(2, layout.Places[3].Column);
            Assert.AreEqual(0, layout.Places[4].Row);
            Assert.AreEqual(3, layout.Places[4].Column);
        }

        [TestCase(360, 780, false, 36.0911f, 29.14f, 358.62f, 273.69f, 502.13f)]
        [TestCase(360, 780, true, 33.7868f, 22.72f, 365.85f, 219.52f, 365.85f)]
        [TestCase(320, 780, false, 36.0911f, 24.14f, 358.62f, 238.69f, 502.13f)]
        [TestCase(360, 640, false, 31.279f, 32.85f, 285.73f, 277.6f, 419.04f)]
        [TestCase(320, 640, true, 29.2517f, 22.22f, 292.1f, 195.02f, 292.1f)]
        [TestCase(360, 740, false, 31.279f, 32.85f, 335.73f, 277.6f, 469.04f)]
        public void TheThirdOrderFitsEveryShapeOfScreen(int width, int height, bool extra, float scale, float x0, float y0, float xLast, float yLast)
        {
            FieldLayout layout = FieldLayout.Of(Order3(extra), width, height, extra)!;
            Near(scale, layout.Scale);
            Near(x0, layout.Places[0].Place.X);
            Near(y0, layout.Places[0].Place.Y);
            BoxU last = layout.Places[layout.Places.Count - 1].Place;
            Near(xLast, last.X);
            Near(yLast, last.Y);
        }

        [TestCase(360, 780, 8, 352, 252, 628)]
        [TestCase(320, 640, 8, 312, 188, 524)]
        public void AVesselMayFlyOnlyInTheWorkingZone(int width, int height, float left, float right, float top, float bottom)
        {
            BoxU motion = FieldLayout.Of(Order3(false), width, height, false)!.Motion;
            Near(left, motion.X);
            Near(right, motion.Right);
            Near(top, motion.Y);
            Near(bottom, motion.Bottom);
        }

        [Test]
        public void EveryVesselCanBeTapped()
        {
            foreach (FieldPlace place in FieldLayout.Of(Order3(true), 320, 640, true)!.Places)
            {
                Assert.IsTrue(place.Hit.Width >= 48f && place.Hit.Height >= 48f);
            }
        }

        [Test]
        public void AnOrderOfAnotherShapeHasNoLayoutHere()
        {
            Assert.IsNull(FieldLayout.Of(Fits(Vessel.Flask, Vessel.Vial), 360, 780, false));
        }
    }
}
