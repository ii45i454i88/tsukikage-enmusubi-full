using System;
using System.IO;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>玩家自定义：两位女主角的显示名、基础立绘与按心情上传的自定义立绘。</summary>
    [Serializable]
    public class CustomData
    {
        public string nameSui = "小穗";
        public string nameShio = "小汐";
        public string spriteSui = "sui";    // "sui"/"shio" 表示跟随剧情表情；否则为具体立绘 id
        public string spriteShio = "shio";

        // 8 个心情槽位，保存导入后的本地图片路径；空字符串表示使用内置立绘。
        public string[] moodSui = new string[Custom.MoodCount];
        public string[] moodShio = new string[Custom.MoodCount];

        // V4.0.0：按故事线独立保存的“剧情动作/侧身”立绘。
        // 0=原篇，1=DLC 白夜花，2=隐藏故事线；各线互不影响。
        public string[] actionSui = new string[Custom.RouteCount];
        public string[] actionShio = new string[Custom.RouteCount];

        // V4.1.1.1：角色默认使用实时 3D 模型；empty 表示使用内置 PMX。
        // 自定义模型保存为可读取的最终模型路径（ZIP 会在导入时解包）。
        public bool use3D = false;
        public int formatVersion = 1;
        public string modelSui = "";
        public string modelShio = "";
        public string modelSuiLabel = "";
        public string modelShioLabel = "";
    }

    public static class Custom
    {
        private const string KeyName = "tsukikage_custom_v2";
        private static CustomData _data;

        public const int MoodCount = 8;
        public const int RouteCount = 3;
        public const int RouteOriginal = 0;
        public const int RouteDlc = 1;
        public const int RouteHidden = 2;

        public static readonly string[] RouteNames =
        {
            "原篇", "DLC 白夜花", "隐藏故事"
        };
        public const int MoodNormal = 0;
        public const int MoodSmile = 1;
        public const int MoodShy = 2;
        public const int MoodSurprise = 3;
        public const int MoodBlink = 4;
        public const int MoodSad = 5;
        public const int MoodAngry = 6;
        public const int MoodPose = 7;

        public static readonly string[] MoodIds =
        {
            "normal", "smile", "shy", "surprise", "blink", "sad", "angry", "pose"
        };

        public static readonly string[] MoodNames =
        {
            "平静", "微笑", "害羞", "惊讶", "眨眼", "难过", "生气", "动作 / 侧身"
        };

        public static readonly string[] PortraitIds =
        {
            "sui_normal", "sui_smile", "sui_shy", "sui_surprise",
            "sui_blink", "sui_side", "shio_normal", "shio_side"
        };

        public static readonly string[] PortraitNames =
        {
            "小穗·微笑", "小穗·笑颜", "小穗·害羞", "小穗·惊讶",
            "小穗·眨眼", "小穗·侧颜", "小汐·静立", "小汐·侧颜"
        };

        public static CustomData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            var raw = PlayerPrefs.GetString(KeyName, "");
            if (string.IsNullOrEmpty(raw))
            {
                _data = new CustomData();
                return;
            }
            try { _data = JsonUtility.FromJson<CustomData>(raw) ?? new CustomData(); }
            catch { _data = new CustomData(); }
            if (string.IsNullOrEmpty(_data.nameSui)) _data.nameSui = "小穗";
            if (string.IsNullOrEmpty(_data.nameShio)) _data.nameShio = "小汐";
            // V5.1.0：名字规范化（去首尾空白/控制符），避免旧存档残留导致替换误判
            _data.nameSui = _data.nameSui.Trim();
            _data.nameShio = _data.nameShio.Trim();
            if (_data.nameSui.Length == 0) _data.nameSui = "小穗";
            if (_data.nameShio.Length == 0) _data.nameShio = "小汐";
            // V5.1.0：清理历史遗留的自检残留（旧版自检被中途终止时，可能把测试名「栞」持久化）
            if (_data.nameShio == "栞" && _data.nameSui == "小穗") _data.nameShio = "小汐";
            if (string.IsNullOrEmpty(_data.spriteSui)) _data.spriteSui = "sui";
            if (string.IsNullOrEmpty(_data.spriteShio)) _data.spriteShio = "shio";

            // 兼容旧存档/旧偏好：补齐新增的心情数组。
            _data.moodSui = NormalizeMoodArray(_data.moodSui);
            _data.moodShio = NormalizeMoodArray(_data.moodShio);
            _data.actionSui = NormalizeRouteArray(_data.actionSui);
            _data.actionShio = NormalizeRouteArray(_data.actionShio);
            if (_data.modelSui == null) _data.modelSui = "";
            if (_data.modelShio == null) _data.modelShio = "";
            if (_data.modelSuiLabel == null) _data.modelSuiLabel = "";
            if (_data.modelShioLabel == null) _data.modelShioLabel = "";
            if (_data.formatVersion < 2)
            {
                // V4.1.1.2：默认改用经典 2D 立绘，3D 舞台需在设置里手动开启。
                _data.use3D = false;
                _data.formatVersion = 2;
            }
        }

        private static string[] NormalizeRouteArray(string[] source)
        {
            var result = new string[RouteCount];
            if (source != null)
            {
                int n = Mathf.Min(source.Length, RouteCount);
                for (int i = 0; i < n; i++) result[i] = source[i] ?? "";
            }
            return result;
        }

        private static string[] NormalizeMoodArray(string[] source)
        {
            var result = new string[MoodCount];
            if (source != null)
            {
                int n = Mathf.Min(source.Length, MoodCount);
                for (int i = 0; i < n; i++) result[i] = source[i] ?? "";
            }
            return result;
        }

        public static void Save()
        {
            if (_data == null) return;
            _data.formatVersion = 2;
            _data.moodSui = NormalizeMoodArray(_data.moodSui);
            _data.moodShio = NormalizeMoodArray(_data.moodShio);
            _data.actionSui = NormalizeRouteArray(_data.actionSui);
            _data.actionShio = NormalizeRouteArray(_data.actionShio);
            PlayerPrefs.SetString(KeyName, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            _data = new CustomData();
            Save();
            CustomPortraits.ClearCache();
        }

        public static bool Use3D
        {
            get { return Data.use3D; }
            set { Data.use3D = value; Save(); }
        }

        public static string ModelPath(string who)
        {
            return who == "sui" ? Data.modelSui : who == "shio" ? Data.modelShio : "";
        }

        public static string ModelLabel(string who)
        {
            string label = who == "sui" ? Data.modelSuiLabel : who == "shio" ? Data.modelShioLabel : "";
            if (!string.IsNullOrEmpty(label)) return label;
            string path = ModelPath(who);
            if (!string.IsNullOrEmpty(path)) return "自定义 · " + System.IO.Path.GetFileName(path);
            return ModelLoader3D.BuiltinLabel(who);
        }

        public static void SetModel(string who, string path, string label)
        {
            if (who == "sui") { Data.modelSui = path ?? ""; Data.modelSuiLabel = label ?? ""; }
            else if (who == "shio") { Data.modelShio = path ?? ""; Data.modelShioLabel = label ?? ""; }
            Save();
        }

        public static bool HasCustomModel(string who)
        {
            string path = ModelPath(who);
            return !string.IsNullOrEmpty(path) && System.IO.File.Exists(path);
        }

        // 私有区占位符，避免两个名字互相包含时发生二次替换（例如小穗改成“小汐”）。
        private const string SuiToken = "\uE000";
        private const string ShioToken = "\uE001";

        /// <summary>把剧本里的默认人名替换成玩家自定义名。</summary>
        public static string Text(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var d = Data;
            // 先一次性换掉原文里的默认名，再回填自定义名，避免替换结果被第二轮命中。
            s = s.Replace("小穗", SuiToken).Replace("小汐", ShioToken);
            s = s.Replace(SuiToken, d.nameSui).Replace(ShioToken, d.nameShio);
            return s;
        }

        public static string Display(string who)
        {
            return Text(who);
        }

        /// <summary>剧本角色代号 → 实际使用的基础立绘 id。</summary>
        public static string BaseSprite(string who)
        {
            var d = Data;
            if (who == "sui") return d.spriteSui;
            if (who == "shio") return d.spriteShio;
            return who;
        }

        public static string NameOf(string who)
        {
            var d = Data;
            if (who == "sui") return d.nameSui;
            if (who == "shio") return d.nameShio;
            return who;
        }

        public static string[] MoodsOf(string who)
        {
            var d = Data;
            return who == "sui" ? d.moodSui : who == "shio" ? d.moodShio : null;
        }

        public static string GetMoodPath(string who, int mood)
        {
            var arr = MoodsOf(who);
            if (arr == null || mood < 0 || mood >= arr.Length) return "";
            return arr[mood] ?? "";
        }

        public static bool HasCustomMood(string who, int mood)
        {
            string path = GetMoodPath(who, mood);
            return !string.IsNullOrEmpty(path) && File.Exists(path);
        }

        public static bool HasAnyCustomMood(string who)
        {
            for (int i = 0; i < MoodCount; i++)
                if (HasCustomMood(who, i)) return true;
            return false;
        }

        public static void SetMoodPath(string who, int mood, string path)
        {
            var arr = MoodsOf(who);
            if (arr == null || mood < 0 || mood >= arr.Length) return;
            arr[mood] = path ?? "";
        }

        public static void ClearMood(string who, int mood)
        {
            string old = GetMoodPath(who, mood);
            SetMoodPath(who, mood, "");
            Save();
            DeletePortraitFile(old);
            CustomPortraits.ClearCache();
        }

        // ---------------- 按故事线独立的剧情动作 ----------------

        public static string[] ActionsOf(string who)
        {
            var d = Data;
            return who == "sui" ? d.actionSui : who == "shio" ? d.actionShio : null;
        }

        public static string GetActionPath(string who, int route)
        {
            var arr = ActionsOf(who);
            if (arr == null || route < 0 || route >= arr.Length) return "";
            return arr[route] ?? "";
        }

        public static bool HasCustomAction(string who, int route)
        {
            string path = GetActionPath(who, route);
            return !string.IsNullOrEmpty(path) && File.Exists(path);
        }

        public static void SetActionPath(string who, int route, string path)
        {
            var arr = ActionsOf(who);
            if (arr == null || route < 0 || route >= arr.Length) return;
            arr[route] = path ?? "";
        }

        public static void ClearAction(string who, int route)
        {
            string old = GetActionPath(who, route);
            SetActionPath(who, route, "");
            Save();
            DeletePortraitFile(old);
            CustomPortraits.ClearCache();
        }

        public static string ActionSpriteId(string who, int route)
        {
            if (route < 0 || route >= RouteCount) route = RouteOriginal;
            return "customact_" + who + "_" + route;
        }

        public static string RouteNameAt(int route)
        {
            if (route < 0 || route >= RouteNames.Length) return RouteNames[0];
            return RouteNames[route];
        }

        public static int RouteIndexOfChapter(string chapterId)
        {
            if (string.IsNullOrEmpty(chapterId)) return RouteOriginal;
            if (chapterId.StartsWith("yan", StringComparison.Ordinal)) return RouteHidden;
            if (chapterId.StartsWith("dlc", StringComparison.Ordinal)) return RouteDlc;
            return RouteOriginal;
        }

        public static void DeletePortraitFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e) { Debug.LogWarning("[Custom] delete portrait failed: " + e.Message); }
        }

        public static int MoodIndexOf(string moodId)
        {
            if (string.IsNullOrEmpty(moodId)) return -1;
            for (int i = 0; i < MoodIds.Length; i++)
                if (MoodIds[i] == moodId) return i;
            return -1;
        }

        public static string MoodIdAt(int mood)
        {
            if (mood < 0 || mood >= MoodIds.Length) return "normal";
            return MoodIds[mood];
        }

        public static string MoodNameAt(int mood)
        {
            if (mood < 0 || mood >= MoodNames.Length) return "平静";
            return MoodNames[mood];
        }

        private static int MoodOf(string emo)
        {
            if (string.IsNullOrEmpty(emo)) return MoodNormal;
            switch (emo)
            {
                case "normal": return MoodNormal;
                case "smile":
                case "happy": return MoodSmile;
                case "shy": return MoodShy;
                case "surprise": return MoodSurprise;
                case "blink": return MoodBlink;
                case "sad": return MoodSad;
                case "angry": return MoodAngry;
                case "pose":
                case "side":
                case "pose2": return MoodPose;
                default: return MoodNormal;
            }
        }

        /// <summary>自定义立绘的稳定 id；真正的文件路径在读取时从全局偏好里解析。</summary>
        public static string CustomSpriteId(string who, int mood)
        {
            return "custom_" + who + "_" + MoodIdAt(mood);
        }

        /// <summary>
        /// 根据剧情情绪标签与台词推断心情；只有在玩家上传了对应心情的立绘时才使用自定义图。
        /// 动作/侧身槽位优先使用当前故事线独立上传的动作图，避免原篇、DLC 与隐藏线互相覆盖。
        /// </summary>
        public static string PortraitId(string who, string emo, string text, int route = RouteOriginal)
        {
            int mood = MoodOf(emo);
            // 分线动作比“锁定立绘”更具体：玩家为当前故事线上传了动作图时，先使用动作图。
            if (mood == MoodPose && HasCustomAction(who, route))
                return ActionSpriteId(who, route);

            string baseId = BaseSprite(who);
            if (baseId != who) return baseId;

            bool hasCustom = HasAnyCustomMood(who);
            // 剧本里 normal 占大多数；此时用台词关键词补足表情变化。
            if (hasCustom && mood == MoodNormal)
            {
                int inferred = InferMood(text);
                if (inferred >= 0 && HasCustomMood(who, inferred)) mood = inferred;
            }

            if (mood == MoodPose && HasCustomAction(who, route))
                return ActionSpriteId(who, route);
            if (HasCustomMood(who, mood)) return CustomSpriteId(who, mood);
            string builtIn = who + "_" + MoodIdAt(mood == MoodPose ? MoodNormal : mood);
            return builtIn;
        }

        private static int InferMood(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            if (ContainsAny(text, "哭", "泪", "难过", "悲伤", "痛苦", "寂寞", "失去", "离开", "对不起",
                "心口", "想念", "消失", "忘记", "冰冷", "再见", "舍不得", "孤独")) return MoodSad;
            if (ContainsAny(text, "生气", "愤怒", "讨厌", "混蛋", "笨蛋", "过分", "凭什么", "咬牙",
                "握拳", "皱眉", "恼火", "别这样", "不许")) return MoodAngry;
            if (ContainsAny(text, "脸红", "害羞", "耳根", "心跳", "告白", "喜欢你", "别开脸",
                "小声", "低下头", "不好意思", "羞涩")) return MoodShy;
            if (ContainsAny(text, "惊讶", "吃惊", "愣住", "瞪", "竟然", "没想到", "突然", "咦",
                "什么？", "怎么会")) return MoodSurprise;
            if (ContainsAny(text, "笑", "开心", "高兴", "温柔", "眼睛弯", "嘴角", "真好",
                "太好了", "轻声", "嘻嘻")) return MoodSmile;
            if (ContainsAny(text, "转身", "侧身", "背过", "伸出手", "握住", "拥抱", "靠近",
                "抬头", "望向", "站起来", "走过去")) return MoodPose;
            return -1;
        }

        private static bool ContainsAny(string text, params string[] words)
        {
            for (int i = 0; i < words.Length; i++)
                if (text.Contains(words[i])) return true;
            return false;
        }
    }

    /// <summary>自定义立绘的运行时加载缓存。文件路径由 CustomData 保存，跨平台存档只存稳定 id。</summary>
    public static class CustomPortraits
    {
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> Cache =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        public static bool IsCustomId(string id)
        {
            return !string.IsNullOrEmpty(id)
                && (id.StartsWith("custom_", StringComparison.Ordinal)
                    || id.StartsWith("customact_", StringComparison.Ordinal));
        }

        public static Sprite Load(string id)
        {
            if (!IsCustomId(id)) return null;
            if (Cache.TryGetValue(id, out var cached) && cached != null) return cached;

            string path = "";
            if (id.StartsWith("customact_", StringComparison.Ordinal))
            {
                string tail = id.Substring("customact_".Length);
                int split = tail.LastIndexOf('_');
                if (split <= 0) return null;
                string who = tail.Substring(0, split);
                int route;
                if (!int.TryParse(tail.Substring(split + 1), out route)) return null;
                path = Custom.GetActionPath(who, route);
            }
            else
            {
                string tail = id.Substring("custom_".Length);
                int split = tail.IndexOf('_');
                if (split <= 0) return null;
                string who = tail.Substring(0, split);
                string moodId = tail.Substring(split + 1);
                int mood = Custom.MoodIndexOf(moodId);
                if (mood < 0) return null;
                path = Custom.GetMoodPath(who, mood);
            }
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Texture2D tex;
                if (path.EndsWith(".raw", StringComparison.OrdinalIgnoreCase))
                {
                    // Android 原生层输出的 RGBA 数据：width、height、自下而上的像素。
                    if (bytes.Length < 8) return null;
                    int w = BitConverter.ToInt32(bytes, 0);
                    int h = BitConverter.ToInt32(bytes, 4);
                    if (w < 1 || h < 1 || w > 1600 || h > 1600) return null;
                    int expected = 8 + w * h * 4;
                    if (bytes.Length < expected) return null;
                    byte[] raw = new byte[w * h * 4];
                    Buffer.BlockCopy(bytes, 8, raw, 0, raw.Length);
                    tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tex.LoadRawTextureData(raw);
                    tex.Apply();
                }
                else
                {
                    tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!tex.LoadImage(bytes))
                    {
                        UnityEngine.Object.Destroy(tex);
                        return null;
                    }
                }
                tex.wrapMode = TextureWrapMode.Clamp;
                var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                Cache[id] = sprite;
                return sprite;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Custom] load portrait failed: " + path + " / " + e.Message);
                return null;
            }
        }

        public static void ClearCache()
        {
            foreach (var s in Cache.Values)
                if (s != null) UnityEngine.Object.Destroy(s);
            Cache.Clear();
        }
    }
}
