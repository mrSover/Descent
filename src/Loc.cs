using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;

namespace Descent
{
    // Переклади меню. Мова — за мовою гри (Localization.s_Language); невідома мова → англійська.
    internal static class Loc
    {
        // ключ → (en, ru, uk)
        private static readonly Dictionary<string, string[]> T = new()
        {
            ["DSC_SEC_MAIN"] = new[] { "Descent: New Difficulties", "Descent: New Difficulties", "Descent: New Difficulties" },
            ["DSC_ENABLED"] = new[] { "Enable Descent", "Включить Descent", "Увімкнути Descent" },
            ["DSC_ENABLED_D"] = new[] { "Changes the Misery experience. Other modes are not affected.", "Меняет режим «Страдания». Другие режимы не затрагиваются.", "Змінює режим «Страждання». Інші режими не змінюються." },
            ["DSC_PRESET"] = new[] { "Preset", "Пресет", "Пресет" },
            ["DSC_PRESET_D"] = new[] { "Sets affliction days and loot at once. Any field can still be changed by hand.", "Сразу задаёт дни недугов и лут. Любое поле можно изменить вручную.", "Одразу задає дні ефектів і лут. Будь-яке поле можна змінити вручну." },
            ["DSC_P_EASY"] = new[] { "Struggle", "Борьба", "Боротьба" },
            ["DSC_P_MEDIUM"] = new[] { "Torment", "Мучения", "Муки" },
            ["DSC_P_HARD"] = new[] { "Agony", "Агония", "Агонія" },
            ["DSC_P_MISERY"] = new[] { "Oblivion", "Забвение", "Забуття" },
            ["DSC_P_CUSTOM"] = new[] { "Custom", "Свой", "Свій" },

            ["DSC_SEC_AFFL"] = new[] { "Misery afflictions (day of onset, new game only)", "Недуги страданий (день появления, только для новой игры)", "Ефекти страждань (день появи, лише для нової гри)" },
            ["DSC_D_WC"] = new[] { "{GAMEPLAY_WeakConstitution}", "{GAMEPLAY_WeakConstitution}", "{GAMEPLAY_WeakConstitution}" },
            ["DSC_D_SS"] = new[] { "{GAMEPLAY_SourStomach}", "{GAMEPLAY_SourStomach}", "{GAMEPLAY_SourStomach}" },
            ["DSC_D_PC"] = new[] { "{GAMEPLAY_PoorCirculation}", "{GAMEPLAY_PoorCirculation}", "{GAMEPLAY_PoorCirculation}" },
            ["DSC_D_WJ"] = new[] { "{GAMEPLAY_WeakJoints}", "{GAMEPLAY_WeakJoints}", "{GAMEPLAY_WeakJoints}" },
            ["DSC_D_US"] = new[] { "{GAMEPLAY_UnsettledSleep}", "{GAMEPLAY_UnsettledSleep}", "{GAMEPLAY_UnsettledSleep}" },
            ["DSC_D_BB"] = new[] { "{GAMEPLAY_BrokenBody}", "{GAMEPLAY_BrokenBody}", "{GAMEPLAY_BrokenBody}" },

            ["DSC_SEC_LOOT"] = new[] { "World loot", "Лут в мире", "Лут у світі" },
            ["DSC_L_TOOLS"] = new[] { "Tools and cookware", "Инструменты и посуда", "Інструменти і посуд" },
            ["DSC_L_TOOLS_D"] = new[] { "Prybar, simple and quality tools, can opener, cooking pot, skillet, recycled can. Sewing kits and whetstones are found in worse condition.", "Гвоздодёр, простые и качественные инструменты, консервный нож, котелок, сковорода, пустая банка. Ухудшение состояния швейных наборов и точильных камней.", "Лом, прості та якісні інструменти, консервний ніж, каструля, сковорідка, бляшанка. Погіршення стану швейних наборів і точильних каменів." },
            ["DSC_L_OUTER"] = new[] { "Outer clothing", "Верхняя одежда", "Верхній одяг" },
            ["DSC_L_OUTER_D"] = new[] { "Coats, pants, boots, gloves, hats — can be crafted.", "Куртки, штаны, ботинки, перчатки, шапки — можно скрафтить.", "Куртки, штани, черевики, рукавиці, шапки — можна скрафтити." },
            ["DSC_L_INNER"] = new[] { "Inner clothing", "Нижняя одежда", "Спідній одяг" },
            ["DSC_L_INNER_D"] = new[] { "Shirts, sweaters, long johns, socks — cannot be crafted.", "Рубашки, свитеры, термобельё, носки — не крафтятся.", "Сорочки, светри, термобілизна, шкарпетки — не крафтяться." },
            ["DSC_L_MEDS"] = new[] { "Medicine", "Лекарства", "Ліки" },
            ["DSC_L_MEDS_D"] = new[] { "Except the emergency stim.", "Кроме адреналина.", "Крім стимулятора." },
            ["DSC_L_FOOD"] = new[] { "World food: frequency and calories", "Частота и калорийность еды в мире", "Частота і калорійність їжі у світі" },
            ["DSC_L_COOK"] = new[] { "Cookware", "Посуда", "Посуд" },
            ["DSC_L_COOK_D"] = new[] { "Cooking pots, skillets, recycled cans.", "Кастрюли, сковороды, жестяные банки.", "Каструлі, пательні, бляшанки." },
            ["DSC_LV_VAN"] = new[] { "Vanilla", "Ваниль", "Ваніль" },
            ["DSC_LV_20"] = new[] { "-20%", "-20%", "-20%" },
            ["DSC_LV_35"] = new[] { "-35%", "-35%", "-35%" },
            ["DSC_LV_40"] = new[] { "-40%", "-40%", "-40%" },
            ["DSC_LV_60"] = new[] { "-60%", "-60%", "-60%" },
            ["DSC_LV_70"] = new[] { "-70%", "-70%", "-70%" },
            ["DSC_LV_NONE"] = new[] { "None", "Нет", "Немає" },
            ["DSC_STARTLOOT"] = new[] { "Starting gear", "Стартовое снаряжение", "Стартове спорядження" },
            ["DSC_STARTLOOT_D"] = new[] { "Minimal: T-shirt, jeans, running shoes (worn) and a recycled can.", "Минимум: футболка, джинсы, кроссовки (надеты) и пустая банка.", "Мінімум: футболка, джинси, кросівки (вдягнені) і бляшанка." },
            ["DSC_SL_VAN"] = new[] { "Vanilla", "Ваниль", "Ваніль" },
            ["DSC_SL_NOUW"] = new[] { "No long johns and socks", "Без кальсон и носков", "Без кальсон і шкарпеток" },
            ["DSC_SL_MIN"] = new[] { "Minimal", "Минимум", "Мінімум" },
            ["DSC_SL_NONE"] = new[] { "Nothing", "Ничего", "Нічого" },
            ["DSC_LIVES"] = new[] { "{GAMEPLAY_CheatDeath}: lives", "{GAMEPLAY_CheatDeath}: жизней", "{GAMEPLAY_CheatDeath}: життів" },
            ["DSC_LIVES_D"] = new[] { "Misery has none in vanilla. Rules as in Interloper: recovery camp, lost items, temporary affliction. Applied at new game.", "В ванильном Страдании их нет. Правила как в Незваном госте: лагерь восстановления, потеря вещей, временная хворь. Применяется при новой игре.", "У ванільному Стражданні їх немає. Правила як у Незваному гості: табір відновлення, втрата речей, тимчасова недуга. Застосовується при новій грі." },
            ["DSC_GRACE"] = new[] { "{GAMEPLAY_CheatDeath}: respite (days)", "{GAMEPLAY_CheatDeath}: передышка (дней)", "{GAMEPLAY_CheatDeath}: перепочинок (днів)" },
            ["DSC_GRACE_D"] = new[] { "After respawn all Misery afflictions are lifted and return together after this many days. 0 = right away.", "После возрождения все хвори Страдания снимаются и возвращаются вместе через столько дней. 0 = сразу.", "Після відродження всі недуги Страждання знімаються і повертаються разом через стільки днів. 0 = одразу." },
            ["DSC_MATCHES"] = new[] { "Matches per box", "Спичек в коробке", "Сірників у коробці" },
            ["DSC_MATCHES_D"] = new[] { "Number of boxes is unchanged. Vanilla: 12. Applied at new game.", "Количество коробок не меняется. Ваниль: 12. Применяется при новой игре.", "Кількість коробок не змінюється. Ваніль: 12. Застосовується при новій грі." },

            ["DSC_SEC_BODY"] = new[] { "Body", "Тело", "Тіло" },
            ["DSC_BB_DMG"] = new[] { "{GAMEPLAY_BrokenBody}: damage multiplier", "{GAMEPLAY_BrokenBody}: множитель урона", "{GAMEPLAY_BrokenBody}: множник шкоди" },
            ["DSC_BB_DMG_D"] = new[] { "Vanilla: 2.0", "Ваниль: 2.0", "Ваніль: 2.0" },
            ["DSC_BB_TEA"] = new[] { "{GAMEPLAY_BrokenBody}: {GAMEPLAY_BirchbarkTea} heal, %", "{GAMEPLAY_BrokenBody}: {GAMEPLAY_BirchbarkTea}, %", "{GAMEPLAY_BrokenBody}: {GAMEPLAY_BirchbarkTea}, %" },
            ["DSC_BB_STIM"] = new[] { "{GAMEPLAY_BrokenBody}: {GAMEPLAY_EmergencyStim} heal, %", "{GAMEPLAY_BrokenBody}: {GAMEPLAY_EmergencyStim}, %", "{GAMEPLAY_BrokenBody}: {GAMEPLAY_EmergencyStim}, %" },
            ["DSC_STARVE"] = new[] { "Starvation damage multiplier", "Множитель урона от голода", "Множник шкоди від голоду" },
            ["DSC_SS_PEN"] = new[] { "{GAMEPLAY_SourStomach}: max calorie penalty", "{GAMEPLAY_SourStomach}: штраф к макс. сытости", "{GAMEPLAY_SourStomach}: штраф до макс. ситості" },
            ["DSC_SS_PEN_D"] = new[] { "Share of the max calorie store (2500 kcal) removed. Vanilla: 40%", "Доля от макс. запаса калорий (2500 ккал). Ваниль: 40%", "Частка від максимального запасу калорій (2500 ккал). Ваніль: 40%" },
            ["DSC_SLEEPDELAY"] = new[] { "Sleep: hours before healing starts", "Сон: часов до начала лечения", "Сон: годин до початку лікування" },
            ["DSC_SLEEPDELAY_D"] = new[] { "First N hours of each sleep restore no condition", "Первые N часов сна не восстанавливают состояние", "Перші N годин кожного сну не відновлюють стан" },
            ["DSC_SEARCH"] = new[] { "Container search speed", "Скорость обыска", "Швидкість обшуку" },
            ["DSC_SEARCH_D"] = new[] { "Vanilla: 2 s. Accelerated: 1 s. Fast: 0.5 s (like already searched containers).", "Ваниль: 2 с. Ускоренно: 1 с. Быстро: 0,5 с (как у уже обысканных).", "Ваніль: 2 с. Пришвидшено: 1 с. Швидко: 0,5 с (як у вже обшуканих)." },
            ["DSC_SR_VAN"] = new[] { "Vanilla", "Ваниль", "Ваніль" },
            ["DSC_SR_ACC"] = new[] { "Accelerated", "Ускоренно", "Пришвидшено" },
            ["DSC_SR_FAST"] = new[] { "Fast", "Быстро", "Швидко" },
            ["DSC_X_HAMMER"] = new[] { "Heavy hammers per world", "Тяжёлых молотов на мир", "Важких молотів на світ" },
            ["DSC_X_HAMMER_D"] = new[] { "2 guaranteed hammers lie in: Hushed River Valley, Ash Canyon, Blackrock", "2 гарантированных молота лежат на локациях: Долина Тихой реки, Пепельный каньон, Чёрный камень", "2 гарантовані молоти лежать на локаціях: Долина Тихої річки, Попелястий каньйон, Чорний камінь" },
            ["DSC_X_HACKSAW"] = new[] { "Hacksaws per world", "Ножовок на мир", "Ножівок на світ" },
            ["DSC_X_HACKSAW_D"] = new[] { "2 guaranteed hacksaws lie in: Timberwolf Mountain, Desolation Point, Hushed River Valley", "2 гарантированные ножовки лежат на локациях: Волчья гора, Зона запустения, Долина Тихой реки", "2 гарантовані ножівки лежать на локаціях: Вовча гора, Зона запустіння, Долина Тихої річки" },
            ["DSC_BEDROLL"] = new[] { "Bedrolls", "Спальники", "Спальники" },
            ["DSC_X_BEDROLL"] = new[] { "Bedrolls per world", "Спальников на мир", "Спальників на світ" },
            ["DSC_X_BEDROLL_D"] = new[] { "2 guaranteed bedrolls lie in: Mountain Town, Blackrock, Bleak Inlet", "2 гарантированных спальника лежат на локациях: Милтон, Чёрный камень, Бледная бухта", "2 гарантовані спальники лежать на локаціях: Мілтон, Чорний камінь, Бліда бухта" },
            ["DSC_WJ_SPRINT"] = new[] { "{GAMEPLAY_WeakJoints}: sprint speed", "{GAMEPLAY_WeakJoints}: скорость бега", "{GAMEPLAY_WeakJoints}: швидкість бігу" },
            ["DSC_WJ_SPRINT_D"] = new[] { "Vanilla: 0.6. Stacks with the movement bonus.", "Ваниль: 0.6. Складывается с бонусом передвижения.", "Ваніль: 0.6. Множиться з бонусом пересування." },
            ["DSC_WALK"] = new[] { "Movement speed bonus, %", "Бонус скорости передвижения, %", "Бонус швидкості пересування, %" },
            ["DSC_WALK_D"] = new[] { "One multiplier for walking, sprinting and crouching.", "Один множитель для ходьбы, бега и подкрадывания.", "Один множник для ходьби, бігу і підкрадання." },
            ["DSC_RANDSTART"] = new[] { "Random start location", "Случайное место старта", "Випадкове місце старту" },
            ["DSC_RANDSTART_D"] = new[] { "Start region is picked from the Interloper list.", "Регион старта выбирается из списка Незваного гостя.", "Регіон старту вибирається зі списку Незваного гостя." },

            ["DSC_SEC_DEBUG"] = new[] { "Debug", "Отладка", "Налагодження" },
            ["DSC_TIMEUNIT"] = new[] { "Affliction time unit", "Единица времени недугов", "Одиниця часу ефектів" },
            ["DSC_TIMEUNIT_D"] = new[] { "Minutes = in-game minutes instead of days, for testing.", "Минуты = игровые минуты вместо дней, для теста.", "Хвилини = ігрові хвилини замість днів, для тесту." },
            ["DSC_TU_DAYS"] = new[] { "Days", "Дни", "Дні" },
            ["DSC_TU_MIN"] = new[] { "Minutes (test)", "Минуты (тест)", "Хвилини (тест)" },
        };

        internal static int LangIndex()
        {
            string lang = null;
            try { lang = Localization.s_Language; } catch { }
            if (string.IsNullOrEmpty(lang)) return 0;
            lang = lang.ToLowerInvariant();
            if (lang.Contains("ukrain") || lang.StartsWith("uk")) return 2;
            if (lang.Contains("russian") || lang.StartsWith("ru")) return 1;
            return 0;
        }

        // "{GAMEPLAY_X}" → ванільний переклад гри (менше хардкоду, назви завжди як у грі)
        private static readonly System.Text.RegularExpressions.Regex Ref = new(@"\{([A-Za-z0-9_]+)\}");
        private static string Expand(string t)
        {
            if (t.IndexOf('{') < 0) return t;
            return Ref.Replace(t, new System.Text.RegularExpressions.MatchEvaluator(Vanilla));
        }

        private static string Vanilla(System.Text.RegularExpressions.Match m)
        {
            string k = m.Groups[1].Value;
            string r = "";
            if (!k.StartsWith("DSC_")) { try { r = Localization.Get(k) ?? ""; } catch { } }
            return r.Length == 0 || r == k ? m.Value : r;
        }

        internal static bool TryGet(string key, out string text)
        {
            text = null;
            if (key == null || !key.StartsWith("DSC_") || !T.TryGetValue(key, out var v)) return false;
            text = Expand(v[LangIndex()]);
            return true;
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Get), new[] { typeof(string) })]
    internal static class Patch_LocalizationGet
    {
        private static bool Prefix(string key, ref string __result)
        {
            if (Loc.TryGet(key, out var text)) { __result = text; return false; }
            return true;
        }
    }
}
