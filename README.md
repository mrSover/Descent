# Descent: New Difficulties

A difficulty overhaul for **The Long Dark** that reworks the **Misery** mode: four presets, a gradual affliction schedule, scarcer loot, Cheat Death with Interloper rules, and a tougher start. Other game modes are not touched.

**Українською:** мод для The Long Dark, що переробляє режим «Страждання»: чотири пресети складності, поступові страждання, менше луту, «Обдурити смерть» за правилами Незваного гостя і важчий старт. Інші режими не змінюються. Довідник: [GUIDE.uk.md](docs/GUIDE.uk.md) · по-русски: [GUIDE.ru.md](docs/GUIDE.ru.md).

- Game: The Long Dark **2.61**
- Loader: **MelonLoader 0.7.2**
- Requires: **ModSettings**, **ModData**
- Version: **0.2.5** (beta)

## Features

- **Four presets**: Struggle, Torment, Agony, Oblivion — every value can also be set by hand.
- **Afflictions arrive gradually.** Each Misery affliction has its own onset day, in a fixed order. Broken Body gets its own settings: damage multiplier and how much birch bark tea and the emergency stim heal.
- **Cheat Death in Misery**: 0–3 lives with Interloper rules. Fewer lives mean harsher penalties from the very first death. After a respawn the afflictions back off for a few days.
- **Less loot**: clothing, tools and cookware, medicine and food are trimmed by category (−35%, −70% or none at all), in the world and in containers. Storm lanterns are rare; sewing kits and whetstones are found worn.
- **Key items** — heavy hammer, hacksaw, bedroll — are guaranteed to exist, but there are few of them.
- **Start**: minimal gear, a random region from the Interloper list, fewer matches per box.
- **Faster container search**, to cut down on routine.
- A small "No war!" label is shown in the corner when the game language is Ukrainian or Russian.

All settings: in game, **Options → Mod Settings → Descent: New Difficulties**. Every mechanic and preset value is described in the player guide: [English](docs/GUIDE.en.md) · [Українською](docs/GUIDE.uk.md) · [По-русски](docs/GUIDE.ru.md).

## Installation

See [INSTALL.md](INSTALL.md). In short: MelonLoader 0.7.2, then `ModSettings.dll`, `ModData.dll` and `Descent.dll` into `Mods`, then start a **new** Misery game.

## Compatibility

- Do not use together with **MiseryModePlus** — both change Misery.
- Works only in Misery worlds created with the mod; older Misery saves stay vanilla.
- Loot changes apply to new games; saves started before installing keep their world.

## Building from source

```
dotnet build -c Beta      # player build → bin/Beta/Descent.dll
dotnet build -c Release   # developer build with full logs and test keys (copied into the game's Mods folder)
```

Needs the .NET SDK and a game folder with MelonLoader run at least once. Details: [docs/DEVELOPER.md](docs/DEVELOPER.md) · [docs/DEVELOPER.uk.md](docs/DEVELOPER.uk.md).

## Reporting problems

Send `<game folder>\MelonLoader\Latest.log` together with a short description of what happened.

## License

[MIT](LICENSE) © 2026 Sover.

## Credits

MelonLoader (LavaGang), ModSettings (Digitalzombie, based on work by zeobviouslyfakeacc), ModData (MonsieurMeh), and the TLD modding community.
