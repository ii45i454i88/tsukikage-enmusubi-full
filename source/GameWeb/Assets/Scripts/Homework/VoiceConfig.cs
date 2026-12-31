using System;
using System.Globalization;
using System.Text;

namespace JiaoMeiMei.Core
{
    /// <summary>
    /// v1.8 配音选项（纯 C#，可被核心单测编译）：
    ///  - 配音引擎：builtin（游戏内置合成，Windows 用随包 SpeechBridge + 内置变声 DSP，网页端用捆绑的 meSpeak.js，离线可用）、
    ///    system（Windows SAPI / 浏览器 Web Speech）或 mambotts（MamboTTS 本地 AI 配音）。
    ///  - 可更换配音：12 档声线——原声 / 元气少女 / 温柔学姐 / 傲娇学妹 / 高冷御姐 / 病娇低语 /
    ///    曼波 / 初音未来 / 洛天依 / 芙宁娜 / 雷电将军 / 猫娘。内置声线为参数化风格合成（音高、语速、变声变体、
    ///    颤音/回声等效果），不是官方音源克隆。
    /// </summary>
    public static class VoicePresetRules
    {
        public const string EngineBuiltin = "builtin";
        public const string EngineSystem = "system";
        public const string EngineMamboTts = "mambotts";
        public const string EngineCosy = "cosy";
        public const string DefaultEngine = EngineBuiltin;
        public const string DefaultMamboTtsUrl = "http://127.0.0.1:9880";
        public const string MamboTtsCutPunc = "，。？！；：、…,.;?!";
        public const int Count = 20;

        private static readonly string[] Names =
        {
            "原声", "元气少女", "温柔学姐", "傲娇学妹", "高冷御姐", "病娇低语",
            "曼波", "初音未来", "洛天依", "芙宁娜", "雷电将军", "猫娘",
            "软萌萝莉", "治愈少女", "清冷少年", "沉稳学长", "元气正太", "星穹歌姬", "电台御姐", "古风公子"
        };

        private static readonly string[] Descriptions =
        {
            "不加修饰的默认妹妹声线",
            "音调更高、语速轻快，认真又活泼",
            "音调柔和、语速偏慢，轻声细语",
            "音调更亮、语速稍快，嘴硬又精神",
            "音调更低、语速平稳，清冷克制",
            "音调轻柔、语速放慢，黏人低语",
            "魔性跳脱的高音曼波腔：语速快、带颤音和一点回声，开口先喊“曼波曼波～”",
            "明亮清脆的葱娘系高音，语速轻快，带一点电子合唱感",
            "温润国风少女声线，中高音、慢速、轻微回声",
            "戏剧感十足的高音少女，语调活泼、带俏皮颤音",
            "低沉冷静的御姐声线，慢速、克制、带一点空间感",
            "软萌高音猫娘：语速偏快、尾音上扬，句尾加“喵～”",
            "软糯小奶音：音调偏高、语速轻快，尾音带着甜味",
            "轻柔治愈系少女：中音、慢速，尾音带一点暖回声",
            "清朗的少年音：中低音、干净利落，少量空间感",
            "沉稳学长音：低音、慢速、电台质感，适合讲题与陪伴",
            "元气少年音：中高音、语速明快，干净有精神",
            "舞台感少女高音：清脆明亮、带轻微颤音与舞台回声",
            "深夜电台御姐：中低音、缓慢沉稳，尾音有空间感",
            "温润古风公子音：中低音、从容舒缓，带一点古风回声"
        };

        // 系统 / 浏览器语音：音高倍率与语速倍率（1 = 不改变）
        private static readonly float[] Pitches =
        {
            1.00f, 1.14f, 0.92f, 1.20f, 0.88f, 0.98f,
            1.28f, 1.35f, 1.10f, 1.22f, 0.82f, 1.40f,
            1.32f, 0.96f, 0.84f, 0.78f, 1.12f, 1.26f, 0.86f, 0.80f
        };
        private static readonly float[] Speeds =
        {
            1.00f, 1.06f, 0.95f, 1.08f, 0.96f, 0.90f,
            1.12f, 1.10f, 0.93f, 1.05f, 0.92f, 1.08f,
            1.06f, 0.94f, 0.98f, 0.92f, 1.05f, 1.02f, 0.90f, 0.94f
        };

        // 内置合成（Windows SpeechBridge+DSP / 网页 meSpeak）：音高 0..99、语速 wpm、变体（f1..f5 / m1..m7）、
        // 颤音深度（播放速率调制比例）、颤音频率 Hz、回声混合量 0..1。
        private static readonly int[] BuiltinPitches =
        {
            50, 70, 42, 76, 28, 35,
            82, 88, 62, 78, 22, 92,
            80, 58, 34, 26, 66, 84, 38, 30
        };
        private static readonly int[] BuiltinSpeeds =
        {
            165, 185, 155, 195, 150, 130,
            210, 205, 150, 190, 140, 180,
            190, 142, 160, 136, 180, 175, 148, 146
        };
        private static readonly string[] BuiltinVariants =
        {
            "f2", "f2", "f1", "f3", "f1", "f4",
            "f3", "f3", "f2", "f4", "f1", "f4",
            "f4", "f2", "m3", "m2", "m5", "f3", "f1", "m4"
        };
        private static readonly float[] Wobbles =
        {
            0.000f, 0.010f, 0.000f, 0.015f, 0.000f, 0.020f,
            0.055f, 0.012f, 0.018f, 0.030f, 0.000f, 0.025f,
            0.016f, 0.006f, 0.004f, 0.006f, 0.010f, 0.028f, 0.006f, 0.010f
        };
        private static readonly float[] WobbleHz =
        {
            0f, 5.5f, 0f, 6.0f, 0f, 3.2f,
            7.5f, 6.5f, 5.0f, 6.0f, 0f, 7.0f,
            6.0f, 4.8f, 4.5f, 4.0f, 5.2f, 6.2f, 3.8f, 4.2f
        };
        private static readonly float[] Echoes =
        {
            0.00f, 0.00f, 0.05f, 0.00f, 0.08f, 0.15f,
            0.12f, 0.04f, 0.10f, 0.06f, 0.10f, 0.00f,
            0.03f, 0.09f, 0.05f, 0.07f, 0.02f, 0.12f, 0.11f, 0.12f
        };
        private static readonly string[] FlavorPrefixes =
        {
            "", "", "", "", "", "",
            "曼波曼波～ ", "", "", "", "", "",
            "", "", "", "", "", "", "", ""
        };
        private static readonly string[] FlavorSuffixes =
        {
            "", "", "", "", "", "",
            "", "", "", "", "", " 喵～",
            "", "", "", "", "", "", "", ""
        };

        public static int Clamp(int preset)
        {
            if (preset < 0) return 0;
            if (preset >= Count) return Count - 1;
            return preset;
        }

        public static string Name(int preset) { return Names[Clamp(preset)]; }

        public static string Describe(int preset) { return Descriptions[Clamp(preset)]; }

        public static float PitchOf(int preset) { return Pitches[Clamp(preset)]; }

        public static float SpeedOf(int preset) { return Speeds[Clamp(preset)]; }

        // 内置合成参数
        public static int BuiltinPitchOf(int preset) { return BuiltinPitches[Clamp(preset)]; }

        public static int BuiltinSpeedOf(int preset) { return BuiltinSpeeds[Clamp(preset)]; }

        public static string VariantOf(int preset) { return BuiltinVariants[Clamp(preset)]; }

        public static float WobbleOf(int preset) { return Wobbles[Clamp(preset)]; }

        public static float WobbleHzOf(int preset) { return WobbleHz[Clamp(preset)]; }

        public static float EchoOf(int preset) { return Echoes[Clamp(preset)]; }

        public static string FlavorPrefixOf(int preset) { return FlavorPrefixes[Clamp(preset)]; }

        public static string FlavorSuffixOf(int preset) { return FlavorSuffixes[Clamp(preset)]; }

        /// <summary>内置合成实际朗读的文本（曼波加开场口头禅、猫娘加句尾“喵～”）。</summary>
        public static string BuiltinSpeakText(string text, int preset)
        {
            string t = (text ?? "").Trim();
            if (t.Length == 0) return "";
            return FlavorPrefixOf(preset) + t + FlavorSuffixOf(preset);
        }

        /// <summary>v2.0：检查所选系统声线是否真实存在；不存在时按与 SpeechBridge 相同的规则给出实际会使用的回退声线。</summary>
        public static string ResolveSystemVoice(string preferred, System.Collections.Generic.IList<string> available)
        {
            if (available == null || available.Count == 0) return "";
            string want = (preferred ?? "").Trim();
            for (int i = 0; i < available.Count; i++)
            {
                if (string.Equals(available[i], want, StringComparison.OrdinalIgnoreCase)) return available[i];
            }
            // 回退：优先选列表里的中文女声（语音列表顺序与 SpeechBridge 一致），否则第一个
            for (int i = 0; i < available.Count; i++)
            {
                string v = available[i] ?? "";
                if (v.IndexOf("Huihui", StringComparison.OrdinalIgnoreCase) >= 0) return v;
                if (v.IndexOf("Yaoyao", StringComparison.OrdinalIgnoreCase) >= 0) return v;
            }
            return available[0] ?? "";
        }

        public static bool IsAnimePreset(int preset)
        {
            return Clamp(preset) >= 6;
        }

        public static string NormalizeEngine(string engine)
        {
            string e = (engine ?? "").Trim().ToLowerInvariant();
            if (e == EngineMamboTts) return EngineMamboTts;
            if (e == EngineCosy) return EngineCosy;
            if (e == EngineSystem) return EngineSystem;
            return EngineBuiltin;
        }

        public static bool IsBuiltin(string engine)
        {
            return NormalizeEngine(engine) == EngineBuiltin;
        }

        public static bool IsSystem(string engine)
        {
            return NormalizeEngine(engine) == EngineSystem;
        }

        public static bool IsCosy(string engine)
        {
            return NormalizeEngine(engine) == EngineCosy;
        }

        public static bool IsMamboTts(string engine)
        {
            return NormalizeEngine(engine) == EngineMamboTts;
        }

        public static string EngineName(string engine)
        {
            if (IsMamboTts(engine)) return "MamboTTS 本地 AI 配音";
            if (IsCosy(engine)) return "CosyVoice3 · 提瓦特神之嘴（网页按需拉取）";
            if (IsSystem(engine)) return "系统语音";
            return "内置声线合成";
        }

        /// <summary>把用户输入的 MamboTTS 地址规范成 http(s)://host:port 形式；非法或空白回落到默认 127.0.0.1:9880。</summary>
        public static string NormalizeBaseUrl(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length == 0) return DefaultMamboTtsUrl;
            bool hasScheme = s.IndexOf("://", StringComparison.Ordinal) >= 0;
            if (!hasScheme) s = "http://" + s.TrimStart('/');
            if (!s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !s.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return DefaultMamboTtsUrl;
            }
            s = s.TrimEnd('/');
            Uri uri;
            if (!Uri.TryCreate(s, UriKind.Absolute, out uri)) return DefaultMamboTtsUrl;
            if (uri.Scheme != "http" && uri.Scheme != "https") return DefaultMamboTtsUrl;
            if (string.IsNullOrEmpty(uri.Host)) return DefaultMamboTtsUrl;
            return s;
        }

        public static string ControlUrl(string baseUrl)
        {
            return NormalizeBaseUrl(baseUrl) + "/control";
        }

        public static string SynthUrl(string baseUrl)
        {
            return NormalizeBaseUrl(baseUrl) + "/";
        }

        /// <summary>
        /// 按 MamboTTS（GPT-SoVITS 旧版 API 字段）构造 POST / 的 JSON 请求体。
        /// 不携带参考音频字段时，由 MamboTTS 引擎使用它自己的默认音色 models/refer.wav + models/refer.txt。
        /// </summary>
        public static string BuildMamboTtsPayload(string text, int preset, float speed = -1f)
        {
            float sp = speed > 0f ? speed : SpeedOf(preset);
            if (sp < 0.1f) sp = 0.1f;
            if (sp > 3.0f) sp = 3.0f;
            var sb = new StringBuilder(180);
            sb.Append("{\"text\":\"").Append(JsonEscape(text ?? "")).Append("\"");
            sb.Append(",\"text_language\":\"zh\"");
            sb.Append(",\"speed\":").Append(sp.ToString("0.00", CultureInfo.InvariantCulture));
            sb.Append(",\"cut_punc\":\"").Append(MamboTtsCutPunc).Append("\"");
            sb.Append(",\"top_k\":15");
            sb.Append(",\"top_p\":0.8");
            sb.Append(",\"temperature\":0.8}");
            return sb.ToString();
        }

        public static string JsonEscape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}