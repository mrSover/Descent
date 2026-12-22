using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace Descent
{
    // Лут: план на весь світ (фіксовані місця + ключові предмети), «K з N» у групах, шанс у ящиках, рослини.
    internal static class Loot
    {
        internal class Spot { public string s { get; set; } public string n { get; set; } public float[] p { get; set; } public string c { get; set; } public int f { get; set; } }
        internal class DataFile { public List<Spot> @fixed { get; set; } public List<Spot> key { get; set; } public Dictionary<string, string> cats { get; set; } public Dictionary<string, string> regions { get; set; } }

        internal static DataFile D;
        internal static readonly string[] Cats = { "tools", "outer", "inner", "meds", "food" };

        // План (перераховується з зерна; однаковий для того ж сейву).
        private static int _planSeed = -1;
        private static HashSet<int> _keptFixed;                         // індекси в D.fixed, які лишаються
        private static Dictionary<string, List<Spot>> _keysByScene;     // наші ключові предмети по локаціях

        private static float _processAt = -1f;

        internal static void LoadData()
        {
            using var st = typeof(Loot).Assembly.GetManifestResourceStream("descent_spots.json");
            using var rd = new StreamReader(st);
            D = JsonSerializer.Deserialize<DataFile>(rd.ReadToEnd());
            foreach (var kv in ExtraCats) D.cats[kv.Key] = kv.Value;
            DescentMod.Log.Msg($"[loot] data: fixed {D.@fixed.Count}, key {D.key.Count}, cats {D.cats.Count}");
        }

        // Доповнення до бази категорій.
        // Термоси — «інструменти»; нова їжа — «їжа» (лише спавн, калорійність ванільна);
        // «fire» — фаєри, пальне для лампи, паливні брикети, газети: урізаються на половину урізання інструментів.
        // Гілки, деревину, колоди й меблі, що розбираються на деревину, не чіпаємо.
        private static readonly Dictionary<string, string> ExtraCats = new()
        {
            ["InsulatedFlask_A"] = "tools", ["InsulatedFlask_B"] = "tools", ["InsulatedFlask_C"] = "tools", ["InsulatedFlask_D"] = "tools",
            ["InsulatedFlask_E"] = "tools", ["InsulatedFlask_F"] = "tools", ["InsulatedFlask_G"] = "tools",
            ["CannedPeasAndCarrots"] = "food", ["CannedBeansB"] = "food", ["DriedMangos"] = "food",
            ["Pickled_Eggs"] = "food", ["Pickled_Onions"] = "food",
            ["FlareA"] = "fire", ["BlueFlare"] = "fire", ["LampFuel"] = "fire", ["LampFuelFull"] = "fire",
            ["Firelog"] = "fire", ["Newsprint"] = "fire", ["NewsprintRoll"] = "fire",
        };

        internal static string Cat(string goName)
        {
            string n = Core.GearName(goName);
            return D.cats.TryGetValue(n, out var c) ? c : null;
        }

        internal static bool Ready()
        {
            if (!Core.InGame()) return false;
            try { State.Ensure(); return State.Cur != null; } catch { return false; }
        }

        // Ці предмети мод прибирає всі й розставляє сам за планом.
        internal static bool Replaced(string cat) => cat == "key" || (cat == "lantern" && LanternCount() > 0);

        // Частка, що лишається в ящиках: ключові — 0, ліхтарі — як інструменти.
        private static float ContainerKeep(string cat) => cat == "key" ? 0f : cat == "lantern" ? Keep("tools") : Keep(cat);

        // Швейний набір, точильний камінь: кількість та сама, стан = рівень категорії інструментів (30% / 65%).
        private static void ApplyCond(GearItem gi, string where)
        {
            float k = Keep("tools");
            if (k >= 1f) return;
            float cond = Math.Max(k, 0.3f);
            try
            {
                float before = gi.GetNormalizedCondition();
                gi.SetNormalizedHP(cond, true);
                if (gi.gameObject.activeInHierarchy || where.StartsWith("container"))
                    DescentMod.Log.Msg($"[loot] {where}: {Core.GearName(gi.gameObject.name)} condition {before:0.00} -> {cond:0.00}");
            }
            catch (Exception e) { DescentMod.Log.Warning($"[loot] condition {gi.name}: {e.Message}"); }
        }

        // Для логу: стан і (для ліхтаря) гас.
        private static string GearState(GearItem gi)
        {
            try
            {
                string r = $" | condition {gi.GetNormalizedCondition():0.00}";
                var lamp = gi.m_KeroseneLampItem;
                if (lamp != null) r += $", fuel {lamp.GetPercentFuelRemaining():0}%";
                return r;
            }
            catch (Exception e) { return " | state ? " + e.Message; }
        }

        internal static int LanternCount()
        {
            if (State.Cur == null) return DescentSettings.Lanterns(DescentMod.S.Tools);
            if (State.Cur.Lanterns < 0) { State.Cur.Lanterns = DescentSettings.Lanterns(DescentMod.S.Tools); State.Save(); }
            return State.Cur.Lanterns;
        }

        internal static float Keep(string cat)
        {
            if (cat == "fire") return 1f - (1f - Keep("tools")) / 2f;   // −35% → −17.5%, −70% → −35%
            return cat == null || State.Cur == null || !State.Cur.Keep.TryGetValue(cat, out var k) ? 1f : k;
        }

        // ---------- План ----------
        private static void EnsurePlan()
        {
            State.Ensure();
            if (_planSeed == State.Seed && _keptFixed != null) return;
            _planSeed = State.Seed;
            string seed = State.Seed.ToString();

            _keptFixed = new HashSet<int>();
            var sb = new List<string>();
            foreach (var cat in Cats)
            {
                var idx = Enumerable.Range(0, D.@fixed.Count).Where(i => D.@fixed[i].c == cat).ToList();
                float keep = Keep(cat);
                int target = (int)Math.Round(keep * idx.Count, MidpointRounding.AwayFromZero);
                // Розподіл між локаціями методом найбільшого залишку → потім вибір місць хешем.
                var byScene = idx.GroupBy(i => D.@fixed[i].s).ToList();
                var quota = byScene.ToDictionary(g => g.Key, g => (int)Math.Floor(keep * g.Count()));
                int left = target - quota.Values.Sum();
                foreach (var g in byScene.OrderByDescending(g => keep * g.Count() - Math.Floor(keep * g.Count()))
                                         .ThenBy(g => Core.Hash01(seed + "|q|" + cat + "|" + g.Key)))
                {
                    if (left <= 0) break;
                    if (quota[g.Key] < g.Count()) { quota[g.Key]++; left--; }
                }
                foreach (var g in byScene)
                    foreach (var i in g.OrderBy(i => Core.Hash01(seed + "|f|" + i)).Take(quota[g.Key]))
                        _keptFixed.Add(i);
                sb.Add($"{cat} {quota.Values.Sum()}/{idx.Count}");
            }

            _keysByScene = new Dictionary<string, List<Spot>>();
            PlanKey("Hammer", State.Cur.ExtraHammers, seed);
            PlanKey("Hacksaw", State.Cur.ExtraHacksaws, seed);
            if (State.Cur.BedrollOn) PlanKey("BedRoll", State.Cur.ExtraBedrolls, seed);
            if (LanternCount() > 0) PlanSpread("KeroseneLampB", LanternCount(), seed);
            DescentMod.Log.Msg($"[loot] plan seed {State.Seed}: fixed kept {string.Join(", ", sb)}");
            foreach (var kv in _keysByScene.OrderBy(k => k.Key))
                foreach (var sp in kv.Value)
                    DescentMod.Log.Msg($"[loot]   plan key {sp.n,-8} @ {kv.Key} ({sp.p[0]:0.0} {sp.p[1]:0.0} {sp.p[2]:0.0})");
        }

        // Гарантовані трійки (регіони). Інтер'єри зводяться до регіону через D.regions.
        internal static readonly Dictionary<string, string[]> Guaranteed = new()
        {
            ["Hammer"] = new[] { "RiverValleyRegion", "AshCanyonRegion", "BlackrockRegion" },
            ["Hacksaw"] = new[] { "CrashMountainRegion", "WhalingStationRegion", "RiverValleyRegion" },
            ["BedRoll"] = new[] { "MountainTownRegion", "BlackrockRegion", "CanneryRegion" },
        };

        internal static string Region(string scene) =>
            D.regions != null && D.regions.TryGetValue(scene, out var r) ? r : scene;

        // Регіон доступний у цій копії гри? (без DLC — Розколотий перевал, Закинутий аеродром тощо недоступні)
        private static readonly Dictionary<string, bool> _avail = new();
        internal static bool Available(string region)
        {
            if (_avail.TryGetValue(region, out var ok)) return ok;
            try { ok = Il2CppTLD.Scenes.SceneSetManager.FindSceneSetForSceneName(region, false) != null; }
            catch { ok = true; }
            _avail[region] = ok;
            DescentMod.Log.Msg($"[loot] region {region} available: {ok}");
            return ok;
        }

        private static void Add(Spot sp)
        {
            if (!_keysByScene.TryGetValue(sp.s, out var l)) _keysByScene[sp.s] = l = new List<Spot>();
            l.Add(sp);
        }

        private static string SpotId(Spot k) => $"{k.s}|{k.p[0]:0.00}|{k.p[2]:0.00}";

        private static void PlanKey(string item, int extra, string seed)
        {
            var all = D.key.Where(k => k.n == item).ToList();
            var g = Guaranteed[item];
            // 2 з 3 гарантованих локацій, у кожній — 1 випадкова НЗ-точка.
            var chosen = g.OrderBy(r => Core.Hash01(seed + "|gl|" + item + "|" + r)).Take(2).ToList();
            foreach (var r in chosen)
            {
                var pts = all.Where(k => Region(k.s) == r).OrderBy(k => Core.Hash01(seed + "|gp|" + item + "|" + SpotId(k))).ToList();
                if (pts.Count == 0) { DescentMod.Log.Warning($"[loot] {item}: no spots in guaranteed {r}"); continue; }
                Add(pts[0]);
                DescentMod.Log.Msg($"[loot]   {item} GUARANTEED {r} ({pts.Count} spots) -> {pts[0].s}");
            }
            // Додаткові: інші локації, не більше 1 на локацію.
            var other = all.Where(k => !g.Contains(Region(k.s)) && Available(Region(k.s))).GroupBy(k => Region(k.s))
                           .OrderBy(gr => Core.Hash01(seed + "|xl|" + item + "|" + gr.Key)).ToList();
            int n = 0;
            foreach (var gr in other)
            {
                if (n >= extra) break;
                Add(gr.OrderBy(k => Core.Hash01(seed + "|xp|" + item + "|" + SpotId(k))).First());
                n++;
            }
            if (n < extra) DescentMod.Log.Warning($"[loot] {item}: wanted {extra} extra, only {other.Count} other locations");
            DescentMod.Log.Msg($"[loot]   {item}: guaranteed in {string.Join(" + ", chosen)}, extra {n} (of {other.Count} possible locations)");
        }

        // N предметів у N різних регіонах (без гарантованих), з усіх ванільних точок.
        private static void PlanSpread(string item, int count, string seed)
        {
            var regs = D.key.Where(k => k.n == item && Available(Region(k.s))).GroupBy(k => Region(k.s))
                            .OrderBy(gr => Core.Hash01(seed + "|sl|" + item + "|" + gr.Key)).ToList();
            int n = 0;
            foreach (var gr in regs)
            {
                if (n >= count) break;
                Add(gr.OrderBy(k => Core.Hash01(seed + "|sp|" + item + "|" + SpotId(k))).First());
                n++;
            }
            DescentMod.Log.Msg($"[loot]   {item}: {n} of {count} wanted, {regs.Count} possible regions");
        }

        internal static void Report()
        {
            if (!Core.InGame()) return;
            EnsurePlan();
            DescentMod.Log.Msg($"[loot] ==== F6 report: seed {State.Seed}, active {Core.Active()}, slot {State.SlotName()}");
            foreach (var kv in _keysByScene.OrderBy(k => k.Key))
                foreach (var sp in kv.Value)
                    DescentMod.Log.Msg($"[loot]   key {sp.n,-8} @ {kv.Key} ({sp.p[0]:0.0} {sp.p[1]:0.0} {sp.p[2]:0.0})");
            DescentMod.Log.Msg($"[loot]   processed: {string.Join(", ", State.Cur.Processed)}");
            DescentMod.Log.Msg($"[loot]   groups scaled this session: {GroupLog.Count}, containers populated {ContCalls}, trimmed: {_contTrim}/{_contSeen} items");
        }

        // ---------- Обробка локації при першому відвідуванні ----------
        internal static void OnSceneInitialized(string scene)
        {
            if (Core.IsMenuScene(scene))
            {
                // Перехід між локаціями або в меню: попередні групи «K з N» вивантажено. Кеш тримається за адресами
                // об'єктів, які гра може видати новим групам, тож очищаємо, щоб нова група не взяла чуже K.
                GroupLog.Clear(); MixedGroups.Clear(); _pending.Clear(); _mixed.Clear();
                Carcass.Reset();
                return;
            }
            _processAt = Time.unscaledTime + 3f; // чекаємо, поки довантажаться сцени і групи «K з N» виберуть свої предмети
        }

        // Предмети з груп, які гра ще не розклала на момент обробки локації: перевіряємо пізніше.
        private static readonly List<(GearItem gi, RandomSpawnObject grp, string sb, string name, string cat, float t)> _pending = new();
        private static float _pendingNext;

        // Група щойно вирішила, скільки предметів увімкнути: перевіряємо відкладені за кілька кадрів
        // (а не в цей самий момент — гра вмикає предмети вже після нашого постфікса).
        internal static void GroupDecided()
        {
            if (_pending.Count == 0) return;
            float soon = Time.unscaledTime + 0.1f;
            if (soon < _pendingNext) _pendingNext = soon;
        }

        private static void UpdatePending()
        {
            if (_pending.Count == 0 || Time.unscaledTime < _pendingNext) return;
            _pendingNext = Time.unscaledTime + 2f;   // резервне опитування; основний тригер — GroupDecided
            int scaled = 0, keep = 0, del = 0, gone = 0, timeout = 0;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var p = _pending[i];
                try
                {
                    if (p.gi == null || p.grp == null) { gone++; _pending.RemoveAt(i); continue; }
                    if (!GroupLog.TryGetValue(p.grp.Pointer, out _))
                    {
                        if (Time.unscaledTime - p.t > 300f) { timeout++; _pending.RemoveAt(i); }
                        continue;
                    }
                    _pending.RemoveAt(i);
                    if (!p.gi.gameObject.activeInHierarchy) { gone++; continue; }
                    if (!MixedGroups.Contains(p.grp.Pointer)) { scaled++; continue; }
                    var pos = p.gi.transform.position;
                    double r = Core.Hash01($"{State.Seed}|u|{p.sb}|{p.name}|{pos.x:0.0}|{pos.z:0.0}");
                    if (r < Keep(p.cat)) { keep++; continue; }
                    GearManager.DestroyGearObject(p.gi); del++;
                }
                catch { _pending.RemoveAt(i); gone++; }
            }
            if (scaled + keep + del + gone + timeout > 0)
                DescentMod.Log.Msg($"[loot] pending group items: scaled {scaled}, roll keep {keep}, roll removed {del}, gone/inactive {gone}, timeout {timeout}, left {_pending.Count}");
        }

        // Змішана група («K з N» з предметами різних категорій) вибирає предмети заново при кожному завантаженні локації,
        // тож предмет, вимкнений під час першого відвідування, може з'явитися пізніше. Після кожного рішення такої групи
        // перевіряємо увімкнені предмети тим самим детермінованим кидком, що й при першому відвідуванні.
        private static readonly List<(RandomSpawnObject grp, float at)> _mixed = new();

        internal static void MixedDecided(RandomSpawnObject rso)
        {
            if (rso != null && MixedGroups.Contains(rso.Pointer)) _mixed.Add((rso, Time.unscaledTime + 0.5f));
        }

        private static void UpdateMixed()
        {
            if (_mixed.Count == 0) return;
            for (int i = _mixed.Count - 1; i >= 0; i--)
            {
                var m = _mixed[i];
                if (Time.unscaledTime < m.at) continue;
                _mixed.RemoveAt(i);
                try
                {
                    if (m.grp == null || m.grp.m_ObjectList == null) continue;
                    foreach (var go in m.grp.m_ObjectList)
                    {
                        if (go == null || !go.activeInHierarchy) continue;
                        foreach (var gi in go.GetComponentsInChildren<GearItem>(false))
                        {
                            if (gi == null || gi.m_InPlayerInventory || gi.m_InsideContainer || QuestItem(gi) != null) continue;
                            string name = Core.GearName(gi.gameObject.name);
                            if (Matches.Is(name)) continue;
                            string cat = Cat(gi.gameObject.name);
                            if (cat == null || cat == "cond" || Replaced(cat) || Keep(cat) >= 1f) continue;
                            string sb = Core.SceneBase(gi.gameObject.scene.name);
                            var pos = gi.transform.position;
                            double r = Core.Hash01($"{State.Seed}|u|{sb}|{name}|{pos.x:0.0}|{pos.z:0.0}");
                            if (r < Keep(cat)) { DescentMod.Log.Msg($"[loot] mixed group @ {sb}: keep {name} ({cat})"); continue; }
                            DescentMod.Log.Msg($"[loot] mixed group @ {sb}: remove {name} ({cat}) @ {Core.P(pos)}");
                            GearManager.DestroyGearObject(gi);
                        }
                    }
                }
                catch (Exception e) { DescentMod.Log.Warning("[loot] mixed group: " + e.Message); }
            }
        }

        internal static void Update()
        {
            UpdatePending();
            UpdateMixed();
            if (_processAt < 0 || Time.unscaledTime < _processAt) return;
            _processAt = -1f;
            if (!Core.Active() || !Core.InGame()) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            // Підключений старий світ: локації не чіпаємо, лише калорійність і ящики.
            if (!(Loot.Ready() && State.Attached))
                try { ProcessLoaded(); } catch (Exception e) { DescentMod.Log.Error("[loot] process: " + e); }
            Food.ApplyAll();
            DescentMod.Log.Msg($"[perf] scene processing took {sw.Elapsed.TotalMilliseconds:0.0} ms");
        }

        private static void ProcessLoaded()
        {
            EnsurePlan();
            var processed = new HashSet<string>(State.Cur.Processed);
            BuildMembership();
            var byScene = new Dictionary<string, List<GearItem>>();
            foreach (var gi in Resources.FindObjectsOfTypeAll<GearItem>())
            {
                if (gi == null) continue;
                var go = gi.gameObject;
                if (!go.scene.IsValid() || !go.scene.isLoaded) continue;     // префаби
                if (gi.m_InPlayerInventory || gi.m_InsideContainer) continue;
                string sb = Core.SceneBase(go.scene.name);
                if (processed.Contains(sb)) continue;
                if (!byScene.TryGetValue(sb, out var l)) byScene[sb] = l = new List<GearItem>();
                l.Add(gi);
            }
            // Також локації, де немає жодного предмета, але є наші ключові.
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                string sb = Core.SceneBase(sc.name);
                if (sc.isLoaded && !processed.Contains(sb) && !byScene.ContainsKey(sb) && _keysByScene.ContainsKey(sb))
                    byScene[sb] = new List<GearItem>();
            }

            foreach (var kv in byScene)
            {
                ProcessScene(kv.Key, kv.Value);
                State.Cur.Processed.Add(kv.Key);
            }
            if (byScene.Count > 0) State.Save();
        }

        // Хто з предметів належить групі «K з N»: id об'єкта → група.
        private static Dictionary<int, RandomSpawnObject> _member;

        private static void BuildMembership()
        {
            _member = new Dictionary<int, RandomSpawnObject>();
            foreach (var rso in Resources.FindObjectsOfTypeAll<RandomSpawnObject>())
            {
                if (rso == null || !rso.gameObject.scene.IsValid() || rso.m_ObjectList == null) continue;
                foreach (var go in rso.m_ObjectList)
                {
                    if (go == null) continue;
                    _member[go.GetInstanceID()] = rso;
                    foreach (var gi in go.GetComponentsInChildren<GearItem>(true)) _member[gi.gameObject.GetInstanceID()] = rso;
                }
            }
        }

        private static void ProcessScene(string sb, List<GearItem> items)
        {
            var spots = Enumerable.Range(0, D.@fixed.Count).Where(i => D.@fixed[i].s == sb).ToList();
            var used = new HashSet<int>();
            int keyDel = 0, fixDel = 0, fixKeep = 0, unmatched = 0, inactive = 0, grpScaled = 0, grpPending = 0, rollKeep = 0, rollDel = 0;
            var unmatchedNames = new List<string>();

            foreach (var gi in items)
            {
                string name = Core.GearName(gi.gameObject.name);
                string quest = QuestItem(gi);
                if (quest != null) { if (Cat(gi.gameObject.name) != null) DescentMod.Log.Msg($"[loot] {sb}: skip quest item {name} ({quest}) active={gi.gameObject.activeInHierarchy}"); continue; }
                if (Matches.Is(name)) { Matches.Adjust(gi, sb); continue; }
                string cat = Cat(gi.gameObject.name);
                if (cat == null) continue;
                if (cat == "cond") { ApplyCond(gi, sb); continue; }
                if (Replaced(cat))
                {
                    DescentMod.Log.Msg($"[loot] {sb}: remove vanilla {name} @ {Core.P(gi.transform.position)} active={gi.gameObject.activeInHierarchy}{GearState(gi)}");
                    GearManager.DestroyGearObject(gi); keyDel++;
                    continue;
                }
                if (Keep(cat) >= 1f) continue;
                if (!gi.gameObject.activeInHierarchy) { inactive++; continue; }  // група «K з N» — рахується окремо
                var pos = gi.transform.position;
                int best = -1; float bestD = 1f;
                foreach (var i in spots)
                {
                    var sp = D.@fixed[i];
                    if (sp.n != name || used.Contains(i)) continue;
                    float d = Vector3.Distance(pos, new Vector3(sp.p[0], sp.p[1], sp.p[2]));
                    if (d < bestD) { bestD = d; best = i; }
                }
                if (best < 0)
                {
                    unmatched++;
                    // Предмет із групи. Однорідну групу вже зменшено через K — не чіпаємо.
                    if (_member.TryGetValue(gi.gameObject.GetInstanceID(), out var grp))
                    {
                        if (!GroupLog.TryGetValue(grp.Pointer, out _)) { grpPending++; _pending.Add((gi, grp, sb, name, cat, Time.unscaledTime)); continue; }
                        if (!MixedGroups.Contains(grp.Pointer)) { grpScaled++; continue; }
                    }
                    // Змішана група або місце, якого немає в нашій базі → кидок за часткою (детермінований).
                    double r = Core.Hash01($"{State.Seed}|u|{sb}|{name}|{pos.x:0.0}|{pos.z:0.0}");
                    if (r < Keep(cat)) { rollKeep++; continue; }
                    if (unmatchedNames.Count < 12) unmatchedNames.Add(name);
                    GearManager.DestroyGearObject(gi); rollDel++;
                    continue;
                }
                used.Add(best);
                if (_keptFixed.Contains(best)) { fixKeep++; continue; }
                GearManager.DestroyGearObject(gi); fixDel++;
            }

            int spawned = 0;
            if (_keysByScene.TryGetValue(sb, out var keys))
                foreach (var sp in keys)
                {
                    try
                    {
                        var gi = GearItem.InstantiateGearItem("GEAR_" + sp.n);
                        if (gi == null) { DescentMod.Log.Warning($"[loot] InstantiateGearItem GEAR_{sp.n} returned null"); continue; }
                        gi.transform.position = new Vector3(sp.p[0], sp.p[1] + 0.05f, sp.p[2]);
                        gi.SkipSpawnChanceRollInitialDecayAndAutoEvolve();
                        if (sp.n == "KeroseneLampB")
                        {
                            // vanilla-placed lanterns observed at 22..99% condition (avg 58%); stable per save+spot
                            var rng = new System.Random(State.Seed ^ (int)(sp.p[0] * 31 + sp.p[2] * 17));
                            gi.SetNormalizedHP(0.2f + (float)rng.NextDouble() * 0.8f, true);
                        }
                        var target = FindScene(sb);
                        if (target.IsValid()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gi.gameObject, target);
                        spawned++;
                        DescentMod.Log.Msg($"[loot] {sb}: SPAWN {sp.n} @ {Core.P(gi.transform.position)} scene={gi.gameObject.scene.name}{GearState(gi)}");
                    }
                    catch (Exception e) { DescentMod.Log.Error($"[loot] spawn {sp.n}: {e.Message}"); }
                }

            int planned = spots.Count, plannedKept = spots.Count(i => _keptFixed.Contains(i));
            DescentMod.Log.Msg($"[loot] {sb}: fixed spots {planned} (plan keep {plannedKept}) | matched keep {fixKeep}, removed {fixDel} | other active {unmatched}: in scaled groups {grpScaled}, group not ready {grpPending}, roll keep {rollKeep}, roll removed {rollDel} | inactive {inactive} | key removed {keyDel}, spawned {spawned}" +
                                  (unmatchedNames.Count > 0 ? $" | roll-removed e.g. {string.Join(",", unmatchedNames)}" : ""));
        }

        private static UnityEngine.SceneManagement.Scene FindScene(string sb)
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (sc.name == sb) return sc;
            }
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (Core.SceneBase(sc.name) == sb) return sc;
            }
            return default;
        }

        // ---------- Групи «K з N» ----------
        internal static readonly Dictionary<IntPtr, int> GroupLog = new();
        internal static readonly HashSet<IntPtr> MixedGroups = new();

        internal static int ScaleGroup(RandomSpawnObject rso, int k)
        {
            if (GroupLog.TryGetValue(rso.Pointer, out int cached)) return cached;
            int res = k;
            string cat = null; bool mixed = false; int n = 0;
            var list = rso.m_ObjectList;
            if (list != null)
                foreach (var go in list)
                {
                    if (go == null) continue;
                    n++;
                    var qgi = go.GetComponentInChildren<GearItem>(true);
                    if (qgi != null && QuestItem(qgi) != null) { DescentMod.Log.Msg($"[loot] group {rso.name} @ {rso.gameObject.scene.name}: quest member {go.name} — group untouched"); GroupLog[rso.Pointer] = k; MixedGroups.Add(rso.Pointer); return k; }
                    string c = Cat(go.name);
                    if (cat == null && !mixed) cat = c;
                    else if (c != cat) mixed = true;
                }
            if (!mixed && cat != null)
            {
                if (Replaced(cat)) res = 0;
                else
                {
                    float keep = Keep(cat), exact = k * keep;
                    var p = rso.transform.position;
                    double r = Core.Hash01($"{State.Seed}|g|{rso.gameObject.scene.name}|{p.x:0.0}|{p.z:0.0}");
                    res = (int)Math.Floor(exact) + (r < exact - Math.Floor(exact) ? 1 : 0);
                }
            }
            GroupLog[rso.Pointer] = res;
            if (mixed || cat == null) MixedGroups.Add(rso.Pointer);
            if (res != k || Replaced(cat))
                DescentMod.Log.Msg($"[loot] group {rso.name} @ {rso.gameObject.scene.name} [{(mixed ? "mixed" : cat)} x{n}] K {k} -> {res}");
            return res;
        }

        // ---------- Ящики ----------
        private static int _contSeen, _contTrim;
        private static readonly System.Random Rng = new();

        internal static int ContCalls;
        private static readonly HashSet<int> _trimmed = new();
        // Тест 3: PopulateWithRandomGear викликається при завантаженні з 0 предметів, тож урізаємо при першому відкритті.
        private static string ProtectedContainer(Container c)
        {
            if (c.GetComponentInParent<Il2CppTLD.Trader.ExchangeBox>() != null || c.GetComponentInChildren<Il2CppTLD.Trader.ExchangeBox>() != null) return "trader";
            if (!string.IsNullOrEmpty(c.m_MissionSupplyObjectiveId)) return "mission-supply";
            if (c.GetComponentInParent<Il2CppTLD.Gameplay.RecoveryCamp>() != null || c.name.IndexOf("Travois", System.StringComparison.OrdinalIgnoreCase) >= 0) return "recovery-camp";
            var mo = c.m_MissionObject;
            if (mo != null && !IsResearchOnly(mo)) return "mission";
            mo = c.GetComponentInParent<MissionObjectIdentifier>();
            if (mo != null && !IsResearchOnly(mo)) return "mission";
            return null;
        }

        // Квестовий предмет (Казки, торговець): має MissionObjectIdentifier, що не є просто ванільним «набором точок» research1..4.
        internal static string QuestItem(GearItem gi)
        {
            try
            {
                if (gi.m_HasBeenOwnedByPlayer || gi.m_BeenInPlayerInventory) return "player-owned";
                var mo = gi.GetComponentInParent<MissionObjectIdentifier>();
                if (mo == null || IsResearchOnly(mo)) return null;
                return string.IsNullOrEmpty(mo.m_Id) ? (mo.m_ActivityTags ?? "tagged") : mo.m_Id;
            }
            catch { return null; }
        }

        private static bool IsResearchOnly(MissionObjectIdentifier mo)
        {
            string tags = mo.m_ActivityTags ?? "";
            bool blankId = string.IsNullOrEmpty(mo.m_Id) || mo.IsBlankId();
            if (!blankId) return false;
            if (tags.Length == 0) return true;
            foreach (var t in tags.Split(';'))
            {
                var tt = t.Trim();
                if (tt.Length > 0 && !tt.StartsWith("research")) return false;
            }
            return true;
        }

        private static string ContainerKey(Container c)
        {
            var cp = c.transform.position;
            return $"{Core.SceneBase(c.gameObject.scene.name)}|{c.name}|{cp.x:0.0}|{cp.y:0.0}|{cp.z:0.0}";
        }

        // Ящик, який гра вже позначила обшуканим (наприклад, у старому світі до підключення), не урізаємо ніколи.
        internal static void MarkIfSearched(Container c)
        {
            try
            {
                if (!c.IsInspected() || c.m_StartInspected) return;
                string key = ContainerKey(c);
                if (State.Cur.Trimmed.Contains(key)) return;
                State.Cur.Trimmed.Add(key); State.Save();
                DescentMod.Log.Msg($"[loot] container {c.name} @ {c.gameObject.scene.name}: already searched before — never trimmed");
            }
            catch (Exception e) { DescentMod.Log.Warning("[loot] searched check: " + e.Message); }
        }

        internal static void TrimContainer(Container c, string via)
        {
            if (!_trimmed.Add(c.GetInstanceID())) return;
            string key = ContainerKey(c);
            if (State.Cur.Trimmed.Contains(key)) return;      // уже бачили в цьому сейві
            // Перше відкриття: гра щойно наповнила ящик. Позначаємо НАВІТЬ порожній — інакше потім урізали б речі,
            // які гравець сам туди поклав.
            State.Cur.Trimmed.Add(key); State.Save();
            // Скринька торговця, квестові ящики (Казки, схрони, запити торговця) — не чіпаємо.
            string why = ProtectedContainer(c);
            if (why != null) { DescentMod.Log.Msg($"[loot] skip {why} container {c.name} @ {c.gameObject.scene.name}, items {c.m_Items?.Count ?? 0}"); return; }
            if ((c.m_Items?.Count ?? 0) == 0) return;
            ContCalls++;
            if (ContCalls <= 30) DescentMod.Log.Msg($"[loot] {via} #{ContCalls}: {c.name} @ {c.gameObject.scene.name}, items {c.m_Items?.Count ?? 0}");
            var items = c.m_Items;
            if (items == null || items.Count == 0) return;
            var toDel = new List<GearItem>();
            var names = new List<string>();
            for (int i = 0; i < items.Count; i++)
            {
                var gi = items[i]?.m_GearItem;
                if (gi == null) continue;
                _contSeen++;
                if (QuestItem(gi) != null) continue;
                if (Matches.Is(Core.GearName(gi.gameObject.name))) { Matches.Adjust(gi, c.name); continue; }
                string cat = Cat(gi.gameObject.name);
                if (cat == null) continue;
                if (cat == "cond") { ApplyCond(gi, "container " + c.name); continue; }
                float keep = ContainerKeep(cat);
                if (keep >= 1f || Rng.NextDouble() < keep) continue;
                toDel.Add(gi); names.Add(Core.GearName(gi.gameObject.name));
            }
            foreach (var gi in toDel) c.DestroyGear(gi);
            _contTrim += toDel.Count;
            if (toDel.Count > 0)
                DescentMod.Log.Msg($"[loot] container {c.name} @ {c.gameObject.scene.name}: removed {toDel.Count}/{items.Count + toDel.Count}: {string.Join(",", names)}");
        }
    }

    [HarmonyPatch(typeof(RandomSpawnObject), nameof(RandomSpawnObject.GetNumObjectsToEnableCurrentXPMode))]
    internal static class Patch_GroupK
    {
        private static void Postfix(RandomSpawnObject __instance, ref int __result)
        {
            if (!Core.Active() || !Loot.Ready() || State.Attached) return;
            try { __result = Loot.ScaleGroup(__instance, __result); Loot.GroupDecided(); Loot.MixedDecided(__instance); }
            catch (Exception e) { DescentMod.Log.Warning("[loot] group: " + e.Message); }
        }
    }

    // Тест 4: на BeginContainerOpen предметів ще 0 (вантажаться асинхронно). Ловимо момент показу вмісту.
    [HarmonyPatch(typeof(Container), nameof(Container.ShowItemsAfterSearch))]
    internal static class Patch_ContainerSearch
    {
        private static void Prefix(Container __instance)
        {
            if (!Core.Active() || !Loot.Ready()) return;
            try { Loot.TrimContainer(__instance, "after search"); }
            catch (Exception e) { DescentMod.Log.Warning("[loot] container: " + e.Message); }
        }
    }

    // Початок відкриття: чи гра вже позначила ящик обшуканим (до того, як цей обшук його позначить).
    [HarmonyPatch(typeof(Container), nameof(Container.BeginContainerOpen))]
    internal static class Patch_ContainerOpen
    {
        private static void Prefix(Container __instance)
        {
            if (!Core.Active() || !Loot.Ready()) return;
            Loot.MarkIfSearched(__instance);
        }
    }

    // ShowContainerContents не патчимо: на момент виклику ящик ще порожній (гра наповнює його всередині).

    [HarmonyPatch(typeof(ExperienceModeManager), nameof(ExperienceModeManager.GetCustomPlantSpawnModifier))]
    internal static class Patch_Plants
    {
        private static bool _logged;
        private static void Postfix(ref float __result)
        {
            if (!Core.Active() || State.Attached) return;
            float v = DescentSettings.PlantModifier((PlantLevel)State.B.Plants);
            if (!_logged) { _logged = true; DescentMod.Log.Msg($"[plants] GetCustomPlantSpawnModifier called: vanilla {__result} -> {v}"); }
            __result = v;
        }
    }
}
