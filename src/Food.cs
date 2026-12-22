using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace Descent
{
    // Калорійність знайденої їжі. Урізається на той самий відсоток, що й спавн категорії «їжа» (−20% / −40% / −60%),
    // з округленням до десятків. Лише звичайна їжа, яку не можна скрафтити; м'ясо, риба, страви кулінарії,
    // в'ялене м'ясо, інгредієнти, овочі й рослини мають ванільну калорійність навіть знайдені у світі.
    // Відсоток береться зі знімка сейву (State.Keep["food"]), тож для створеного світу не змінюється.
    internal static class Food
    {
        internal static readonly HashSet<string> Cal = new()
        {
            "CandyBar", "EnergyBar", "GranolaBar", "BeefJerky", "Crackers", "KetchupChips",
            "AirlineFoodChick", "AirlineFoodVeg", "MRE",
            "CannedBeans", "CannedSardines", "PinnacleCanPeaches", "TomatoSoupCan",
            "DogFood", "CondensedMilk", "PeanutButter", "MapleSyrup",
            "Soda", "SodaGrape", "SodaOrange"
        };

        private static readonly Dictionary<string, float> Van = new();     // ванільна калорійність за назвою
        private static readonly HashSet<string> Logged = new();

        // Відсоток, що лишається (100 — не чіпаємо).
        internal static int Pct()
        {
            if (!Core.Active() || State.Cur == null) return 100;
            float k = Loot.Keep("food");
            if (k <= 0f || k >= 1f) return 100;
            return (int)Math.Round(k * 100f);
        }

        // Округлення до десятків за правилами математики (x5 → вгору).
        internal static float Target(float van, int pct)
        {
            int x = (int)Math.Round(van) * pct;          // калорії × 100
            return (x + 500) / 1000 * 10;
        }

        internal static void Capture(FoodItem fi)
        {
            try
            {
                string n = Core.GearName(fi.gameObject.name);
                if (Cal.Contains(n) && !Van.ContainsKey(n) && fi.m_CaloriesTotal > 0f) Van[n] = fi.m_CaloriesTotal;
            }
            catch { }
        }

        internal static void Apply(FoodItem fi)
        {
            try
            {
                string n = Core.GearName(fi.gameObject.name);
                if (!Cal.Contains(n) || !Van.TryGetValue(n, out float van)) return;
                int pct = Pct();
                if (pct >= 100) return;
                float target = Target(van, pct);
                float tot = fi.m_CaloriesTotal;
                if (Math.Abs(tot - target) < 0.5f) return;
                if (Math.Abs(tot - van) >= 0.5f)
                {
                    if (Logged.Add(n + "?")) DescentMod.Log.Warning($"[food] {n}: unexpected calories {tot} (vanilla {van}, target {target}) — left as is");
                    return;
                }
                float rem = fi.m_CaloriesRemaining;
                fi.m_CaloriesTotal = target;
                fi.m_CaloriesRemaining = tot > 0f ? rem * target / tot : target;
                if (Logged.Add(n)) DescentMod.Log.Msg($"[food] {n}: {van:0} -> {target:0} kcal ({pct}%)");
            }
            catch (Exception e) { DescentMod.Log.Warning("[food] apply: " + e.Message); }
        }

        // Усі харчі в завантажених сценах, інвентарі й ящиках (у тому числі ті, що завантажились до нашого знімка).
        internal static void ApplyAll()
        {
            if (Pct() >= 100) return;
            int n = 0;
            try
            {
                foreach (var fi in Resources.FindObjectsOfTypeAll<FoodItem>())
                {
                    if (fi == null || !fi.gameObject.scene.IsValid()) continue;   // префаби не чіпаємо
                    Capture(fi);
                    float before = fi.m_CaloriesTotal;
                    Apply(fi);
                    if (fi.m_CaloriesTotal != before) n++;
                }
            }
            catch (Exception e) { DescentMod.Log.Warning("[food] scan: " + e.Message); }
            if (n > 0) DescentMod.Log.Msg($"[food] adjusted {n} items ({Pct()}%)");
        }
    }

    [HarmonyPatch(typeof(FoodItem), nameof(FoodItem.Awake))]
    internal static class Patch_FoodAwake
    {
        private static void Postfix(FoodItem __instance)
        {
            Food.Capture(__instance);                       // до будь-яких змін: значення префаба = ваніль
            if (State.Cur != null) Food.Apply(__instance);
        }
    }

    [HarmonyPatch(typeof(FoodItem), nameof(FoodItem.Deserialize))]
    internal static class Patch_FoodDeserialize
    {
        private static void Postfix(FoodItem __instance)
        {
            if (State.Cur != null) Food.Apply(__instance);   // старий сейв: ванільні калорії → урізаємо пропорційно
        }
    }
}
