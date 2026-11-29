using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using LiquidSort.Core;
using LiquidSort.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LiquidSort.Tests
{
    public sealed class SaveLayoutTest
    {
        private AppPlayer _player;

        [SetUp]
        public void Fresh()
        {
            _player = new AppPlayer(Path.Combine(Application.temporaryCachePath, "save-layout"));
        }

        [TearDown]
        public void Clean()
        {
            _player.Dispose();
        }

        [UnityTest]
        public IEnumerator APlayersSavesLieInTheGameFolderAndThePathFolder()
        {
            yield return _player.Open();
            yield return _player.Press(UiNames.HomeSettings);
            yield return _player.Press(UiNames.Sound);
            yield return _player.Press(UiNames.SettingsBack);
            yield return _player.Press(UiNames.Play);
            yield return _player.Board(UiNames.PotionStoryBoard);

            Assert.That(Files(), Is.EqualTo(new[]
            {
                "review-nav/first-potion-01/first-potion-backup.txt",
                "review-nav/first-potion-01/first-potion.txt",
                "saves/progress.txt",
            }));

            string game = File.ReadAllText(Path.Combine(_player.GameFolder, GameModel.SaveKey + ".txt"));
            Assert.That(game, Does.StartWith("v1\n"));
            Assert.That(Lines(game, "^([a-z.]+)=.*$"), Is.EqualTo(new[]
            {
                "level", "orders.level", "coins", "wins", "losses", "stock.undo", "stock.shuffle", "stock.add", "sound", "symbols", "short", "language", "tips",
            }));
            Assert.That(game, Does.Contain("\nsound=0\n"));

            string path = File.ReadAllText(Path.Combine(_player.PathFolder, FirstPotion.Key + ".txt"));
            Assert.That(path, Does.StartWith("{\n  \"schema_version\": 1,\n  \"phase\": \"story\",\n  \"intro_card\": 1,\n"));
            Assert.That(Lines(path, "^  \"([a-z0-9_]+)\": .*$"), Is.EqualTo(new[]
            {
                "schema_version", "phase", "intro_card", "level_id", "level_revision", "layout_hash", "attempt_id", "puzzle_encoded", "t00_completed",
                "sound_preference", "capacity",
            }));
        }

        [Test]
        public void TheSavesKeepTheirNames()
        {
            Assert.That(GameModel.SaveKey, Is.EqualTo("progress"));
            Assert.That(FirstPotion.Key, Is.EqualTo("first-potion"));
            Assert.That(SecondPotion.Key, Is.EqualTo("empty-bottle"));
            Assert.That(ThirdPotion.Key, Is.EqualTo("cauldron-t02"));
            Assert.That(PotionOrder.Key, Is.EqualTo("order-tobias-warm"));
            Assert.That(FirstMeetings.Key, Is.EqualTo("first-meetings"));
        }

        [UnityTest]
        public IEnumerator TheLanguageChosenIsKeptAcrossARestart()
        {
            yield return _player.Open();
            string other = _player.Language == Languages.Russian ? Languages.English : Languages.Russian;
            yield return _player.Press(UiNames.HomeSettings);
            yield return _player.Press(UiNames.Language);
            yield return _player.Press(UiNames.SettingsBack);
            Assert.That(File.ReadAllText(Path.Combine(_player.GameFolder, GameModel.SaveKey + ".txt")), Does.Contain("\nlanguage=" + other + "\n"));

            yield return _player.Open();
            Assert.That(_player.Language, Is.EqualTo(other));
        }

        [UnityTest]
        public IEnumerator TheGamesOwnSaveOfTodayOpensTheAppInItsLanguage()
        {
            yield return _player.Open();
            string chosen = _player.Language == Languages.Russian ? Languages.English : Languages.Russian;
            _player.Keep(_player.GameFolder, GameModel.SaveKey, "progress-" + chosen);
            yield return _player.Open();
            Assert.That(_player.Language, Is.EqualTo(chosen));
        }

        [UnityTest]
        public IEnumerator TheGamesOwnSaveOfTodayKeepsTheSoundOff()
        {
            _player.Keep(_player.GameFolder, GameModel.SaveKey, "progress-muted");
            yield return _player.Open();
            yield return _player.Press(UiNames.HomeSettings);
            yield return _player.Until(() => _player.Takes(UiNames.Sound), "the settings");
            Assert.That(_player.Ui.Q<Button>(UiNames.Sound).text, Is.EqualTo(_player.Text(TextKeys.SoundOff)));
        }

        private string[] Files()
        {
            string[] files = Directory.GetFiles(_player.Saves, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                files[i] = files[i].Substring(_player.Saves.Length + 1).Replace('\\', '/');
            }

            System.Array.Sort(files, System.StringComparer.Ordinal);
            return files;
        }

        private static string[] Lines(string text, string pattern)
        {
            var found = new List<string>();
            foreach (Match match in Regex.Matches(text, pattern, RegexOptions.Multiline))
            {
                found.Add(match.Groups[1].Value);
            }

            return found.ToArray();
        }
    }
}
