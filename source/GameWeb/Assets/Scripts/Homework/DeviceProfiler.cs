using System;
using System.Globalization;

namespace JiaoMeiMei.Core
{
    /// <summary>v2.0：设备环境与自动档位（纯 C#，可被核心单测编译）。</summary>
    public class DeviceEnv
    {
        public int Cores = 4;
        public int MemoryMB = 4096;
        public string Gpu = "";
        public bool IsWeb = false;
        public bool HasWebGPU = false;
        public bool HasWebGL2 = false;
        public bool SpeechRecognition = false;
        public bool BrowserTts = false;
        public bool MeSpeak = false;
        public int BrowserVoices = 0;
        public int SystemVoices = 0;
        public string MicPermission = "unknown";
        public bool HasNeuralTts = false;
        public double MemoryGB { get { return MemoryMB / 1024.0; } }
    }

    public static class DeviceProfiler
    {
        public const int Auto = 0;
        public const int Low = 1;
        public const int Mid = 2;
        public const int High = 3;

        public static int ClampSetting(int setting)
        {
            if (setting < Auto) return Auto;
            if (setting > High) return High;
            return setting;
        }

        public static string TierName(int tier)
        {
            switch (ClampSetting(tier))
            {
                case Auto: return "自动识别";
                case Low: return "轻量";
                case Mid: return "均衡";
                case High: return "高配";
                default: return "自动识别";
            }
        }

        /// <summary>按设备打分：轻量（≤4GB/2 核）→ 轻量；≥16GB 且 ≥8 核 → 高配；其余均衡。Web 端无 WebGPU 最高只给均衡。</summary>
        public static int ResolveTier(int setting, DeviceEnv env)
        {
            int s = ClampSetting(setting);
            if (s != Auto) return s;
            env = env ?? new DeviceEnv();
            int cores = Math.Max(1, env.Cores);
            double mem = Math.Max(0.5, env.MemoryGB);
            if (cores <= 2 || mem <= 4.0) return Low;
            if (cores >= 8 && mem >= 15.0)
            {
                if (env.IsWeb && !env.HasWebGPU) return Mid;
                return High;
            }
            return Mid;
        }

        public static int RecommendMaxTokens(int tier)
        {
            switch (ClampSetting(tier))
            {
                case Low: return 160;
                case High: return 512;
                default: return 360;
            }
        }

        public static double RecommendTemperature(int tier)
        {
            switch (ClampSetting(tier))
            {
                case Low: return 0.6;
                case High: return 0.8;
                default: return 0.7;
            }
        }

        /// <summary>推荐配音引擎：网页高配且有 WebGPU（或高配桌面带本地神经语音）→ CosyVoice3；其余内置 20 档声线。</summary>
        public static string RecommendVoiceEngine(int tier, DeviceEnv env)
        {
            int t = ResolveTier(tier, env);
            env = env ?? new DeviceEnv();
            if (t == High)
            {
                if (env.IsWeb && env.HasWebGPU) return VoicePresetRules.EngineCosy;
                if (!env.IsWeb && env.HasNeuralTts) return "local_neural";
            }
            return VoicePresetRules.EngineBuiltin;
        }

        public static string RecommendationLine(int setting, DeviceEnv env)
        {
            int tier = ResolveTier(setting, env);
            string voice = RecommendVoiceEngine(setting, env);
            string voiceLabel = voice == VoicePresetRules.EngineCosy ? "CosyVoice3（网页按需拉取+缓存）"
                : (voice == "local_neural" ? "本地神经语音" : "内置 20 档声线（离线）");
            return "设备档位：" + TierName(tier) + " · 推荐文本 " + RecommendMaxTokens(tier) + " tokens · 推荐语音：" + voiceLabel;
        }

        public static string Summary(DeviceEnv env)
        {
            if (env == null) return "尚未检测设备";
            string mem = env.MemoryGB >= 1.0 ? env.MemoryGB.ToString("0.#", CultureInfo.InvariantCulture) + "GB" : env.MemoryMB + "MB";
            string s = env.Cores + " 核 · " + mem;
            if (!string.IsNullOrEmpty(env.Gpu)) s += " · " + ShortGpu(env.Gpu);
            if (env.IsWeb)
            {
                s += " · 语音识别" + (env.SpeechRecognition ? "✓" : "✗");
                s += " · 浏览器语音" + (env.BrowserTts ? "✓" : "✗");
                s += " · meSpeak" + (env.MeSpeak ? "✓" : "✗");
                s += " · WebGPU" + (env.HasWebGPU ? "✓" : "✗");
                if (env.BrowserVoices > 0) s += " · 系统声线 " + env.BrowserVoices + " 条";
                if (!string.IsNullOrEmpty(env.MicPermission) && env.MicPermission != "unknown" && env.MicPermission != "prompt")
                    s += " · 麦克风 " + MicName(env.MicPermission);
            }
            else
            {
                s += " · 系统声线 " + env.SystemVoices + " 条";
                s += " · 语音识别" + (env.SpeechRecognition ? "✓" : "✗");
            }
            return s;
        }

        public static string MicName(string state)
        {
            switch ((state ?? "").ToLowerInvariant())
            {
                case "granted": return "已授权";
                case "denied": return "已拒绝";
                case "prompt": return "待授权";
                default: return "未检测";
            }
        }

        private static string ShortGpu(string gpu)
        {
            string g = (gpu ?? "").Trim();
            if (g.Length <= 26) return g;
            return g.Substring(0, 26) + "…";
        }

        /// <summary>解析 JmmWebSpeech 的 JMM_WebDevice_Probe 回传的扁平 JSON；解析失败保留默认值。</summary>
        public static DeviceEnv ParseWebProbe(string json)
        {
            var env = new DeviceEnv { IsWeb = true };
            if (string.IsNullOrEmpty(json)) return env;
            int v;
            if (TryInt(json, "cores", out v)) env.Cores = Math.Max(1, v);
            double d;
            if (TryDouble(json, "memoryGB", out d)) env.MemoryMB = (int)Math.Round(Math.Max(0.25, d) * 1024.0);
            else if (TryInt(json, "memoryMB", out v)) env.MemoryMB = Math.Max(256, v);
            env.HasWebGPU = ReadBool(json, "webgpu");
            env.HasWebGL2 = ReadBool(json, "webgl2");
            env.SpeechRecognition = ReadBool(json, "speechRecognition");
            env.BrowserTts = ReadBool(json, "browserTts");
            env.MeSpeak = ReadBool(json, "meSpeak");
            if (TryInt(json, "browserVoices", out v) || TryInt(json, "voices", out v)) env.BrowserVoices = Math.Max(0, v);
            string gpu = ReadString(json, "gpu");
            if (!string.IsNullOrEmpty(gpu)) env.Gpu = gpu;
            env.MicPermission = ReadString(json, "micPermission");
            if (string.IsNullOrEmpty(env.MicPermission)) env.MicPermission = "unknown";
            return env;
        }

        private static bool ReadBool(string json, string key)
        {
            string p = "\"" + key + "\"";
            int i = json.IndexOf(p, StringComparison.Ordinal);
            if (i < 0) return false;
            i = json.IndexOf(':', i + p.Length);
            if (i < 0) return false;
            i++;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t')) i++;
            return string.CompareOrdinal(json, i, "true", 0, 4) == 0;
        }

        private static string ReadRaw(string json, string key, out int start)
        {
            start = -1;
            string p = "\"" + key + "\"";
            int i = json.IndexOf(p, StringComparison.Ordinal);
            if (i < 0) return null;
            i = json.IndexOf(':', i + p.Length);
            if (i < 0) return null;
            i++;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t')) i++;
            if (i >= json.Length) return null;
            start = i;
            if (json[i] == '"')
            {
                int end = i + 1;
                while (end < json.Length && json[end] != '"')
                {
                    if (json[end] == '\\' && end + 1 < json.Length) end += 2;
                    else end++;
                }
                return json.Substring(i + 1, Math.Max(0, end - i - 1));
            }
            int j = i;
            while (j < json.Length && json[j] != ',' && json[j] != '}' && json[j] != '\n') j++;
            return json.Substring(i, j - i).Trim();
        }

        private static string ReadString(string json, string key)
        {
            int st;
            return ReadRaw(json, key, out st) ?? "";
        }

        private static bool TryInt(string json, string key, out int value)
        {
            value = 0;
            int st;
            string s = ReadRaw(json, key, out st);
            if (string.IsNullOrEmpty(s)) return false;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryDouble(string json, string key, out double value)
        {
            value = 0;
            int st;
            string s = ReadRaw(json, key, out st);
            if (string.IsNullOrEmpty(s)) return false;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}