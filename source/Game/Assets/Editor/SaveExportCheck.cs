using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Tsukikage.EditorTools
{
    /// <summary>
    /// V4.2.6：存档导出/导入自检。
    /// 重点验证两件事：
    /// 1) 导出文件落在玩家真能找到的目录（Windows「下载/月影缘结存档」）；
    /// 2) 导出的包能被自己重新导入，且不破坏原有存档。
    /// </summary>
    public static class SaveExportCheck
    {
        public static void Run()
        {
            string backup0 = PlayerPrefs.GetString("tsukikage_slot_0", "");
            string backupGlobal = PlayerPrefs.GetString("tsukikage_global", "");
            string backupSettings = PlayerPrefs.GetString("tsukikage_settings", "");
            string exportPath = null;
            bool ok = true;
            var lines = new List<string>();

            try
            {
                // 造一份带标记的存档，确保导入后能认出是这份。
                var slot = new SaveSlot
                {
                    used = true,
                    chapterId = "dlc03",
                    lineIndex = 42,
                    affSui = 63,
                    affShio = 58,
                    flags = new List<string> { "dlc_mode", "check_v426" },
                    preview = "V4.2.6 存档互通自检",
                    chapterTitle = "自检章节",
                    time = DateTime.Now.ToString("yyyy/MM/dd HH:mm")
                };
                SaveSystem.WriteSlot(0, slot);
                SaveSystem.Flush();

                exportPath = SaveTransfer.ExportAll();
                bool exists = !string.IsNullOrEmpty(exportPath) && File.Exists(exportPath);
                long size = exists ? new FileInfo(exportPath).Length : 0;
                bool inPublic = exists && exportPath.StartsWith(SaveTransfer.PublicExportDir, StringComparison.OrdinalIgnoreCase);
                lines.Add(string.Format("export path={0}", exportPath));
                lines.Add(string.Format("exists={0} size={1} inPublicDir={2} publicDir={3}",
                    exists, size, inPublic, SaveTransfer.PublicExportDir));
                ok &= exists && size > 200 && inPublic;

                // 清掉再导入，验证能真的写回
                SaveSystem.ClearSlot(0);
                SaveSystem.Flush();
                string err;
                int n = SaveTransfer.Import(exportPath, out err);
                var back = SaveSystem.LoadSlot(0);
                bool restored = back.used && back.chapterId == "dlc03" && back.lineIndex == 42
                    && back.affSui == 63 && back.affShio == 58
                    && back.flags != null && back.flags.Contains("check_v426");
                lines.Add(string.Format("imported={0} err={1} restored={2} chapter={3} line={4} aff={5}/{6}",
                    n, err, restored, back.chapterId, back.lineIndex, back.affSui, back.affShio));
                ok &= n >= 1 && restored;

                // 扫描列表里要能看到刚导出的包
                var found = SaveTransfer.FindBundles();
                bool listed = found.Exists(p => string.Equals(p, exportPath, StringComparison.OrdinalIgnoreCase));
                lines.Add(string.Format("findBundles={0} listed={1}", found.Count, listed));
                ok &= listed;
            }
            catch (Exception e)
            {
                lines.Add("exception: " + e);
                ok = false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(backup0)) PlayerPrefs.SetString("tsukikage_slot_0", backup0);
                else PlayerPrefs.DeleteKey("tsukikage_slot_0");
                if (!string.IsNullOrEmpty(backupGlobal)) PlayerPrefs.SetString("tsukikage_global", backupGlobal);
                if (!string.IsNullOrEmpty(backupSettings)) PlayerPrefs.SetString("tsukikage_settings", backupSettings);
                SaveSystem.Flush();
                try { if (!string.IsNullOrEmpty(exportPath) && File.Exists(exportPath)) File.Delete(exportPath); } catch { }
                try
                {
                    string latest = Path.Combine(SaveTransfer.PublicExportDir, SaveTransfer.BundlePrefix + "最新.json");
                    if (File.Exists(latest)) File.Delete(latest);
                    string latest2 = Path.Combine(SaveTransfer.ExportDir, SaveTransfer.BundlePrefix + "最新.json");
                    if (File.Exists(latest2)) File.Delete(latest2);
                }
                catch { }
            }

            foreach (var l in lines) Debug.Log("[SaveExportCheck] " + l);
            Debug.Log("[SaveExportCheck] => " + (ok ? "PASS" : "FAIL"));
        }
    }
}
