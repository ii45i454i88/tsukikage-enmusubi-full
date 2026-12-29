using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>自定义立绘导入：Windows 原生文件对话框 + Android ACTION_GET_CONTENT。</summary>
    public static class PortraitUploader
    {
        public static void Pick(string who, int mood)
        {
            if (Application.platform == RuntimePlatform.Android)
            {
                PickAndroid(who, mood);
                return;
            }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor)
            {
                string path = PickWindows("选择自定义立绘");
                if (string.IsNullOrEmpty(path)) return;
                string error;
                if (Import(path, who, mood, out error))
                {
                    Menus.OnPortraitUploaded(who);
                    if (GameApp.I != null) GameApp.I.Toast("已导入「" + Custom.MoodNameAt(mood) + "」立绘");
                }
                else if (GameApp.I != null)
                {
                    GameApp.I.Toast("导入失败：" + error);
                }
                return;
            }
#endif

            if (GameApp.I != null) GameApp.I.Toast("当前平台暂不支持文件选择");
        }

        /// <summary>为指定故事线单独上传剧情动作/侧身立绘，不会覆盖其他故事线的动作。</summary>
        public static void PickAction(string who, int route)
        {
            if (route < 0 || route >= Custom.RouteCount)
            {
                if (GameApp.I != null) GameApp.I.Toast("故事线编号无效");
                return;
            }
            if (Application.platform == RuntimePlatform.Android)
            {
                PickAndroidAction(who, route);
                return;
            }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor)
            {
                string path = PickWindows("选择剧情动作立绘");
                if (string.IsNullOrEmpty(path)) return;
                string error;
                if (ImportAction(path, who, route, out error))
                {
                    Menus.OnPortraitUploaded(who);
                    if (GameApp.I != null) GameApp.I.Toast("已导入「" + Custom.RouteNameAt(route) + "」剧情动作");
                }
                else if (GameApp.I != null)
                {
                    GameApp.I.Toast("导入失败：" + error);
                }
                return;
            }
#endif

            if (GameApp.I != null) GameApp.I.Toast("当前平台暂不支持文件选择");
        }

        public static bool Import(string sourcePath, string who, int mood, out string error)
        {
            error = "";
            if (who != "sui" && who != "shio")
            {
                error = "角色代号无效";
                return false;
            }
            if (mood < 0 || mood >= Custom.MoodCount)
            {
                error = "心情槽位无效";
                return false;
            }
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                error = "找不到选择的图片文件";
                return false;
            }

            if (sourcePath.EndsWith(".raw", StringComparison.OrdinalIgnoreCase))
                return ImportRaw(sourcePath, who, mood, out error);

            Texture2D tex = null;
            try
            {
                long length = new FileInfo(sourcePath).Length;
                if (length <= 0) { error = "图片文件为空"; return false; }
                if (length > 20L * 1024L * 1024L) { error = "图片超过 20MB，请换一张较小的图"; return false; }

                byte[] bytes = File.ReadAllBytes(sourcePath);
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    error = "无法识别图片格式，请使用 PNG / JPG / WEBP";
                    return false;
                }
                if (tex.width < 64 || tex.height < 64)
                {
                    error = "图片尺寸太小，至少需要 64×64";
                    return false;
                }

                // 控制运行时显存与安装包体积：最长边不超过 1600 像素。
                const int MaxSide = 1600;
                int maxSide = Mathf.Max(tex.width, tex.height);
                if (maxSide > MaxSide)
                {
                    float scale = MaxSide / (float)maxSide;
                    int nw = Mathf.Max(1, Mathf.RoundToInt(tex.width * scale));
                    int nh = Mathf.Max(1, Mathf.RoundToInt(tex.height * scale));
                    var rt = RenderTexture.GetTemporary(nw, nh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(tex, rt);
                    var old = RenderTexture.active;
                    RenderTexture.active = rt;
                    var resized = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
                    resized.ReadPixels(new Rect(0, 0, nw, nh), 0, 0);
                    resized.Apply();
                    RenderTexture.active = old;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.Destroy(tex);
                    tex = resized;
                }

                byte[] png = tex.EncodeToPNG();
                if (png == null || png.Length == 0)
                {
                    error = "图片编码失败";
                    return false;
                }

                string dir = Path.Combine(Application.persistentDataPath, "CustomPortraits");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, who + "_" + Custom.MoodIdAt(mood) + "_"
                    + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".png");
                File.WriteAllBytes(file, png);

                string oldPath = Custom.GetMoodPath(who, mood);
                Custom.SetMoodPath(who, mood, file);
                Custom.Save();
                CustomPortraits.ClearCache();
                if (!string.IsNullOrEmpty(oldPath) && oldPath != file) Custom.DeletePortraitFile(oldPath);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogWarning("[Custom] import portrait failed: " + e);
                return false;
            }
            finally
            {
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
        }

        // Android 原生层输出的 RGBA 原始纹理：只校验头部并保存，避免 Texture2D.LoadImage 在部分模拟器上触发 SIGILL。
        private static bool ImportRaw(string sourcePath, string who, int mood, out string error)
        {
            error = "";
            try
            {
                using (var fs = File.OpenRead(sourcePath))
                using (var reader = new BinaryReader(fs))
                {
                    int w = reader.ReadInt32();
                    int h = reader.ReadInt32();
                    if (w < 64 || h < 64)
                    {
                        error = "图片尺寸太小，至少需要 64×64";
                        return false;
                    }
                    if (w > 1600 || h > 1600)
                    {
                        error = "图片尺寸超出限制";
                        return false;
                    }
                    long expected = 8L + (long)w * h * 4L;
                    if (fs.Length != expected)
                    {
                        error = "图片数据不完整";
                        return false;
                    }

                    string dir = Path.Combine(Application.persistentDataPath, "CustomPortraits");
                    Directory.CreateDirectory(dir);
                    string file = Path.Combine(dir, who + "_" + Custom.MoodIdAt(mood) + "_"
                        + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".raw");
                    File.Copy(sourcePath, file, true);

                    string oldPath = Custom.GetMoodPath(who, mood);
                    Custom.SetMoodPath(who, mood, file);
                    Custom.Save();
                    CustomPortraits.ClearCache();
                    if (!string.IsNullOrEmpty(oldPath) && oldPath != file) Custom.DeletePortraitFile(oldPath);
                    return true;
                }
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogWarning("[Custom] import raw portrait failed: " + e);
                return false;
            }
        }

        public static bool Import(string sourcePath, string who, int mood)
        {
            string error;
            return Import(sourcePath, who, mood, out error);
        }

        // ---------------- 按故事线独立的剧情动作导入 ----------------

        public static bool ImportAction(string sourcePath, string who, int route, out string error)
        {
            error = "";
            if (who != "sui" && who != "shio")
            {
                error = "角色代号无效";
                return false;
            }
            if (route < 0 || route >= Custom.RouteCount)
            {
                error = "故事线编号无效";
                return false;
            }
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                error = "找不到选择的图片文件";
                return false;
            }
            if (sourcePath.EndsWith(".raw", StringComparison.OrdinalIgnoreCase))
                return ImportRawAction(sourcePath, who, route, out error);

            Texture2D tex = null;
            try
            {
                long length = new FileInfo(sourcePath).Length;
                if (length <= 0) { error = "图片文件为空"; return false; }
                if (length > 20L * 1024L * 1024L) { error = "图片超过 20MB，请换一张较小的图"; return false; }

                byte[] bytes = File.ReadAllBytes(sourcePath);
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    error = "无法识别图片格式，请使用 PNG / JPG / WEBP";
                    return false;
                }
                if (tex.width < 64 || tex.height < 64)
                {
                    error = "图片尺寸太小，至少需要 64×64";
                    return false;
                }

                const int MaxSide = 1600;
                int maxSide = Mathf.Max(tex.width, tex.height);
                if (maxSide > MaxSide)
                {
                    float scale = MaxSide / (float)maxSide;
                    int nw = Mathf.Max(1, Mathf.RoundToInt(tex.width * scale));
                    int nh = Mathf.Max(1, Mathf.RoundToInt(tex.height * scale));
                    var rt = RenderTexture.GetTemporary(nw, nh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    Graphics.Blit(tex, rt);
                    var old = RenderTexture.active;
                    RenderTexture.active = rt;
                    var resized = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
                    resized.ReadPixels(new Rect(0, 0, nw, nh), 0, 0);
                    resized.Apply();
                    RenderTexture.active = old;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.Destroy(tex);
                    tex = resized;
                }

                byte[] png = tex.EncodeToPNG();
                if (png == null || png.Length == 0) { error = "图片编码失败"; return false; }

                string dir = Path.Combine(Application.persistentDataPath, "CustomPortraits");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, who + "_action_r" + route + "_"
                    + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".png");
                File.WriteAllBytes(file, png);

                string oldPath = Custom.GetActionPath(who, route);
                Custom.SetActionPath(who, route, file);
                Custom.Save();
                CustomPortraits.ClearCache();
                if (!string.IsNullOrEmpty(oldPath) && oldPath != file) Custom.DeletePortraitFile(oldPath);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogWarning("[Custom] import action portrait failed: " + e);
                return false;
            }
            finally
            {
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
        }

        private static bool ImportRawAction(string sourcePath, string who, int route, out string error)
        {
            error = "";
            try
            {
                using (var fs = File.OpenRead(sourcePath))
                using (var reader = new BinaryReader(fs))
                {
                    int w = reader.ReadInt32();
                    int h = reader.ReadInt32();
                    if (w < 64 || h < 64) { error = "图片尺寸太小，至少需要 64×64"; return false; }
                    if (w > 1600 || h > 1600) { error = "图片尺寸超出限制"; return false; }
                    long expected = 8L + (long)w * h * 4L;
                    if (fs.Length != expected) { error = "图片数据不完整"; return false; }

                    string dir = Path.Combine(Application.persistentDataPath, "CustomPortraits");
                    Directory.CreateDirectory(dir);
                    string file = Path.Combine(dir, who + "_action_r" + route + "_"
                        + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".raw");
                    File.Copy(sourcePath, file, true);

                    string oldPath = Custom.GetActionPath(who, route);
                    Custom.SetActionPath(who, route, file);
                    Custom.Save();
                    CustomPortraits.ClearCache();
                    if (!string.IsNullOrEmpty(oldPath) && oldPath != file) Custom.DeletePortraitFile(oldPath);
                    return true;
                }
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogWarning("[Custom] import raw action portrait failed: " + e);
                return false;
            }
        }

        public static bool ImportAction(string sourcePath, string who, int route)
        {
            string error;
            return ImportAction(sourcePath, who, route, out error);
        }

        private static void PickAndroid(string who, int mood)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    activity.Call("pickPortrait", who, mood);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Custom] android picker failed: " + e);
                if (GameApp.I != null) GameApp.I.Toast("无法打开安卓文件选择器：" + e.Message);
            }
        }

        /// <summary>
        /// Android 原生选择器复用原有的 pickPortrait(who, mood) 接口：
        /// mood 100 + 故事线编号 表示剧情动作槽，避免修改已稳定通过的 Java 代码。
        /// </summary>
        private static void PickAndroidAction(string who, int route)
        {
            PickAndroid(who, 100 + route);
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public string lpstrFilter;
            public string lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public IntPtr lpstrFile;
            public int nMaxFile;
            public IntPtr lpstrFileTitle;
            public int nMaxFileTitle;
            public string lpstrInitialDir;
            public string lpstrTitle;
            public int flags;
            public short nFileOffset;
            public short nFileExtension;
            public string lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public string lpTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int flagsEx;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetOpenFileNameW(ref OpenFileName ofn);

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        private static string PickWindows(string title)
        {
            return PickWindowsFile(title, "图片文件\0*.png;*.jpg;*.jpeg;*.webp\0所有文件\0*.*\0");
        }

        /// <summary>供 3D 模型上传复用原生文件对话框。</summary>
        public static string PickWindowsFile(string title, string filter)
        {
            const int OFN_FILEMUSTEXIST = 0x00001000;
            const int OFN_PATHMUSTEXIST = 0x00000800;
            const int OFN_NOCHANGEDIR = 0x00000008;
            IntPtr fileBuffer = IntPtr.Zero;
            try
            {
                fileBuffer = Marshal.AllocHGlobal(4096 * 2);
                Marshal.WriteInt16(fileBuffer, 0, 0);
                var ofn = new OpenFileName();
                ofn.lStructSize = Marshal.SizeOf(typeof(OpenFileName));
                ofn.hwndOwner = GetActiveWindow();
                ofn.lpstrFilter = filter;
                ofn.nFilterIndex = 1;
                ofn.lpstrFile = fileBuffer;
                ofn.nMaxFile = 4096;
                ofn.lpstrTitle = title;
                ofn.flags = OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR;
                bool ok = GetOpenFileNameW(ref ofn);
                if (!ok) return null;
                string path = Marshal.PtrToStringUni(fileBuffer);
                return string.IsNullOrEmpty(path) ? null : path;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Custom] win file dialog failed: " + e);
                if (GameApp.I != null) GameApp.I.Toast("打开文件对话框失败：" + e.Message);
                return null;
            }
            finally
            {
                if (fileBuffer != IntPtr.Zero) Marshal.FreeHGlobal(fileBuffer);
            }
        }
#endif
    }
}
