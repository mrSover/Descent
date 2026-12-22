using System;
using System.IO;
using System.Linq;
using Il2Cpp;
using MelonLoader.Utils;
using UnityEngine;

namespace Descent
{
    // F5 — копія останнього збереження поточного світу (файл слота + дані мода) у Mods/Descent_backups/<слот>/<дата_час>.
    // Копіюється те, що гра вже записала на диск, а не поточна мить. Зберігаються 3 найновіші бекапи кожного світу.
    internal static class Backup
    {
        private const int KeepCount = 3;
        private static string _slot;
        private static float _next, _deadline;

        internal static void Update()
        {
            if (Input.GetKeyDown(KeyCode.F5)) Request();
            if (_slot != null && Time.unscaledTime >= _next) Run();
        }

        private static void Request()
        {
            if (!Core.InGame() || _slot != null) return;
            string slot = State.SlotName();
            if (string.IsNullOrEmpty(slot) || slot == "?") return;
            _slot = slot; _next = 0f; _deadline = Time.unscaledTime + 15f;
        }

        private static void Run()
        {
            // Гра саме пише сейв — чекаємо (до 15 с), щоб не скопіювати недописаний файл.
            bool pending = false;
            try { pending = SaveGameSystem.IsAsyncSavePending(_slot); } catch { }
            if (pending && Time.unscaledTime < _deadline) { _next = Time.unscaledTime + 0.5f; return; }

            string slot = _slot; _slot = null;
            try
            {
                string src = FindSave(slot);
                if (src == null) { DescentMod.Log.Warning($"[backup] save file for {slot} not found"); Show("DSC_BK_FAIL"); return; }
                string root = Path.Combine(MelonEnvironment.ModsDirectory, "Descent_backups", slot);
                string dir = Path.Combine(root, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                Directory.CreateDirectory(dir);
                File.Copy(src, Path.Combine(dir, slot), true);
                string md = Path.Combine(MelonEnvironment.ModsDirectory, "ModData", slot + ".moddata");
                if (File.Exists(md)) File.Copy(md, Path.Combine(dir, slot + ".moddata"), true);
                foreach (var old in new DirectoryInfo(root).GetDirectories().OrderByDescending(d => d.Name).Skip(KeepCount))
                    old.Delete(true);
                DescentMod.Log.Info($"[backup] {slot} -> {dir} (game save from {File.GetLastWriteTime(src):HH:mm})");
                Show("DSC_BK_OK", File.GetLastWriteTime(src).ToString("HH:mm"));
            }
            catch (Exception e) { DescentMod.Log.Error("[backup] " + e.Message); Show("DSC_BK_FAIL"); }
        }

        // Steam-версія: %LOCALAPPDATA%/Hinterland/TheLongDark/Survival/<слот>; інакше шукаємо в тій самій теці.
        private static string FindSave(string slot)
        {
            string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hinterland", "TheLongDark");
            string p = Path.Combine(baseDir, "Survival", slot);
            if (File.Exists(p)) return p;
            if (!Directory.Exists(baseDir)) return null;
            return Directory.EnumerateFiles(baseDir, slot, SearchOption.AllDirectories).FirstOrDefault();
        }

        private static void Show(string key, string arg = null)
        {
            try
            {
                if (!Loc.TryGet(key, out var t)) return;
                if (arg != null) t = t.Replace("{0}", arg);
                HUDMessage.AddMessage(t, 4f, false, true);
            }
            catch { }
        }
    }
}
