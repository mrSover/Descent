using System.Reflection;
using ModSettings;

namespace Descent
{
    public enum Preset { Easy, Medium, Hard, Misery, Custom }
    public enum LootLevel { Vanilla, Minus35, Minus70, None }
    // Їжа: −20% / −40% / −60% / немає. Назви Minus35/Minus70 лишились від старих рівнів — так їх пише Descent.json.
    public enum FoodLevel { Vanilla, Minus35, Minus70, Minus60, None }
    // Інструменти й посуд не можна прибрати повністю.
    public enum ToolsLevel { Vanilla, Minus35, Minus70 }
    public enum PlantLevel { Low, Medium, High }
    public enum SearchSpeed { Vanilla, Accelerated, Fast }
    public enum StartLootLevel { Vanilla, NoUnderwear, Minimal, Nothing }

    // Назви полів — ключі DSC_*; текст підставляє Loc (за мовою гри).
    internal class DescentSettings : JsonModSettings
    {
        [Section("DSC_SEC_MAIN", Localize = true)]
        [Name("DSC_ENABLED", Localize = true)]
        [Description("DSC_ENABLED_D")]
        public bool Enabled = true;

        [Name("DSC_ATTACH", Localize = true)]
        [Description("DSC_ATTACH_D")]
        public bool AttachOldWorld = false;

        [Name("DSC_PRESET", Localize = true)]
        [Description("DSC_PRESET_D")]
        [Choice("DSC_P_EASY", "DSC_P_MEDIUM", "DSC_P_HARD", "DSC_P_MISERY", "DSC_P_CUSTOM", Localize = true)]
        public Preset Preset = Preset.Medium;

        [Section("DSC_SEC_AFFL", Localize = true)]
        [Name("DSC_D_WC", Localize = true)] [Slider(0, 120)] public int DayWeakConstitution = 5;
        [Name("DSC_D_SS", Localize = true)] [Slider(0, 120)] public int DaySourStomach = 10;
        [Name("DSC_D_PC", Localize = true)] [Slider(0, 120)] public int DayPoorCirculation = 20;
        [Name("DSC_D_WJ", Localize = true)] [Slider(0, 120)] public int DayWeakJoints = 30;
        [Name("DSC_D_US", Localize = true)] [Slider(0, 120)] public int DayUnsettledSleep = 30;
        [Name("DSC_D_BB", Localize = true)] [Slider(0, 120)] public int DayBrokenBody = 40;

        [Section("DSC_SEC_LOOT", Localize = true)]
        // Загальна кількість на світ: 2 гарантовані (у 2 з 3 локацій) + решта в інших локаціях.
        [Name("DSC_X_HAMMER", Localize = true)] [Description("DSC_X_HAMMER_D")] [Slider(2, 8)]
        public int HammerCount = 5;
        [Name("DSC_X_HACKSAW", Localize = true)] [Description("DSC_X_HACKSAW_D")] [Slider(2, 8)]
        public int HacksawCount = 5;
        [Name("DSC_BEDROLL", Localize = true)]
        public bool BedrollEnabled = true;
        [Name("DSC_X_BEDROLL", Localize = true)] [Description("DSC_X_BEDROLL_D")] [Slider(2, 6)]
        public int BedrollCount = 4;
        [Name("DSC_L_TOOLS", Localize = true)] [Description("DSC_L_TOOLS_D")]
        [Choice("DSC_LV_VAN", "DSC_LV_35", "DSC_LV_70", Localize = true)] public ToolsLevel Tools = ToolsLevel.Minus35;
        [Name("DSC_L_OUTER", Localize = true)] [Description("DSC_L_OUTER_D")]
        [Choice("DSC_LV_VAN", "DSC_LV_35", "DSC_LV_70", "DSC_LV_NONE", Localize = true)] public LootLevel OuterClothing = LootLevel.Minus70;
        [Name("DSC_L_INNER", Localize = true)] [Description("DSC_L_INNER_D")]
        [Choice("DSC_LV_VAN", "DSC_LV_35", "DSC_LV_70", "DSC_LV_NONE", Localize = true)] public LootLevel InnerClothing = LootLevel.Minus35;
        [Name("DSC_L_MEDS", Localize = true)] [Description("DSC_L_MEDS_D")]
        [Choice("DSC_LV_VAN", "DSC_LV_35", "DSC_LV_70", "DSC_LV_NONE", Localize = true)] public LootLevel Medicine = LootLevel.Minus35;
        [Name("DSC_L_FOOD", Localize = true)] [Description("DSC_L_FOOD_D")]
        [Choice("DSC_LV_VAN", "DSC_LV_20", "DSC_LV_40", "DSC_LV_60", "DSC_LV_NONE", Localize = true)] public FoodLevel Food = FoodLevel.Minus35;
        [Name("GAMEPLAY_CustomModePlantSpawnFreq", Localize = true)] [Description("GAMEPLAY_CustomModeTooltipPlantSpawnFreq")]
        [Choice("GAMEPLAY_Low", "GAMEPLAY_Medium", "GAMEPLAY_High", Localize = true)] public PlantLevel Plants = PlantLevel.High;
        [Name("DSC_STARTLOOT", Localize = true)] [Description("DSC_STARTLOOT_D")]
        [Choice("DSC_SL_VAN", "DSC_SL_NOUW", "DSC_SL_MIN", "DSC_SL_NONE", Localize = true)] public StartLootLevel StartLoot = StartLootLevel.NoUnderwear;
        [Name("DSC_MATCHES", Localize = true)] [Description("DSC_MATCHES_D")] [Slider(2, 10)]
        public int MatchesPerBox = 8;

        [Section("DSC_SEC_BODY", Localize = true)]
        [Name("DSC_BB_DMG", Localize = true)] [Description("DSC_BB_DMG_D")] [Slider(1f, 2f, 11, NumberFormat = "{0:F1}")]
        public float BrokenBodyDamage = 1.7f;
        [Name("DSC_BB_TEA", Localize = true)] [Slider(0, 5)] public int BirchTeaHealUnderBB = 3;
        [Name("DSC_BB_STIM", Localize = true)] [Slider(0, 15)] public int StimHealUnderBB = 10;
        [Name("DSC_STARVE", Localize = true)] [Slider(1f, 3f, 21, NumberFormat = "{0:F1}")]
        public float StarvationMultiplier = 2f;
        [Name("DSC_WJ_SPRINT", Localize = true)] [Description("DSC_WJ_SPRINT_D")] [Slider(0.5f, 1f, 11, NumberFormat = "{0:F2}")]
        public float RheumaticSprint = 0.80f;
        [Name("DSC_SS_PEN", Localize = true)] [Description("DSC_SS_PEN_D")]
        [Slider(10, 50, NumberFormat = "{0:D}%")]
        public int SourStomachPenalty = 25;
        [Name("DSC_SLEEPDELAY", Localize = true)] [Description("DSC_SLEEPDELAY_D")] [Slider(0, 5)]
        public int SleepRegenDelayHours = 2;
        [Name("DSC_LIVES", Localize = true)] [Description("DSC_LIVES_D")] [Choice("0", "1", "2", "3")]
        public int CheatDeathLives = 2;
        [Name("DSC_GRACE", Localize = true)] [Description("DSC_GRACE_D")] [Slider(0, 7)]
        public int RespawnGraceDays = 4;
        [Name("DSC_WALK", Localize = true)] [Description("DSC_WALK_D")] [Slider(0, 20)]
        public int MoveBonusPercent = 13;
        [Name("DSC_RANDSTART", Localize = true)] [Description("DSC_RANDSTART_D")]
        public bool RandomStart = true;
        [Name("DSC_SEARCH", Localize = true)] [Description("DSC_SEARCH_D")]
        [Choice("DSC_SR_VAN", "DSC_SR_ACC", "DSC_SR_FAST", Localize = true)]
        public SearchSpeed ContainerSearch = SearchSpeed.Accelerated;

        // Стан перемикача «Підключити до старого світу» в меню (для підказок луту).
        internal static bool AttachShown;

        private bool _applying;

        // Після завантаження пересинхронізуємо пресет: так приховані й нові поля (ліхтарі тощо) завжди відповідають пресету.
        internal DescentSettings() : base("Descent")
        {
            if (Preset != Preset.Custom) { _applying = true; try { ApplyPreset(Preset); } finally { _applying = false; } }
            UpdateVisibility();
        }

        // Кількість спальників — лише коли спальники увімкнені; перепочинок — лише коли є життя для обману смерті.
        // Під час зміни поля значення передаємо явно: гра може ще не записати його в поле.
        // Поки ввімкнено «Підключити старий світ», ховаємо те, що до старого світу не застосовується.
        private static readonly string[] NotForOldWorld =
        {
            nameof(DayWeakConstitution), nameof(DaySourStomach), nameof(DayPoorCirculation), nameof(DayWeakJoints),
            nameof(DayUnsettledSleep), nameof(DayBrokenBody), nameof(HammerCount), nameof(HacksawCount), nameof(BedrollEnabled),
            nameof(Plants), nameof(StartLoot), nameof(MatchesPerBox), nameof(RandomStart)
        };

        private void UpdateVisibility(bool? bedroll = null, int? lives = null, bool? attach = null)
        {
            try
            {
                bool old = attach ?? AttachOldWorld;
                AttachShown = old;
                foreach (var f in NotForOldWorld) SetFieldVisible(f, !old);
                SetFieldVisible(nameof(BedrollCount), !old && (bedroll ?? BedrollEnabled));
                SetFieldVisible(nameof(RespawnGraceDays), !old && (lives ?? CheatDeathLives) > 0);
            }
            catch (System.Exception e) { MelonLoader.MelonLogger.Warning("[settings] visibility: " + e.Message); }
        }

        // Поля, якими керує пресет: ручна зміна будь-якого з них перемикає пресет на «Свій».
        private static readonly string[] PresetFields =
        {
            nameof(DayWeakConstitution), nameof(DaySourStomach), nameof(DayPoorCirculation), nameof(DayWeakJoints),
            nameof(DayUnsettledSleep), nameof(DayBrokenBody), nameof(HammerCount), nameof(HacksawCount), nameof(BedrollEnabled), nameof(BedrollCount), nameof(Tools),
            nameof(OuterClothing), nameof(InnerClothing), nameof(Medicine), nameof(Food), nameof(Plants), nameof(StartLoot), nameof(MatchesPerBox), nameof(RandomStart), nameof(ContainerSearch), nameof(SourStomachPenalty), nameof(MoveBonusPercent), nameof(RheumaticSprint), nameof(SleepRegenDelayHours), nameof(CheatDeathLives), nameof(RespawnGraceDays), nameof(BrokenBodyDamage), nameof(StarvationMultiplier)
        };

        protected override void OnChange(FieldInfo field, object oldValue, object newValue)
        {
            if (field.Name == nameof(BedrollEnabled)) UpdateVisibility(bedroll: (bool)newValue);
            if (field.Name == nameof(CheatDeathLives)) UpdateVisibility(lives: (int)newValue);
            if (field.Name == nameof(AttachOldWorld)) { UpdateVisibility(attach: (bool)newValue); return; }
            if (_applying || Equals(oldValue, newValue)) return;
            // Перепочинок іде за кількістю життів, а не за пресетом: інакше «Свій» з іншими життями давав би чужий перепочинок.
            if (field.Name == nameof(CheatDeathLives))
            {
                _applying = true; RespawnGraceDays = GraceFor((int)newValue); if (Preset != Preset.Custom) Preset = Preset.Custom; _applying = false;
                Refresh();
                return;
            }
            if (field.Name == nameof(Preset))
            {
                var p = (Preset)newValue;
                if (p != Preset.Custom) { ApplyPreset(p); Refresh(); UpdateVisibility(); }
                return;
            }
            if (System.Array.IndexOf(PresetFields, field.Name) >= 0 && Preset != Preset.Custom)
            {
                _applying = true; Preset = Preset.Custom; _applying = false;
                Refresh();
            }
        }

        // RefreshGUI сам викликає OnChange для кожного поля — глушимо, інакше пресет стає «Свій».
        private void Refresh() { _applying = true; try { RefreshGUI(); } finally { _applying = false; } }

        internal void ApplyPreset(Preset p)
        {
            _applying = true;
            switch (p)
            {
                case Preset.Easy:
                    Days(5, 15, 25, 35, 45, 55); Keys(7, 7, true, 5);
                    Tools = ToolsLevel.Minus35; OuterClothing = LootLevel.Minus35; InnerClothing = LootLevel.Minus35;
                    Medicine = LootLevel.Minus35; Food = FoodLevel.Minus35; Plants = PlantLevel.High; StarvationMultiplier = 1.5f;
                    StartLoot = StartLootLevel.Vanilla; MatchesPerBox = 10; RandomStart = true; ContainerSearch = SearchSpeed.Fast; SourStomachPenalty = 20; MoveBonusPercent = 15; RheumaticSprint = 0.85f; SleepRegenDelayHours = 1; CheatDeathLives = 3; RespawnGraceDays = GraceFor(3); BrokenBodyDamage = 1.6f;
                    break;
                case Preset.Medium:
                    Days(5, 10, 20, 30, 30, 40); Keys(5, 5, true, 4);
                    Tools = ToolsLevel.Minus35; OuterClothing = LootLevel.Minus70; InnerClothing = LootLevel.Minus35;
                    Medicine = LootLevel.Minus35; Food = FoodLevel.Minus35; Plants = PlantLevel.High; StarvationMultiplier = 2f;
                    StartLoot = StartLootLevel.NoUnderwear; MatchesPerBox = 8; RandomStart = true; ContainerSearch = SearchSpeed.Accelerated; SourStomachPenalty = 25; MoveBonusPercent = 13; RheumaticSprint = 0.80f; SleepRegenDelayHours = 2; CheatDeathLives = 2; RespawnGraceDays = GraceFor(2); BrokenBodyDamage = 1.7f;
                    break;
                case Preset.Hard:
                    Days(0, 5, 10, 25, 25, 35); Keys(4, 4, true, 2);
                    Tools = ToolsLevel.Minus70; OuterClothing = LootLevel.None; InnerClothing = LootLevel.Minus70;
                    Medicine = LootLevel.Minus70; Food = FoodLevel.Minus70; Plants = PlantLevel.Medium; StarvationMultiplier = 2f;
                    StartLoot = StartLootLevel.Minimal; MatchesPerBox = 6; RandomStart = true; ContainerSearch = SearchSpeed.Accelerated; SourStomachPenalty = 33; MoveBonusPercent = 10; RheumaticSprint = 0.75f; SleepRegenDelayHours = 3; CheatDeathLives = 1; RespawnGraceDays = GraceFor(1); BrokenBodyDamage = 1.8f;
                    break;
                case Preset.Misery:
                    Days(0, 5, 10, 15, 15, 20); Keys(2, 2, false, 2);
                    Tools = ToolsLevel.Minus70; OuterClothing = LootLevel.None; InnerClothing = LootLevel.Minus70;
                    Medicine = LootLevel.None; Food = FoodLevel.Minus60; Plants = PlantLevel.Medium; StarvationMultiplier = 2.5f;
                    StartLoot = StartLootLevel.Minimal; MatchesPerBox = 4; RandomStart = true; ContainerSearch = SearchSpeed.Accelerated; SourStomachPenalty = 40; MoveBonusPercent = 7; RheumaticSprint = 0.70f; SleepRegenDelayHours = 4; CheatDeathLives = 0; RespawnGraceDays = GraceFor(0); BrokenBodyDamage = 1.9f;
                    break;
            }
            Preset = p;
            _applying = false;
            UpdateVisibility();
        }

        private void Keys(int hammers, int hacksaws, bool bedroll, int bedrolls)
        {
            HammerCount = hammers; HacksawCount = hacksaws; BedrollEnabled = bedroll; BedrollCount = bedrolls;
        }

        private void Days(int wc, int ss, int pc, int wj, int us, int bb)
        {
            DayWeakConstitution = wc; DaySourStomach = ss; DayPoorCirculation = pc;
            DayWeakJoints = wj; DayUnsettledSleep = us; DayBrokenBody = bb;
        }

        // Перепочинок після відродження (днів) за кількістю життів: 3 → 5, 2 → 4, 1 → 3, 0 → 0.
        internal static int GraceFor(int lives) => lives switch { >= 3 => 5, 2 => 4, 1 => 3, _ => 0 };

        // Штормових ліхтарів у світі: −35% → 4, −70% → 3; ваніль → 0 (мод ліхтарі не чіпає).
        internal static int Lanterns(ToolsLevel l) => l switch { ToolsLevel.Minus35 => 4, ToolsLevel.Minus70 => 3, _ => 0 };

        internal static float Keep(ToolsLevel l) => Keep((LootLevel)(int)l);

        // Їжа: −20% / −40% / −60% (спавн і калорійність), «немає» — уся знайдена їжа прибирається (не в пресетах).
        internal static float FoodKeep(FoodLevel l) => l switch
        {
            FoodLevel.Vanilla => 1f, FoodLevel.Minus35 => 0.80f, FoodLevel.Minus70 => 0.60f, FoodLevel.Minus60 => 0.40f, _ => 0f
        };

        internal static float Keep(LootLevel l) => l switch
        {
            LootLevel.Vanilla => 1f, LootLevel.Minus35 => 0.65f, LootLevel.Minus70 => 0.30f, _ => 0f
        };

        internal static float PlantModifier(PlantLevel l) => l switch
        {
            PlantLevel.Low => 0.5f, PlantLevel.Medium => 0.75f, _ => 1f
        };
    }
}
