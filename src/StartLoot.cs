using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace Descent
{
    // Стартовий лут: тільки забираємо з ванільного набору (Незваний гість/Страждання), нічого понад нього не додаємо.
    // «Мінімум»: прибираємо все і видаємо футболку, джинси, кросівки (вдягнені) і бляшанку.
    internal static class StartLoot
    {
        private static float _at = -1f;
        private static int _tries;

        // Внутрішні запаси води — не предмети, не чіпаємо.
        private static bool Protected(string n) => n.StartsWith("WaterSupply");

        private static readonly HashSet<string> Tops = new() { "TeeShirt", "CottonShirt", "FleeceSweater", "CottonHoodie", "PlaidShirt" };
        private static readonly HashSet<string> Shoes = new() { "BasicShoes", "LeatherShoes" };

        internal static void Schedule()
        {
            if (!Core.Active()) return;
            if (DescentMod.S.StartLoot == StartLootLevel.Vanilla) { DescentMod.Log.Msg("[start] loot preset: vanilla"); return; }
            _at = Time.unscaledTime + 1.5f; _tries = 0;
        }

        internal static void Update()
        {
            if (_at < 0 || Time.unscaledTime < _at) return;
            if (!Core.InGame()) { _at = Time.unscaledTime + 0.5f; if (++_tries > 60) _at = -1f; return; }
            _at = -1f;
            // Захист: тільки на самому початку гри.
            if (Core.HoursPlayed() > 0.5f) { DescentMod.Log.Warning($"[start] skipped: hours played {Core.HoursPlayed():0.00}"); return; }
            try { Apply(DescentMod.S.StartLoot); } catch (Exception e) { DescentMod.Log.Error("[start] " + e); }
        }

        // Мінімум: футболка, джинси, найгірше взуття, бляшанка — видаємо заново (одяг одразу вдягнений).
        private static readonly (string gear, bool wear)[] MinimalKit =
            { ("TeeShirt", true), ("Jeans", true), ("BasicShoes", true), ("RecycledCan", false) };

        private static void Apply(StartLootLevel lvl)
        {
            var inv = GameManager.GetInventoryComponent();
            var pm = GameManager.GetPlayerManagerComponent();
            var items = new List<GearItem>();
            foreach (var o in inv.m_Items) { var gi = o?.m_GearItem; if (gi != null) items.Add(gi); }

            var names = new List<string>();
            foreach (var gi in items) names.Add(Core.GearName(gi.gameObject.name) + (IsWorn(gi) ? "*" : ""));
            DescentMod.Log.Msg($"[start] preset {lvl}; vanilla start gear (*=worn): {string.Join(", ", names)}");

            // Стан ванільних речей — щоб видані мали такий самий (верх/взуття — зі слота).
            var cond = new Dictionary<string, float>();
            var removed = new List<string>();
            foreach (var gi in items)
            {
                string n = Core.GearName(gi.gameObject.name);
                if (Protected(n)) continue;
                bool remove = lvl == StartLootLevel.NoUnderwear ? (n == "LongUnderwear" || n == "CottonSocks") : true;
                if (!remove) continue;
                float c = 1f; try { c = gi.GetNormalizedCondition(); } catch { }
                string key = Tops.Contains(n) ? "TeeShirt" : Shoes.Contains(n) ? "BasicShoes" : n;
                if (!cond.ContainsKey(key) || n == key) cond[key] = c;
                if (IsWorn(gi)) pm.TakeOffClothingItem(gi);
                inv.DestroyGear(gi);
                removed.Add(n);
            }
            DescentMod.Log.Msg($"[start] removed: {string.Join(", ", removed)}");

            if (lvl != StartLootLevel.Minimal) return;
            foreach (var (gear, wear) in MinimalKit)
                Give(pm, gear, cond.TryGetValue(gear, out var c) ? c : 1f, wear);
        }

        private static void Give(PlayerManager pm, string gear, float cond, bool wear)
        {
            var gi = pm.InstantiateItemInPlayerInventory("GEAR_" + gear, 1, cond);
            if (gi == null) { DescentMod.Log.Warning("[start] instantiate failed: " + gear); return; }
            if (wear)
            {
                try { if (!IsWorn(gi)) pm.PutOnClothingItem(gi, ClothingLayer.NumLayers); }
                catch (Exception e) { DescentMod.Log.Warning($"[start] wear {gear}: {e.Message}"); }
            }
            DescentMod.Log.Msg($"[start] gave {gear} cond {cond:0.00}" + (wear ? $" worn={IsWorn(gi)}" : ""));
        }

        private static bool IsWorn(GearItem gi)
        {
            try { var c = gi.GetComponent<ClothingItem>(); return c != null && c.IsWearing(); } catch { return false; }
        }
    }

    [HarmonyPatch(typeof(Il2CppTLD.Gear.StartGear), nameof(Il2CppTLD.Gear.StartGear.AddAllToInventory))]
    internal static class Patch_StartGear
    {
        private static void Postfix()
        {
            DescentMod.Log.Msg($"[startgear] AddAllToInventory called | mode={Core.ModeName()}");
            StartLoot.Schedule();
        }
    }

    // Сірники: кількість коробок та сама, у коробці N замість ваніль 12 (пропорційно, якщо коробка не повна).
    internal static class Matches
    {
        internal static bool Is(string name) => name == "WoodMatches" || name == "PackMatches";

        internal static void Adjust(GearItem gi, string where)
        {
            int per = State.Cur?.MatchesPerBox ?? 12;
            if (per >= 12) return;
            var st = gi.GetComponent<StackableItem>();
            if (st == null) return;
            int before = st.m_Units;
            int after = Math.Max(1, (int)Math.Round(before * per / 12.0));
            if (after >= before) return;
            st.m_Units = after;
            // Вимкнені (не обрані групою / вимкнені для режиму) теж міняємо — раптом група ввімкне пізніше, але в лог не пишемо.
            if (gi.gameObject.activeInHierarchy)
                DescentMod.Log.Msg($"[matches] {Core.GearName(gi.gameObject.name)} @ {where}: {before} -> {after}");
        }
    }
}
