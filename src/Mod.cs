using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using Il2Cpp;
using Il2CppTLD.Gameplay;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(Descent.DescentMod), "Descent", Descent.DescentMod.Version, "Sover")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonAdditionalDependencies("ModSettings", "ModData")]

namespace Descent
{
    public class DescentMod : MelonMod
    {
        // Версія мода: MAJOR.MINOR.PATCH. Міняти тут (і в описі релізу).
        public const string Version = "0.2.5";

        internal static DescentSettings S;
        internal static ModLog Log;

        public override void OnInitializeMelon()
        {
            Log = new ModLog(LoggerInstance);
            S = new DescentSettings();
            S.AddToModSettings("Descent: New Difficulties");
            Loot.LoadData();
#if BETA
            Log.Info($"Descent: New Difficulties {Version} (beta) loaded.");
#else
            Log.Info($"Descent: New Difficulties {Version} (dev) loaded. F7 walk bonus on/off, F6 loot report.");
#endif
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            Core.LastSceneInit = Time.unscaledTime;
            Log.Msg($"[scene] init {sceneName} | mode={Core.ModeName()} | lang={SafeLang()}");
            // Головне меню: забуваємо дані попереднього сейву. Інакше до завантаження нового сейву життя, їжа
            // й лут читали б чужий знімок, а після виходу без збереження — знімок новіший за сам сейв.
            if (sceneName != null && sceneName.StartsWith("MainMenu")) State.Reset();
            Loot.OnSceneInitialized(sceneName);
            Tunables.Apply("scene " + sceneName);
        }

        public override void OnUpdate()
        {
            Loot.Update();
            StartLoot.Update();
            Movement.Update();
            Health.SleepTrack();
            Tunables.Update();
            Backup.Update();
#if !BETA
            if (Input.GetKeyDown(KeyCode.F7)) Movement.ToggleBoost();
            if (Input.GetKeyDown(KeyCode.F6)) Loot.Report();
#endif
        }

        private static GUIStyle _peaceStyle;
        private static string _peaceLang, _peaceText;

        public override void OnGUI()
        {
            // Невеликий напис у лівому верхньому куті — лише українською й російською мовами гри.
            string lang = SafeLang();
            if (lang != _peaceLang)
            {
                _peaceLang = lang;
                _peaceText = lang == "Ukrainian" ? "Ні війні!" : lang == "Russian" ? "Нет войне!" : null;
            }
            if (_peaceText != null)
            {
                _peaceStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 24 };
                _peaceStyle.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
                GUI.Label(new Rect(8, 4, 400, 36), _peaceText, _peaceStyle);
            }
        }

        private static string SafeLang()
        {
            try { return Localization.s_Language; } catch { return "?"; }
        }
    }

    // Логер: у бета-збірці (без символу DEV) виклики Msg повністю вирізаються компілятором разом з обчисленням тексту.
    // Warning/Error лишаються — це справжні проблеми, їх мало.
    internal sealed class ModLog
    {
        private readonly MelonLogger.Instance _l;
        internal ModLog(MelonLogger.Instance l) { _l = l; }
        [System.Diagnostics.Conditional("DEV")] public void Msg(string s) => _l.Msg(s);
        public void Info(string s) => _l.Msg(s);
        public void Warning(string s) => _l.Warning(s);
        public void Error(string s) => _l.Error(s);
    }

    internal static class Core
    {
        internal static float LastSceneInit = -100f;
        // Після завантаження сцени гра кілька секунд відновлює стан із сейву (години = 0, недуг «немає»).
        internal static bool Settled() => Time.unscaledTime - LastSceneInit > 6f;

        internal static bool InGame()
        {
            try { return GameManager.GetConditionComponent() != null && GameManager.GetTimeOfDayComponent() != null && !IsMenuScene(GameManager.m_ActiveScene); }
            catch { return false; }
        }

        internal static bool IsMenuScene(string s) =>
            string.IsNullOrEmpty(s) || s == "Empty" || s.StartsWith("MainMenu") || s.StartsWith("Boot");

        internal static string ModeName()
        {
            try { return ExperienceModeManager.GetCurrentExperienceModeType().ToString(); } catch { return "?"; }
        }

        // Мод діє лише в режимі «Страждання», коли увімкнений, і лише у світах, створених із модом.
        internal static bool Active()
        {
            if (DescentMod.S == null || !DescentMod.S.Enabled || State.Foreign) return false;
            try { return ExperienceModeManager.GetCurrentExperienceModeType() == ExperienceModeType.Misery; }
            catch { return false; }
        }

        internal static float HoursPlayed()
        {
            try { return GameManager.GetTimeOfDayComponent().GetHoursPlayedNotPaused(); } catch { return 0f; }
        }

        private static readonly Regex SceneSuffix =
            new(@"_(SANDBOX|Light|VFX|WILDLIFE|DARKWALKER|DEADMANWALKING|HUNTEDPART2|[A-Z0-9]+)$", RegexOptions.Compiled);

        internal static string SceneBase(string scene) => scene == null ? "" : SceneSuffix.Replace(scene, "");

        private static readonly Regex CloneSuffix = new(@"(\(Clone\)|\s*\(\d+\))+$", RegexOptions.Compiled);

        // "GEAR_Hammer (1)(Clone)" → "Hammer"
        internal static string GearName(string goName)
        {
            if (goName == null) return "";
            string n = CloneSuffix.Replace(goName.Trim(), "").Trim();
            return n.StartsWith("GEAR_") ? n.Substring(5) : n;
        }

        // Детермінований хеш → [0,1)
        internal static double Hash01(string s)
        {
            ulong h = 1469598103934665603UL;
            foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
            h ^= h >> 33; h *= 0xff51afd7ed558ccdUL; h ^= h >> 33;
            return (h >> 11) * (1.0 / (1UL << 53));
        }

        internal static string P(Vector3 v) => $"{v.x:0.0} {v.y:0.0} {v.z:0.0}";

        internal static string StatusLine()
        {
            try
            {
                var c = GameManager.GetConditionComponent();
                var bb = GameManager.GetBrokenBody();
                string speed = Movement.LastSpeed.ToString("0.00");
                return $"Descent {(Active() ? "ON" : "off")} | {ModeName()} | t={HoursPlayed():0.00}h | HP={c.m_CurrentHP:0.0}" +
                       $" | BB={(bb != null && bb.HasAffliction ? "yes" : "no")} x{(bb != null ? bb.m_DamageMultiplier : 0):0.0}" +
                       $" | next: {Afflictions.NextInfo()} | speed {speed} move+{(Movement.BoostOn ? DescentMod.S.MoveBonusPercent : 0)}%" +
                       $" | seed {State.Seed}";
            }
            catch (Exception e) { return "Descent status error: " + e.Message; }
        }
    }

    // Стан, що зберігається в сейві (ModData): зерно, знімок налаштувань луту, оброблені локації.
    internal static class State
    {
        private static readonly ModData.ModDataManager Data = new("Descent", false);

        internal class Snapshot
        {
            public int Seed { get; set; }
            public int ExtraHammers { get; set; }
            public int ExtraHacksaws { get; set; }
            public bool BedrollOn { get; set; }
            public int ExtraBedrolls { get; set; }
            public Dictionary<string, float> Keep { get; set; } = new();
            public List<string> Processed { get; set; } = new();
            public List<string> Applied { get; set; } = new();
            public List<string> Trimmed { get; set; } = new();
            public int MatchesPerBox { get; set; } = 12;
            public int Lives { get; set; } = -1; // -1: старий сейв, беремо з налаштувань
            public bool LivesOffsetDone { get; set; }
            public int Lanterns { get; set; } = -1;  // -1: старий сейв, беремо з налаштувань; 0 — ліхтарі ванільні
            public bool GracePending { get; set; }   // щойно відродились, відлік ще не почато
            public float GraceUntil { get; set; }    // година гри, до якої недуги Страждання зняті (0 — ні)
            public int[] Days { get; set; }          // дні недуг цього сейву; null — старий сейв, беремо з налаштувань один раз
            public int FoodRev { get; set; }         // 0 — старий сейв (їжа −35/−70), 1 — їжа −20/−40/−60 з калорійністю
            public bool Attached { get; set; }       // старий світ, підключений до мода: ванільний розклад недуг, лише ящики
            public BodyParams Body { get; set; }     // параметри тіла цього світу; null — сейв до 0.2.4, беремо з налаштувань один раз
        }

        // Параметри, що фіксуються для світу при створенні або підключенні.
        internal class BodyParams
        {
            public float BB { get; set; }
            public int Tea { get; set; }
            public int Stim { get; set; }
            public float Starve { get; set; }
            public float WJ { get; set; }
            public int SS { get; set; }
            public int Sleep { get; set; }
            public int Grace { get; set; }
            public int Plants { get; set; }

            internal static BodyParams FromSettings()
            {
                var s = DescentMod.S;
                return new BodyParams
                {
                    BB = s.BrokenBodyDamage, Tea = s.BirchTeaHealUnderBB, Stim = s.StimHealUnderBB, Starve = s.StarvationMultiplier,
                    WJ = s.RheumaticSprint, SS = s.SourStomachPenalty, Sleep = s.SleepRegenDelayHours, Grace = s.RespawnGraceDays, Plants = (int)s.Plants
                };
            }
        }

        // Параметри тіла поточного світу (до завантаження світу — з налаштувань).
        internal static BodyParams B
        {
            get
            {
                if (Cur == null) return BodyParams.FromSettings();
                if (Cur.Body == null) { Cur.Body = BodyParams.FromSettings(); Save(); DescentMod.Log.Info("[state] body settings fixed for this save"); }
                return Cur.Body;
            }
        }

        internal static bool Attached => Cur != null && Cur.Attached;

        internal static Snapshot Cur;
        internal static int Seed => Cur?.Seed ?? 0;
        private static string _loadedFor;

        // Поточний сейв створено без мода — мод його не чіпає.
        internal static bool Foreign;
        // Слот, який гра щойно створила для нової гри (SaveGameSystem.GenerateNewSaveName).
        internal static string NewSlot;

        // Сейви до 0.2.2: їжа була −35% / −70% лише за спавном. Тепер −20% / −40% разом із калорійністю («немає» лишається).
        // Ще не відвідані локації й не відкриті ящики підуть за новим рівнем; оброблені лишаються як є.
        private static void MigrateFood()
        {
            if (Cur.FoodRev >= 1) return;
            float old = Cur.Keep.TryGetValue("food", out var k) ? k : 1f;
            float now = old >= 0.99f ? 1f : Math.Abs(old - 0.65f) < 0.01f ? 0.80f : Math.Abs(old - 0.30f) < 0.01f ? 0.60f : old;
            Cur.Keep["food"] = now; Cur.FoodRev = 1; Save();
            DescentMod.Log.Info($"[state] food level migrated for this save: keep {old} -> {now}");
        }

        // Викликається, коли гравець уже в грі. Для нової гри створює знімок.
        internal static void Ensure()
        {
            string slot = SlotName();
            if ((Cur != null || Foreign) && _loadedFor == slot) return;
            _loadedFor = slot; Cur = null; Foreign = false;
            string raw = null;
            try { raw = Data.Load("state"); } catch (Exception e) { DescentMod.Log.Warning("ModData load failed: " + e.Message); }
            if (!string.IsNullOrEmpty(raw))
            {
                ConsumeAttach("world already has the mod");
                try { Cur = JsonSerializer.Deserialize<Snapshot>(raw); DescentMod.Log.Msg($"[state] loaded: seed {Cur.Seed}, processed {Cur.Processed.Count} locations"); MigrateFood(); return; }
                catch (Exception e) { DescentMod.Log.Warning("state parse failed: " + e.Message); }
            }
            // Даних мода немає. Це новий світ, якщо гра щойно створила цей слот (або в світі ще й пів години не минуло);
            // інакше — старий сейв без мода.
            bool fresh = slot == NewSlot || Core.HoursPlayed() < 0.5f;
            if (!fresh)
            {
                if (DescentMod.S.AttachOldWorld) { Attach(slot); return; }
                Foreign = true;
                DescentMod.Log.Info($"[state] save {slot} was created without the mod — the mod stays off for it");
                return;
            }
            ConsumeAttach("new world");
            var s = DescentMod.S;
            Cur = new Snapshot
            {
                Seed = new System.Random().Next(1, int.MaxValue),
                ExtraHammers = s.HammerCount - 2,
                ExtraHacksaws = s.HacksawCount - 2,
                BedrollOn = s.BedrollEnabled,
                ExtraBedrolls = s.BedrollCount - 2,
                MatchesPerBox = s.MatchesPerBox,
                Lives = s.CheatDeathLives,
                Lanterns = DescentSettings.Lanterns(s.Tools),
                Days = Afflictions.SettingsDays(),
                FoodRev = 1,
                Body = BodyParams.FromSettings(),
                Keep = new Dictionary<string, float>
                {
                    ["tools"] = DescentSettings.Keep(s.Tools), ["outer"] = DescentSettings.Keep(s.OuterClothing),
                    ["inner"] = DescentSettings.Keep(s.InnerClothing), ["meds"] = DescentSettings.Keep(s.Medicine),
                    ["food"] = DescentSettings.FoodKeep(s.Food)
                }
            };
            DescentMod.Log.Msg($"[state] NEW game plan: seed {Cur.Seed}, extra hammers {Cur.ExtraHammers}, hacksaws {Cur.ExtraHacksaws}, bedroll {(Cur.BedrollOn ? "on +" + Cur.ExtraBedrolls : "off")}, matches/box {Cur.MatchesPerBox}, lives {Cur.Lives}, lanterns {Cur.Lanterns}, keep {JsonSerializer.Serialize(Cur.Keep)}");
            Save();
        }

        // Підключення старого світу: правила тіла, Обман смерті, калорійність і ще не відкриті ящики.
        // Розклад недуг, локації, рослини, сірники й ключові предмети лишаються ванільними.
        internal static void Attach(string slot)
        {
            var s = DescentMod.S;
            Cur = new Snapshot
            {
                Seed = new System.Random().Next(1, int.MaxValue),
                Attached = true,
                BedrollOn = false, Lanterns = 0,
                MatchesPerBox = 12,   // сірники в старому світі не чіпаємо
                Lives = s.CheatDeathLives,
                FoodRev = 1,
                Body = BodyParams.FromSettings(),
                Keep = new Dictionary<string, float>
                {
                    ["tools"] = DescentSettings.Keep(s.Tools), ["outer"] = DescentSettings.Keep(s.OuterClothing),
                    ["inner"] = DescentSettings.Keep(s.InnerClothing), ["meds"] = DescentSettings.Keep(s.Medicine),
                    ["food"] = DescentSettings.FoodKeep(s.Food)
                }
            };
            _loadedFor = slot; Foreign = false;
            Save();
            DescentMod.Log.Info($"[state] old world {slot} attached to the mod: keep {JsonSerializer.Serialize(Cur.Keep)}, lives {Cur.Lives}");
            ConsumeAttach(null);
        }

        // Перемикач «Підключити старий світ» одноразовий: вимикаємо після першого ж завантаженого світу.
        internal static void ConsumeAttach(string why)
        {
            var s = DescentMod.S;
            if (s == null || !s.AttachOldWorld) return;
            s.AttachOldWorld = false;
            try { s.Save(); s.RefreshGUI(); } catch (Exception e) { DescentMod.Log.Warning("attach toggle save: " + e.Message); }
            if (why != null) DescentMod.Log.Info($"[state] attach toggle reset: {why}");
        }

        // Перемикач увімкнули в меню паузи: діє на поточний світ.
        internal static void CheckAttach()
        {
            var s = DescentMod.S;
            if (s == null || !s.AttachOldWorld || !Core.InGame()) return;
            string slot = SlotName();
            if (_loadedFor != slot) return;                  // світ ще не розпізнано — вирішить Ensure
            if (Foreign) Attach(slot);
            else ConsumeAttach("world already has the mod");
        }

        internal static void Reset()
        {
            if (Cur != null || Foreign) DescentMod.Log.Msg($"[state] reset (main menu), was {_loadedFor}");
            Cur = null; _loadedFor = null; Foreign = false;
        }

        internal static void Save()
        {
            try { Data.Save(JsonSerializer.Serialize(Cur), "state"); }
            catch (Exception e) { DescentMod.Log.Warning("ModData save failed: " + e.Message); }
        }

        internal static string SlotName()
        {
            try { return SaveGameSystem.GetCurrentSaveName(); } catch { return "?"; }
        }
    }

    // Гра створює ім'я слота лише для нової гри — так ми відрізняємо новий світ від старого сейву без мода.
    // Метод нічого не повертає: нове ім'я беремо з поточного слота після нього.
    [HarmonyLib.HarmonyPatch(typeof(SaveGameSystem), nameof(SaveGameSystem.GenerateNewSaveName))]
    internal static class Patch_NewSaveName
    {
        private static void Postfix()
        {
            try { State.NewSlot = SaveGameSystem.GetCurrentSaveName(); } catch { }
            DescentMod.Log.Msg($"[state] new game slot: {State.NewSlot}");
        }
    }
}
