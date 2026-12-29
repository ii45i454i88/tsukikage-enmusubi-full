using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Tsukikage
{
    [Serializable]
    public class SaveBundle
    {
        public string app;
        public int format;
        public string exportedAt;
        public string platform;
        public string version;
        public List<SaveBundleSlot> slots = new List<SaveBundleSlot>();
        public string global;
        public string settings;
        public string archives;
    }

    [Serializable]
    public class SaveBundleSlot
    {
        public int slot;
        public string json;
    }

    /// <summary>
    /// 跨平台存档导出/导入。存档本体在 PlayerPrefs（Windows 注册表 / Android SharedPreferences），
    /// 导出时打包成一个 JSON 文件，Windows 与安卓共用同一格式，复制文件即可互通。
    /// </summary>
    public static class SaveTransfer
    {
        public const string AppTag = "tsukikage-enmusubi";
        public const string BundlePrefix = "月影缘结存档_";

        /// <summary>导出目录：persistentDataPath/存档导出（Windows 在 LocalLow，安卓在 Android/data/包名/files）。</summary>
        public static string ExportDir
        {
            get { return Path.Combine(Application.persistentDataPath, "存档导出"); }
        }

        /// <summary>
        /// 玩家真正拿得到的目录。
        /// Windows 走「下载/月影缘结存档」，安卓走「内部存储/Download/月影缘结存档」。
        /// Android 11 以后普通应用写公共目录可能被拒，所以调用方必须容忍失败并回落到 ExportDir。
        /// </summary>
        public static string PublicExportDir
        {
            get
            {
                if (Application.platform == RuntimePlatform.Android)
                    return "/storage/emulated/0/Download/月影缘结存档";
                try
                {
                    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    string dl = Path.Combine(home, "Downloads");
                    if (Directory.Exists(dl)) return Path.Combine(dl, "月影缘结存档");
                    string desk = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    if (Directory.Exists(desk)) return Path.Combine(desk, "月影缘结存档");
                }
                catch { }
                return ExportDir;
            }
        }

        /// <summary>把同一份 JSON 写到公共目录；失败返回 null。</summary>
        private static string TryWritePublic(string fileName, string json)
        {
            try
            {
                string dir = PublicExportDir;
                if (string.IsNullOrEmpty(dir) || dir == ExportDir) return null;
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, fileName);
                File.WriteAllText(path, json, new UTF8Encoding(false));
                // 写完立刻回读一次，确认不是“创建成功但内容为空”的假成功。
                if (!File.Exists(path) || new FileInfo(path).Length < 50) return null;
                return path;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveTransfer] public export failed: " + e.Message);
                return null;
            }
        }

        public static string ExportAll()
        {
            var bundle = new SaveBundle();
            bundle.app = AppTag;
            bundle.format = 1;
            bundle.exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            bundle.platform = Application.platform.ToString();
            bundle.version = Application.version;

            var slots = new List<int> { SaveSystem.SlotAuto, SaveSystem.SlotNewRun, SaveSystem.SlotEnding };
            for (int i = 0; i < SaveSystem.SlotCount; i++) slots.Add(i);
            foreach (int s in slots)
            {
                var data = SaveSystem.LoadSlot(s);
                if (!data.used) continue;
                bundle.slots.Add(new SaveBundleSlot { slot = s, json = JsonUtility.ToJson(data) });
            }
            bundle.global = PlayerPrefs.GetString("tsukikage_global", "");
            bundle.settings = PlayerPrefs.GetString("tsukikage_settings", "");
            bundle.archives = PlayerPrefs.GetString("tsukikage_archives", "");

            Directory.CreateDirectory(ExportDir);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string json = JsonUtility.ToJson(bundle, true);
            string fileName = BundlePrefix + stamp + ".json";
            string path = Path.Combine(ExportDir, fileName);
            File.WriteAllText(path, json, new UTF8Encoding(false));

            // 优先给玩家一个能直接找到的副本：Windows 下载目录 / 安卓 Download。
            string pub = TryWritePublic(fileName, json);
            if (pub != null)
            {
                path = pub;
                // 固定名副本，方便手机文件管理器里一眼看到最新那份。
                TryWritePublic(BundlePrefix + "最新.json", json);
            }
            else
            {
                try { File.WriteAllText(Path.Combine(ExportDir, BundlePrefix + "最新.json"), json, new UTF8Encoding(false)); } catch { }
            }
            Debug.Log("[SaveTransfer] exported " + bundle.slots.Count + " slots -> " + path);
            return path;
        }

        public static int Import(string path, out string error)
        {
            error = null;
            try
            {
                if (!File.Exists(path)) { error = "文件不存在"; return 0; }
                var bundle = JsonUtility.FromJson<SaveBundle>(File.ReadAllText(path, Encoding.UTF8));
                if (bundle == null || bundle.app != AppTag)
                {
                    error = "不是《月影缘结》的存档文件";
                    return 0;
                }
                int count = 0;
                if (bundle.slots != null)
                {
                    foreach (var s in bundle.slots)
                    {
                        if (s == null || string.IsNullOrEmpty(s.json)) continue;
                        SaveSystem.ImportSlotRaw(s.slot, s.json);
                        count++;
                    }
                }
                if (!string.IsNullOrEmpty(bundle.global)) PlayerPrefs.SetString("tsukikage_global", bundle.global);
                if (!string.IsNullOrEmpty(bundle.settings)) PlayerPrefs.SetString("tsukikage_settings", bundle.settings);
                if (!string.IsNullOrEmpty(bundle.archives)) PlayerPrefs.SetString("tsukikage_archives", bundle.archives);
                SaveSystem.Flush();
                Debug.Log("[SaveTransfer] imported " + count + " slots from " + path);
                if (count == 0) error = "文件里没有可用的存档";
                return count;
            }
            catch (Exception e)
            {
                error = e.Message;
                return 0;
            }
        }

        /// <summary>扫描常见位置里的存档包，按修改时间从新到旧。</summary>
        public static List<string> FindBundles()
        {
            var found = new List<string>();
            var dirs = new List<string> { PublicExportDir, ExportDir, Application.persistentDataPath };
            if (Application.platform == RuntimePlatform.WindowsPlayer || Application.isEditor)
            {
                dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
                dirs.Add(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            }
            else if (Application.platform == RuntimePlatform.Android)
            {
                dirs.Add("/storage/emulated/0/Download");
                dirs.Add("/storage/emulated/0/Documents");
                dirs.Add("/storage/emulated/0/Download/月影缘结存档");
            }

            foreach (var dir in dirs)
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (var f in Directory.GetFiles(dir, "*.json"))
                    {
                        string name = Path.GetFileName(f);
                        if (name.IndexOf("月影缘结", StringComparison.Ordinal) < 0 &&
                            name.IndexOf("tsukikage", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (!found.Contains(f)) found.Add(f);
                    }
                }
                catch { }
            }
            found.Sort((a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)));
            return found;
        }
    }
}
