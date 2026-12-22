using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;

namespace Descent
{
    // Туші оленів і вовків, заздалегідь розкладені у світі. У кожної є ванільний шанс появи, який гра кидає один раз
    // (m_RolledSpawnChance) і запам'ятовує в сейві. Поки кидка ще не було — знижуємо шанс за рівнем рослин світу:
    // високий 0%, середній −25%, низький −50%. Тож відвідані локації не змінюються, а невідвідані — урізаються.
    // Туші тварин, яких убили гравець чи хижаки, мають BaseAi — їх не чіпаємо. Підключені старі світи — теж ні.
    internal static class Carcass
    {
        private static readonly HashSet<int> _seen = new();

        internal static void Reset() => _seen.Clear();

        private static float RemoveChance() => State.B.Plants switch { 0 => 0.5f, 1 => 0.25f, _ => 0f };

        private static bool DeerOrWolf(string n)
        {
            n = n.ToLowerInvariant();
            return n.Contains("deer") || n.Contains("stag") || n.Contains("doe") || n.Contains("wolf");
        }

        internal static void Check(BodyHarvest bh)
        {
            if (bh == null) return;
            int id = bh.GetInstanceID();
            if (_seen.Contains(id)) return;
            if (!Core.Active() || !Loot.Ready()) return;   // ще не готові — спробуємо в наступному кадрі
            _seen.Add(id);
            try
            {
                if (State.Attached || bh.IsGearItem() || bh.GetComponentInParent<BaseAi>() != null) return;
                if (!string.IsNullOrEmpty(bh.m_MissionIdSerialized)) return;
                string name = bh.gameObject.name;
                if (!DeerOrWolf(name)) return;
                string scene = bh.gameObject.scene.name;
                if (bh.m_RolledSpawnChance) { DescentMod.Log.Msg($"[carcass] {name} @ {scene}: already rolled, spawn chance {bh.m_SpawnChance:0.##}"); return; }
                float p = RemoveChance();
                if (p <= 0f) return;
                float before = bh.m_SpawnChance;
                bh.m_SpawnChance = before * (1f - p);
                DescentMod.Log.Msg($"[carcass] {name} @ {scene}: spawn chance {before:0.##} -> {bh.m_SpawnChance:0.##}");
            }
            catch (Exception e) { DescentMod.Log.Warning("[carcass] " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(BodyHarvest), nameof(BodyHarvest.Update))]
    internal static class Patch_BodyHarvestUpdate
    {
        private static void Prefix(BodyHarvest __instance) => Carcass.Check(__instance);
    }
}
