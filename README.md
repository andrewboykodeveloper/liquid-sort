# Liquid Sort

A puzzle of pouring colors in a witch's shop. Pour the liquids from vessel to vessel until each holds one color, and brew the potions
the village orders: each order is three brews, poured into the cauldron and finished with a spell. Three lessons teach the pouring, the
spare vessel and the cauldron; then the villagers come with their orders.

![The witch's shop](Assets/Game/Content/Art/apothecary-shop.png)

Play it in a browser: https://andrewboykodeveloper.itch.io/liquid-sort

## Requirements

Unity 6000.6.7f1, with Web Build Support for the web build.

## Getting started

Open the folder in Unity Hub, open `Assets/Scenes/Bootstrap.unity` and press Play: the game starts at its main menu, as its web build
does. It speaks Russian and English, by the device's language or the player's choice in its settings.

## Tests

Run them from **Window > General > Test Runner**. The EditMode tests are the game's rules, in `Assets/Game/Tests/Core`. The PlayMode
tests play its path through the UI, check its saves, and play its classic levels, in `Assets/Game/Tests`.

## Building

**File > Build Profiles**, the Web platform, then **Build**: the folder it makes is the web page.

## Layout

- `Assets/Game/Core`: the rules, with no engine in them: the puzzle, the three lessons, the orders, the cauldron, the spell and the saves.
- `Assets/Game/Unity`: what the player sees and touches: the composition root, `GameRoot`; the presenters of the path, the orders, the
  ritual, the spell, the main menu and the classic levels; the views of the field.
- `Assets/Game/Data`: the tables: the numbers in `Config.csv`, every text in both languages in `Localization.csv`, and the levels.
- `Assets/UI`: the screens in UXML, and their look in USS.
- `Assets/Game/Content`: the pictures and the sounds, and the catalog that names them.
- `Assets/Game/Icon`: the app's icon.
- `Assets/Game/Foundation`: the framework the game is built on.
- `Assets/Game/Tests`: the tests.

## Credits

Made by Andrew Boyko.

## License

All rights reserved; see [LICENSE](LICENSE). Third-party notices: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
