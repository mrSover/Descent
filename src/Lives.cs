using System;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppTLD.Gameplay;
using T = Il2CppTLD.Gameplay.LifeAfterDeathTunables;

namespace Descent
{
    // «Обман смерті» в «Стражданні». У ванілі в цього режиму 0 життів і всі параметри порожні,
    // тому заповнюємо їх значеннями «Незваного гостя».
    // Гра завжди вважає, що життів 3 (Max), а частину з них ми на старті позначаємо як уже використані:
    // так вогнища на екрані правильні, а штрафи одразу як за 2-гу чи 3-тю смерть.
    [HarmonyLib.HarmonyPatch(typeof(LifeAfterDeathManager), nameof(LifeAfterDeathManager.PerformRespawn))]
    internal static class Patch_PerformRespawn
    {
        private static void Prefix(LifeAfterDeathSpawnPointType spawnPointType, bool permanentAffliction)
        {
            if (!Core.Active()) return;
            DescentMod.Log.Msg($"[lives] PerformRespawn {spawnPointType}, permanent {permanentAffliction}");
            Lives.LogInventory("before respawn");
            Afflictions.OnRespawn();
        }
    }

    // Діагностика: куди гра кладе втрачені речі (табір відновлення: розкидані навколо / в контейнері / зламані сани)
    [HarmonyLib.HarmonyPatch(typeof(RecoveryCamp), nameof(RecoveryCamp.ActivateRecoveryCamp))]
    internal static class Patch_RecoveryCampActivate
    {
        private static void Postfix(RecoveryCamp __instance, bool isDeserialized)
        {
            if (!Core.Active()) return;
            try
            {
                var names = new System.Collections.Generic.List<string>();
                var items = __instance.m_RecoveryItems;
                if (items != null)
                    foreach (var gi in items)
                    {
                        if (gi == null) continue;
                        bool inCont = __instance.m_Container != null && gi.transform.parent != null && gi.transform.IsChildOf(__instance.m_Container.transform);
                        names.Add($"{Core.GearName(gi.gameObject.name)}{(inCont ? "[box]" : "")} @ {Core.P(gi.transform.position)}");
                    }
                DescentMod.Log.Msg($"[lives] recovery camp {__instance.gameObject.scene.name} @ {Core.P(__instance.transform.position)} deserialized={isDeserialized}, container={(__instance.m_Container != null ? Core.P(__instance.m_Container.transform.position) : "none")}, items {names.Count}: {string.Join(", ", names)}");
            }
            catch (Exception e) { DescentMod.Log.Warning("recovery camp log: " + e.Message); }
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(RecoveryCamp), nameof(RecoveryCamp.PlaceRuinedTravois))]
    internal static class Patch_RecoveryCampTravois
    {
        private static void Prefix(RecoveryCamp __instance, Il2CppSystem.Collections.Generic.List<RecoveryCampState.RecoveryItem> ruinedTravoisItems)
        {
            if (!Core.Active()) return;
            try { DescentMod.Log.Msg($"[lives] ruined travois at camp {__instance.gameObject.scene.name}: {ruinedTravoisItems?.Count ?? 0} items"); }
            catch (Exception e) { DescentMod.Log.Warning("travois log: " + e.Message); }
        }
    }

    internal static class Lives
    {
        internal const int Max = 3;

        private static string _lastLog;

        internal static int Count()
        {
            if (State.Cur == null) return 0;
            if (State.Cur.Lives < 0) { State.Cur.Lives = DescentMod.S.CheatDeathLives; State.Save(); }
            return Math.Clamp(State.Cur.Lives, 0, Max);
        }

        internal static void Apply(string why)
        {
            if (!Core.Active() || State.Cur == null) return;
            try
            {
                int n = Count();
                int avail = n > 0 ? Max : 0;
                int offset = Max - n;
                var mode = ExperienceModeManager.Instance?.GetCurrentExperienceMode();
                if (mode == null) return;
                var t = mode.m_LifeAfterDeathTunables;
                bool changed = false;
                if (t.m_AvailableLives != avail || (avail > 0 && t.CheatDeathTempHoursActive <= 0f))
                {
                    if (avail > 0) Fill(t);
                    t.m_AvailableLives = avail;
                    mode.m_LifeAfterDeathTunables = t;
                    changed = true;
                }
                var mgr = GameManager.GetLifeAfterDeathManager();
                if (mgr != null)
                {
                    var mt = mgr.m_Tunables;
                    if (mt.m_AvailableLives != avail || (avail > 0 && mt.CheatDeathTempHoursActive <= 0f)) { mgr.m_Tunables = mode.m_LifeAfterDeathTunables; changed = true; }
                    var st = mgr.m_LifeAfterDeathState;
                    if (avail > 0 && st != null && !st.m_PerformingRespawn)
                    {
                        if (!st.m_SystemEnabled) { st.m_SystemEnabled = true; changed = true; }
                        // Один раз на сейв додаємо «використані» життя; далі лише стежимо, щоб їх не стало менше
                        // (наприклад, якщо гравець вийшов без збереження гри).
                        int used = st.m_LivesUsed;
                        int want = State.Cur.LivesOffsetDone ? Math.Max(used, offset) : Math.Min(used + offset, Max);
                        if (want != used) { st.m_LivesUsed = want; changed = true; }
                        if (!State.Cur.LivesOffsetDone) { State.Cur.LivesOffsetDone = true; State.Save(); }
                    }
                }
                string info = mgr == null ? "manager null" :
                    $"enabled {mgr.IsSystemEnabled}, used {mgr.LivesUsed}/{mgr.TotalLives} (offset {offset}), state.enabled {mgr.m_LifeAfterDeathState?.m_SystemEnabled} | debuffs: cheat-death {Debuff()}, diminished {GameManager.GetDiminishedState()?.HasAffliction}";
                string line = $"lives {n}{(changed ? " (set)" : "")} | {info}";
                if (changed || line != _lastLog)
                {
                    _lastLog = line;
                    DescentMod.Log.Msg($"[lives] {why ?? "periodic"}: {line}");
                }
            }
            catch (Exception e) { DescentMod.Log.Warning("lives: " + e.Message); }
        }

        // Інвентар у лог: назва, кількість у стосі (сірники), * — вдягнуте.
        internal static void LogInventory(string when)
        {
            try
            {
                var inv = GameManager.GetInventoryComponent();
                var names = new System.Collections.Generic.List<string>();
                foreach (var o in inv.m_Items)
                {
                    var gi = o?.m_GearItem;
                    if (gi == null) continue;
                    string n = Core.GearName(gi.gameObject.name);
                    var st = gi.m_StackableItem;
                    if (st != null && st.m_Units > 1) n += " x" + st.m_Units;
                    var cl = gi.m_ClothingItem;
                    if (cl != null && cl.IsWearing()) n += "*";
                    n += $" {gi.CurrentHP / gi.GearItemData.m_MaxHP * 100f:0}%";
                    names.Add(n);
                }
                DescentMod.Log.Msg($"[lives] inventory {when} ({names.Count}): {string.Join(", ", names)}");
            }
            catch (Exception e) { DescentMod.Log.Warning("inventory log: " + e.Message); }
        }

        private static string Debuff()
        {
            var cd = GameManager.GetCheatDeathAffliction();
            if (cd == null) return "?";
            return cd.HasAffliction ? $"{(cd.IsPermanent ? "permanent" : "temporary")} {cd.MaxConditionModifier}, {cd.HoursRemaining:0}h left" : "none";
        }

        // Значення «Незваного гостя» (EXPERIENCEMODE_Interloper, гра 2.61).
        private static void Fill(T t)
        {
            t.CheatDeathTempHoursActive = 720f;
            t.DiminishedStateHoursActivePerDeath = new Il2CppStructArray<float>(new[] { 60f, 72f, 84f });

            var safe = t.m_SafeSpawnEnvironment;
            safe.m_PotentialWeatherStages = new Il2CppStructArray<WeatherStage>(new[] { (WeatherStage)1, (WeatherStage)5, (WeatherStage)3 });
            safe.m_MinTOD = "10"; safe.m_MaxTOD = "12"; safe.m_MinHoursPassed = 3f;
            t.m_SafeSpawnEnvironment = safe;

            var risky = t.m_RiskySpawnEnvironment;
            risky.m_PotentialWeatherStages = new Il2CppStructArray<WeatherStage>(new[] { (WeatherStage)7, (WeatherStage)0, (WeatherStage)2 });
            risky.m_MinTOD = "24"; risky.m_MaxTOD = "2"; risky.m_MinHoursPassed = 3f;
            t.m_RiskySpawnEnvironment = risky;

            t.m_SafeSpawnPlayerState = PS(0.25f, 0.35f, 0.10f, 0.15f);
            t.m_RiskySpawnPlayerState = PS(0.15f, 0.25f, 0.05f, 0.10f);

            var inv = t.m_Inventory;
            inv.m_LostItemsPercent = 75f;
            inv.m_WearableConditionDamagePercent = 50f;
            inv.m_PercentageInContainer = 12.5f;
            inv.m_LostDecorationItemsPercent = 0f;
            inv.m_KeptCalories = 250f;
            inv.m_KeptMatches = 3;
            inv.m_KeptLightSources = 0;
            inv.m_KeptTinder = 1;
            inv.m_KeptFirewood = 1;
            inv.m_KeptBedrolls = 0;
            t.m_Inventory = inv;
        }

        // Стан гравця після відродження: кондиція, втома, спрага — від a до b; холод і голод — від c до d.
        private static T.RespawnPlayerState PS(float a, float b, float c, float d)
        {
            var s = new T.RespawnPlayerState();
            s.m_Condition = new T.RespawnStatus { m_Min = a, m_Max = b };
            s.m_Fatigue = new T.RespawnStatus { m_Min = a, m_Max = b };
            s.m_Thirst = new T.RespawnStatus { m_Min = a, m_Max = b };
            s.m_Cold = new T.RespawnStatus { m_Min = c, m_Max = d };
            s.m_Hunger = new T.RespawnStatus { m_Min = c, m_Max = d };
            return s;
        }
    }
}
