using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace Descent
{
    // Бонус швидкості пересування (ходьба, біг, підкрадання — один множник). F7 у dev-збірці вмикає/вимикає для порівняння.
    internal static class Movement
    {
        internal static bool BoostOn = true;
        internal static float LastSpeed;
        internal static readonly Dictionary<string, int> Calls = new();
        private static float _next;
        private static Vector3 _prev;
        private static bool _hasPrev;

        internal static void ToggleBoost()
        {
            BoostOn = !BoostOn;
            DescentMod.Log.Msg($"[move] walk bonus {(BoostOn ? "ON" : "OFF")} — порівняй швидкість у рядку стану");
        }

        internal static float Factor()
        {
            if (!BoostOn || !Core.Active()) return 1f;
            // Один множник для ходьби, бігу і підкрадання — співвідношення між ними як у ванілі.
            return 1f + DescentMod.S.MoveBonusPercent / 100f;
        }

        internal static float SafeFactor() { try { return Factor(); } catch { return 1f; } }

        internal static void Count(string n) { Calls.TryGetValue(n, out int c); Calls[n] = c + 1; }

        internal static void Update()
        {
            if (!Core.InGame()) return;
            try
            {
                // Швидкість за зміною позиції (GetVelocity у тесті 1 давав 0).
                var cam = Camera.main;
                var p = cam != null ? cam.transform.position : GameManager.GetPlayerTransform().position;
                float dt = Time.deltaTime;
                if (_hasPrev && dt > 0f)
                {
                    float sp = new Vector2(p.x - _prev.x, p.z - _prev.z).magnitude / dt;
                    if (sp < 50f) LastSpeed = Mathf.Lerp(LastSpeed, sp, 0.1f);
                }
                _prev = p; _hasPrev = true;
            }
            catch { _hasPrev = false; }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 60f;
            if (Calls.Count == 0) return;
            var parts = new List<string>();
            foreach (var kv in Calls) parts.Add($"{kv.Key}={kv.Value}");
            DescentMod.Log.Msg("[move/60s] getter calls: " + string.Join(", ", parts) + $" | speed now {LastSpeed:0.00} m/s, factor {SafeFactor():0.00}");
            Calls.Clear();
        }
    }

    // Тест 1 показав: Material/Sprint/Indoor гра не викликає, а SnowDepth і Wind — щокадру. Бонус вішаємо на SnowDepth.
    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.GetMaterialMovementMultiplier))]
    internal static class Patch_MatMul { private static void Postfix() => Movement.Count("Material"); }

    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.GetSprintMovementMultiplier))]
    internal static class Patch_SprintMul { private static void Postfix() => Movement.Count("Sprint"); }

    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.GetSnowDepthMovementMultiplier))]
    internal static class Patch_SnowMul
    {
        private static void Postfix(ref float __result)
        {
            Movement.Count("SnowDepth");
            try { __result *= Movement.Factor(); } catch { }
        }
    }

    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.GetIndoorMovementSlowdownMultiplier))]
    internal static class Patch_IndoorMul { private static void Postfix() => Movement.Count("Indoor"); }

    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.GetWindMovementMultiplier))]
    internal static class Patch_WindMul { private static void Postfix() => Movement.Count("Wind"); }
}
