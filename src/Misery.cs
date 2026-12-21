using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Gameplay;
using MA = Il2CppTLD.Gameplay.MiseryManager.MiseryAffliction;

namespace Descent
{
    // Наш розклад афлікшенів замість ванільних «стадій» Страждання.
    internal static class Afflictions
    {
        internal static readonly MA[] Order =
            { MA.WeakConstitution, MA.SourStomach, MA.PoorCirculation, MA.WeakJoints, MA.UnsettledSleep, MA.BrokenBody };

        internal static int[] SettingsDays()
        {
            var s = DescentMod.S;
            return new[] { s.DayWeakConstitution, s.DaySourStomach, s.DayPoorCirculation, s.DayWeakJoints, s.DayUnsettledSleep, s.DayBrokenBody };
        }

        // Дні фіксуються в сейві при створенні гри: зміна налаштувань посеред гри не накладе недуги раптово.
        internal static int[] Days()
        {
            var c = State.Cur;
            if (c == null) return SettingsDays();
            if (c.Days == null || c.Days.Length != Order.Length) { c.Days = SettingsDays(); State.Save(); DescentMod.Log.Msg($"[misery] days fixed for this save: {string.Join("/", c.Days)}"); }
            return c.Days;
        }

        // Поріг у годинах гри: дні×24, або (тест) хвилини/60.
        internal static float ThresholdHours(int day) =>
            DescentMod.S.AfflictionTimeUnit == TimeUnit.Minutes ? day / 60f : day * 24f;

        internal static bool Has(MA a)
        {
            try
            {
                return a switch
                {
                    MA.WeakConstitution => GameManager.GetWeakConstitution().HasAffliction,
                    MA.SourStomach => GameManager.GetSourStomach().HasAffliction,
                    MA.PoorCirculation => GameManager.GetPoorCirculation().HasAffliction,
                    MA.WeakJoints => GameManager.GetWeakJoints().HasAffliction,
                    MA.UnsettledSleep => GameManager.GetUnsettledSleep().HasAffliction,
                    MA.BrokenBody => GameManager.GetBrokenBody().HasAffliction,
                    _ => false
                };
            }
            catch { return false; }
        }

        private static float _restoreNext;

        // Тест 4: після переходу між локаціями гра знімає недуги, бо їх відновлює ванільний менеджер, який ми вимкнули.
        // Тому повертаємо їх самі, тихо (deserialized = true, як робить гра при завантаженні).
        // Перепочинок після обману смерті: гра знімає недуги при відродженні, і ми їх не повертаємо до кінця строку.
        internal static bool InGrace() => State.Cur != null && (State.Cur.GracePending || State.Cur.GraceUntil > 0f);

        internal static void OnRespawn()
        {
            if (State.Cur == null) return;
            State.Cur.GracePending = true; State.Cur.GraceUntil = 0f; State.Save();
            DescentMod.Log.Msg($"[misery] cheat death respawn: afflictions paused, grace {DescentMod.S.RespawnGraceDays} {DescentMod.S.AfflictionTimeUnit} starts after load");
        }

        // true — ще триває перепочинок.
        private static bool Grace(MiseryManager mm, float h)
        {
            var c = State.Cur;
            if (c.GracePending)
            {
                c.GracePending = false;
                c.GraceUntil = h + ThresholdHours(DescentMod.S.RespawnGraceDays);
                if (c.GraceUntil <= 0f) c.GraceUntil = 0.0001f;
                State.Save();
                DescentMod.Log.Msg($"[misery] grace started at t={h:0.000}h, until t={c.GraceUntil:0.000}h");
                Lives.LogInventory("after respawn");
                return true;
            }
            if (c.GraceUntil <= 0f) return false;
            if (h < c.GraceUntil) return true;
            c.GraceUntil = 0f; State.Save();
            DescentMod.Log.Msg($"[misery] grace over at t={h:0.000}h, afflictions return");
            foreach (var a in Order)
            {
                if (!c.Applied.Contains(a.ToString()) || Has(a)) continue;
                try { mm.ApplyMiseryAffliction(a, false); }
                catch (Exception e) { DescentMod.Log.Error($"grace re-apply {a}: {e.Message}"); }
                DescentMod.Log.Msg($"[misery]   back {a} -> has={Has(a)}");
            }
            Tunables.Apply("grace over");
            return false;
        }

        private static void Restore(MiseryManager mm)
        {
            if (InGrace()) return;
            if (UnityEngine.Time.unscaledTime < _restoreNext) return;
            _restoreNext = UnityEngine.Time.unscaledTime + 0.05f;
            foreach (var a in Order)
            {
                if (!State.Cur.Applied.Contains(a.ToString()) || Has(a)) continue;
                try { mm.ApplyMiseryAffliction(a, true); }
                catch (Exception e) { DescentMod.Log.Error($"restore {a}: {e.Message}"); }
                DescentMod.Log.Msg($"[misery] restored {a} silently after load -> has={Has(a)}");
                Tunables.Apply("restore " + a);
            }
        }

        internal static void Tick(MiseryManager mm)
        {
            if (!Core.InGame() || !Loot.Ready()) return;
            Restore(mm); // без затримки; якщо гра ще раз зніме недугу під час завантаження — повернемо знову
            if (!Core.Settled()) return;
            float h = Core.HoursPlayed();
            if (Grace(mm, h)) return;
            var days = Days();
            for (int i = 0; i < Order.Length; i++)
            {
                string nm = Order[i].ToString();
                if (State.Cur.Applied.Contains(nm)) continue;               // вже накладали в цьому сейві
                if (Has(Order[i])) { State.Cur.Applied.Add(nm); State.Save(); continue; }
                if (h < ThresholdHours(days[i])) continue;
                DescentMod.Log.Msg($"[misery] t={h:0.000}h apply {Order[i]} (threshold {days[i]} {DescentMod.S.AfflictionTimeUnit})");
                try { mm.ApplyMiseryAffliction(Order[i], false); }
                catch (Exception e) { DescentMod.Log.Error($"ApplyMiseryAffliction {Order[i]}: {e}"); }
                DescentMod.Log.Msg($"[misery]   -> has={Has(Order[i])}");
                State.Cur.Applied.Add(nm); State.Save();
                Tunables.Apply("after " + Order[i]);
                return; // по одному за кадр
            }
        }

        internal static string NextInfo()
        {
            if (InGrace()) return State.Cur.GracePending ? "grace (pending)" : $"grace until {State.Cur.GraceUntil:0.0}h";
            var days = Days();
            for (int i = 0; i < Order.Length; i++)
                if (!Has(Order[i])) return $"{Order[i]}@{days[i]}{(DescentMod.S.AfflictionTimeUnit == TimeUnit.Minutes ? "min" : "d")}";
            return "all";
        }
    }

    [HarmonyPatch(typeof(MiseryManager), nameof(MiseryManager.Update))]
    internal static class Patch_MiseryUpdate
    {
        private static bool _logged;
        private static bool Prefix(MiseryManager __instance)
        {
            if (!Core.Active()) return true;
            if (!_logged)
            {
                _logged = true;
                try
                {
                    var st = __instance.m_MiseryStageSettings;
                    string d = "";
                    for (int i = 0; i < st.Count; i++) d += $"[{st[i].m_StageDurationDays}d {st[i].m_StaticAffliction} +{st[i].m_RandomAfflictions}rnd] ";
                    DescentMod.Log.Msg($"[misery] vanilla stages (suppressed): {d}");
                }
                catch (Exception e) { DescentMod.Log.Warning("stage dump: " + e.Message); }
            }
            Afflictions.Tick(__instance);
            return false;
        }
    }

    // Числа, які ми підставляємо в компоненти гри. Ванільні значення запам'ятовуємо один раз.
    internal static class Tunables
    {
        private static float _vanStarve = -1, _vanBB = -1, _vanWJ = -1, _vanSS = -1, _vanRegen = -1;
        private static float _next;

        internal static void Update()
        {
            if (UnityEngine.Time.unscaledTime < _next) return;
            _next = UnityEngine.Time.unscaledTime + 5f;
            Apply(null);
        }

        internal static void Apply(string why)
        {
            if (!Core.InGame()) return;
            try
            {
                var s = DescentMod.S;
                bool on = Core.Active();
                var c = GameManager.GetConditionComponent();
                var bb = GameManager.GetBrokenBody();
                var wj = GameManager.GetWeakJoints();
                if (_vanStarve < 0) _vanStarve = c.m_HPDecreasePerDayFromStarving;
                if (_vanBB < 0) _vanBB = bb.m_DamageMultiplier;
                if (_vanWJ < 0) _vanWJ = wj.m_SprintSpeedMultiplier;
                var ss = GameManager.GetSourStomach();
                if (_vanSS < 0) _vanSS = ss.m_HungerMaxCalorieReduction;
                if (_vanRegen < 0) _vanRegen = c.m_HPIncreasePerDayWhileHealthy;
                // Штраф = відсоток від максимального запасу ситості (2500 ккал). Ваніль: 1000 ккал = 40%.
                float maxRes = GameManager.GetHungerComponent().m_MaxReserveCalories;
                float ssv = on ? maxRes * s.SourStomachPenalty / 100f : _vanSS;
                // Під «Розбитим тілом» — жодної регенерації без сну.
                bool bbOn = on && bb.HasAffliction;
                float regen = bbOn ? 0f : _vanRegen;
                bool ch2 = ss.m_HungerMaxCalorieReduction != ssv || c.m_HPIncreasePerDayWhileHealthy != regen;
                ss.m_HungerMaxCalorieReduction = ssv;
                c.m_HPIncreasePerDayWhileHealthy = regen;
                if (ch2 || why != null)
                {
                    var hu = GameManager.GetHungerComponent();
                    DescentMod.Log.Msg($"[tune] stomach SS={ss.HasAffliction} reduction {_vanSS}->{ssv} kcal (property {ss.HungerMaxCalorieReduction:0}, max reserve {hu.m_MaxReserveCalories}, modifier {hu.GetMaxReserveCaloriesModifier():0.###}, adjusted max now {hu.GetAdjustedMaxReserveCalories():0}, current {hu.m_CurrentReserveCalories:0}) | awake regen {_vanRegen}->{regen}/day (BB {bbOn})");
                }

                float starve = on ? _vanStarve * s.StarvationMultiplier : _vanStarve;
                float bbm = on ? s.BrokenBodyDamage : _vanBB;
                float wjm = on ? s.RheumaticSprint : _vanWJ;
                bool changed = c.m_HPDecreasePerDayFromStarving != starve || bb.m_DamageMultiplier != bbm || wj.m_SprintSpeedMultiplier != wjm;
                c.m_HPDecreasePerDayFromStarving = starve;
                bb.m_DamageMultiplier = bbm;
                wj.m_SprintSpeedMultiplier = wjm;
                if (changed || why != null)
                    DescentMod.Log.Msg($"[tune] {why ?? "periodic"}: starve {_vanStarve}->{starve}/day, BB x{_vanBB}->{bbm}, WJ sprint {_vanWJ}->{wjm}");
            }
            catch (Exception e) { DescentMod.Log.Warning("tunables: " + e.Message); }
            ApplySearch(why);
            Lives.Apply(why);
        }

        private static float _vanSearch = -1, _vanOpen = -1;
        private static void ApplySearch(string why)
        {
            try
            {
                var im = InterfaceManager.m_Instance;
                if (im == null) return;
                if (_vanSearch < 0) { _vanSearch = im.m_ContainerSearchSeconds; _vanOpen = im.m_ContainerOpenSeconds; }
                var mode = Core.Active() ? DescentMod.S.ContainerSearch : SearchSpeed.Vanilla;
                float search = mode switch { SearchSpeed.Accelerated => 1f, SearchSpeed.Fast => _vanOpen, _ => _vanSearch };
                float open = _vanOpen;
                if (im.m_ContainerSearchSeconds != search || im.m_ContainerOpenSeconds != open || why != null)
                    DescentMod.Log.Msg($"[search] {mode}: search {_vanSearch}->{search}s, open {_vanOpen}->{open}s");
                im.m_ContainerSearchSeconds = search;
                im.m_ContainerOpenSeconds = open;
            }
            catch (Exception e) { DescentMod.Log.Warning("search: " + e.Message); }
        }
    }
}

namespace Descent
{
    // Збір рослин (гриби, шипшина, рогіз...) — утримання кнопки. Прив'язано до швидкості обшуку:
    // пришвидшено 1,5 с, швидко 1 с (ваніль 2 с); ніколи не довше за ванільний час.
    // Міняємо і базовий час (m_DefaultHoldTime), і поточний (HoldTime) ДО початку утримання — тоді індикатор
    // заповнюється до кінця, а не обривається посередині.
    [HarmonyPatch(typeof(HarvestableInteraction), nameof(HarvestableInteraction.BeginHold))]
    internal static class Patch_HarvestHold
    {
        private static readonly System.Collections.Generic.Dictionary<int, float> Vanilla = new();

        private static void Prefix(HarvestableInteraction __instance) => Set(__instance, true);
        private static void Postfix(HarvestableInteraction __instance) => Set(__instance, false);

        private static void Set(HarvestableInteraction hi, bool log)
        {
            try
            {
                int id = hi.GetInstanceID();
                if (!Vanilla.TryGetValue(id, out float van)) { van = hi.m_DefaultHoldTime; Vanilla[id] = van; }
                var mode = Core.Active() ? DescentMod.S.ContainerSearch : SearchSpeed.Vanilla;
                float want = mode switch { SearchSpeed.Accelerated => 1.5f, SearchSpeed.Fast => 1f, _ => van };
                float t = Math.Min(van, want);
                hi.m_DefaultHoldTime = t;
                hi.HoldTime = t;
                if (log) DescentMod.Log.Msg($"[harvest] {hi.name}: {mode}, hold {van}->{t}s");
            }
            catch (Exception e) { DescentMod.Log.Warning("harvest hold: " + e.Message); }
        }
    }
}
