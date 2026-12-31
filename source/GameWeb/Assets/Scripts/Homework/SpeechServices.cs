using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;
using JiaoMeiMei.Core;
using Debug = UnityEngine.Debug;

namespace JiaoMeiMei.Speech
{
    public class SpeechCapabilities
    {
        public bool HelperAvailable;
        public bool HasChineseRecognizer;
        public string RecognizerName = "";
        public string RecognizerCulture = "";
        public List<string> Voices = new List<string>();
        public List<string> ChineseVoices = new List<string>();
        public string Error = "";
    }

    public static class SpeechPaths
    {
        public static string HelperPath
        {
            get
            {
                string p1 = Path.Combine(Application.streamingAssetsPath, "Tools", "SpeechBridge.exe");
                if (File.Exists(p1)) return p1;
                string p2 = Path.Combine(Application.streamingAssetsPath, "SpeechBridge.exe");
                if (File.Exists(p2)) return p2;
                return p1;
            }
        }
    }

    /// <summary>WebGL 端通过 JmmWebSpeech.jslib 调用浏览器 Web Speech API；桌面端不会调用。</summary>
    internal static class WebSpeechBridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void JMM_WebSpeech_Init();
        [DllImport("__Internal")] private static extern int JMM_WebSpeech_Supported();
        [DllImport("__Internal")] private static extern int JMM_WebSpeech_TtsSupported();
        [DllImport("__Internal")] private static extern int JMM_WebSpeech_Start(int seconds, string objectName, string methodName);
        [DllImport("__Internal")] private static extern void JMM_WebSpeech_Stop();
        [DllImport("__Internal")] private static extern void JMM_WebSpeech_Speak(string text, float rate);
        [DllImport("__Internal")] private static extern void JMM_WebSpeech_SpeakEx(string text, float rate, float pitch, int engine, string mambottsUrl, float speed);
        [DllImport("__Internal")] private static extern void JMM_WebSpeech_SpeakBuiltin(string text, int pitch, int wpm, string variant, float wobble, float wobbleHz, float echo, float rateScale);
        [DllImport("__Internal")] private static extern void JMM_WebSpeech_StopSpeak();
        [DllImport("__Internal")] private static extern void JMM_WebDevice_Probe(string objectName, string methodName);
        // v1.9：CosyVoice3（提瓦特神之嘴 122 角色音色）——网页端按需拉取模型/音色特征并缓存到浏览器，不随包内置
        [DllImport("__Internal")] private static extern void JMM_WebCosy_Init();
        [DllImport("__Internal")] private static extern int JMM_WebCosy_Status();
        [DllImport("__Internal")] private static extern void JMM_WebCosy_Start();
        [DllImport("__Internal")] private static extern void JMM_WebCosy_Speak(string text, string roleId, string promptText, string instruct, float speed);
        [DllImport("__Internal")] private static extern void JMM_WebCosy_Stop();
        // v2.0.1：设置页实时显示 CosyVoice3 的加载阶段 / 下载进度 / 失败类型
        [DllImport("__Internal")] private static extern int JMM_WebCosy_Stage();
        [DllImport("__Internal")] private static extern int JMM_WebCosy_Progress();
        [DllImport("__Internal")] private static extern int JMM_WebCosy_ErrorKind();

        private static bool _jsAudioReady;
        private static bool _cosyLibReady;

        // v1.9 BUG 修复：$JmmCosy 这类 "$" 辅助对象不会被 Unity 的 jslib 合并器输出，
        // 所以控制器代码放进被 DllImport 的 JMM_WebCosy_Init 里，首次调用前先确保定义好 window.__jmmCosyLib。
        private static void EnsureCosyLib()
        {
            if (_cosyLibReady) return;
            _cosyLibReady = true;
            try { JMM_WebCosy_Init(); } catch { }
        }

        // v1.7 BUG 修复：Unity 的 jslib 合并器只会输出被 C# DllImport 直接引用的函数，
        // 共享的音频状态/工具函数由 JMM_WebSpeech_Init 在首次调用时挂到 window.__jmmAudio，
        // 因此每个入口调用前都必须先确保初始化，否则会报 "jmmStopAudio is not defined"。
        private static void EnsureJsAudio()
        {
            if (_jsAudioReady) return;
            _jsAudioReady = true;
            try { JMM_WebSpeech_Init(); } catch { }
        }
#endif

        public static bool IsRecognitionSupported()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); return JMM_WebSpeech_Supported() == 1; } catch { return false; }
#else
            return false;
#endif
        }

        public static bool IsTtsSupported()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); return JMM_WebSpeech_TtsSupported() == 1; } catch { return false; }
#else
            return false;
#endif
        }

        public static bool StartRecognition(int seconds, string objectName, string methodName)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); return JMM_WebSpeech_Start(seconds, objectName, methodName) == 1; } catch { return false; }
#else
            return false;
#endif
        }

        public static void StopRecognition()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); JMM_WebSpeech_Stop(); } catch { }
#endif
        }

        public static void Speak(string text, float rate)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); JMM_WebSpeech_Speak(text, rate); } catch { }
#endif
        }

        /// <summary>
        /// v1.7：带配音风格与配音引擎的朗读。
        /// engine = 0 系统/浏览器语音（pitch/rate 生效）；engine = 1 MamboTTS 本地 AI 配音
        ///（JS 端先尝试 POST 到 mambottsUrl 合成 WAV，失败自动回退浏览器语音）。
        /// </summary>
        public static void SpeakEx(string text, float rate, float pitch, int engine, string mambottsUrl, float speed)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); JMM_WebSpeech_SpeakEx(text, rate, pitch, engine, mambottsUrl ?? "", speed); } catch { }
#endif
        }

        public static void SpeakBuiltin(string text, int pitch, int wpm, string variant, float wobble, float wobbleHz, float echo, float rateScale)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); JMM_WebSpeech_SpeakBuiltin(text ?? "", pitch, wpm, variant ?? "f2", wobble, wobbleHz, echo, rateScale); } catch { }
#endif
        }

        public static void StopSpeak()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); JMM_WebSpeech_StopSpeak(); } catch { }
#endif
        }

        /// <summary>v2.0：异步探测浏览器设备与语音能力，结果回传 Unity 的 OnWebDeviceProbe(string json)。</summary>
        public static void ProbeDevice(string objectName, string methodName)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureJsAudio(); JMM_WebDevice_Probe(objectName ?? "GameApp", methodName ?? "OnWebDeviceProbe"); } catch { }
#endif
        }

        /// <summary>v1.9 CosyVoice3 网页端：0=当前环境不支持 1=未加载 2=正在拉取/加载 3=已就绪 4=加载失败。</summary>
        public static int CosyStatus()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureCosyLib(); return JMM_WebCosy_Status(); } catch { return 0; }
#else
            return 0;
#endif
        }

        public static bool CosySupported
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return CosyStatus() != 0;
#else
                return false;
#endif
            }
        }

        public static void CosyStart()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureCosyLib(); JMM_WebCosy_Start(); } catch { }
#endif
        }

        public static void CosySpeak(string text, string roleId, string promptText, string instruct, float speed)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureCosyLib(); JMM_WebCosy_Speak(text ?? "", roleId ?? CosyVoiceCatalog.DefaultRoleId, promptText ?? "", instruct ?? "", speed); } catch { }
#endif
        }

        public static void CosyStop()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureCosyLib(); JMM_WebCosy_Stop(); } catch { }
#endif
        }

        /// <summary>v2.0.1：CosyVoice3 阶段码（0 未开始 / 1 连接 / 2 下载校验 / 3 加载词表 / 4 初始化 / 5 预热 / 6 就绪 / 7 合成 / 8 播放 / 9 完成 / 10 失败）。</summary>
        public static int CosyStage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureCosyLib(); return JMM_WebCosy_Stage(); } catch { return 0; }
#else
            return 0;
#endif
        }

        /// <summary>v2.0.1：CosyVoice3 模型下载/校验进度（0~100）。</summary>
        public static int CosyProgress()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureCosyLib(); return Mathf.Clamp(JMM_WebCosy_Progress(), 0, 100); } catch { return 0; }
#else
            return 0;
#endif
        }

        /// <summary>v2.0.1：CosyVoice3 失败类型（1 无 WebGPU / 2 推理线程或网络 / 3 超时 / 4 其他）。</summary>
        public static int CosyErrorKind()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { EnsureCosyLib(); return JMM_WebCosy_ErrorKind(); } catch { return 0; }
#else
            return 0;
#endif
        }
    }

    public static class SpeechDiagnostics
    {
        private static SpeechCapabilities _cached;

        public static SpeechCapabilities Check(bool force = false)
        {
            if (_cached != null && !force) return _cached;
            var cap = new SpeechCapabilities();
            _cached = cap;
#if UNITY_WEBGL && !UNITY_EDITOR
            bool sr = WebSpeechBridge.IsRecognitionSupported();
            bool tts = WebSpeechBridge.IsTtsSupported();
            cap.HelperAvailable = sr || tts;
            if (sr)
            {
                cap.HasChineseRecognizer = true;
                cap.RecognizerName = "浏览器语音识别（Web Speech API）";
                cap.RecognizerCulture = "zh-CN";
            }
            if (tts)
            {
                cap.Voices.Add("浏览器语音合成");
                cap.ChineseVoices.Add("浏览器语音合成");
            }
            if (!sr) cap.Error = "当前浏览器不支持语音识别，可直接打字输入";
            return cap;
#else
            string helper = SpeechPaths.HelperPath;
            if (!File.Exists(helper))
            {
                cap.Error = "未找到语音组件 SpeechBridge.exe";
                return cap;
            }
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = helper,
                    Arguments = "check",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(4000);
                    cap.HelperAvailable = true;
                    string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string[] parts = lines[i].Split(new[] { '|' }, 2);
                        if (parts.Length != 2) continue;
                        string val = FromB64(parts[1]);
                        if (parts[0] == "REC")
                        {
                            string[] rp = val.Split('|');
                            if (rp.Length >= 2 && rp[0].StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                            {
                                if (!cap.HasChineseRecognizer)
                                {
                                    cap.HasChineseRecognizer = true;
                                    cap.RecognizerCulture = rp[0];
                                    cap.RecognizerName = rp[1];
                                }
                            }
                        }
                        else if (parts[0] == "VOICE")
                        {
                            string[] vp = val.Split('|');
                            if (vp.Length >= 2)
                            {
                                cap.Voices.Add(vp[0]);
                                if (vp[1].StartsWith("zh", StringComparison.OrdinalIgnoreCase)) cap.ChineseVoices.Add(vp[0]);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                cap.Error = ex.Message;
            }
            return cap;
#endif
        }

        public static string FromB64(string b64)
        {
            try
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(b64));
            }
            catch
            {
                return "";
            }
        }

        public static void Reset()
        {
            _cached = null;
        }
    }

    public static class WavUtility
    {
        public static AudioClip Parse(byte[] wav, string name)
        {
            if (wav == null || wav.Length < 44) return null;
            if (!(wav[0] == 'R' && wav[1] == 'I' && wav[2] == 'F' && wav[3] == 'F')) return null;
            if (!(wav[8] == 'W' && wav[9] == 'A' && wav[10] == 'V' && wav[11] == 'E')) return null;

            int pos = 12;
            int format = 1;
            int channels = 1;
            int sampleRate = 22050;
            int bits = 16;
            int dataOffset = -1;
            int dataLength = 0;

            while (pos + 8 <= wav.Length)
            {
                string chunkId = Encoding.ASCII.GetString(wav, pos, 4);
                int chunkSize = BitConverter.ToInt32(wav, pos + 4);
                int chunkData = pos + 8;
                if (chunkId == "fmt " && chunkSize >= 16 && chunkData + 16 <= wav.Length)
                {
                    format = BitConverter.ToInt16(wav, chunkData);
                    channels = BitConverter.ToInt16(wav, chunkData + 2);
                    sampleRate = BitConverter.ToInt32(wav, chunkData + 4);
                    bits = BitConverter.ToInt16(wav, chunkData + 14);
                }
                else if (chunkId == "data")
                {
                    dataOffset = chunkData;
                    dataLength = Math.Min(chunkSize, wav.Length - chunkData);
                    break;
                }
                pos = chunkData + chunkSize + (chunkSize & 1);
            }

            if (dataOffset < 0 || dataLength <= 0 || channels <= 0 || sampleRate <= 0) return null;
            int bytesPerSample = bits / 8;
            if (bytesPerSample <= 0) return null;
            int sampleCount = dataLength / bytesPerSample;
            if (sampleCount <= 0) return null;

            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                int o = dataOffset + i * bytesPerSample;
                if (format == 3 && bits == 32)
                {
                    data[i] = Mathf.Clamp(BitConverter.ToSingle(wav, o), -1f, 1f);
                }
                else if (bits == 16)
                {
                    short s = BitConverter.ToInt16(wav, o);
                    data[i] = s / 32768f;
                }
                else if (bits == 8)
                {
                    data[i] = (wav[o] - 128) / 128f;
                }
                else if (bits == 24)
                {
                    int v = wav[o] | (wav[o + 1] << 8) | (wav[o + 2] << 16);
                    if ((v & 0x800000) != 0) v |= ~0xFFFFFF;
                    data[i] = Mathf.Clamp(v / 8388608f, -1f, 1f);
                }
                else if (bits == 32)
                {
                    int v = BitConverter.ToInt32(wav, o);
                    data[i] = Mathf.Clamp(v / 2147483648f, -1f, 1f);
                }
            }

            int frames = sampleCount / channels;
            if (frames <= 0) return null;
            AudioClip clip = AudioClip.Create(name, frames, channels, sampleRate, false);
            if (!clip.SetData(data, 0))
            {
                return null;
            }
            return clip;
        }
    }

    /// <summary>
    /// v1.7：MamboTTS 本地 AI 配音客户端（协议对齐 Tsukimisaka/MamboTTS 的 GSVHttpClient）：
    ///  - 探测：GET {base}/control，返回可解析 JSON 即视为引擎在线；
    ///  - 合成：POST {base}/（JSON：text / text_language / speed / cut_punc / top_k / top_p / temperature），响应体为 WAV。
    ///  - 若本机没有运行 MamboTTS（或没有 NVIDIA GPU 跑不动 GPT-SoVITS 引擎），TtsService 会自动回退到系统语音。
    /// </summary>
    public static class MamboTtsProbe
    {
        public static bool Probe(string baseUrl, out string message)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            message = "浏览器端无法直接探测本机端口；保存后点“试听”会尝试连接 MamboTTS，连不上会自动回退浏览器语音。";
            return false;
#else
            string url = VoicePresetRules.ControlUrl(baseUrl);
            try
            {
                var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = 1600;
                req.ReadWriteTimeout = 1600;
                req.Proxy = null;
                req.KeepAlive = false;
                using (var resp = (System.Net.HttpWebResponse)req.GetResponse())
                {
                    string body = ReadResponseText(resp);
                    if (LooksLikeJson(body))
                    {
                        message = "MamboTTS 引擎在线（" + VoicePresetRules.NormalizeBaseUrl(baseUrl) + "）";
                        return true;
                    }
                    message = "端口有响应但不是 MamboTTS 引擎（GET /control 未返回 JSON）。";
                    return false;
                }
            }
            catch (System.Net.WebException we)
            {
                // MamboTTS 的探测约定：即使 /control 返回 404/422，只要响应体是可解析 JSON，也认为引擎在线
                try
                {
                    if (we.Response != null)
                    {
                        string body = ReadResponseText((System.Net.HttpWebResponse)we.Response);
                        if (LooksLikeJson(body))
                        {
                            message = "MamboTTS 引擎在线（" + VoicePresetRules.NormalizeBaseUrl(baseUrl) + "）";
                            return true;
                        }
                    }
                }
                catch { }
                message = "未连接 MamboTTS 引擎（" + url + "）：请先启动 MamboTTS 工作台/引擎，或检查地址。";
                return false;
            }
            catch (Exception ex)
            {
                message = "MamboTTS 探测失败：" + ex.Message;
                return false;
            }
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        public static bool Synthesize(string baseUrl, string text, int voicePreset, out byte[] wavBytes, out string error)
        {
            wavBytes = null;
            error = "";
            string url = VoicePresetRules.SynthUrl(baseUrl);
            try
            {
                string payload = VoicePresetRules.BuildMamboTtsPayload(text, voicePreset);
                byte[] body = Encoding.UTF8.GetBytes(payload);
                var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json; charset=utf-8";
                req.ContentLength = body.Length;
                req.Timeout = 3000;
                req.ReadWriteTimeout = 45000;
                req.Proxy = null;
                req.KeepAlive = false;
                req.UserAgent = "JiaoMeiMeiZuoYe/1.7";
                using (Stream rs = req.GetRequestStream()) rs.Write(body, 0, body.Length);
                using (var resp = (System.Net.HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (var ms = new MemoryStream())
                {
                    if (s != null) s.CopyTo(ms);
                    byte[] data = ms.ToArray();
                    if (data.Length < 44 || data[0] != 'R' || data[1] != 'I' || data[2] != 'F' || data[3] != 'F'
                        || data[8] != 'W' || data[9] != 'A' || data[10] != 'V' || data[11] != 'E')
                    {
                        error = "MamboTTS 返回的不是有效 WAV（" + data.Length + " 字节）";
                        return false;
                    }
                    wavBytes = data;
                    return true;
                }
            }
            catch (System.Net.WebException we)
            {
                string detail = "";
                try
                {
                    if (we.Response != null) detail = ReadResponseText((System.Net.HttpWebResponse)we.Response);
                }
                catch { }
                if (detail.Length > 90) detail = detail.Substring(0, 90);
                error = string.IsNullOrEmpty(detail) ? ("MamboTTS 合成请求失败：" + we.Message) : ("MamboTTS 合成失败：" + detail);
                return false;
            }
            catch (Exception ex)
            {
                error = "MamboTTS 合成失败：" + ex.Message;
                return false;
            }
        }

        private static string ReadResponseText(System.Net.HttpWebResponse resp)
        {
            try
            {
                if (resp == null) return "";
                using (Stream s = resp.GetResponseStream())
                using (var sr = new StreamReader(s, Encoding.UTF8))
                {
                    char[] buf = new char[512];
                    int n = sr.Read(buf, 0, buf.Length);
                    return n > 0 ? new string(buf, 0, n).Trim() : "";
                }
            }
            catch { return ""; }
        }
#endif

        private static bool LooksLikeJson(string body)
        {
            string s = (body ?? "").Trim();
            if (s.Length == 0) return false;
            char c = s[0];
            return c == '{' || c == '[' || c == '"' || c == '-' || (c >= '0' && c <= '9')
                || s == "null" || s == "true" || s == "false";
        }
    }

    /// <summary>负责调用本机 Windows 中文语音合成（或 MamboTTS 本地 AI 配音）并异步播放，带内存与临时文件缓存。</summary>
    public class TtsService : MonoBehaviour
    {
        private class TtsResult
        {
            public int Version;
            public string Hash;
            public byte[] Bytes;
            public string Error;
            public string Backend = "system";
            public bool MamboTtsFallback;
            public bool FailNotice;
        }

        private AudioSource _source;
        private readonly ConcurrentQueue<TtsResult> _completed = new ConcurrentQueue<TtsResult>();
        private readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        private string _cacheDir;
        private int _speakVersion;
        private bool _available;
        private bool _destroyed;
        private bool _mamboTtsFallbackNotified;
        private volatile bool _fallbackNoticePending;
        private volatile string _fallbackNoticeText = "";

        public bool Enabled = true;
        public float Volume = 0.9f;
        public string VoiceName = "Microsoft Huihui Desktop";
        public int Rate = 1;
        // v1.7：配音引擎与配音风格；v1.8 默认内置合成
        public string Engine = VoicePresetRules.DefaultEngine;
        public int VoicePreset = 0;
        public string MamboTtsUrl = VoicePresetRules.DefaultMamboTtsUrl;
        // v1.9：CosyVoice3 角色音色与情绪
        public string CosyRoleId = CosyVoiceCatalog.DefaultRoleId;
        public string CosyEmotion = "neutral";
        public string LastError = "";
        public string LastBackend = "";
        public int FallbackCount;
        public bool IsSpeaking { get { return _source != null && _source.isPlaying; } }

        private float BaseRateFactor
        {
            get { return Mathf.Clamp(1f + (Rate - 1) * 0.06f, 0.75f, 1.4f); }
        }

        private float BrowserRate
        {
            get { return Mathf.Clamp(BaseRateFactor * VoicePresetRules.SpeedOf(VoicePreset), 0.6f, 1.8f); }
        }

        private float PlaybackPitch
        {
            get
            {
                if (VoicePresetRules.IsMamboTts(Engine)) return 1f; // MamboTTS 由引擎按 speed 合成；音色在工作台里换参考音频
                if (VoicePresetRules.IsCosy(Engine)) return 1f; // CosyVoice3 直接输出自然音高
                if (VoicePresetRules.IsBuiltin(Engine)) return 1f; // 内置合成已在音频里完成音高/颤音/回声处理，不再二次变调
                return Mathf.Clamp(VoicePresetRules.PitchOf(VoicePreset) * VoicePresetRules.SpeedOf(VoicePreset), 0.65f, 1.55f);
            }
        }

        public bool TakeFallbackNotice(out string message)
        {
            message = "";
            if (!_fallbackNoticePending) return false;
            _fallbackNoticePending = false;
            message = _fallbackNoticeText ?? "";
            return message.Length > 0;
        }

        public void Initialize()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.loop = false;
            _source.volume = Mathf.Clamp01(Volume);
#if UNITY_WEBGL && !UNITY_EDITOR
            _available = WebSpeechBridge.IsTtsSupported();
#else
            _cacheDir = Path.Combine(Application.temporaryCachePath, "XiaoyanTTS_" + Process.GetCurrentProcess().Id);
            try { Directory.CreateDirectory(_cacheDir); } catch { }
            _available = File.Exists(SpeechPaths.HelperPath);
#endif
        }

        public void ApplySettings(AppSettings settings)
        {
            if (settings == null) return;
            Enabled = settings.ttsEnabled;
            Volume = Mathf.Clamp01(settings.masterVolume);
            VoiceName = settings.voiceName;
            Rate = settings.ttsRate;
            Engine = VoicePresetRules.NormalizeEngine(settings.ttsEngine);
            VoicePreset = VoicePresetRules.Clamp(settings.voicePreset);
            MamboTtsUrl = VoicePresetRules.NormalizeBaseUrl(settings.mamboTtsUrl);
            CosyRoleId = CosyVoiceCatalog.NormalizeRoleId(settings.cosyRoleId);
            CosyEmotion = CosyVoiceCatalog.NormalizeEmotion(settings.cosyEmotion);
            if (_source != null)
            {
                _source.volume = Mathf.Clamp01(Volume);
                _source.pitch = PlaybackPitch;
            }
            if (!Enabled) Stop();
        }

        public void Stop()
        {
            _speakVersion++;
            if (_source != null) _source.Stop();
#if UNITY_WEBGL && !UNITY_EDITOR
            WebSpeechBridge.StopSpeak();
            WebSpeechBridge.CosyStop();
#endif
        }

        public void Speak(string text)
        {
            if (!Enabled || !_available || string.IsNullOrEmpty(text) || _destroyed) return;
            text = text.Trim();
            if (text.Length == 0) return;
            if (text.Length > 180) text = text.Substring(0, 180);
#if UNITY_WEBGL && !UNITY_EDITOR
            _speakVersion++;
            if (VoicePresetRules.IsCosy(Engine))
            {
                // v1.9：先停掉内置/浏览器语音，再由 CosyVoice3 控制器按需拉取模型+角色特征并缓存到浏览器
                WebSpeechBridge.StopSpeak();
                CosyVoiceRole role = CosyVoiceCatalog.Find(CosyRoleId) ?? CosyVoiceCatalog.Find(CosyVoiceCatalog.DefaultRoleId);
                string promptText = role != null ? role.PromptText : "";
                WebSpeechBridge.CosyStart();
                WebSpeechBridge.CosySpeak(text, CosyRoleId, promptText, CosyVoiceCatalog.EmotionInstruct(CosyEmotion), BaseRateFactor);
                LastBackend = "cosy";
                return;
            }
            if (VoicePresetRules.IsBuiltin(Engine))
            {
                int bp = VoicePreset;
                WebSpeechBridge.SpeakBuiltin(
                    VoicePresetRules.BuiltinSpeakText(text, bp),
                    VoicePresetRules.BuiltinPitchOf(bp),
                    VoicePresetRules.BuiltinSpeedOf(bp),
                    VoicePresetRules.VariantOf(bp),
                    VoicePresetRules.WobbleOf(bp),
                    VoicePresetRules.WobbleHzOf(bp),
                    VoicePresetRules.EchoOf(bp),
                    BaseRateFactor);
                return;
            }
            bool mamboTts = VoicePresetRules.IsMamboTts(Engine);
            WebSpeechBridge.SpeakEx(text, BrowserRate, VoicePresetRules.PitchOf(VoicePreset), mamboTts ? 1 : 0,
                MamboTtsUrl ?? VoicePresetRules.DefaultMamboTtsUrl, VoicePresetRules.SpeedOf(VoicePreset));
            return;
#else
            int version = ++_speakVersion;
            bool useBuiltin = VoicePresetRules.IsBuiltin(Engine) || VoicePresetRules.IsCosy(Engine); // 桌面端没有 CosyVoice3 浏览器引擎：自动使用同声线内置合成，不弹警告
            bool useMamboTts = VoicePresetRules.IsMamboTts(Engine);
            string key = MakeKey(text + "|" + Engine + "|" + VoicePreset + "|" + VoiceName + "|" + Rate + "|" + (useMamboTts ? MamboTtsUrl : ""));
            AudioClip cached;
            if (_cache.TryGetValue(key, out cached) && cached != null)
            {
                LastBackend = useBuiltin ? "builtin-cache" : (useMamboTts ? "mambotts-cache" : "system-cache");
                LastError = "";
                PlayClip(cached);
                return;
            }

            string outPath = Path.Combine(_cacheDir, key + ".wav");
            string voice = VoiceName ?? "";
            int rate = Rate;
            int preset = VoicePreset;
            string mUrl = MamboTtsUrl;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (File.Exists(outPath))
                    {
                        try { File.Delete(outPath); } catch { }
                    }
                    if (useMamboTts)
                    {
                        byte[] mamboTtsBytes;
                        string mamboTtsErr;
                        if (MamboTtsProbe.Synthesize(mUrl, text, preset, out mamboTtsBytes, out mamboTtsErr)
                            && mamboTtsBytes != null && mamboTtsBytes.Length > 44)
                        {
                            try { File.WriteAllBytes(outPath, mamboTtsBytes); } catch { }
                            _completed.Enqueue(new TtsResult
                            {
                                Version = version, Hash = key, Bytes = mamboTtsBytes, Backend = "mambotts"
                            });
                            return;
                        }
                        _completed.Enqueue(new TtsResult
                        {
                            Version = version, Hash = key, Bytes = null, FailNotice = true, MamboTtsFallback = true,
                            Error = string.IsNullOrEmpty(mamboTtsErr) ? "MamboTTS 未连接" : mamboTtsErr, Backend = "system"
                        });
                    }

                    string sysErr;
                    if (useBuiltin)
                    {
                        // v1.8 Windows 内置声线：SpeechBridge 离线合成（可带曼波口头禅/猫娘尾音）→ 内置 DSP 变声
                        string spoken = VoicePresetRules.BuiltinSpeakText(text, preset);
                        byte[] rawBytes = RunSpeechBridge(spoken, outPath, voice, rate, out sysErr);
                        if (rawBytes != null && rawBytes.Length > 44)
                        {
                            byte[] fxBytes = BuiltinVoiceEffect.ApplyPreset(rawBytes, preset);
                            byte[] finalBytes = (fxBytes != null && fxBytes.Length > 44) ? fxBytes : rawBytes;
                            try { File.WriteAllBytes(outPath, finalBytes); } catch { }
                            _completed.Enqueue(new TtsResult
                            {
                                Version = version, Hash = key, Bytes = finalBytes, Backend = "builtin"
                            });
                            return;
                        }
                        _completed.Enqueue(new TtsResult
                        {
                            Version = version, Hash = key, Bytes = null, FailNotice = true,
                            Error = string.IsNullOrEmpty(sysErr) ? "内置声线合成失败" : sysErr, Backend = "builtin"
                        });
                        return;
                    }
                    byte[] sysBytes = RunSpeechBridge(text, outPath, voice, rate, out sysErr);
                    if (sysBytes != null && sysBytes.Length > 44)
                    {
                        _completed.Enqueue(new TtsResult
                        {
                            Version = version, Hash = key, Bytes = sysBytes, Backend = useMamboTts ? "system-fallback" : "system"
                        });
                    }
                    else
                    {
                        _completed.Enqueue(new TtsResult
                        {
                            Version = version, Hash = key, Bytes = null, FailNotice = true,
                            Error = string.IsNullOrEmpty(sysErr) ? "系统语音合成失败" : sysErr, Backend = "system"
                        });
                    }
                }
                catch (Exception ex)
                {
                    _completed.Enqueue(new TtsResult
                    {
                        Version = version, Hash = key, Bytes = null, Error = ex.Message, FailNotice = true
                    });
                }
            });
#endif
        }

        private void PlayClip(AudioClip clip)
        {
            if (_source == null || clip == null) return;
            _source.Stop();
            _source.volume = Mathf.Clamp01(Volume);
            _source.pitch = PlaybackPitch;
            _source.clip = clip;
            _source.Play();
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private static byte[] RunSpeechBridge(string text, string outPath, string voice, int rate, out string error)
        {
            error = "";
            try
            {
                string helper = SpeechPaths.HelperPath;
                if (string.IsNullOrEmpty(helper) || !File.Exists(helper))
                {
                    error = "未找到语音组件 SpeechBridge.exe";
                    return null;
                }
                string text64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
                var psi = new ProcessStartInfo
                {
                    FileName = helper,
                    Arguments = "tts --text64 " + text64 + " --out \"" + outPath + "\" --voice \"" + (voice ?? "").Replace("\"", "") + "\" --rate " + rate,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                using (Process p = Process.Start(psi))
                {
                    System.Threading.Tasks.Task<string> soTask = p.StandardOutput.ReadToEndAsync();
                    System.Threading.Tasks.Task<string> seTask = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(9000))
                    {
                        try { p.Kill(); } catch { }
                        error = "系统语音合成超时";
                        return null;
                    }
                    string so = soTask.Wait(600) ? soTask.Result : "";
                    string se = seTask.Wait(600) ? seTask.Result : "";
                    if (p.ExitCode == 0 && File.Exists(outPath))
                    {
                        return File.ReadAllBytes(outPath);
                    }
                    string detail = string.IsNullOrEmpty(se) ? so : se;
                    error = "系统语音合成失败（exit=" + p.ExitCode + "）" + (string.IsNullOrEmpty(detail) ? "" : "：" + detail.Trim());
                    return null;
                }
            }
            catch (Exception ex)
            {
                error = "系统语音合成异常：" + ex.Message;
                return null;
            }
        }
#endif

        private void Update()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            TtsResult res;
            while (_completed.TryDequeue(out res))
            {
                if (res.FailNotice)
                {
                    LastError = res.Error ?? LastError;
                    if (res.MamboTtsFallback && !_mamboTtsFallbackNotified)
                    {
                        _mamboTtsFallbackNotified = true;
                        _fallbackNoticeText = "MamboTTS 暂时没连上，已自动回退系统语音";
                        _fallbackNoticePending = true;
                    }
                }
                if (res.Bytes == null || res.Bytes.Length == 0) continue;
                AudioClip clip = WavUtility.Parse(res.Bytes, "xiaoyan_" + res.Hash);
                if (clip == null)
                {
                    LastError = "语音音频解析失败";
                    continue;
                }
                if (res.Backend == "system-fallback")
                {
                    FallbackCount++;
                    LastBackend = "system-fallback";
                }
                else if (res.Backend == "mambotts")
                {
                    LastBackend = "mambotts";
                    LastError = "";
                    _mamboTtsFallbackNotified = false;
                }
                else
                {
                    LastError = "";
                    LastBackend = res.Backend ?? "system";
                }
                if (_cache.Count > 64)
                {
                    _cache.Clear();
                }
                _cache[res.Hash] = clip;
                if (res.Version == _speakVersion && Enabled && !_destroyed && _source != null)
                {
                    PlayClip(clip);
                }
            }
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private static string MakeKey(string input)
        {
            using (var md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
#endif

        private void OnDestroy()
        {
            _destroyed = true;
            Stop();
#if !UNITY_WEBGL || UNITY_EDITOR
            try
            {
                if (!string.IsNullOrEmpty(_cacheDir) && Directory.Exists(_cacheDir)) Directory.Delete(_cacheDir, true);
            }
            catch { }
#endif
        }
    }

    /// <summary>调用 SpeechBridge listen 调用 Windows 中文识别器；所有回调都在 Unity 主线程触发。</summary>
    public class VoiceInputService : MonoBehaviour
    {
        private struct VoiceEvent
        {
            public string Tag;
            public string Text;
            public int ExitCode;
        }

        private readonly ConcurrentQueue<VoiceEvent> _events = new ConcurrentQueue<VoiceEvent>();
#if !UNITY_WEBGL || UNITY_EDITOR
        private Process _process;
#endif
        private bool _ignoreExit;
        private bool _finalDelivered;
        private bool _cancelRequested;
        private bool _available;
        private int _sessionId;

        public bool IsListening { get; private set; }
        public string LastPartial { get; private set; }
        public string LastError { get; private set; }

        public event Action<string> OnPartial;
        public event Action<string> OnFinal;
        public event Action<string> OnError;
        public event Action OnStopped;

        public void Initialize()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            _available = WebSpeechBridge.IsRecognitionSupported();
#else
            _available = File.Exists(SpeechPaths.HelperPath);
#endif
            LastPartial = "";
        }

        /// <summary>供 WebGL 的 JmmWebSpeech.jslib 通过 SendMessage 回调，格式 "TAG|base64(UTF8)"。</summary>
        public void OnWebSpeechEvent(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            string[] parts = line.Split(new[] { '|' }, 2);
            if (parts.Length != 2) return;
            string text = SpeechDiagnostics.FromB64(parts[1]);
            _events.Enqueue(new VoiceEvent { Tag = parts[0], Text = text });
        }

        public bool StartListening(int seconds = 10)
        {
            if (!_available)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                LastError = "当前浏览器不支持语音识别，请直接打字输入。";
#else
                LastError = "语音组件不可用，请检查 StreamingAssets/Tools/SpeechBridge.exe";
#endif
                if (OnError != null) OnError(LastError);
                return false;
            }
            StopInternal(false, false);
            _events.Clear();
            LastPartial = "";
            LastError = "";
            _ignoreExit = false;
            _finalDelivered = false;
            _cancelRequested = false;
            _sessionId++;

#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                int secs = Mathf.Clamp(seconds, 3, 18);
                string go = gameObject != null ? gameObject.name : "GameApp";
                if (!WebSpeechBridge.StartRecognition(secs, go, "OnWebSpeechEvent"))
                {
                    LastError = "无法启动浏览器语音识别，请检查麦克风权限或改用打字输入。";
                    IsListening = false;
                    if (OnError != null) OnError(LastError);
                    return false;
                }
                IsListening = true;
                return true;
            }
            catch (Exception ex)
            {
                LastError = "启动浏览器语音识别失败：" + ex.Message;
                IsListening = false;
                if (OnError != null) OnError(LastError);
                return false;
            }
#else
            try
            {
                string helper = SpeechPaths.HelperPath;
                var psi = new ProcessStartInfo
                {
                    FileName = helper,
                    Arguments = "listen --seconds " + Mathf.Clamp(seconds, 3, 18) + " --culture zh-CN",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (string.IsNullOrEmpty(e.Data)) return;
                    string[] parts = e.Data.Split(new[] { '|' }, 2);
                    if (parts.Length != 2) return;
                    string text = SpeechDiagnostics.FromB64(parts[1]);
                    _events.Enqueue(new VoiceEvent { Tag = parts[0], Text = text });
                };
                proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (!string.IsNullOrEmpty(e.Data)) _events.Enqueue(new VoiceEvent { Tag = "ERR", Text = e.Data });
                };
                proc.Exited += delegate(object s, EventArgs e)
                {
                    if (_ignoreExit) return;
                    int code = 0;
                    try { code = proc.ExitCode; } catch { }
                    _events.Enqueue(new VoiceEvent { Tag = "EXIT", ExitCode = code });
                };
                if (!proc.Start())
                {
                    LastError = "语音识别进程启动失败。";
                    if (OnError != null) OnError(LastError);
                    return false;
                }
                _process = proc;
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                IsListening = true;
                return true;
            }
            catch (Exception ex)
            {
                LastError = "启动语音识别失败：" + ex.Message;
                IsListening = false;
                if (OnError != null) OnError(LastError);
                return false;
            }
#endif
        }

        public void StopListening(bool usePartialAsFinal)
        {
            StopInternal(usePartialAsFinal, false);
        }

        public void CancelListening()
        {
            StopInternal(false, true);
        }

        private void StopInternal(bool deliverPartial, bool cancelled)
        {
            bool wasListening = IsListening;
            IsListening = false;
            _cancelRequested = cancelled;
            _ignoreExit = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebSpeechBridge.StopRecognition();
#else
            Process proc = _process;
            _process = null;
            if (proc != null)
            {
                try
                {
                    if (!proc.HasExited) proc.Kill();
                }
                catch { }
                try { proc.Dispose(); } catch { }
            }
#endif
            if (wasListening)
            {
                if (deliverPartial && !cancelled && !_finalDelivered && !string.IsNullOrEmpty(LastPartial))
                {
                    _finalDelivered = true;
                    if (OnFinal != null) OnFinal(LastPartial);
                }
                if (OnStopped != null) OnStopped();
            }
        }

        private void Update()
        {
            VoiceEvent ev;
            while (_events.TryDequeue(out ev))
            {
                if (!IsListening && ev.Tag != "ERR" && ev.Tag != "EXIT") continue;
                if (ev.Tag == "P")
                {
                    if (!string.IsNullOrEmpty(ev.Text))
                    {
                        LastPartial = ev.Text;
                        if (OnPartial != null) OnPartial(ev.Text);
                    }
                }
                else if (ev.Tag == "F")
                {
                    if (string.IsNullOrEmpty(ev.Text)) continue;
                    LastPartial = ev.Text;
                    _finalDelivered = true;
                    if (OnFinal != null) OnFinal(ev.Text);
                    StopInternal(false, false);
                    return;
                }
                else if (ev.Tag == "X")
                {
                    if (!_cancelRequested)
                    {
                        LastError = string.IsNullOrEmpty(ev.Text) ? "语音识别出错。" : ev.Text;
                        _finalDelivered = true;
                        if (OnError != null) OnError(LastError);
                    }
                    StopInternal(false, false);
                    return;
                }
                else if (ev.Tag == "D")
                {
                    if (!IsListening) continue;
                    if (!_finalDelivered && !string.IsNullOrEmpty(LastPartial))
                    {
                        _finalDelivered = true;
                        if (OnFinal != null) OnFinal(LastPartial);
                    }
                    StopInternal(false, false);
                    return;
                }
                else if (ev.Tag == "EXIT")
                {
                    if (_ignoreExit || !IsListening) continue;
                    IsListening = false;
#if !UNITY_WEBGL || UNITY_EDITOR
                    _process = null;
#endif
                    if (!_finalDelivered && !string.IsNullOrEmpty(LastPartial))
                    {
                        _finalDelivered = true;
                        if (OnFinal != null) OnFinal(LastPartial);
                    }
                    else if (!_finalDelivered && !_cancelRequested)
                    {
                        LastError = "语音识别已结束，没有听到清晰的内容。";
                        if (OnError != null) OnError(LastError);
                    }
                    if (OnStopped != null) OnStopped();
                }
            }
        }

        private void OnDestroy()
        {
            StopInternal(false, true);
        }
    }
}