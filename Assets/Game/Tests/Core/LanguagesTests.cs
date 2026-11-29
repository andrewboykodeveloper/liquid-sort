using LiquidSort.Core;
using NUnit.Framework;

namespace LiquidSort.Core.Tests
{
    public class LanguagesTests
    {
        [Test]
        public void A_first_start_follows_the_device()
        {
            Assert.AreEqual(Languages.Russian, Languages.Pick(null, null, true));
            Assert.AreEqual(Languages.English, Languages.Pick(null, null, false));
            Assert.AreEqual(Languages.English, Languages.Pick("", "", false));
        }

        [Test]
        public void The_players_choice_wins_over_the_device_and_a_check()
        {
            Assert.AreEqual(Languages.English, Languages.Pick(Languages.English, Languages.Russian, true));
            Assert.AreEqual(Languages.Russian, Languages.Pick(Languages.Russian, null, false));
        }

        [Test]
        public void A_check_asks_over_the_device()
        {
            Assert.AreEqual(Languages.Russian, Languages.Pick(null, Languages.Russian, false));
            Assert.AreEqual(Languages.English, Languages.Pick(null, Languages.English, true));
        }

        [Test]
        public void The_settings_switch_goes_to_the_other_language()
        {
            Assert.AreEqual(Languages.English, Languages.Other(Languages.Russian));
            Assert.AreEqual(Languages.Russian, Languages.Other(Languages.English));
        }
    }
}
