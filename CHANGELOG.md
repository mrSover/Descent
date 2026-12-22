# Changelog

## 0.2.3

- The mod works only in Misery worlds created with it. Misery saves started without the mod stay vanilla (before, the mod treated them as a new world: trimmed loot on the next visit, applied missed afflictions at once).

## 0.2.2

- World food is reworked: "World food: frequency and calories". Levels −20% / −40% / −60% cut both the number of found food items (water bottles included) and the calories of ordinary found food that cannot be crafted (bars, chips, crackers, airline meals, MRE, canned beans, peaches, sardines, tomato soup, dog food, condensed milk, peanut butter, maple syrup, sodas), rounded to tens. Meat, fish, cooked dishes, cured meat, ingredients, vegetables and plants keep vanilla calories. "None" stays as a manual option, not used by presets.
- Food presets: Struggle −20%, Torment −20%, Agony −40%, Oblivion −60%.
- The food level is fixed in the save at new game. Saves from 0.2.1 and earlier are migrated once: old −35% becomes −20%, old −70% becomes −40%; locations not visited yet and containers not opened yet follow the new level.
- Starvation damage presets: ×1.5 / ×2 / ×2 / ×2.5.
- Fix: the mod's per-save data is reset on the main menu. Before, loading another save in the same session could briefly use the previous save's data (Cheat Death lives, food calories), and quitting without a game save could leave newer mod data than the save itself.
- Fix: the "K of N" group cache is cleared on every location change, so a group in a new location can no longer pick up another group's item count.

## 0.2.1

- Affliction onset days are fixed in the save at new game; changing settings mid-game no longer applies afflictions suddenly.
- Plant picking follows the container search setting: Accelerated 1.5 s, Fast 1 s (vanilla 2 s).
- Container search: "Instant" removed.
- Movement bonus presets 15 / 13 / 10 / 7%, maximum 20%.
- Respite after Cheat Death follows the number of lives: 3 → 5 days, 2 → 4, 1 → 3, 0 → none.

## 0.2.0

- First public beta.
