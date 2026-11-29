using System.Collections;
using System.IO;
using LiquidSort.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LiquidSort.Tests
{
    public sealed class RootLifeTest
    {
        private AppPlayer _player;

        [SetUp]
        public void Fresh()
        {
            _player = new AppPlayer(Path.Combine(Application.temporaryCachePath, "root-life"));
        }

        [TearDown]
        public void Clean()
        {
            _player.Dispose();
        }

        [UnityTest]
        public IEnumerator AButtonAnswersOnceAfterTheRootIsEnabledAgain()
        {
            yield return _player.Open();
            _player.Root.enabled = false;
            yield return null;
            _player.Root.enabled = true;
            yield return null;
            yield return _player.Press(UiNames.HomeSettings);
            yield return _player.Until(() => _player.Takes(UiNames.Sound), "the settings");
            Assert.That(_player.Ui.Q<Button>(UiNames.Sound).text, Is.EqualTo(_player.Text(TextKeys.SoundOn)));
            yield return _player.Press(UiNames.Sound);
            Assert.That(_player.Ui.Q<Button>(UiNames.Sound).text, Is.EqualTo(_player.Text(TextKeys.SoundOff)));
        }

        [UnityTest]
        public IEnumerator TheFieldGoesWithTheRoot()
        {
            yield return _player.Open();
            Assert.That(GameObject.Find("Board"), Is.Not.Null, "the field is made with the theme's colors");
            Object.Destroy(_player.Root.gameObject);
            yield return null;
            Assert.That(GameObject.Find("Board"), Is.Null);
        }
    }
}
