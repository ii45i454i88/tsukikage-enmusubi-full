using System;
using System.IO;
using UnityEngine;
using JiaoMeiMei.Core;

namespace JiaoMeiMei.Speech
{
    /// <summary>
    /// v1.8 Windows 端「内置声线合成」的后处理：SpeechBridge（随游戏打包的离线中文语音组件）先合成原始 WAV，
    /// 再由这里做变声 DSP：音高重采样 + OLA 时长保持（按预设语速）+ 颤音 + 回声。
    /// 所有 12 档声线（含曼波 / 初音未来 / 洛天依 / 芙宁娜 / 雷电将军 / 猫娘）都靠参数化效果区分，
    /// 属于内置风格化合成，不是官方音源或声优克隆。
    /// </summary>
    public static class BuiltinVoiceEffect
    {
        public static byte[] ApplyPreset(byte[] wav, int preset)
        {
            if (wav == null || wav.Length < 44) return null;
            try
            {
                float[] src;
                int sampleRate;
                if (!DecodeMono(wav, out src, out sampleRate) || src.Length == 0) return null;
                int p = VoicePresetRules.Clamp(preset);
                float pitch = VoicePresetRules.PitchOf(p);
                float speed = VoicePresetRules.SpeedOf(p);
                if (pitch < 0.5f) pitch = 0.5f;
                if (pitch > 1.8f) pitch = 1.8f;
                if (speed < 0.5f) speed = 0.5f;
                if (speed > 1.8f) speed = 1.8f;

                // 1) 重采样：音高 ×pitch，同时时长变为 1/pitch
                int n2 = Math.Max(1, (int)Math.Round(src.Length / pitch));
                float[] a = new float[n2];
                for (int i = 0; i < n2; i++)
                {
                    double pos = i * (double)pitch;
                    a[i] = SampleLinear(src, pos);
                }
                // 2) OLA 时长调整：把语速拉回预设倍率 speed（目标时长 = 原始 / speed）
                float ratio = pitch / speed;
                float[] b = a;
                if (Math.Abs(ratio - 1f) > 0.015f)
                {
                    b = TimeStretchOla(a, ratio);
                }
                // 3) 颤音（播放位置正弦调制，产生 ±depth 的音高波动）
                float depth = VoicePresetRules.WobbleOf(p);
                float hz = VoicePresetRules.WobbleHzOf(p);
                float[] c = b;
                if (depth > 0.0005f && hz > 0.1f && b.Length > sampleRate / 10)
                {
                    c = Vibrato(b, sampleRate, depth, hz);
                }
                // 4) 回声（95ms 单反射 + 190ms 弱反射）
                float echo = VoicePresetRules.EchoOf(p);
                float[] d = c;
                if (echo > 0.001f && c.Length > sampleRate / 5)
                {
                    d = Echo(c, sampleRate, echo);
                }
                return EncodeWav16(d, sampleRate);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[BuiltinVoice] effect failed preset=" + preset + ": " + ex.Message);
                return null;
            }
        }

        private static bool DecodeMono(byte[] wav, out float[] samples, out int sampleRate)
        {
            samples = null;
            sampleRate = 22050;
            int pos = 12;
            int format = 1, channels = 1, bits = 16;
            int dataOffset = -1, dataLength = 0;
            while (pos + 8 <= wav.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
                int size = BitConverter.ToInt32(wav, pos + 4);
                int data = pos + 8;
                if (id == "fmt " && size >= 16 && data + 16 <= wav.Length)
                {
                    format = BitConverter.ToInt16(wav, data);
                    channels = Math.Max(1, (int)BitConverter.ToInt16(wav, data + 2));
                    sampleRate = BitConverter.ToInt32(wav, data + 4);
                    bits = BitConverter.ToInt16(wav, data + 14);
                }
                else if (id == "data")
                {
                    dataOffset = data;
                    dataLength = Math.Min(size, wav.Length - data);
                    break;
                }
                pos = data + size + (size & 1);
            }
            if (dataOffset < 0 || dataLength <= 0 || sampleRate <= 0) return false;
            int bps = bits / 8;
            if (bps <= 0) return false;
            int frames = dataLength / (bps * channels);
            if (frames <= 0) return false;
            samples = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                float sum = 0f;
                for (int ch = 0; ch < channels; ch++)
                {
                    int o = dataOffset + (i * channels + ch) * bps;
                    if (format == 3 && bits == 32)
                    {
                        sum += BitConverter.ToSingle(wav, o);
                    }
                    else if (bits == 16)
                    {
                        sum += BitConverter.ToInt16(wav, o) / 32768f;
                    }
                    else if (bits == 8)
                    {
                        sum += (wav[o] - 128) / 128f;
                    }
                    else if (bits == 24)
                    {
                        int v = wav[o] | (wav[o + 1] << 8) | (wav[o + 2] << 16);
                        if ((v & 0x800000) != 0) v |= unchecked((int)0xFF000000);
                        sum += v / 8388608f;
                    }
                }
                samples[i] = Mathf.Clamp(sum / channels, -1f, 1f);
            }
            return true;
        }

        private static float SampleLinear(float[] a, double pos)
        {
            int i0 = (int)Math.Floor(pos);
            if (i0 < 0) return 0f;
            if (i0 >= a.Length - 1) return i0 == a.Length - 1 ? a[i0] : 0f;
            float frac = (float)(pos - i0);
            return a[i0] * (1f - frac) + a[i0 + 1] * frac;
        }

        private static float[] TimeStretchOla(float[] input, float ratio)
        {
            const int frame = 512;
            const int hopS = 256;
            int hopA = Math.Max(1, (int)Math.Round(hopS / ratio));
            int outLen = Math.Max(1, (int)Math.Round(input.Length * ratio));
            float[] acc = new float[outLen];
            float[] norm = new float[outLen];
            float[] win = new float[frame];
            for (int j = 0; j < frame; j++)
            {
                win[j] = 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * j / (frame - 1));
            }
            for (int inPos = 0, outPos = 0; outPos < outLen; inPos += hopA, outPos += hopS)
            {
                for (int j = 0; j < frame; j++)
                {
                    int si = inPos + j;
                    int di = outPos + j;
                    if (si >= input.Length || di >= outLen) break;
                    float w = win[j];
                    acc[di] += input[si] * w;
                    norm[di] += w;
                }
            }
            float[] output = new float[outLen];
            for (int i = 0; i < outLen; i++)
            {
                output[i] = norm[i] > 1e-4f ? acc[i] / norm[i] : 0f;
            }
            return output;
        }

        private static float[] Vibrato(float[] input, int sampleRate, float depth, float hz)
        {
            int maxLen = (int)(input.Length * 1.04f) + 8;
            float[] output = new float[maxLen];
            double pos = 0.0;
            int idx = 0;
            while (pos < input.Length - 1 && idx < maxLen)
            {
                output[idx] = SampleLinear(input, pos);
                double t = idx / (double)sampleRate;
                pos += 1.0 + depth * Math.Sin(2.0 * Math.PI * hz * t);
                idx++;
            }
            if (idx == output.Length) return output;
            float[] trimmed = new float[idx];
            Array.Copy(output, trimmed, idx);
            return trimmed;
        }

        private static float[] Echo(float[] input, int sampleRate, float echo)
        {
            int d1 = Math.Max(1, (int)Math.Round(sampleRate * 0.095));
            int d2 = d1 * 2;
            float[] output = new float[input.Length];
            for (int i = 0; i < input.Length; i++)
            {
                float v = input[i];
                if (i >= d1) v += echo * input[i - d1];
                if (i >= d2) v += echo * 0.45f * input[i - d2];
                output[i] = v;
            }
            return output;
        }

        private static byte[] EncodeWav16(float[] samples, int sampleRate)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Math.Abs(samples[i]);
                if (a > peak) peak = a;
            }
            float scale = peak > 0.98f ? 0.98f / peak : 1f;
            int dataLen = samples.Length * 2;
            byte[] wav = new byte[44 + dataLen];
            using (var ms = new MemoryStream(wav))
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataLen);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataLen);
                for (int i = 0; i < samples.Length; i++)
                {
                    short v = (short)Math.Round(Mathf.Clamp(samples[i] * scale, -1f, 1f) * 32767f);
                    bw.Write(v);
                }
            }
            return wav;
        }
    }
}