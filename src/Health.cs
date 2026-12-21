using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;

namespace Descent
{
    // Перевірка: де саме «Розбите тіло» блокує лікування, і наш дозвіл на чай (+3%), стимулятор (+10%) та сон.
    internal static class Health
    {
        internal static int Depth;
        internal static float HpBefore;
        private static readonly Dictionary<string, (int n, float asked, float got)> Agg = new();
        private static float _flush;

        // ---- Сон: затримка регенерації і журнал по годинах ----
        internal static bool Sleeping;
        internal static float SleepStartH;
        internal static readonly SortedDictionary<int, float> SleepHours = new();

        internal static void SleepTrack()
        {
            bool now = false;
            try { now = Core.InGame() && GameManager.GetRestComponent().IsSleeping(); } catch { }
            if (now && !Sleeping)
            {
                SleepStartH = Core.HoursPlayed(); SleepHours.Clear();
                DescentMod.Log.Msg($"[sleep] start at t={SleepStartH:0.00}h, HP {GameManager.GetConditionComponent().m_CurrentHP:0.00}, delay {DescentMod.S.SleepRegenDelayHours}h, HM={Afflictions.Has(Il2CppTLD.Gameplay.MiseryManager.MiseryAffliction.UnsettledSleep)}, BB={Afflictions.Has(Il2CppTLD.Gameplay.MiseryManager.MiseryAffliction.BrokenBody)}");
            }
            if (!now && Sleeping)
            {
                var parts = new List<string>(); float sum = 0;
                foreach (var kv in SleepHours) { parts.Add($"h{kv.Key + 1} +{kv.Value:0.000}"); sum += kv.Value; }
                DescentMod.Log.Msg($"[sleep] end: slept {Core.HoursPlayed() - SleepStartH:0.00}h, total +{sum:0.000} | {string.Join(", ", parts)} | HP {GameManager.GetConditionComponent().m_CurrentHP:0.00}");
            }
            Sleeping = now;
        }

        internal static float SleptHours() => Sleeping ? Core.HoursPlayed() - SleepStartH : 0f;

        internal static void Record(DamageSource cause, float asked, float got)
        {
            if (cause == DamageSource.Sleeping && Sleeping)
            {
                int h = (int)Math.Floor(SleptHours());
                SleepHours.TryGetValue(h, out float v); SleepHours[h] = v + got;
            }
            string k = cause.ToString();
            Agg.TryGetValue(k, out var a);
            Agg[k] = (a.n + 1, a.asked + asked, a.got + got);
            // Разові великі події логуємо одразу (бійка, ліки, падіння).
            if (Math.Abs(asked) >= 1f || cause == DamageSource.EmergencyStim || cause == DamageSource.FirstAid)
                DescentMod.Log.Msg($"[hp] {cause}: asked {asked:+0.00;-0.00} got {got:+0.00;-0.00} -> HP {GameManager.GetConditionComponent().m_CurrentHP:0.0} | BB={Afflictions.Has(Il2CppTLD.Gameplay.MiseryManager.MiseryAffliction.BrokenBody)}");
            if (UnityEngine.Time.unscaledTime > _flush)
            {
                _flush = UnityEngine.Time.unscaledTime + 30f;
                var parts = new List<string>();
                foreach (var kv in Agg) parts.Add($"{kv.Key} n={kv.Value.n} asked={kv.Value.asked:0.00} got={kv.Value.got:0.00}");
                if (parts.Count > 0) DescentMod.Log.Msg("[hp/30s] " + string.Join(" | ", parts));
                Agg.Clear();
            }
        }

        internal static void After(Condition c, float hp, DamageSource cause)
        {
            float got = c.m_CurrentHP - HpBefore;
            if (hp > 0f && Math.Abs(got) < 0.0001f && Core.Active() &&
                Afflictions.Has(Il2CppTLD.Gameplay.MiseryManager.MiseryAffliction.BrokenBody))
            {
                var s = DescentMod.S;
                float add = cause switch
                {
                    DamageSource.Sleeping => hp,                        // сон: як без BB (Одержимий розум уже ріже)
                    DamageSource.EmergencyStim => s.StimHealUnderBB,    // стимулятор
                    DamageSource.FirstAid => s.BirchTeaHealUnderBB,     // припущення: чай з берези йде як FirstAid
                    _ => 0f
                };
                if (add > 0f)
                {
                    float max = c.GetAdjustedMaxHP();
                    c.m_CurrentHP = Math.Min(max, c.m_CurrentHP + add);
                    got = c.m_CurrentHP - HpBefore;
                    if (cause != DamageSource.Sleeping)
                        DescentMod.Log.Msg($"[hp] BB override {cause}: game asked {hp:0.00}, we add {add:0.00}");
                }
            }
            Record(cause, hp, got);
        }
    }

    [HarmonyPatch(typeof(Condition), nameof(Condition.AddHealth), new[] { typeof(float), typeof(DamageSource) })]
    internal static class Patch_AddHealth2
    {
        private static void Prefix(Condition __instance, ref float hp, DamageSource cause)
        {
            if (Health.Depth++ == 0) Health.HpBefore = __instance.m_CurrentHP;
            // Затримка: перші N годин сну — без відновлення.
            if (cause == DamageSource.Sleeping && hp > 0f && Health.Sleeping && Core.Active() &&
                Health.SleptHours() < DescentMod.S.SleepRegenDelayHours) hp = 0f;
        }
        private static void Postfix(Condition __instance, float hp, DamageSource cause)
        {
            if (--Health.Depth == 0) { try { Health.After(__instance, hp, cause); } catch (Exception e) { DescentMod.Log.Warning("hp: " + e.Message); } }
        }
    }

    [HarmonyPatch(typeof(Condition), nameof(Condition.AddHealth), new[] { typeof(float), typeof(DamageSource), typeof(bool) })]
    internal static class Patch_AddHealth3
    {
        private static void Prefix(Condition __instance, ref float hp, DamageSource cause)
        {
            if (Health.Depth++ == 0) Health.HpBefore = __instance.m_CurrentHP;
            // Затримка: перші N годин сну — без відновлення.
            if (cause == DamageSource.Sleeping && hp > 0f && Health.Sleeping && Core.Active() &&
                Health.SleptHours() < DescentMod.S.SleepRegenDelayHours) hp = 0f;
        }
        private static void Postfix(Condition __instance, float hp, DamageSource cause)
        {
            if (--Health.Depth == 0) { try { Health.After(__instance, hp, cause); } catch (Exception e) { DescentMod.Log.Warning("hp: " + e.Message); } }
        }
    }
}
