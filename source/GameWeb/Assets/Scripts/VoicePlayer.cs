using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>
    /// 逐句语音总入口（网页版与 Windows 版共用）：
    ///   · 引擎一（默认）edge-tts：全部 309 条声线（14 条中文 + 295 条其他语言），小穗 / 悠 / 小汐 / 旁白 各自任选。
    ///   · 引擎二（V4.3.0）云端 API：OpenAI 兼容的 /audio/speech 接口（OpenAI、硅基流动 SiliconFlow、one-api/new-api 网关等），
    ///     接口地址 / API Key / 模型 / 每角色 voice 名 / 输出格式均可设置，按情绪调整语速（speed）并在支持的模型上附带情感 instructions。
    ///   · 网页版（WebGL）：转交页面里的 TsukiTTS（浏览器内直连 edge-tts 或云端 API；失败回退系统朗读）。
    ///   · Windows 版：随包 EdgeVoice 运行时（Python）逐句合成（edge-tts 或 POST 云端 API），结果转 WAV 缓存到 persistentDataPath 后播放；
    ///     云端 API 失败先回退 edge-tts，再失败回退 TsukiVoice.exe 系统中文语音。
    /// </summary>
    public static class VoicePlayer
    {
        public const string VersionTag = "5.1.0";

        /// <summary>可选声线的四个角色（含旁白）；「其他」配角沿用「小穗」的声线。</summary>
        public static readonly string[] RoleKeys = { "小穗", "悠", "小汐", "旁白" };

        // ---------------------------------------------------------------- 声线目录（edge-tts 全量 309 条）

        [Serializable]
        public class EdgeVoiceInfo
        {
            public string name;
            public string locale;
            public string localeName;
            public string gender;
            public string label;
            public string friendly;
            public string personalities;
            public int cn;
            public int rank;
        }

        [Serializable]
        private class EdgeVoiceDoc
        {
            public string version;
            public string source;
            public int count;
            public EdgeVoiceInfo[] voices;
        }

        private static EdgeVoiceInfo[] _voices;
        private static Dictionary<string, EdgeVoiceInfo> _voiceMap;

        private static void LoadCatalog()
        {
            if (_voices != null) return;
            var ta = Resources.Load<TextAsset>("Voice/edge_voices");
            if (ta != null)
            {
                try
                {
                    var doc = JsonUtility.FromJson<EdgeVoiceDoc>(ta.text);
                    if (doc != null && doc.voices != null && doc.voices.Length > 0) _voices = doc.voices;
                }
                catch (Exception e) { Debug.LogWarning("[Voice] edge_voices.json 解析失败：" + e.Message); }
            }
            if (_voices == null)
            {
                _voices = new[]
                {
                    new EdgeVoiceInfo { name = "zh-CN-XiaoxiaoNeural", locale = "zh-CN", label = "晓晓 · 温暖女声（大陆）", cn = 1 },
                    new EdgeVoiceInfo { name = "zh-CN-XiaoyiNeural", locale = "zh-CN", label = "晓伊 · 活泼女声（大陆）", cn = 1 },
                    new EdgeVoiceInfo { name = "zh-CN-YunxiaNeural", locale = "zh-CN", label = "云夏 · 可爱少年（大陆）", cn = 1 },
                };
            }
            _voiceMap = new Dictionary<string, EdgeVoiceInfo>();
            foreach (var v in _voices) if (v != null && !string.IsNullOrEmpty(v.name)) _voiceMap[v.name] = v;
            Debug.Log("[Voice] edge-tts 声线目录条目数 = " + _voices.Length);
        }

        /// <summary>全部 edge-tts 声线（中文在前，其后英语/日语/韩语/其他语言）。</summary>
        public static EdgeVoiceInfo[] AllVoices { get { LoadCatalog(); return _voices; } }

        public static bool IsKnownVoice(string key)
        {
            LoadCatalog();
            return !string.IsNullOrEmpty(key) && _voiceMap.ContainsKey(key);
        }

        public static string VoiceLabel(string key)
        {
            LoadCatalog();
            EdgeVoiceInfo v;
            if (!string.IsNullOrEmpty(key) && _voiceMap.TryGetValue(key, out v)) return v.label;
            return key ?? "";
        }

        public static string VoiceName(string key) { return VoiceLabel(key); }

        /// <summary>角色默认声线（V4.2.9 起使用 edge-tts 中文声线）。</summary>
        public static string DefaultVoiceOf(string whoOrRole)
        {
            switch (whoOrRole)
            {
                case "小穗": return "zh-CN-XiaoyiNeural";
                case "悠": return "zh-CN-XiaoxiaoNeural";
                case "小汐": return "zh-CN-YunxiaNeural";
                case "旁白": return "zh-CN-XiaoxiaoNeural";
                default: return "zh-CN-XiaoyiNeural";
            }
        }

        /// <summary>旧版 CosyVoice3 声线短名（存档里可能残留）→ 对应的 edge-tts 默认声线。</summary>
        public static string MigrateLegacyVoice(string key)
        {
            if (key == "barbara") return "zh-CN-XiaoyiNeural";
            if (key == "columbia") return "zh-CN-XiaoxiaoNeural";
            if (key == "paimon") return "zh-CN-YunxiaNeural";
            return null;
        }

        private static string Norm(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (IsKnownVoice(key)) return key;
            string m = MigrateLegacyVoice(key);
            if (m != null && IsKnownVoice(m)) return m;
            return null;
        }

        /// <summary>取某个说话人当前选用的声线（edge-tts ShortName）；旁白/空名为旁白声线，其余配角用「其他角色」声线。</summary>
        public static string VoiceOf(string who, Settings s)
        {
            if (s == null) s = new Settings();
            string k;
            if (string.IsNullOrEmpty(who) || who == "旁白") k = Norm(s.voiceNarr);
            else if (who == "小穗") k = Norm(s.voiceShio);
            else if (who == "悠") k = Norm(s.voiceYou);
            else if (who == "小汐") k = Norm(s.voiceXi);
            else k = Norm(s.voiceOther);
            if (k != null) return k;
            if (!string.IsNullOrEmpty(who) && who != "旁白" && who != "小穗" && who != "悠" && who != "小汐")
                return Norm(s.voiceShio) ?? DefaultVoiceOf("其他");
            return DefaultVoiceOf(string.IsNullOrEmpty(who) ? "旁白" : who);
        }

        public static void SetRoleVoice(Settings s, string role, string key)
        {
            string k = Norm(key);
            if (s == null || k == null) return;
            if (role == "小穗") s.voiceShio = k;
            else if (role == "悠") s.voiceYou = k;
            else if (role == "小汐") s.voiceXi = k;
            else if (role == "旁白") s.voiceNarr = k;
            else s.voiceOther = k;
        }

        // ---------------------------------------------------------------- 云端 API 引擎（V4.3.1：五家服务商）
        // openai        OpenAI 兼容 POST {url}/audio/speech（OpenAI / 硅基流动 / one-api / new-api / 302.AI …）
        // azure         Azure OpenAI POST {endpoint}/openai/deployments/{部署名}/audio/speech?api-version=2024-10-21（请求头 api-key）
        // qwen-tts      阿里云百炼 Qwen-TTS 原生 HTTP（qwen3-tts-flash / qwen-tts …；返回 output.audio.data 或 url）
        // qwen-realtime 阿里云百炼 Qwen-Audio-Realtime WebSocket（qwen-audio-3.1-realtime-flash / plus …）
        // volcengine    火山引擎豆包语音合成 HTTP（Access Token + AppID + cluster + voice_type，返回 base64 mp3）

        public static readonly string[] CloudProviders = { "openai", "azure", "qwen-tts", "qwen-realtime", "volcengine" };

        /// <summary>云端 API 配置里可分别填写 voice 名的角色（含旁白与「其他」配角）。</summary>
        public static readonly string[] CloudRoleKeys = { "小穗", "悠", "小汐", "旁白", "其他" };

        public static string NormCloudProvider(string p)
        {
            string s = (p ?? "").Trim().ToLowerInvariant();
            for (int i = 0; i < CloudProviders.Length; i++) if (CloudProviders[i] == s) return s;
            return "openai";
        }

        public static string CloudProvider(Settings s) { return NormCloudProvider(s != null ? s.cloudProvider : null); }

        public static string CloudProviderLabel(string p)
        {
            switch (NormCloudProvider(p))
            {
                case "azure": return "Azure OpenAI";
                case "qwen-tts": return "阿里云 · Qwen-TTS";
                case "qwen-realtime": return "阿里云 · Qwen 实时";
                case "volcengine": return "火山引擎 · 豆包";
                default: return "OpenAI 兼容";
            }
        }

        public static string CloudProviderShort(string p)
        {
            switch (NormCloudProvider(p))
            {
                case "azure": return "azure";
                case "qwen-tts": return "qwen-tts";
                case "qwen-realtime": return "qwen-rt";
                case "volcengine": return "volc";
                default: return "openai";
            }
        }

        public static string CloudDefaultBaseOf(string p)
        {
            switch (NormCloudProvider(p))
            {
                case "azure": return "https://你的资源名.openai.azure.com";
                case "qwen-tts": return "https://dashscope.aliyuncs.com";
                case "qwen-realtime": return "wss://dashscope.aliyuncs.com/api-ws/v1/realtime";
                case "volcengine": return "https://openspeech.bytedance.com/api/v1/tts";
                default: return "https://api.openai.com/v1";
            }
        }

        public static string CloudDefaultModelOf(string p)
        {
            switch (NormCloudProvider(p))
            {
                case "azure": return "tts";
                case "qwen-tts": return "qwen3-tts-flash";
                case "qwen-realtime": return "qwen-audio-3.1-realtime-flash";
                case "volcengine": return "volcano_tts";
                default: return "tts-1";
            }
        }

        public static string CloudDefaultFormatOf(string p)
        {
            switch (NormCloudProvider(p))
            {
                case "qwen-tts":
                case "qwen-realtime": return "wav";
                default: return "mp3";
            }
        }

        public static string CloudDefaultVoiceOf(string provider, string role)
        {
            switch (NormCloudProvider(provider))
            {
                case "azure":
                    switch (role) { case "小穗": return "zh-CN-XiaoyiNeural"; case "悠": return "zh-CN-XiaoxiaoNeural"; case "小汐": return "zh-CN-YunxiaNeural"; case "旁白": return "zh-CN-XiaoxiaoNeural"; default: return "zh-CN-XiaoyiNeural"; }
                case "qwen-tts":
                    switch (role) { case "小穗": return "Cherry"; case "悠": return "Serena"; case "小汐": return "Chelsie"; case "旁白": return "Cherry"; default: return "Ethan"; }
                case "qwen-realtime":
                    return "longanqian_v3.1";
                case "volcengine":
                    switch (role) { case "小穗": return "zh_female_shuangkuaisisi_moon_bigtts"; case "悠": return "zh_female_vv_moon_bigtts"; case "小汐": return "zh_female_cancan_mars_bigtts"; case "旁白": return "zh_female_cancan_mars_bigtts"; default: return "zh_male_M392_conversation_wvae_bigtts"; }
                default:
                    switch (role) { case "小穗": return "nova"; case "悠": return "shimmer"; case "小汐": return "alloy"; case "旁白": return "alloy"; default: return "nova"; }
            }
        }

        /// <summary>旧签名（默认 OpenAI 兼容声线），保留供旧调用方使用。</summary>
        public static string CloudDefaultVoiceOf(string role) { return CloudDefaultVoiceOf("openai", role); }

        /// <summary>切换服务商并套用该家推荐的 接口地址 / 模型 / 格式 / 五条默认声线（保留已填的 API Key 与 AppID）。</summary>
        public static void ApplyCloudProviderPreset(Settings s, string provider)
        {
            if (s == null) return;
            string p = NormCloudProvider(provider);
            s.cloudProvider = p;
            s.cloudApiBase = CloudDefaultBaseOf(p);
            s.cloudModel = CloudDefaultModelOf(p);
            s.cloudFormat = CloudDefaultFormatOf(p);
            s.cloudVoiceShio = CloudDefaultVoiceOf(p, "小穗");
            s.cloudVoiceYou = CloudDefaultVoiceOf(p, "悠");
            s.cloudVoiceXi = CloudDefaultVoiceOf(p, "小汐");
            s.cloudVoiceNarr = CloudDefaultVoiceOf(p, "旁白");
            s.cloudVoiceOther = CloudDefaultVoiceOf(p, "其他");
        }

        public static bool IsCloudEngine(Settings s) { return s != null && s.ttsEngine == "cloud"; }

        public static void SetEngine(Settings s, string engine)
        {
            if (s == null) return;
            s.ttsEngine = engine == "cloud" ? "cloud" : "edge";
        }

        /// <summary>某说话人在「云端 API」引擎下应使用的 voice 参数（自由文本，空则用默认）。</summary>
        public static string CloudVoiceOf(string who, Settings s)
        {
            if (s == null) s = new Settings();
            bool other = !string.IsNullOrEmpty(who) && who != "旁白" && who != "小穗" && who != "悠" && who != "小汐";
            if (other) return CloudVoiceOfRole(s, "其他");
            if (string.IsNullOrEmpty(who) || who == "旁白") return CloudVoiceOfRole(s, "旁白");
            return CloudVoiceOfRole(s, who);
        }

        public static string CloudVoiceOfRole(Settings s, string role)
        {
            if (s == null) s = new Settings();
            string k;
            if (role == "小穗") k = s.cloudVoiceShio;
            else if (role == "悠") k = s.cloudVoiceYou;
            else if (role == "小汐") k = s.cloudVoiceXi;
            else if (role == "旁白") k = s.cloudVoiceNarr;
            else k = s.cloudVoiceOther;
            return string.IsNullOrEmpty(k) || k.Trim().Length == 0 ? CloudDefaultVoiceOf(CloudProvider(s), role) : k.Trim();
        }

        public static void SetCloudVoice(Settings s, string role, string voice)
        {
            if (s == null) return;
            string v = (voice ?? "").Trim();
            if (role == "小穗") s.cloudVoiceShio = v;
            else if (role == "悠") s.cloudVoiceYou = v;
            else if (role == "小汐") s.cloudVoiceXi = v;
            else if (role == "旁白") s.cloudVoiceNarr = v;
            else s.cloudVoiceOther = v;
        }

        public static string CloudFormat(Settings s)
        {
            string p = CloudProvider(s);
            if (p == "qwen-tts" || p == "qwen-realtime") return "wav";
            if (p == "volcengine") return "mp3";
            string f = s != null ? (s.cloudFormat ?? "").Trim().ToLowerInvariant() : "";
            return f == "wav" ? "wav" : "mp3";
        }

        /// <summary>OpenAI 兼容：把用户填写的接口地址规范化为 /audio/speech 完整地址（与网页端 / Python 端规则一致）。</summary>
        public static string CloudEndpoint(string baseUrl)
        {
            string b = (baseUrl ?? "").Trim().TrimEnd('/');
            if (b.Length == 0) return "";
            string low = b.ToLowerInvariant();
            if (low.EndsWith("/audio/speech")) return b;
            if (low.Contains("/v1")) return b + "/audio/speech";
            return b + "/v1/audio/speech";
        }

        /// <summary>Azure OpenAI：{endpoint}/openai/deployments/{部署名}/audio/speech?api-version=2024-10-21。</summary>
        public static string AzureEndpoint(string baseUrl, string deployment)
        {
            string b = (baseUrl ?? "").Trim().TrimEnd('/');
            if (b.Length == 0) return "";
            string low = b.ToLowerInvariant();
            if (low.Contains("/audio/speech"))
                return low.Contains("api-version") ? b : b + (b.Contains("?") ? "&" : "?") + "api-version=2024-10-21";
            string dep = (deployment ?? "").Trim();
            return b + "/openai/deployments/" + dep + "/audio/speech?api-version=2024-10-21";
        }

        /// <summary>阿里云百炼 Qwen-TTS 原生 HTTP 端点。</summary>
        public static string QwenTtsEndpoint(string baseUrl)
        {
            string b = (baseUrl ?? "").Trim().TrimEnd('/');
            if (b.Length == 0) b = "https://dashscope.aliyuncs.com";
            string low = b.ToLowerInvariant();
            if (low.EndsWith("/multimodal-generation/generation")) return b;
            if (low.EndsWith("/api/v1")) return b + "/services/aigc/multimodal-generation/generation";
            return b + "/api/v1/services/aigc/multimodal-generation/generation";
        }

        /// <summary>阿里云百炼 Qwen-Audio-Realtime WebSocket 地址（自动纠正 http→wss 并补 ?model=）。</summary>
        public static string QwenRealtimeUrl(string baseUrl, string model)
        {
            string b = (baseUrl ?? "").Trim();
            if (b.Length == 0) b = "wss://dashscope.aliyuncs.com/api-ws/v1/realtime";
            string low = b.ToLowerInvariant();
            if (low.StartsWith("https://")) b = "wss://" + b.Substring(8);
            else if (low.StartsWith("http://")) b = "ws://" + b.Substring(7);
            int q = b.IndexOf('?');
            if (q >= 0) b = b.Substring(0, q);
            b = b.TrimEnd('/');
            if (!b.ToLowerInvariant().EndsWith("/realtime")) b = b + "/api-ws/v1/realtime";
            string m = (model ?? "").Trim();
            return b + (m.Length > 0 ? "?model=" + Uri.EscapeDataString(m) : "");
        }

        /// <summary>火山引擎豆包语音合成 HTTP 端点。</summary>
        public static string VolcEndpoint(string baseUrl)
        {
            string b = (baseUrl ?? "").Trim().TrimEnd('/');
            if (b.Length == 0) b = "https://openspeech.bytedance.com/api/v1/tts";
            string low = b.ToLowerInvariant();
            if (low.EndsWith("/api/v1/tts")) return b;
            if (low.EndsWith("/api/v1")) return b + "/tts";
            return b + "/api/v1/tts";
        }

        /// <summary>当前服务商实际请求的完整地址（用于面板展示与日志）。</summary>
        public static string CloudFullEndpoint(Settings s)
        {
            if (s == null) return "";
            string p = CloudProvider(s);
            string b = (s.cloudApiBase ?? "").Trim();
            switch (p)
            {
                case "azure": return AzureEndpoint(b, (s.cloudModel ?? "").Trim());
                case "qwen-tts": return QwenTtsEndpoint(b);
                case "qwen-realtime": return b.Length == 0 ? "" : QwenRealtimeUrl(b, (s.cloudModel ?? "").Trim());
                case "volcengine": return VolcEndpoint(b);
                default: return CloudEndpoint(b);
            }
        }

        /// <summary>云端 API 配置缺失原因（空串=已配置完整；OpenAI 兼容 / 本地网关允许空 Key）。</summary>
        public static string CloudConfigProblem(Settings s)
        {
            if (s == null) return "未读取到设置";
            string p = CloudProvider(s);
            string url = (s.cloudApiBase ?? "").Trim(), model = (s.cloudModel ?? "").Trim(), key = (s.cloudApiKey ?? "").Trim();
            if (url.Length == 0) return "接口地址为空";
            if (model.Length == 0) return "模型为空";
            if (p == "azure" && key.Length == 0) return "Azure API Key 为空";
            if (p == "qwen-tts" && key.Length == 0) return "百炼 API Key 为空";
            if (p == "qwen-realtime" && key.Length == 0) return "百炼 API Key 为空";
            if (p == "volcengine")
            {
                if (key.Length == 0) return "火山引擎 Access Token 为空";
                if ((s.cloudAppId ?? "").Trim().Length == 0) return "火山引擎 AppID 为空";
            }
            return "";
        }

        /// <summary>云端 API 请求是否已配置完整。</summary>
        public static bool IsCloudConfigured(Settings s)
        {
            return CloudConfigProblem(s).Length == 0;
        }

        /// <summary>最近一次云端 API 合成结果（成功/失败原因），供设置面板显示。</summary>
        public static string LastCloudStatus = "";
        public static bool LastCloudOk = false;

        // ---------------------------------------------------------------- 情绪推断（与 VoiceTool / 网页端保持一致）
        public const string EmoNeutral = "neutral", EmoHappy = "happy", EmoGentle = "gentle", EmoShy = "shy",
            EmoSad = "sad", EmoSurprise = "surprise", EmoAngry = "angry";

        public static string InferEmotion(string who, string rawEmo, string text)
        {
            string e = (rawEmo ?? "").Trim().ToLowerInvariant();
            switch (e)
            {
                case "smile": case "happy": return EmoHappy;
                case "shy": return EmoShy;
                case "sad": return EmoSad;
                case "surprise": return EmoSurprise;
                case "angry": return EmoAngry;
                case "blink": return EmoGentle;
                case "gentle": return EmoGentle;
                case "neutral": return EmoNeutral;
            }
            string t = text ?? "";
            if (Regex.IsMatch(t, "笨蛋|混蛋|讨厌死了|烦死|闭嘴|可恶|气死|过分|太过分|不许|不准|哼[！!]")) return EmoAngry;
            if (Regex.IsMatch(t, "呜|呜呜|对不起|抱歉|难过|想哭|寂寞|舍不得|不要走|别走|永别|眼泪|哭了|伤心|孤单|再也见不到|离开我")) return EmoSad;
            if (Regex.IsMatch(t, "？！|\\?!|诶[？?]|欸[？?]|咦[？?]|哎[？?]|真的吗|怎么会|不会吧|竟然|居然|骗人|骗人的吧|怎么会这样")) return EmoSurprise;
            if (Regex.IsMatch(t, "才不是|才没有|别说了|不许看|不准看|好害羞|好难为情|脸红|（脸红|人家才|别、别")) return EmoShy;
            if (Regex.IsMatch(t, "哈哈|嘿嘿|嘻嘻|太好了|好开心|开心|高兴|太棒|真棒|干杯|万岁|呀呼|好耶")) return EmoHappy;
            if (Regex.IsMatch(t, "[！!]") && Regex.IsMatch(t, "(吧|呀|哦|啦|呢|嘛|啊|哟|咯)[！!]+[」”\"』）)]*$")) return EmoHappy;
            bool narr = string.IsNullOrEmpty(who) || who == "旁白";
            if (narr) return EmoGentle;
            if (Regex.IsMatch(t, "谢谢|拜托|请问|辛苦了|加油|没关系|慢点|小心|保重|晚安|早上好|早安")) return EmoGentle;
            return EmoNeutral;
        }

        // ---------------------------------------------------------------- 对外接口
        public static void Speak(string who, string text, string emo)
        {
            if (string.IsNullOrEmpty(text)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebTts.Speak(who ?? "", text, emo ?? "");
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            EdgeSpeak(who ?? "", text, emo ?? "");
#endif
        }

        public static void Stop()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebTts.Stop();
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            StopNative();
#endif
        }

        /// <summary>提前启动 Windows 端 edge-tts 合成服务，减少第一句台词的等待。</summary>
        public static void Prewarm()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try { Src(); EnsureServer(); } catch { }
#endif
        }

        /// <summary>设置变化时调用：网页版同步到 TsukiTTS；Windows 版立刻调整正在播放的音频音量。
        /// boot=true 表示启动时同步：网页版不覆盖页面里保存的引擎与云端配置（以页面「语音」面板为准）。</summary>
        public static void ApplySettings(Settings s, bool boot = false)
        {
            if (s == null) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebTts.SetVolume(s.voiceVolume);
            for (int i = 0; i < RoleKeys.Length; i++)
                WebTts.SetRoleVoice(RoleKeys[i], VoiceOf(RoleKeys[i], s));
            WebTts.SetRoleVoice("*", VoiceOf("其他", s));
            if (!boot)
            {
                WebTts.SetEngine(s.ttsEngine == "cloud" ? "cloud" : "edge");
                WebTts.SetCloudConfig(s.cloudApiBase ?? "", s.cloudApiKey ?? "", s.cloudModel ?? "", CloudFormat(s),
                    CloudVoiceOfRole(s, "小穗"), CloudVoiceOfRole(s, "悠"), CloudVoiceOfRole(s, "小汐"), CloudVoiceOfRole(s, "旁白"), CloudVoiceOfRole(s, "其他"),
                    CloudProvider(s), s.cloudAppId ?? "");
            }
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_src != null) _src.volume = Mathf.Clamp01(s.voiceVolume);
            if (s.voiceVolume <= 0.001f) StopNative();
#endif
        }

        public static string Hash16(string s)
        {
            using (var sha = System.Security.Cryptography.SHA1.Create())
            {
                var b = sha.ComputeHash(Encoding.UTF8.GetBytes(s ?? ""));
                var sb = new StringBuilder(16);
                for (int i = 0; i < 8; i++) sb.Append(b[i].ToString("x2"));
                return sb.ToString();
            }
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // ================================================================ Windows 端：edge-tts 在线合成 + 本地缓存
        private const long CacheSoftLimitBytes = 360L * 1024 * 1024;

        [Serializable]
        private class EdgeResponse { public int id; public bool ok; public string error; public int ms; public float sec; }

        private struct Prosody { public string rate; public string pitch; }

        private static AudioSource _src;
        private static System.Diagnostics.Process _proc;      // edge-tts 常驻 Python 服务
        private static System.Diagnostics.Process _sapiProc;  // TsukiVoice.exe 兜底朗读
        private static Stream _procIn;
        private static readonly object _writeLock = new object();
        private static readonly ConcurrentQueue<EdgeResponse> _respQueue = new ConcurrentQueue<EdgeResponse>();
        private static readonly Dictionary<int, string> _reqOut = new Dictionary<int, string>();
        private static volatile bool _serverReady;
        private static volatile string _lastStderr = "";
        private static string _serverError = "";
        private static bool _pruned;
        private static int _reqSeq;
        private static int _activeReqId;
        private static string _activeLine = "";
        private static string _pendingWho = "", _pendingText = "", _pendingRawEmo = "";
        private static string _pendingEngine = "edge";   // 当前等待结果的请求属于哪个引擎：edge / cloud
        private static string _lastLine = "";

        private static AudioSource Src()
        {
            if (_src != null) return _src;
            var go = new GameObject("VoicePlayer");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _src = go.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = false;
            _src.spatialBlend = 0f;
            _src.priority = 16;
            _src.volume = 1f;
            go.AddComponent<VoicePump>();
            return _src;
        }

        private static string CacheDir()
        {
            string d = Path.Combine(Application.persistentDataPath, "EdgeVoiceCache");
            try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); } catch { }
            return d;
        }

        private static void PruneCacheOnce()
        {
            if (_pruned) return;
            _pruned = true;
            try
            {
                var di = new DirectoryInfo(CacheDir());
                var files = di.GetFiles("*.wav");
                long total = 0;
                foreach (var f in files) total += f.Length;
                if (total <= CacheSoftLimitBytes) return;
                Array.Sort(files, (a, b) => a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc));
                foreach (var f in files)
                {
                    if (total <= CacheSoftLimitBytes * 2 / 3) break;
                    try { long len = f.Length; f.Delete(); total -= len; } catch { }
                }
                Debug.Log("[Voice] 语音缓存已清理，剩余约 " + (total / 1048576) + " MB");
            }
            catch { }
        }

        private static void ReadStdout(System.Diagnostics.Process p)
        {
            try
            {
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0) continue;
                    if (line.IndexOf("\"ready\"", StringComparison.Ordinal) >= 0)
                    {
                        _serverReady = true;
                        Debug.Log("[Voice] " + line);
                        continue;
                    }
                    try
                    {
                        var r = JsonUtility.FromJson<EdgeResponse>(line);
                        if (r != null) _respQueue.Enqueue(r);
                    }
                    catch (Exception e) { Debug.LogWarning("[Voice] 无法解析 edge-tts 响应：" + e.Message + " line=" + line); }
                }
                _serverReady = false;
                Debug.Log("[Voice] edge-tts 服务输出结束");
            }
            catch (Exception e) { Debug.LogWarning("[Voice] 读取 edge-tts 服务输出中断：" + e.Message); }
        }

        private static void ReadStderr(System.Diagnostics.Process p)
        {
            try
            {
                string line;
                while ((line = p.StandardError.ReadLine()) != null)
                {
                    _lastStderr = line;
                    if (line.StartsWith("Traceback", StringComparison.Ordinal) || line.IndexOf("Error", StringComparison.Ordinal) >= 0)
                        Debug.LogWarning("[Voice][edge-py] " + line);
                }
            }
            catch { }
        }

        private static void EnsureServer()
        {
            if (_proc != null)
            {
                try { if (!_proc.HasExited) return; } catch { }
                KillServer();
            }
            string gameDir = Path.GetDirectoryName(Application.dataPath);
            string rtDir = Path.Combine(gameDir, "EdgeVoice");
            string py = Path.Combine(rtDir, "python", "python.exe");
            string script = Path.Combine(rtDir, "edge_tts_server.py");
            if (!File.Exists(py) || !File.Exists(script))
            {
                _serverError = "缺少 EdgeVoice 运行时：" + rtDir;
                Debug.LogWarning("[Voice] " + _serverError);
                return;
            }
            PruneCacheOnce();
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = py,
                    Arguments = "\"" + script + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = rtDir,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = new UTF8Encoding(false),
                    StandardErrorEncoding = new UTF8Encoding(false),
                };
                psi.EnvironmentVariables["PYTHONUTF8"] = "1";
                psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
                var p = new System.Diagnostics.Process { StartInfo = psi };
                p.Start();
                _proc = p;
                _procIn = p.StandardInput.BaseStream;
                _serverReady = false;
                _serverError = "";
                var t1 = new Thread(() => ReadStdout(p)) { IsBackground = true, Name = "EdgeTtsOut" };
                var t2 = new Thread(() => ReadStderr(p)) { IsBackground = true, Name = "EdgeTtsErr" };
                t1.Start(); t2.Start();
                _reqOut.Clear();
                Debug.Log("[Voice] edge-tts 服务启动 pid=" + p.Id);
            }
            catch (Exception e)
            {
                _serverError = e.Message;
                _proc = null;
                Debug.LogWarning("[Voice] 启动 edge-tts 服务失败：" + e.Message);
            }
        }

        private static void KillServer()
        {
            try
            {
                if (_proc != null)
                {
                    try
                    {
                        if (!_proc.HasExited && _procIn != null)
                        {
                            var b = new UTF8Encoding(false).GetBytes("{\"cmd\":\"quit\"}\n");
                            lock (_writeLock) { try { _procIn.Write(b, 0, b.Length); _procIn.Flush(); } catch { } }
                        }
                    }
                    catch { }
                    try { if (!_proc.HasExited) { if (!_proc.WaitForExit(300)) _proc.Kill(); } } catch { }
                    try { _proc.Dispose(); } catch { }
                }
            }
            catch { }
            _proc = null; _procIn = null; _serverReady = false;
        }

        private static string JsonEsc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 16);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        private static Prosody EdgeProsodyFor(string emo)
        {
            int rate = 0, pitch = 0;
            switch (emo)
            {
                case EmoHappy: rate += 6; pitch += 10; break;
                case EmoGentle: rate -= 4; pitch -= 2; break;
                case EmoShy: rate -= 6; pitch += 6; break;
                case EmoSad: rate -= 8; pitch -= 10; break;
                case EmoSurprise: rate += 5; pitch += 14; break;
                case EmoAngry: rate += 4; pitch += 5; break;
            }
            return new Prosody
            {
                rate = (rate >= 0 ? "+" : "") + rate + "%",
                pitch = (pitch >= 0 ? "+" : "") + pitch + "Hz",
            };
        }

        private static void WriteServerLine(string json)
        {
            var bytes = new UTF8Encoding(false).GetBytes(json + "\n");
            lock (_writeLock)
            {
                if (_procIn == null) throw new InvalidOperationException("voice server not running");
                _procIn.Write(bytes, 0, bytes.Length);
                _procIn.Flush();
            }
        }

        private static void SendRequest(int id, string text, string voice, Prosody pr, string outPath)
        {
            string json = "{\"id\":" + id + ",\"text\":\"" + JsonEsc(text) + "\",\"voice\":\"" + JsonEsc(voice)
                          + "\",\"rate\":\"" + pr.rate + "\",\"pitch\":\"" + pr.pitch + "\",\"volume\":\"+0%\",\"out\":\"" + JsonEsc(outPath) + "\"}";
            WriteServerLine(json);
        }

        /// <summary>V4.3.1：发给 Python 运行时的云端 API 合成请求（按 provider 分发到五家服务商）。</summary>
        private static void SendCloudRequest(int id, string provider, string baseUrl, string key, string appId, string model, string voice, string who, string fmt, float speed, string instructions, string text, string outPath)
        {
            string speedStr = speed.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            string json = "{\"id\":" + id + ",\"engine\":\"cloud\",\"provider\":\"" + JsonEsc(provider) + "\",\"text\":\"" + JsonEsc(text) + "\",\"voice\":\"" + JsonEsc(voice)
                          + "\",\"who\":\"" + JsonEsc(who ?? "") + "\",\"url\":\"" + JsonEsc(baseUrl) + "\",\"key\":\"" + JsonEsc(key) + "\",\"appId\":\"" + JsonEsc(appId)
                          + "\",\"model\":\"" + JsonEsc(model) + "\",\"format\":\"" + fmt + "\",\"speed\":" + speedStr
                          + ",\"instructions\":\"" + JsonEsc(instructions) + "\",\"out\":\"" + JsonEsc(outPath) + "\"}";
            WriteServerLine(json);
        }

        private static float CloudSpeedFor(string emo)
        {
            int rate = 0;
            switch (emo)
            {
                case EmoHappy: rate = 6; break;
                case EmoGentle: rate = -4; break;
                case EmoShy: rate = -6; break;
                case EmoSad: rate = -8; break;
                case EmoSurprise: rate = 5; break;
                case EmoAngry: rate = 4; break;
            }
            float sp = 1f + rate / 100f;
            return Mathf.Clamp(Mathf.Round(sp * 100f) / 100f, 0.25f, 4f);
        }

        private static string CloudInstructionsFor(string emo)
        {
            switch (emo)
            {
                case EmoHappy: return "请用轻快、开心、带笑意的语气朗读，富有感情。";
                case EmoGentle: return "请用温柔、柔和的语气朗读，富有感情。";
                case EmoShy: return "请用害羞、轻声、有点不好意思的语气朗读。";
                case EmoSad: return "请用低落、难过的语气朗读。";
                case EmoSurprise: return "请用惊讶、语气上扬的方式朗读。";
                case EmoAngry: return "请用有点生气、语气偏重的口吻朗读。";
                default: return "请用自然、平静、富有感情的语气朗读。";
            }
        }

        private static AudioClip LoadWav(string path)
        {
            try
            {
                byte[] b = File.ReadAllBytes(path);
                if (b.Length < 44 || b[0] != 'R' || b[1] != 'I' || b[2] != 'F' || b[3] != 'F') return null;
                int pos = 12, fmt = 0, ch = 0, sr = 0, bits = 0, dataOff = -1, dataLen = 0;
                while (pos + 8 <= b.Length)
                {
                    string id = Encoding.ASCII.GetString(b, pos, 4);
                    int size = BitConverter.ToInt32(b, pos + 4);
                    if (id == "fmt " && pos + 24 <= b.Length)
                    {
                        fmt = BitConverter.ToInt16(b, pos + 8);
                        ch = BitConverter.ToInt16(b, pos + 10);
                        sr = BitConverter.ToInt32(b, pos + 12);
                        bits = BitConverter.ToInt16(b, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOff = pos + 8;
                        dataLen = Math.Min(size, b.Length - dataOff);
                        break;
                    }
                    if (size < 0) break;
                    pos += 8 + size + (size & 1);
                }
                if (dataOff < 0 || fmt != 1 || ch != 1 || bits != 16 || dataLen < 600) return null;
                int n = dataLen / 2;
                var f = new float[n];
                for (int i = 0; i < n; i++) f[i] = BitConverter.ToInt16(b, dataOff + i * 2) / 32768f;
                var clip = AudioClip.Create("edge_voice", n, 1, sr > 0 ? sr : 24000, false);
                clip.SetData(f, 0);
                return clip;
            }
            catch (Exception e) { Debug.LogWarning("[Voice] 读取 WAV 失败：" + e.Message); return null; }
        }

        private static void PlayClip(AudioClip clip, float vol)
        {
            KillSapi();
            var s = Src();
            s.Stop();
            s.clip = clip;
            s.volume = Mathf.Clamp01(vol);
            s.Play();
        }

        private static float CurrentVolume()
        {
            var set = GameApp.I != null && GameApp.I.Set != null ? GameApp.I.Set : SaveSystem.LoadSettings();
            return Mathf.Clamp01(set.voiceVolume);
        }

        private static void StopNative()
        {
            _activeReqId = 0; _activeLine = "";
            if (_src != null) { try { _src.Stop(); _src.clip = null; } catch { } }
            KillSapi();
        }

        internal static void Shutdown()
        {
            try { KillSapi(); KillServer(); } catch { }
        }

        // ---------------------------------------------------------------- 云端 API 引擎（OpenAI 兼容 /audio/speech）

        private static void CloudSpeak(string who, string text, string emo, Settings set)
        {
            float vol = Mathf.Clamp01(set.voiceVolume);
            if (vol <= 0.001f) { StopNative(); return; }
            Src();

            string provider = CloudProvider(set);
            string problem = CloudConfigProblem(set);
            if (problem.Length > 0)
            {
                LastCloudOk = false; LastCloudStatus = "未配置：" + problem + "，已改用 edge-tts";
                Debug.LogWarning("[Voice] 云端 API 未配置（" + problem + "，服务商=" + provider + "），改用 edge-tts");
                EdgeSpeak(who, text, emo, true);
                return;
            }

            string voiceKey = CloudVoiceOf(who, set);
            string emoKey = InferEmotion(who, emo, text);
            string endpoint = CloudFullEndpoint(set);
            string model = (set.cloudModel ?? "").Trim();
            string fmt = CloudFormat(set);
            float speed = CloudSpeedFor(emoKey);
            string speedStr = speed.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            // 情绪指令：OpenAI/Azure 仅模型名含 gpt-4o 时由运行时发送；Qwen 实时由运行时写入 instructions 与台词提示
            string instr = CloudInstructionsFor(emoKey);
            string appId = (set.cloudAppId ?? "").Trim();
            string cacheKey = "cloud|" + provider + "|" + endpoint + "|" + model + "|" + fmt + "|" + voiceKey + "|" + speedStr + "|" + instr + "|" + appId + "|" + (who ?? "") + "|" + text + "|" + emoKey;
            string cachePath = Path.Combine(CacheDir(), "c_" + Hash16(cacheKey) + ".wav");
            string lineKey = "cloud|" + CloudProviderShort(provider) + "|" + model + "|" + voiceKey;

            if (_src != null) { try { _src.Stop(); } catch { } }
            KillSapi();
            _activeReqId = 0; _activeLine = "";

            if (File.Exists(cachePath))
            {
                var cached = LoadWav(cachePath);
                if (cached != null)
                {
                    PlayClip(cached, vol);
                    _lastLine = lineKey;
                    try { File.SetLastWriteTimeUtc(cachePath, DateTime.UtcNow); } catch { }
                    LastCloudOk = true; LastCloudStatus = "缓存命中 · " + CloudProviderLabel(provider) + " · " + model + " / " + voiceKey;
                    Debug.Log("[Voice] cloud-cache " + lineKey + " who=" + who);
                    return;
                }
                try { File.Delete(cachePath); } catch { }
            }

            EnsureServer();
            _pendingWho = who; _pendingText = text; _pendingRawEmo = emo; _pendingEngine = "cloud";
            if (_proc == null)
            {
                LastCloudOk = false; LastCloudStatus = "EdgeVoice 运行时不可用：" + _serverError + "，已改用 edge-tts / 系统语音";
                Debug.LogWarning("[Voice] 云端合成运行时不可用（" + _serverError + "），改用 edge-tts / 系统语音兜底");
                EdgeSpeak(who, text, emo, true);
                return;
            }

            int id = ++_reqSeq;
            _activeReqId = id;
            _activeLine = lineKey;
            _lastLine = lineKey;
            _reqOut[id] = cachePath;
            if (_reqOut.Count > 64) { var old = new List<int>(_reqOut.Keys); old.Sort(); for (int i = 0; i < old.Count - 32; i++) _reqOut.Remove(old[i]); }
            try
            {
                SendCloudRequest(id, provider, set.cloudApiBase ?? "", set.cloudApiKey ?? "", appId, model, voiceKey, who ?? "", fmt, speed, instr, text, cachePath);
                LastCloudStatus = "请求中… " + CloudProviderLabel(provider) + " · " + model + " / " + voiceKey;
                Debug.Log("[Voice] cloud-req id=" + id + " " + lineKey + " provider=" + provider + " emo=" + emoKey + " speed=" + speedStr + " fmt=" + fmt + " endpoint=" + endpoint + " who=" + who);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Voice] 发送云端 API 请求失败：" + e.Message);
                KillServer();
                _activeReqId = 0; _activeLine = "";
                LastCloudOk = false; LastCloudStatus = "发送失败：" + e.Message + "，已改用 edge-tts";
                EdgeSpeak(who, text, emo, true);
            }
        }

        private static void EdgeSpeak(string who, string text, string emo, bool forceEdge = false)
        {
            var set = GameApp.I != null && GameApp.I.Set != null ? GameApp.I.Set : SaveSystem.LoadSettings();
            float vol = Mathf.Clamp01(set.voiceVolume);
            if (vol <= 0.001f) { StopNative(); return; }
            Src(); // 确保帧泵（VoicePump）已创建，合成结果才能被 Pump 处理并播放
            // V4.3.0：选了「云端 API」引擎时走 CloudSpeak；云端失败回退时传 forceEdge=true 避免递归
            if (!forceEdge && IsCloudEngine(set)) { CloudSpeak(who, text, emo, set); return; }

            string voiceKey = VoiceOf(who, set);
            string emoKey = InferEmotion(who, emo, text);
            string lineHash = Hash16((who ?? "") + "|" + text);
            string cacheKey = voiceKey + "|" + (who ?? "") + "|" + text + "|" + emoKey;
            string cachePath = Path.Combine(CacheDir(), "e_" + Hash16(cacheKey) + ".wav");
            string lineKey = voiceKey + "|" + lineHash;

            if (_src != null) { try { _src.Stop(); } catch { } }
            KillSapi();
            _activeReqId = 0; _activeLine = "";

            if (File.Exists(cachePath))
            {
                var cached = LoadWav(cachePath);
                if (cached != null)
                {
                    PlayClip(cached, vol);
                    _lastLine = lineKey;
                    try { File.SetLastWriteTimeUtc(cachePath, DateTime.UtcNow); } catch { }
                    Debug.Log("[Voice] edge-cache " + lineKey + " who=" + who);
                    return;
                }
                try { File.Delete(cachePath); } catch { }
            }

            EnsureServer();
            _pendingWho = who; _pendingText = text; _pendingRawEmo = emo; _pendingEngine = "edge";
            if (_proc == null)
            {
                Debug.LogWarning("[Voice] edge-tts 不可用（" + _serverError + "），改用系统语音兜底");
                FallbackSapi();
                return;
            }

            int id = ++_reqSeq;
            _activeReqId = id;
            _activeLine = lineKey;
            _lastLine = lineKey;
            _reqOut[id] = cachePath;
            if (_reqOut.Count > 64) { var old = new List<int>(_reqOut.Keys); old.Sort(); for (int i = 0; i < old.Count - 32; i++) _reqOut.Remove(old[i]); }
            var pr = EdgeProsodyFor(emoKey);
            try
            {
                SendRequest(id, text, voiceKey, pr, cachePath);
                Debug.Log("[Voice] edge-req id=" + id + " " + lineKey + " emo=" + emoKey + " rate=" + pr.rate + " pitch=" + pr.pitch + " who=" + who);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Voice] 发送 edge-tts 请求失败：" + e.Message);
                KillServer();
                _activeReqId = 0; _activeLine = "";
                FallbackSapi();
            }
        }

        /// <summary>主线程每帧调用：处理合成结果（edge-tts 或云端 API：播放 / 失败回退）。</summary>
        internal static void Pump()
        {
            EdgeResponse r;
            while (_respQueue.TryDequeue(out r))
            {
                if (r == null || r.id != _activeReqId || _activeLine.Length == 0) continue; // 已翻页/已停止的旧请求
                string outPath;
                if (!_reqOut.TryGetValue(r.id, out outPath)) outPath = null;
                _reqOut.Remove(r.id);
                _activeReqId = 0;
                _activeLine = "";
                bool cloud = _pendingEngine == "cloud";
                string tag = cloud ? "cloud" : "edge";
                string failTag = cloud ? "云端 API" : "edge-tts";
                if (r.ok && outPath != null)
                {
                    var clip = LoadWav(outPath);
                    if (clip != null)
                    {
                        PlayClip(clip, CurrentVolume());
                        if (cloud) { LastCloudOk = true; LastCloudStatus = "成功 " + r.ms + " ms · 音频 " + r.sec.ToString("0.0") + " 秒 · " + _lastLine; }
                        Debug.Log("[Voice] " + tag + " " + _lastLine + " ms=" + r.ms + " sec=" + r.sec);
                        continue;
                    }
                    Debug.LogWarning("[Voice] " + failTag + " 返回的 WAV 无法解码，改用兜底方案");
                    if (cloud) { LastCloudOk = false; LastCloudStatus = "返回的音频无法解码，已改用 edge-tts / 系统语音"; }
                }
                else
                {
                    Debug.LogWarning("[Voice] " + failTag + " 合成失败：" + (r.error ?? "unknown"));
                    if (cloud) { LastCloudOk = false; LastCloudStatus = "失败：" + (r.error ?? "unknown") + "，已改用 edge-tts / 系统语音"; }
                }
                // 云端 API 失败：先回退 edge-tts（forceEdge=true 防止再进 CloudSpeak），edge 也失败才回退系统语音
                if (cloud) EdgeSpeak(_pendingWho ?? "", _pendingText ?? "", _pendingRawEmo ?? "", true);
                else FallbackSapi();
            }
        }

        // ---------------------------------------------------------------- 系统中文语音兜底（TsukiVoice.exe）
        private struct SapiProsody { public string voice; public int rate; public int pitch; }

        private static void KillSapi()
        {
            try
            {
                if (_sapiProc != null)
                {
                    if (!_sapiProc.HasExited) { try { _sapiProc.Kill(); } catch { } }
                    _sapiProc.Dispose();
                }
            }
            catch { }
            _sapiProc = null;
        }

        private static SapiProsody SapiProsodyFor(string who, string emo)
        {
            // 按角色选 SAPI 音色（TsukiVoice.exe 找不到时自动在系统中文语音里轮换）
            SapiProsody p;
            if (who == "小穗") { p.voice = "Microsoft Huihui Desktop"; p.rate = 1; p.pitch = 12; }
            else if (who == "小汐") { p.voice = "Microsoft Yaoyao"; p.rate = 3; p.pitch = 30; }
            else { p.voice = "Microsoft Huihui"; p.rate = -2; p.pitch = -10; }
            switch (emo)
            {
                case EmoHappy: p.rate += 2; p.pitch += 8; break;
                case EmoGentle: p.rate -= 1; break;
                case EmoShy: p.rate -= 1; p.pitch += 6; break;
                case EmoSad: p.rate -= 2; p.pitch -= 6; break;
                case EmoSurprise: p.rate += 2; p.pitch += 10; break;
                case EmoAngry: p.rate += 1; p.pitch += 3; break;
            }
            p.rate = Mathf.Clamp(p.rate, -10, 10);
            p.pitch = Mathf.Clamp(p.pitch, -50, 50);
            return p;
        }

        private static void FallbackSapi()
        {
            float vol = CurrentVolume();
            if (vol <= 0.001f) return;
            string text = _pendingText ?? "";
            if (text.Length == 0) return;
            string who = _pendingWho ?? "";
            string exe = Path.Combine(Path.GetDirectoryName(Application.dataPath), "TsukiVoice.exe");
            if (!File.Exists(exe)) { Debug.LogWarning("[Voice] 缺少 TsukiVoice.exe：" + exe); return; }
            string emoKey = InferEmotion(who, _pendingRawEmo, text);
            var p = SapiProsodyFor(who, emoKey);
            string timbre = who == "小穗" ? "barbara" : (who == "小汐" ? "paimon" : "columbia");
            KillSapi();
            if (_src != null) { try { _src.Stop(); _src.clip = null; } catch { } }
            string args = "--text64 " + Convert.ToBase64String(Encoding.UTF8.GetBytes(text))
                          + " --voice \"" + p.voice + "\" --timbre " + timbre + " --rate " + p.rate + " --pitch " + p.pitch
                          + " --volume " + Mathf.RoundToInt(vol * 100f);
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = exe, Arguments = args, UseShellExecute = false, CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(exe)
                };
                _sapiProc = System.Diagnostics.Process.Start(psi);
                Debug.Log("[Voice] sapi " + _lastLine + " emo=" + emoKey + " who=" + who);
            }
            catch (Exception e) { Debug.LogWarning("[Voice] 启动 TsukiVoice.exe 失败：" + e.Message); }
        }
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    /// <summary>主线程帧泵：处理 edge-tts 合成结果，退出时清理子进程。</summary>
    public class VoicePump : MonoBehaviour
    {
        void Update() { VoicePlayer.Pump(); }
        void OnApplicationQuit() { VoicePlayer.Shutdown(); }
        void OnDestroy() { VoicePlayer.Shutdown(); }
    }
#endif
}