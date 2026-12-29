// 月影缘结 V4.2.8 · TsukiVoice —— Windows 端兜底朗读器（系统自带中文语音，无需联网）
// 用法（由游戏内 VoicePlayer 以隐藏窗口方式启动）：
//   TsukiVoice.exe --text64 <UTF8文本的Base64> [--voice 名称] [--timbre barbara|columbia|paimon]
//                  [--rate -10..10] [--pitch -50..50] [--volume 0..100] [--out 输出wav] [--print]
// 说明：优先使用 --voice 指定的已安装语音；找不到时在系统中文（zh-CN / zh-Hans）语音里按 timbre 轮换挑选；
//       通过 SSML <prosody pitch="±n%"> 调整音高（不支持时自动退回普通朗读），用 Rate/Volume 控制语速与音量。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Speech.Synthesis;
using System.Text;

namespace TsukiVoice
{
    internal static class Program
    {
        private static List<VoiceInfo> ZhVoices(SpeechSynthesizer s)
        {
            var list = new List<VoiceInfo>();
            foreach (var v in s.GetInstalledVoices())
            {
                if (!v.Enabled) continue;
                string c = v.VoiceInfo.Culture.Name ?? "";
                if (c.StartsWith("zh", StringComparison.OrdinalIgnoreCase) || c.StartsWith("cmn", StringComparison.OrdinalIgnoreCase) || c.StartsWith("yue", StringComparison.OrdinalIgnoreCase))
                    list.Add(v.VoiceInfo);
            }
            return list;
        }

        private static string PickVoice(SpeechSynthesizer s, string want, string timbre, bool print)
        {
            var all = new List<VoiceInfo>();
            foreach (var v in s.GetInstalledVoices()) if (v.Enabled) all.Add(v.VoiceInfo);
            if (!string.IsNullOrEmpty(want))
            {
                foreach (var v in all) if (string.Equals(v.Name, want, StringComparison.OrdinalIgnoreCase)) return v.Name;
            }
            var zh = ZhVoices(s);
            if (zh.Count > 0)
            {
                int idx = 0;
                if (timbre == "columbia") idx = 1; else if (timbre == "paimon") idx = 2;
                var pick = zh[idx % zh.Count];
                if (print) Console.WriteLine("fallback-voice=" + pick.Name);
                return pick.Name;
            }
            if (all.Count > 0) return all[0].Name;
            return null;
        }

        private static string Esc(string t)
        {
            return t.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string text64 = null, want = null, timbre = null, outFile = null;
            int rate = 0, pitch = 0, volume = 85; bool print = false, list = false;
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    string v = i + 1 < args.Length ? args[i + 1] : null;
                    switch (a)
                    {
                        case "--text64": text64 = v; i++; break;
                        case "--voice": want = v; i++; break;
                        case "--timbre": timbre = v; i++; break;
                        case "--rate": int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out rate); i++; break;
                        case "--pitch": int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out pitch); i++; break;
                        case "--volume": int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out volume); i++; break;
                        case "--out": outFile = v; i++; break;
                        case "--print": print = true; break;
                        case "--list": list = true; break;
                    }
                }
                if (list)
                {
                    using (var ls = new SpeechSynthesizer())
                        foreach (var vi in ls.GetInstalledVoices())
                            if (vi.Enabled) Console.WriteLine(vi.VoiceInfo.Name + " | " + vi.VoiceInfo.Culture.Name + " | " + vi.VoiceInfo.Gender + " | " + vi.VoiceInfo.Description);
                    return 0;
                }
                if (string.IsNullOrEmpty(text64)) { if (print) Console.WriteLine("no text"); return 2; }
                string text = Encoding.UTF8.GetString(Convert.FromBase64String(text64)).Trim();
                if (text.Length == 0) return 0;
                using (var s = new SpeechSynthesizer())
                {
                    s.Rate = Math.Max(-10, Math.Min(10, rate));
                    s.Volume = Math.Max(0, Math.Min(100, volume));
                    string chosen = PickVoice(s, want, timbre, print);
                    if (chosen != null) { try { s.SelectVoice(chosen); } catch { } }
                    if (!string.IsNullOrEmpty(outFile)) s.SetOutputToWaveFile(outFile); else s.SetOutputToDefaultAudioDevice();
                    bool spoke = false;
                    if (pitch != 0)
                    {
                        try
                        {
                            string sign = pitch > 0 ? "+" : "";
                            string ssml = "<speak version=\"1.0\" xmlns=\"http://www.w3.org/2001/10/synthesis\" xml:lang=\"zh-CN\"><prosody pitch=\"" + sign + pitch + "%\">" + Esc(text) + "</prosody></speak>";
                            s.SpeakSsml(ssml);
                            spoke = true;
                        }
                        catch (Exception e) { if (print) Console.WriteLine("ssml-fallback: " + e.GetType().Name + " " + e.Message); }
                    }
                    if (!spoke) s.Speak(text);
                    if (print) Console.WriteLine("ok voice=" + chosen + " rate=" + s.Rate + " volume=" + s.Volume + " pitch=" + pitch + " chars=" + text.Length + (outFile != null ? " out=" + outFile : ""));
                }
                return 0;
            }
            catch (Exception e)
            {
                if (print) Console.WriteLine("ERR " + e.GetType().Name + ": " + e.Message);
                try { Console.Error.WriteLine("[TsukiVoice] " + e.Message); } catch { }
                return 1;
            }
        }
    }
}