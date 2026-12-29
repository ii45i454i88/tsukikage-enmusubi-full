using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>
    /// 3D 模型导入：Windows 原生对话框 / Android 系统文件选择器。
    /// PMX 会复制同目录贴图；ZIP 会安全解包，推荐安卓用户使用 ZIP 携带贴图。
    /// </summary>
    public static class ModelUploader
    {
        public static void Pick(string who)
        {
            if (who != "sui" && who != "shio") return;
#if UNITY_ANDROID && !UNITY_EDITOR
            PickAndroid(who);
#else
            string path = null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            path = PortraitUploader.PickWindowsFile(
                "选择 3D 角色模型（PMX / GLB / VRM / OBJ / ZIP）",
                "3D 模型 (*.pmx;*.glb;*.vrm;*.obj;*.zip)\0*.pmx;*.glb;*.vrm;*.obj;*.zip\0所有文件\0*.*\0");
#endif
            if (string.IsNullOrEmpty(path)) return;
            string error, finalPath;
            if (Import(path, who, out finalPath, out error))
            {
                if (GameApp.I != null)
                {
                    GameApp.I.Toast("已导入 3D 模型：" + Path.GetFileName(finalPath));
                    GameApp.I.Refresh3DStage();
                }
                Menus.OnModelUploaded(who);
            }
            else if (GameApp.I != null)
            {
                GameApp.I.Toast("模型导入失败：" + error);
            }
#endif
        }

        private static void PickAndroid(string who)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call("pickModel", who);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[3D] android model picker failed: " + e);
                if (GameApp.I != null) GameApp.I.Toast("无法打开安卓模型选择器：" + e.Message);
            }
        }

        public static bool Import(string source, string who, out string finalPath, out string error)
        {
            finalPath = null;
            error = null;
            try
            {
                if (!File.Exists(source)) { error = "文件不存在"; return false; }
                string ext = Path.GetExtension(source).ToLowerInvariant();
                if (Array.IndexOf(ModelLoader3D.SupportedExtensions, ext) < 0)
                {
                    error = "不支持的格式 " + ext + "，请选择 PMX / GLB / VRM / OBJ / ZIP";
                    return false;
                }

                string root = Path.Combine(Application.persistentDataPath, "CustomModels");
                Directory.CreateDirectory(root);
                string dir = Path.Combine(root, who + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                Directory.CreateDirectory(dir);

                if (ext == ".zip")
                {
                    if (!ExtractZip(source, dir, out error)) return false;
                }
                else
                {
                    string copyName = Path.GetFileName(source);
                    File.Copy(source, Path.Combine(dir, copyName), true);
                    string sourceDir = Path.GetDirectoryName(source);
                    // Android 的临时选择目录里可能同时有多个模型，不能整目录复制。
                    if (sourceDir != null && !sourceDir.Replace('\\', '/').Contains("/CustomModels"))
                        CopyCompanions(sourceDir, dir, ext);
                }

                string model = FindModel(dir);
                if (string.IsNullOrEmpty(model))
                {
                    error = "压缩包/目录中没有找到 PMX、GLB、VRM 或 OBJ 模型";
                    return false;
                }
                if (!ModelLoader3D.Probe(model, out error))
                {
                    if (string.IsNullOrEmpty(error)) error = "模型文件无法读取";
                    return false;
                }

                finalPath = model;
                Custom.SetModel(who, model, Path.GetFileName(source));
                // V4.1.1.2：默认仍是 2D 立绘，实时 3D 由玩家在设置里手动开启，导入模型不强制切换。
                Debug.Log("[3D] imported " + who + " -> " + model);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogWarning("[3D] import failed: " + e);
                return false;
            }
        }

        private static bool ExtractZip(string source, string dir, out string error)
        {
            error = null;
            try
            {
                using (var archive = ZipFile.OpenRead(source))
                {
                    string fullRoot = Path.GetFullPath(dir) + Path.DirectorySeparatorChar;
                    foreach (var entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue;
                        string dest = Path.GetFullPath(Path.Combine(dir, entry.FullName.Replace('\\', '/').Replace('/', Path.DirectorySeparatorChar)));
                        if (!dest.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                            throw new Exception("压缩包包含非法路径");
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        entry.ExtractToFile(dest, true);
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                error = "ZIP 解包失败：" + e.Message;
                return false;
            }
        }

        private static void CopyCompanions(string sourceDir, string targetDir, string ext)
        {
            if (string.IsNullOrEmpty(sourceDir) || !Directory.Exists(sourceDir)) return;
            // V4.1.1.2：贴图目录名千差万别（tex / Texture / 材质 / img / Sph ...），
            // 旧版只认固定几个目录，贴图被漏掉就显示成白模。改为递归复制全部素材，
            // 保留原始相对路径（PMX 里的贴图路径是相对模型文件的），并跳过隐藏/系统目录。
            string root = Path.GetFullPath(sourceDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var queue = new Queue<string>();
            queue.Enqueue(root);
            long budget = 800L * 1024 * 1024;
            int guard = 0;
            while (queue.Count > 0 && guard++ < 20000)
            {
                string dir = queue.Dequeue();
                string rel = dir.Length > root.Length ? dir.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar) : "";
                if (rel.Length > 0 && rel.Split(Path.DirectorySeparatorChar).Length > 4) continue; // 最多 4 层子目录
                foreach (string file in Directory.GetFiles(dir))
                {
                    string e = Path.GetExtension(file).ToLowerInvariant();
                    if (!IsCompanionAsset(e)) continue;
                    long len = 0;
                    try { len = new FileInfo(file).Length; } catch { continue; }
                    if (len > budget) continue;
                    budget -= len;
                    string dst = string.IsNullOrEmpty(rel)
                        ? Path.Combine(targetDir, Path.GetFileName(file))
                        : Path.Combine(targetDir, rel, Path.GetFileName(file));
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    if (!File.Exists(dst)) File.Copy(file, dst, false);
                }
                foreach (string sub in Directory.GetDirectories(dir))
                {
                    string name = Path.GetFileName(sub);
                    if (name.StartsWith(".") || name.Equals("__MACOSX", StringComparison.OrdinalIgnoreCase)) continue;
                    queue.Enqueue(sub);
                }
            }
        }

        // 模型运行时会读取的素材类型：贴图、球面贴图、材质与模型本体。
        private static bool IsCompanionAsset(string e)
        {
            switch (e)
            {
                case ".png": case ".jpg": case ".jpeg": case ".bmp": case ".tga": case ".dds": case ".gif":
                case ".spa": case ".sph":
                case ".mtl": case ".obj": case ".pmx": case ".pmd": case ".glb": case ".gltf": case ".vrm":
                case ".txt": case ".json": case ".bin":
                    return true;
                default:
                    return false;
            }
        }

        private static readonly string[] PropKeywords =
        {
            "武器", "weapon", "鞋子", "鞋", "shoe", "旗", "flag", "小物", "prop", "accessory",
            "飾", "饰", "背景", "stage", "ステージ", "剣", "刀", "枪", "槍", "盾", "盾牌"
        };

        private static string FindModel(string dir)
        {
            string[] order = { "*.pmx", "*.glb", "*.vrm", "*.obj" };
            foreach (string pattern in order)
            {
                var files = Directory.GetFiles(dir, pattern, SearchOption.AllDirectories);
                if (files.Length == 0) continue;
                // 一个压缩包里常常同时有角色、武器、鞋子。先排除明显的零件，再取体积最大的那个，
                // 否则会把“武器.pmx / 鞋子.pmx”当成角色加载，出现只有一把刀的画面。
                var chars = new List<string>();
                for (int i = 0; i < files.Length; i++)
                {
                    string n = Path.GetFileNameWithoutExtension(files[i]).ToLowerInvariant();
                    bool prop = false;
                    for (int k = 0; k < PropKeywords.Length; k++)
                        if (n.Contains(PropKeywords[k].ToLowerInvariant())) { prop = true; break; }
                    if (!prop) chars.Add(files[i]);
                }
                var pool = chars.Count > 0 ? chars : new List<string>(files);
                pool.Sort((a, b) => new FileInfo(b).Length.CompareTo(new FileInfo(a).Length));
                return pool[0];
            }
            return null;
        }
    }
}
