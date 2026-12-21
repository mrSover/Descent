using System;
using HarmonyLib;
using Il2CppTLD.Gameplay;
using Il2CppTLD.Scenes;
using UnityEngine;

namespace Descent
{
    // Випадковий старт у «Стражданні» зі списку регіонів «Непрохідного».
    internal static class StartRegion
    {
        private static RegionSpecification _chosen;
        private static float _chosenAt = -100f;
        private static SceneSet _origForce;
        private static bool _origSaved;

        internal static bool Applies(SandboxBaseConfig cfg) =>
            Core.Active() && DescentMod.S.RandomStart && cfg != null &&
            cfg.m_AvailableStartRegions != null && cfg.m_AvailableStartRegions.Length <= 1;

        internal static RegionSpecification Pick()
        {
            if (_chosen != null && Time.unscaledTime - _chosenAt < 60f) return _chosen;
            SandboxBaseConfig best = null;
            foreach (var c in Resources.FindObjectsOfTypeAll<SandboxBaseConfig>())
            {
                int n = c.m_AvailableStartRegions?.Length ?? 0;
                DescentMod.Log.Msg($"[start] config {c.name}: {n} regions");
                if (c.name.IndexOf("Interloper", StringComparison.OrdinalIgnoreCase) >= 0) { best = c; break; }
                if (best == null || n > (best.m_AvailableStartRegions?.Length ?? 0)) best = c;
            }
            if (best == null || best.m_AvailableStartRegions.Length == 0) return null;
            var list = best.m_AvailableStartRegions;
            string names = "";
            foreach (var r in list) names += r.name + " ";
            _chosen = list[new System.Random().Next(list.Length)];
            _chosenAt = Time.unscaledTime;
            DescentMod.Log.Msg($"[start] from {best.name} [{names.Trim()}] picked {_chosen.name}");
            return _chosen;
        }

        internal static void FixForce(SandboxBaseConfig cfg, RegionSpecification r)
        {
            if (!_origSaved) { _origForce = cfg.m_ForceSceneLoad; _origSaved = true; }
            DescentMod.Log.Msg($"[start] m_ForceSceneLoad was {(cfg.m_ForceSceneLoad != null ? cfg.m_ForceSceneLoad.name : "null")}");
            if (_origForce == null) return;
            try
            {
                // GetSpawnSceneSet у конфігу «Страждання» повертав Тиху долину для будь-якого регіону (тест 2), тому шукаємо набір сцен за назвою регіону.
                var set = SceneSetManager.FindSceneSetForSceneName(r.name, true);
                if (set == null) set = cfg.GetSpawnSceneSet(r);
                if (set != null) { cfg.m_ForceSceneLoad = set; DescentMod.Log.Msg($"[start] m_ForceSceneLoad -> {set.name}"); }
                else DescentMod.Log.Warning($"[start] no SceneSet for {r.name}");
            }
            catch (Exception e) { DescentMod.Log.Warning("[start] GetSpawnSceneSet: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(SandboxBaseConfig), nameof(SandboxBaseConfig.ValidateStartingRegion))]
    internal static class Patch_ValidateStart
    {
        private static void Postfix(SandboxBaseConfig __instance, RegionSpecification requestedRegion, ref RegionSpecification __result)
        {
            DescentMod.Log.Msg($"[start] Validate({(requestedRegion != null ? requestedRegion.name : "null")}) on {__instance.name} -> {(__result != null ? __result.name : "null")}");
            if (!StartRegion.Applies(__instance)) return;
            var r = StartRegion.Pick();
            if (r == null) return;
            __result = r;
            StartRegion.FixForce(__instance, r);
        }
    }

    [HarmonyPatch(typeof(SandboxBaseConfig), nameof(SandboxBaseConfig.GetRandomStartingRegion))]
    internal static class Patch_RandomStart
    {
        private static void Postfix(SandboxBaseConfig __instance, ref RegionSpecification __result)
        {
            DescentMod.Log.Msg($"[start] GetRandomStartingRegion on {__instance.name} -> {(__result != null ? __result.name : "null")}");
            if (!StartRegion.Applies(__instance)) return;
            var r = StartRegion.Pick();
            if (r != null) { __result = r; StartRegion.FixForce(__instance, r); }
        }
    }

    [HarmonyPatch(typeof(SandboxBaseConfig), nameof(SandboxBaseConfig.IsValidStartingRegion))]
    internal static class Patch_IsValidStart
    {
        private static void Postfix(SandboxBaseConfig __instance, ref bool __result)
        {
            if (!__result && StartRegion.Applies(__instance)) __result = true;
        }
    }
}
