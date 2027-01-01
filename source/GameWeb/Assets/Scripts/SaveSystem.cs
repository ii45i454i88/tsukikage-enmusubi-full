using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tsukikage
{
    [Serializable]
    public class SaveSlot
    {
        public bool used;
        public int slot;
        public string chapterId;
        public int lineIndex;
        public int affSui;
        public int affShio;
        public List<string> flags;
        public string preview;
        public string chapterTitle;
        public string time;
        public float played;
        public string endingId;
        public string customSui;
        public string customShio;
        // 2.3.1：读档时恢复画面，避免只恢复台词却停留在旧背景/立绘。
        public string bgId;
        public string bgmId;
        public string charLId;
        public string charCId;
        public string charRId;
        public float charLX = 0.26f;
        public float charCX = 0.50f;
        public float charRX = 0.74f;
        public string customSpriteSui;
        public string customSpriteShio;
        // V4.0.0：明确记录故事线，避免隐藏线读档后误回到原篇/DLC。
        public string route;
    }

    [Serializable]
    public class GlobalData
    {
        public List<string> endings = new List<string>();
        public int lastSlot = -1;
        public float totalPlayed = 0f;
        public int totalRuns = 0;
        public bool autoUnlockOmake = false;
    }

    [Serializable]
    public class Settings
    {
        public bool chibi = true;        // V5：Q版立绘模式（默认开启；剧情 / 小游戏通用，设置里可切 原版立绘 / 3D 模型）
        public int antiAlias = 4;        // V5：抗锯齿（0 关 / 2 / 4 / 8）
        public float textSpeed = 1.0f;   // 0.5x - 3x
        public float autoDelay = 2.0f;   // seconds after full text
        public float bgmVolume = 0.55f;
        public float seVolume = 0.8f;
        public bool fullscreen = true;
        public bool hideAfterChoice = false;
        // V4.0.0：隐藏故事线开关。默认关闭，旧设置会自动按 false 载入。
        public bool yandereEnabled = false;
        // V4.2.9：角色语音音量（0~1）与四位角色（小穗/悠/小汐/旁白）各自的演播声线。
        // 声线为 edge-tts ShortName（全部 309 条可选；旧版 barbara/columbia/paimon 由 VoicePlayer.Norm 自动迁移）。
        public float voiceVolume = 0.85f;
        public string voiceShio = "zh-CN-XiaoyiNeural";
        public string voiceYou = "zh-CN-XiaoxiaoNeural";
        public string voiceXi = "zh-CN-YunxiaNeural";
        public string voiceNarr = "zh-CN-XiaoxiaoNeural";
        public string voiceOther = "zh-CN-XiaoyiNeural";
        // V4.3.1：云端服务商（openai / azure / qwen-tts / qwen-realtime / volcengine）与火山引擎 AppID
        public string cloudProvider = "openai";
        public string cloudAppId = "";
        // V4.3.0：语音引擎（"edge" = edge-tts 309 条声线；"cloud" = 自定义云端 TTS API，OpenAI 兼容 /audio/speech）
        public string ttsEngine = "edge";
        public string cloudApiBase = "https://api.openai.com/v1";
        public string cloudApiKey = "";
        public string cloudModel = "tts-1";
        public string cloudFormat = "mp3";           // mp3 / wav
        public string cloudVoiceShio = "nova";
        public string cloudVoiceYou = "shimmer";
        public string cloudVoiceXi = "alloy";
        public string cloudVoiceNarr = "alloy";
        public string cloudVoiceOther = "nova";
    }

    [Serializable]
    public class ArchiveEntry
    {
        public string endingId;
        public string endingTitle;
        public string chapterId;
        public string chapterTitle;
        public int affSui;
        public int affShio;
        public float played;
        public string time;
        public string preview;
        public string customSui;
        public string customShio;
    }

    [Serializable]
    public class ArchiveList
    {
        public List<ArchiveEntry> items = new List<ArchiveEntry>();
    }

    public static class SaveSystem
    {
        public const int SlotCount = 12;
        public const int SlotAuto = -1;
        public const int SlotNewRun = -2;
        public const int SlotEnding = -3;

        public static string SlotLabel(int i)
        {
            if (i == SlotAuto) return "自动存档";
            if (i == SlotNewRun) return "新周目";
            if (i == SlotEnding) return "结局存档";
            return (i + 1).ToString("00");
        }

        private static string Key(int i)
        {
            if (i == SlotAuto) return "tsukikage_auto";
            if (i == SlotNewRun) return "tsukikage_newrun";
            if (i == SlotEnding) return "tsukikage_ending";
            return "tsukikage_slot_" + i;
        }

        public static SaveSlot LoadSlot(int i)
        {
            var raw = PlayerPrefs.GetString(Key(i), "");
            if (string.IsNullOrEmpty(raw)) return new SaveSlot { slot = i, used = false };
            try { return JsonUtility.FromJson<SaveSlot>(raw) ?? new SaveSlot { slot = i }; }
            catch { return new SaveSlot { slot = i }; }
        }

        public static void WriteSlot(int i, SaveSlot data)
        {
            data.slot = i;
            data.used = true;
            data.time = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            PlayerPrefs.SetString(Key(i), JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static void ClearSlot(int i)
        {
            PlayerPrefs.DeleteKey(Key(i));
            PlayerPrefs.Save();
        }

        /// <summary>导入存档时直接写回原始 JSON，避免再序列化丢失字段。</summary>
        public static void ImportSlotRaw(int i, string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            PlayerPrefs.SetString(Key(i), json);
        }

        public static void Flush()
        {
            PlayerPrefs.Save();
        }

        public static bool AnyManualSlot()
        {
            for (int i = 0; i < SlotCount; i++)
                if (LoadSlot(i).used) return true;
            return false;
        }

        public static SaveSlot LatestSave(bool includeYandere = true)
        {
            SaveSlot best = null;
            DateTime bestTime = DateTime.MinValue;
            var candidates = new List<int> { SlotAuto, SlotNewRun };
            for (int i = 0; i < SlotCount; i++) candidates.Add(i);
            foreach (var i in candidates)
            {
                var s = LoadSlot(i);
                if (!s.used) continue;
                if (!includeYandere && s.chapterId != null && s.chapterId.StartsWith("yan", StringComparison.Ordinal)) continue;
                DateTime t;
                if (!DateTime.TryParse(s.time, out t)) t = DateTime.MinValue.AddSeconds(i);
                if (t >= bestTime) { bestTime = t; best = s; }
            }
            return best;
        }

        public static GlobalData LoadGlobal()
        {
            var raw = PlayerPrefs.GetString("tsukikage_global", "");
            if (string.IsNullOrEmpty(raw)) return new GlobalData();
            try { return JsonUtility.FromJson<GlobalData>(raw) ?? new GlobalData(); }
            catch { return new GlobalData(); }
        }

        public static void SaveGlobal(GlobalData g)
        {
            PlayerPrefs.SetString("tsukikage_global", JsonUtility.ToJson(g));
            PlayerPrefs.Save();
        }

        public static Settings LoadSettings()
        {
            var raw = PlayerPrefs.GetString("tsukikage_settings", "");
            if (string.IsNullOrEmpty(raw)) return new Settings();
            try
            {
                var s = JsonUtility.FromJson<Settings>(raw) ?? new Settings();
                // V4.3.1：旧版存档没有 cloudProvider/cloudAppId 字段，做一次规范化
                if (string.IsNullOrEmpty(s.cloudProvider)) s.cloudProvider = "openai";
                if (s.ttsEngine != "cloud") s.ttsEngine = "edge";
                if (s.cloudAppId == null) s.cloudAppId = "";
                return s;
            }
            catch { return new Settings(); }
        }

        public static void SaveSettings(Settings s)
        {
            PlayerPrefs.SetString("tsukikage_settings", JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        // ---------------- 结局归档 ----------------

        public static ArchiveList LoadArchives()
        {
            var raw = PlayerPrefs.GetString("tsukikage_archives", "");
            if (string.IsNullOrEmpty(raw)) return new ArchiveList();
            try { return JsonUtility.FromJson<ArchiveList>(raw) ?? new ArchiveList(); }
            catch { return new ArchiveList(); }
        }

        public static void AddArchive(ArchiveEntry e)
        {
            var list = LoadArchives();
            if (list.items == null) list.items = new List<ArchiveEntry>();
            list.items.Insert(0, e);
            while (list.items.Count > 30) list.items.RemoveAt(list.items.Count - 1);
            PlayerPrefs.SetString("tsukikage_archives", JsonUtility.ToJson(list));
            PlayerPrefs.Save();
        }

        public static void ClearArchives()
        {
            PlayerPrefs.DeleteKey("tsukikage_archives");
            PlayerPrefs.Save();
        }
    }
}
