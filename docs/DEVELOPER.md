# Descent: New Difficulties — developer guide

Maintenance and change guide for the mod. Українська версія: [DEVELOPER.uk.md](DEVELOPER.uk.md).

- Mod version: **0.2.5** (`src/Mod.cs` → `Version`)
- Game: The Long Dark **2.61**, Unity 6, IL2CPP
- Loader: MelonLoader **0.7.2**, target `net6.0`, Harmony patches
- Dependencies (mods): **ModSettings 2.2.6** (settings menu), **ModData 1.6.5** (per-save state)
- Scope: the mod does anything only in the **Misery** experience mode, and only while its `Enabled` setting is on (`Core.Active()`).

---

## 1. Quick start

```
cd tld_mods/Descent
dotnet build -c Release   # dev build → bin/Release/Descent.dll, auto-copied to <TLD>/Mods
dotnet build -c Beta      # tester build → bin/Beta/Descent.dll (NOT copied anywhere)
```

- `<TLD>` defaults to `C:\SteamLibrary\steamapps\common\TheLongDark`; override with `-p:TLDPath=...`.
- References come from `<TLD>/MelonLoader/net6`, `<TLD>/MelonLoader/Il2CppAssemblies` and `<TLD>/Mods` (ModSettings.dll, ModData.dll). The game must have been started once with MelonLoader so the Il2Cpp assemblies exist.
- **Close the game before a Release build**: the copy to `Mods` fails while `tld.exe` holds the DLL.
- After a build, compare `md5sum bin/Release/Descent.dll <TLD>/Mods/Descent.dll` to be sure the game gets the new file.
- The current tester copy is kept as `tld_mods/dist/Descent.dll` (outside the repository: binaries go to GitHub Releases, not into git).

### 1.1 The two builds

| | `Release` (dev) | `Beta` (testers / release) |
|---|---|---|
| Compile symbol | `DEV` | `BETA` |
| `Log.Msg` (all diagnostic lines) | written | **removed by the compiler** (`[Conditional("DEV")]`, the message text is not even built) |
| `Log.Info` / `Warning` / `Error` | written | written |
| F6 (loot report), F7 (movement bonus on/off) | yes | no |
| Copied to `<TLD>/Mods` | yes | no |

Never ship a `Release` build to players.

**Do not bind debug keys to F8**: the game itself takes debug screenshots with the player position in the file name and writes them to the Desktop.

---

## 2. Repository layout

```
tld_mods/
  Descent/                    the mod (this is what goes to GitHub)
    Descent.csproj            build configs Release/Beta, auto-copy target
    src/                      C# sources (namespace Descent)
    data/descent_spots.json   embedded resource: loot spot database
    docs/                     developer guide (EN + UK), player guide (EN/UK/RU)
    INSTALL.md                installation (English only)
    docs/GUIDE.*.md           player guide: all mechanics (en/uk/ru)
    PUBLISH.md / PUBLISH.en.md   GitHub + tldmods.net release guide
    LICENSE                   MIT, Sover
  dist/                       finished tester DLLs
  research/                   design notes, specs and game-data research (not shipped)
    SPEC_mod_v1.md            design spec (Ukrainian), decisions and numbers
    extraction/               asset-extraction scripts and their outputs (see §9)
  LootScout/, HelloTLD/       helper research mods (not part of Descent)
```

### 2.1 Source files

| File | Responsibility |
|---|---|
| `Mod.cs` | `DescentMod` (Melon entry point: init, scene init, update, GUI label), `ModLog`, `Core` helpers, `State` (per-save data in ModData) |
| `Settings.cs` | `DescentSettings` (ModSettings menu): fields, presets, visibility, enums, keep fractions |
| `Loc.cs` | Menu translations (en/ru/uk) + Harmony patch on `Localization.Get`, `{GAMEPLAY_*}` expansion |
| `Misery.cs` | `Afflictions` (our affliction schedule, restore after load, respite after cheat death), `Patch_MiseryUpdate`, `Tunables` (numbers pushed into game components, container search speed) |
| `Lives.cs` | Cheat Death in Misery: lives, Interloper tunables, lives-used offset, diagnostics of respawn / recovery camp |
| `Loot.cs` | World loot plan, per-scene processing, "K of N" spawn groups, containers, key items, lanterns, plants |
| `StartLoot.cs` | Start gear presets; `Matches` (matches per box) |
| `StartRegion.cs` | Random start region from the Interloper list |
| `Health.cs` | Broken Body healing overrides, sleep regeneration delay, HP diagnostics |
| `Movement.cs` | Movement speed bonus (applied through the snow-depth multiplier) |

---

## 3. Runtime flow

1. **`OnInitializeMelon`**: create logger, load settings (`DescentSettings` re-applies its preset on load), register the menu, load `descent_spots.json`.
2. **New game**: `StartGear.AddAllToInventory` postfix → `StartLoot.Schedule()` (applied ~1.5 s later, only if hours played < 0.5). Start region patches act while the game picks the region.
3. **Every scene init** (`OnSceneWasInitialized`): `Loot.OnSceneInitialized` schedules processing 3 s later (sub-scenes and spawn groups need time); `Tunables.Apply` pushes numbers into components.
4. **First time in game for a save**: `State.Ensure()` loads the snapshot from ModData, or creates one (new seed + snapshot of loot settings). From then on loot for this save is driven by the snapshot, not by the live settings.
5. **Every frame** (`OnUpdate`): pending loot checks, start loot timer, movement speed sampling, sleep tracking, `Tunables.Update` (every 5 s).
6. **`MiseryManager.Update`** is replaced by `Afflictions.Tick` while the mod is active.

`Core.Settled()` is false for 6 s after a scene init: the game restores its state from the save during that window (hours played read as 0, afflictions look absent), so time-based logic waits.

---

## 4. Features and how they are implemented

### 4.1 Affliction schedule (`Misery.cs`)
- Vanilla Misery "stages" are suppressed entirely: `Patch_MiseryUpdate` prefix returns `false`. The vanilla stage table is logged once for reference.
- Fixed order: WeakConstitution (Diminished Form) → SourStomach → PoorCirculation (Frigid Bones) → WeakJoints (Rheumatic Joints) → UnsettledSleep (Haunted Mind) → BrokenBody. Each has an onset day (`Day*` settings; 0 = at start).
- `Tick`: at most one new affliction per frame via `MiseryManager.ApplyMiseryAffliction(a, false)` (with the game's notification). Names of applied afflictions are stored in `State.Applied`.
- **Restore**: on scene change the game drops afflictions because its own manager (which we disabled) normally restores them. `Restore` re-applies everything in `Applied` silently (`deserialized = true`).
- **Respite after Cheat Death**: `Patch_PerformRespawn` → `OnRespawn()` sets `GracePending`. The first tick after load sets `GraceUntil = now + RespawnGraceDays` (in the time unit). Restore is skipped during respite; when it ends all applied afflictions come back (with notifications) and tunables are re-applied.
- `ThresholdHours`: days × 24.

### 4.2 Tunables (`Misery.cs` → `Tunables`)
Vanilla values are captured once, then overwritten every 5 s and on events. When the mod is not active the vanilla values are written back.

| Game field | Mod value | Vanilla (2.61) |
|---|---|---|
| `Condition.m_HPDecreasePerDayFromStarving` | vanilla × `StarvationMultiplier` | 25/day |
| `BrokenBody.m_DamageMultiplier` | `BrokenBodyDamage` | 2.0 |
| `WeakJoints.m_SprintSpeedMultiplier` | `RheumaticSprint` | 0.6 |
| `SourStomach.m_HungerMaxCalorieReduction` | `SourStomachPenalty`% of max reserve (2500 kcal) | 1000 kcal (40%) |
| `Condition.m_HPIncreasePerDayWhileHealthy` | 0 while Broken Body is active (no awake regen) | vanilla |
| `InterfaceManager.m_ContainerSearchSeconds` / `m_ContainerOpenSeconds` | Accelerated 1 s; Fast = open time (0.5 s) | 2 s / 0.5 s |
| `HarvestableInteraction.m_DefaultHoldTime` + `HoldTime` (set in a `BeginHold` prefix so the progress bar fills fully) | plant picking: Accelerated 1.5 s, Fast 1 s, never above vanilla | 2 s |

### 4.3 Health (`Health.cs`)
- Patches both `Condition.AddHealth` overloads. `Depth` guards against nested calls.
- **Sleep regeneration delay**: during the first `SleepRegenDelayHours` of a sleep, positive `Sleeping` heals are zeroed in the prefix.
- **Broken Body**: the game blocks some healing under BB. If a heal produced no change, the postfix adds: sleep → the amount the game asked for; Emergency Stim → `StimHealUnderBB`; `FirstAid` → `BirchTeaHealUnderBB`.
  - *Assumption*: birch bark tea arrives as `DamageSource.FirstAid`. Verify this in the logs if it is ever reported wrong.
- Diagnostics (dev only): large single events and a 30 s aggregate per damage source (`[hp]`, `[hp/30s]`), per-hour sleep log (`[sleep]`).

### 4.4 Movement (`Movement.cs`)
- One multiplier `1 + MoveBonusPercent/100` for walk, sprint and crouch (ratios stay vanilla). It is applied in a postfix of `PlayerMovement.GetSnowDepthMovementMultiplier`, because tests showed the game calls only SnowDepth and Wind every frame; Material/Sprint/Indoor getters are not called.
- The other getters are patched only to count calls (dev diagnostics).

### 4.5 Cheat Death (`Lives.cs`)
- Vanilla Misery has 0 lives and empty Life-After-Death tunables. `Fill()` copies the **Interloper** values (game 2.61): temp debuff 720 h, diminished state 60/72/84 h, spawn weather/time, player state ranges, inventory rules (lose 75%, worn clothes −50 condition points, 12.5% of camp items in the container, keep ≤250 kcal food, 3 matches, 1 tinder, 1 firewood — the kept items are the player's own; the game never adds items).
- **Lives offset**: the game always gets 3 lives (`m_AvailableLives = 3`), and `3 − N` of them are marked as already used once per save (`LivesOffsetDone`). Result: the death screen shows the right number of fires, and penalties escalate as if earlier deaths happened (with 1 life the first death already gets the 3rd-death penalty). Afterwards `m_LivesUsed` is only kept ≥ offset (e.g. after quitting without saving). Skipped while `m_PerformingRespawn`.
- `CheatDeathLives = 0` disables the system (`m_AvailableLives = 0`).
- Observed behaviour (tests 2026-12-20/21):
  - Kept-item limits work as caps: 10 matches → 3, 3 cattail tinder + newspaper → 1, sticks/softwood → 1 firewood, food → ≤250 kcal.
  - A **recovery camp** appears in the region where the player died. Part of the lost items lies there (one item in the container, the rest on the ground next to it); the rest is destroyed. The "safe" respawn may be in another region, so the player has to go back for the items.
  - Unknown: how the camp point is chosen inside the region, and whether a new camp replaces an older one.
- Diagnostics (dev only): inventory before/after respawn, recovery camp contents (`[lives] recovery camp ...`), ruined travois.
- Cosmetic: right after a scene loads, the `[lives]` line can show stale "used N/3" before the game deserializes its state; the periodic line a few seconds later is correct.

### 4.6 Loot (`Loot.cs`)
Categories (from `cats` in the data file): `tools`, `outer`, `inner`, `meds`, `food` scaled by a keep fraction (Vanilla 1.0, −35% 0.65, −70% 0.30, None 0). Special categories: `key`, `lantern`, `cond`. Unknown items are never touched.

**Food** (`Food.cs`): keep fraction `FoodKeep` — 0.80 / 0.60 / 0.40 / 0. The same fraction cuts calories of ordinary found food (`Food.Cal` list: bars, chips, crackers, airline meals, MRE, canned beans, peaches, sardines, tomato soup, dog food, condensed milk, peanut butter, maple syrup, sodas), rounded half-up to tens. Vanilla calories are captured in `FoodItem.Awake` (scene/prefab values), applied in `Awake`/`Deserialize` postfixes and in a pass over all `FoodItem`s after scene processing. Idempotent: an item is rescaled only if its total equals vanilla; remaining calories scale proportionally. The fraction comes from the save snapshot. `Snapshot.FoodRev` = 1 for saves made after 0.2.1; older saves are migrated once (0.65 → 0.80, 0.30 → 0.60).


**Per-save plan (`EnsurePlan`)**, recomputed deterministically from `State.Seed`:
- **Fixed spots** (`fixed` in the data file): for each category, `round(keep × count)` spots are kept, distributed between locations by largest remainder, then picked by a seeded hash. The plan is exact (e.g. 30 of 99 tool spots at −70%).
- **Key items** (Hammer, Hacksaw, BedRoll): every vanilla copy in the world is removed. 2 are placed in 2 of 3 "guaranteed" regions (`Loot.Guaranteed`), plus `Count − 2` extras in other regions, max one per region. Regions without the DLC are skipped (`Available`).
- **Lanterns** (KeroseneLampB): if the tools level is −35% or −70%, all vanilla lanterns are removed and 4 / 3 are placed on vanilla spots, max one per region. At Vanilla level lanterns are untouched. Spawned lanterns get a random condition 20–100% (stable per save + spot); vanilla ones observed 22–99%. Fuel is randomized by the game.
- **`cond` items** (SewingKit, SharpeningStone): count unchanged, condition set to 65% (−35%) or 30% (−70%).
- **Matches**: count of boxes unchanged; units per box scaled from 12 to `MatchesPerBox` (proportional for partial boxes).

**Scene processing** (3 s after a scene init, once per scene base name per save, recorded in `State.Processed`):
- Each loose `GearItem` is matched to the nearest fixed spot of the same item within 1 m. Kept by plan → stays, otherwise destroyed.
- Unmatched items that belong to a "K of N" group (`RandomSpawnObject`):
  - **Homogeneous group** (all members in one category): `Patch_GroupK` scales K with the keep fraction (seeded rounding). `Replaced` categories get K = 0.
  - **Mixed group** or no group: deterministic roll per item (`Hash01(seed|scene|name|pos) < keep`).
  - If the group has not decided yet, the item waits in `_pending` (resolved after `GroupDecided`, timeout 300 s).
- Our key items / lanterns for this scene are spawned with `GearItem.InstantiateGearItem` and moved into the right scene.
- Quest items are never touched (`QuestItem`): items with a non-research `MissionObjectIdentifier` (Tales, trader requests) and anything the player has owned.

**Containers**: trimmed on first open (`Container.ShowItemsAfterSearch` prefix), because the game fills containers lazily. Each container is recorded in `State.Trimmed` even if empty, so items the player puts in later are never trimmed. Roll per item with `ContainerKeep` (key items 0, lanterns as tools). Protected: trader exchange box, mission supply, recovery camp / travois, mission containers.

**Plants**: `ExperienceModeManager.GetCustomPlantSpawnModifier` → Low 0.5 / Medium 0.75 / High 1.0 (same as the Custom-mode setting).

**Worlds created without the mod**: `State.Ensure()` creates a snapshot only if the slot was just generated by `SaveGameSystem.GenerateNewSaveName` (`Patch_NewSaveName` → `State.NewSlot`). A save with no mod data that was not just created sets `State.Foreign`, and `Core.Active()` returns false for it. `State.Reset()` on the main menu clears `Cur`, `Foreign` and the loaded slot.

**What is fixed at new game vs live**: everything is snapshotted into `State` when a world is created (or attached): seed, key items, keep fractions, matches, lanterns, lives, affliction days, and `Snapshot.Body` (`BodyParams`: BB damage, tea, stim, starvation, rheumatism sprint, sour stomach, sleep delay, respite, plants; read via `State.B`, filled from settings once for pre-0.2.4 saves). Only `MoveBonusPercent` and `ContainerSearch` (also plant picking) are read live.

**Attaching an old world** (`AttachOldWorld`, one-shot): `State.Ensure()` on a save with no mod data that was not just created calls `State.Attach()` if the toggle is on (or `State.CheckAttach()` from `Tunables.Update` when it is turned on in-game). The snapshot gets `Attached = true`: `Patch_MiseryUpdate` lets the vanilla Misery manager run (vanilla affliction schedule), `OnRespawn` skips the respite, `Loot.Update` skips location processing, `Patch_GroupK` and `Patch_Plants` do nothing. Containers, food calories, tunables, lives and speeds apply. `ConsumeAttach()` turns the toggle off (and saves Descent.json) on the next loaded world of any kind. While the toggle is on, settings that do not apply are hidden (`NotForOldWorld`).

**Searched containers**: `Patch_ContainerOpen` (prefix of `Container.BeginContainerOpen`) adds a container to `State.Trimmed` if the game already marked it inspected (`IsInspected()` and not `m_StartInspected`), so it is never trimmed.

**Extra categories** (`Loot.ExtraCats`, added on top of the data file): thermoses (`InsulatedFlask_A`–`G`) → `tools`; new foods (`CannedPeasAndCarrots`, `CannedBeansB`, `DriedMangos`, `Pickled_Eggs`, `Pickled_Onions`) → `food` (spawn only, vanilla calories); `fire` (`FlareA`, `BlueFlare`, `LampFuel`, `LampFuelFull`, `Firelog`, `Newsprint`, `NewsprintRoll`) — keep = 1 − (1 − tools keep) / 2, i.e. −17.5% / −35%. Sticks, wood, logs and breakable furniture are never touched. `fire` has no setting of its own.

**Mixed groups on every load**: a mixed "K of N" group re-picks its items on each scene load, so an item that was inactive on the first visit could appear later. After every decision of a mixed group (`Loot.MixedDecided` → `UpdateMixed`, 0.5 s later) its active members get the same deterministic roll as on the first visit (`Seed|u|scene|name|x|z`).

**Carcasses (`Carcass.cs`)**: placed deer/wolf `BodyHarvest` objects have a vanilla spawn chance rolled once and saved (`m_RolledSpawnChance`). A prefix on `BodyHarvest.Update` lowers `m_SpawnChance` before that roll by the world's plant level: Low −50%, Medium −25%, High 0. Already rolled carcasses (visited locations) are left alone; objects with `BaseAi` (killed animals), gear carcasses, mission carcasses and attached worlds are skipped. Untested in game as of 0.2.5: check `[carcass]` lines.

### 4.7a Backup (`Backup.cs`, both builds)

F5 copies the current slot file (`%LOCALAPPDATA%/Hinterland/TheLongDark/Survival/<slot>`) and `Mods/ModData/<slot>.moddata` to `Mods/Descent_backups/<slot>/<yyyy-MM-dd_HH-mm-ss>/`, waits up to 15 s while `SaveGameSystem.IsAsyncSavePending`, keeps the 3 newest per slot and shows a HUD message. It copies the last save on disk, not the current moment.

### 4.7 Start gear (`StartLoot.cs`)
Only removes from the vanilla Misery set (never adds beyond it), except Minimal:
- Vanilla: untouched. No long johns and socks: removes LongUnderwear and CottonSocks. Nothing: removes everything except internal water supplies.
- **Minimal**: removes everything, then gives TeeShirt, Jeans, BasicShoes (worn) and a RecycledCan, reusing the condition of the removed equivalents.

### 4.8 Random start (`StartRegion.cs`)
When the Misery config allows ≤1 start region and `RandomStart` is on, the region is picked from the Interloper config's list (7 regions in 2.61). `m_ForceSceneLoad` is redirected to the scene set found by region name (in tests the Misery config's `GetSpawnSceneSet` returned the same scene set whatever region was asked).

### 4.9 GUI
Only the "Ні війні!" / "Нет войне!" label (top left, font 24, 55% white) when the game language is Ukrainian or Russian. All other on-screen debug output was removed on purpose.

---

## 5. Settings and presets

All fields are in `DescentSettings`. Presets: Easy = **Struggle** (Боротьба), Medium = **Torment** (Муки), Hard = **Agony** (Агонія), Misery = **Oblivion** (Забуття), Custom.

| Setting (field) | Struggle | Torment | Agony | Oblivion | Range |
|---|---|---|---|---|---|
| Affliction onset days WC/SS/PC/WJ/US/BB | 5/15/25/35/45/55 | 5/10/20/30/30/40 | 0/5/10/25/25/35 | 0/5/10/15/15/20 | 0–120 |
| Hammers / Hacksaws total (`HammerCount`, `HacksawCount`) | 7 / 7 | 5 / 5 | 4 / 4 | 2 / 2 | 2–8 |
| Bedrolls on / total | on / 5 | on / 4 | on / 2 | **off** | 2–6 |
| Tools & cookware (`Tools`) | −35% | −35% | −70% | −70% | Vanilla/−35/−70 |
| Outer clothing | −35% | −70% | None | None | Vanilla/−35/−70/None |
| Inner clothing | −35% | −35% | −70% | −70% | same |
| Medicine | −35% | −35% | −70% | None | same |
| Food (spawn + calories) | −20% | −20% | −40% | −60% | Vanilla/−20/−40/−60/None (`FoodLevel`; names Minus35/Minus70 kept for Descent.json compatibility) |
| Starvation damage | ×1.5 | ×2 | ×2 | ×2.5 | 1–3 |
| Plants | High | High | Medium | Medium | Low/Medium/High |
| Start gear | Vanilla | No long johns and socks | Minimal | Minimal | +Nothing |
| Matches per box | 10 | 8 | 6 | 4 | 2–10 |
| Broken Body damage ×| 1.6 | 1.7 | 1.8 | 1.9 | 1.0–2.0 |
| Sour Stomach penalty % | 20 | 25 | 33 | 40 | 10–50 |
| Movement bonus % | 15 | 13 | 10 | 7 | 0–20 |
| Rheumatic sprint × | 0.85 | 0.80 | 0.75 | 0.70 | 0.5–1.0 |
| Sleep regen delay h | 1 | 2 | 3 | 4 | 0–5 |
| Cheat Death lives | 3 | 2 | 1 | 0 | 0–3 (arrows) |
| Respite after respawn, days | 5 | 4 | 3 | 0 | 0–7 (hidden when lives = 0) |
| Random start | on | on | on | on | |
| Container search | Fast | Accelerated | Accelerated | Accelerated | Vanilla/Accelerated/Fast |

Not part of presets (same for all): Birch tea under BB 3%, Stim under BB 10%, Enabled. Lanterns follow the tools level (4 at −35%, 3 at −70%, untouched at Vanilla); this is not shown to players on purpose.

Mechanics of the menu:
- Changing any field listed in `PresetFields` switches the preset to Custom.
- Choosing a preset applies it and refreshes the GUI. `Refresh()` suppresses the `OnChange` storm that `RefreshGUI` causes.
- The constructor re-applies the stored preset on load, so new or hidden fields always match the preset.
- Visibility: `BedrollCount` only when bedrolls are on; `RespawnGraceDays` only when lives > 0.
- `RespawnGraceDays` follows `CheatDeathLives` (`GraceFor`: 3→5, 2→4, 1→3, 0→0), both in presets and when lives are changed by hand; it can still be edited afterwards.
- The settings file is `<TLD>/Mods/Descent.json`; enums are stored as strings.

---

## 6. Localization (`Loc.cs`)

- Menu labels use keys `DSC_*`. A Harmony prefix on `Localization.Get(string)` answers `DSC_*` keys from the `T` table: `{en, ru, uk}`, chosen by `Localization.s_Language`; any other language falls back to English.
- Game terms are **never translated by hand**: write `{GAMEPLAY_Key}` inside a string and `Expand` substitutes the game's own translation (e.g. `{GAMEPLAY_BrokenBody}: множник шкоди`). Vanilla keys can also be used directly as attribute keys (plants setting uses `GAMEPLAY_CustomModePlantSpawnFreq`, `GAMEPLAY_Low/Medium/High`).
- Because the game only gives nominative forms, phrase labels as "`<Term>: <property>`".
- Useful vanilla keys: `GAMEPLAY_WeakConstitution`, `GAMEPLAY_SourStomach`, `GAMEPLAY_PoorCirculation`, `GAMEPLAY_WeakJoints`, `GAMEPLAY_UnsettledSleep`, `GAMEPLAY_BrokenBody`, `GAMEPLAY_CheatDeath`, `GAMEPLAY_BirchbarkTea`, `GAMEPLAY_EmergencyStim`. A full dump of the game's en/ru/uk strings is in `research/extraction/loc/*.json` (`m_Entries[{m_Key, m_Languages[0]}]`).
- **ModSettings quirk**: `[Description("KEY", Localize = true)]` shows the raw key. Use `[Description("KEY")]` without `Localize`; ModSettings then calls `Localization.Get`, which our patch handles. `[Name]` and `[Choice]` do need `Localize = true`.

---

## 7. Per-save state (`State`, ModData key `"Descent"`, entry `"state"`)

JSON of `State.Snapshot`:

| Field | Meaning |
|---|---|
| `Seed` | random seed of this world; all plans derive from it |
| `ExtraHammers`, `ExtraHacksaws`, `BedrollOn`, `ExtraBedrolls` | key-item plan |
| `Keep` | keep fraction per category |
| `MatchesPerBox`, `Lanterns`, `Lives` | snapshot at new game (−1 = not set yet, taken from settings) |
| `Days` | affliction onset days (null = old save, taken from settings on first load) |
| `Processed` | scene base names already processed |
| `Trimmed` | containers already trimmed (`scene|name|x|y|z`) |
| `Applied` | afflictions already applied |
| `LivesOffsetDone` | lives offset written |
| `GracePending`, `GraceUntil` | respite after cheat death (hours played) |

Changing the ModData key or the snapshot shape breaks old saves. Alpha saves (key "MiseryPlus") are intentionally not migrated.

---

## 8. Logging and debugging (dev build)

- Log: `<TLD>/MelonLoader/Latest.log` (older runs in `MelonLoader/Logs/`). Lines start with `[Descent]`, then a tag:

| Tag | Content |
|---|---|
| `[state]` | new plan / loaded snapshot |
| `[loot]` | plan, per-scene summary, removes/spawns with condition and fuel, groups, containers |
| `[perf]` | scene processing time (typically 20–120 ms) |
| `[misery]` | affliction applications, restores, respite |
| `[tune]` `[search]` | tunables written |
| `[lives]` | lives state, respawn inventory, recovery camp |
| `[hp]` `[hp/30s]` `[sleep]` | health diagnostics |
| `[start]` `[startgear]` `[matches]` `[plants]` `[move/60s]` `[scene]` | other |

- Keys: **F6** prints the loot plan and counters; **F7** toggles the movement bonus to compare speeds.
- Console commands (DeveloperConsole mod, F1) useful in tests: `set_weather Clear`, `lock_weather_instant Clear`.

Typical log checks after a test:
- per-scene line `fixed spots N (plan keep K) | matched keep ... removed ...` — fixed-spot plan applied;
- `remove vanilla <item>` / `SPAWN <item>` — key items and lanterns;
- `condition 1.00 -> 0.30` — sewing kits / whetstones;
- no `Error` / `Exception` lines from `[Descent]`.

---

## 9. Data file `data/descent_spots.json`

Embedded into the DLL (`LogicalName descent_spots.json`). Shape:

```json
{
  "fixed":   [ { "s": "CoastalHouseH", "n": "BasicWoolScarf", "p": [x, y, z], "c": "outer" }, ... ],
  "key":     [ { "s": "BlackrockInteriorASurvival", "n": "BedRoll", "p": [x, y, z], "f": 1 }, ... ],
  "cats":    { "Prybar": "tools", "Hammer": "key", "KeroseneLampB": "lantern", "SewingKit": "cond", ... },
  "regions": { "AshCabinD": "AshCanyonRegion", ... }
}
```

- `fixed` (523): vanilla loose-item spots outside random groups that are active in Misery. `s` = scene base name, `n` = item name without `GEAR_`, `c` = category.
- `key` (180): all vanilla spots of Hammer (51), Hacksaw (61), BedRoll (36), KeroseneLampB (32). `f: 1` is an informational flag from extraction on 22 spots (believed to mark spots that are always present in vanilla, outside random groups); the code does not read it.
- `cats` (307 items): item → category. Add an item here to make the mod manage it.
- `regions` (86): interior scene → region, used for "max one per region" and guaranteed regions.

How it was produced: the game's asset bundles were parsed with UnityPy (`research/extraction/scripts/extract_all_gear.py`, `containers.py`, `regions.py`, `spawnchance.py` …) into `research/extraction/data/allgear_all.json` (every GEAR object with scene, position, active flag, mode enable/disable lists and group). The spot file was then assembled from that dump with one-off scripts during development; there is no single regeneration script. To regenerate after a game update, re-run the extraction (Python + `pip install UnityPy`, asset bundles under `<TLD>/tld_Data/StreamingAssets`) and rebuild the four sections with the same shapes. `research/extraction/data/spots_before_lanterns_backup.json` is the version before lantern spots were added.

---

## 10. How to change things

**Add a setting**
1. Add a public field with `[Name("DSC_X", Localize = true)]` (+ `[Description("DSC_X_D")]`, `[Slider]` or `[Choice(..., Localize = true)]`) in `DescentSettings`.
2. Add `DSC_X` (and `DSC_X_D`) to `Loc.T` with en/ru/uk texts; use `{GAMEPLAY_*}` for game terms.
3. If presets control it: set it in every `ApplyPreset` case and add it to `PresetFields`.
4. Read it where needed. Decide: live, or snapshot into `State` at new game (add a field to `Snapshot` with a default that keeps old saves working).

**Change a preset number**: edit `ApplyPreset`, then update the table in §5 here and in `research/SPEC_mod_v1.md`.

**Make the mod manage another item**: add it to `cats` in the data file with the right category. If it should be scaled on fixed spots, its spots must also be in `fixed`.

**Add guaranteed regions / key-item spots**: `Loot.Guaranteed` and the `key` list.

**Use a game value instead of a hard-coded one**: capture the vanilla value once (pattern in `Tunables`) and always write the vanilla value back when `Core.Active()` is false.

**Game update checklist**
- Rebuild; fix compile errors from renamed Il2Cpp members.
- Check the log for `Warning`/`Error`, `[loot] data:` counts, `[start] config Interloper: 7 regions`.
- Re-check vanilla numbers (`[tune]` lines show vanilla→mod), the Interloper cheat-death tunables in `Lives.Fill`, and whether spawn spots moved (a big rise in "roll removed" / "unmatched" counts means fixed spots no longer match).

**Release**: see [PUBLISH.en.md](../PUBLISH.en.md) — bump `Version`, build `-c Beta`, attach `bin/Beta/Descent.dll` to the GitHub release.

---

## 11. Test checklist

- New Misery game per preset: start region random, start gear as preset, `[state] NEW game plan` correct.
- Afflictions arrive in order at the set days, survive scene changes and save/load silently.
- Broken Body: damage multiplier (`[hp] ... asked -10 got -18` at 1.8), tea/stim heals, no awake regen.
- Sleep: no regen in the first N hours.
- Cheat Death with each lives value: fires on the death screen, penalty level, respite length, afflictions return, kept items, recovery camp.
- Loot: per-scene plan lines, key items present in guaranteed regions, lanterns count, sewing kit condition, containers trimmed once, player-placed items never trimmed, trader and Tales containers untouched.
- Beta build: log contains only the load line (plus real warnings).

---

## 12. Known limitations and open questions

- Birch tea under BB relies on the `FirstAid` damage source assumption.
- Fall damage under Broken Body is multiplied like other damage; whether that is desired is undecided.
- Tales / bunker quest-item guards are implemented but not fully tested in every quest.
- Recovery camp point choice and camp replacement are not understood (§4.5).
- Container trimming uses a non-seeded random roll (each container is trimmed once, so this is stable in practice).
- Conflicts with MiseryModePlus (both change Misery).
- No automated tests; verification is by log reading after manual play.
