# Descent: New Difficulties — installation

Українська версія: [INSTALL.md](INSTALL.md)

Mod version: **0.2.0**

A mod for The Long Dark **2.61**. It works only in the **Misery** experience mode; other modes are not changed.

## Requirements

| What | Version | Where |
|---|---|---|
| MelonLoader | **0.7.2** | game root folder |
| ModSettings (by Digitalzombie) | 2.2.6 | `Mods` |
| ModData (by MonsieurMeh) | 1.6.5 | `Mods` |
| **Descent.dll** | this mod | `Mods` |

The mod is **one file**, `Descent.dll`. The spawn-spot data is built in; no other files are needed.
ModSettings provides the settings menu, ModData stores the mod's state inside your save. The mod will not start without them.

## Steps

1. **MelonLoader 0.7.2** (if not installed yet):
   - Download `MelonLoader.x64.zip`: https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.2
   - Extract it **into the game root folder** (next to `tld.exe`).
     To open the game folder: Steam → The Long Dark → right click → Manage → Browse local files.
   - Start the game once and wait for the main menu. The first start takes several minutes and shows a black
     console window — this is normal. Afterwards the game folder has a `Mods` folder.
   - If no console appeared: rename `version.dll` in the game root to `winhttp.dll` and start again.
2. Put into `Mods`: `ModSettings.dll`, `ModData.dll`, `Descent.dll`.
   - ModSettings: https://github.com/DigitalzombieTLD/ModSettings/releases/download/v2.2.6/ModSettings.dll
   - ModData: https://github.com/MonsieurMeh/ModData/releases/latest/download/ModData.dll
   - Both are also on https://tldmods.net/
3. Start the game → **Options → Mod Settings → Descent: New Difficulties**. Choose a difficulty preset
   (Struggle / Torment / Agony / Oblivion) or tune it by hand.
4. Start a **new** game in **Misery** mode.

Loot (trim levels, key items, matches, start gear, start region) is fixed when a new game is created;
changing these settings mid-game does not affect an existing world.
Affliction days and body settings (damage, sleep, starvation, speed, searching) apply immediately, even in a running game.

### "Tools and cookware" category

- **Trimmed to the category level (−35% or −70%)**, in the world and in containers: prybar, simple and quality tools,
  can opener, cooking pot, skillet, recycled can.
- **Storm lanterns.** The mod removes all vanilla lanterns from the world and places its own on vanilla spots,
  at most one per region: 4 at −35%, 3 at −70%. Nobody ends up without a lantern.
  In containers lanterns disappear with the same chance as tools. At "Vanilla" level lanterns are untouched.
- **Sewing kits and whetstones** are as common as in vanilla, but have 65% (at −35%) or 30% (at −70%) condition.

**Do not use together with MiseryModePlus** — both mods change Misery.

## Updating

Replace `Descent.dll` in `Mods` with the new version. The game must be closed.

## Uninstalling

Delete `Descent.dll` from `Mods`. The mod's per-save state lives in `Mods\ModData` and can stay.
Saves started with the mod still open afterwards, but without the mod's changes.

## If something goes wrong

Game log: `<game folder>\MelonLoader\Latest.log` — send this file to the author with a description of what happened.
The mod writes only a load line and real errors there (lines with `[Descent]`), nothing else.

## Credits

- **MelonLoader** — LavaGang.
- **ModSettings** — Digitalzombie (based on work by zeobviouslyfakeacc): settings menu.
- **ModData** — MonsieurMeh: storing mod state.
- The TLD modding community (tldmods.net, Discord) — for tools and documentation.
