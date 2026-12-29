using System.Runtime.InteropServices;

/// <summary>
/// 网页版（WebGL）逐句语音朗读桥：把当前台词的说话人 / 文本 / 情绪交给页面里的 TsukiTTS。
/// 非 WebGL 平台为空实现，不影响 Windows / Android 构建。
/// </summary>
public static class WebTts
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void TsukiTtsSpeak(string who, string text, string emo);
    [DllImport("__Internal")] private static extern void TsukiTtsStop();
    [DllImport("__Internal")] private static extern void TsukiTtsSetVolume(float v);
    [DllImport("__Internal")] private static extern void TsukiTtsSetRoleVoice(string who, string id);
    [DllImport("__Internal")] private static extern void TsukiTtsSetEngine(string engine);
    [DllImport("__Internal")] private static extern void TsukiTtsSetCloud(string url, string key, string model, string fmt, string vShio, string vYou, string vXi, string vNarr, string vOther, string provider, string appId);
#endif

    public static void Speak(string who, string text, string emo)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { TsukiTtsSpeak(who ?? "", text ?? "", emo ?? ""); } catch { }
#endif
    }

    public static void Stop()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { TsukiTtsStop(); } catch { }
#endif
    }

    /// <summary>把设置界面里的「语音音量」同步到网页语音面板（0~1）。</summary>
    public static void SetVolume(float v)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { TsukiTtsSetVolume(v); } catch { }
#endif
    }

    /// <summary>把某位角色（小穗/悠/小汐/旁白/*）的 edge-tts 声线同步到网页语音面板（ShortName）。</summary>
    public static void SetRoleVoice(string who, string voiceKey)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { TsukiTtsSetRoleVoice(who ?? "", voiceKey ?? ""); } catch { }
#endif
    }

    /// <summary>V4.3.0：切换网页语音引擎（"edge" / "cloud"）。</summary>
    public static void SetEngine(string engine)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { TsukiTtsSetEngine(engine ?? "edge"); } catch { }
#endif
    }

    /// <summary>V4.3.1：把云端 API 配置同步到网页语音面板（服务商：openai / azure / qwen-tts / qwen-realtime / volcengine）。</summary>
    public static void SetCloudConfig(string url, string key, string model, string fmt, string vShio, string vYou, string vXi, string vNarr, string vOther, string provider, string appId)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { TsukiTtsSetCloud(url ?? "", key ?? "", model ?? "", fmt ?? "mp3", vShio ?? "", vYou ?? "", vXi ?? "", vNarr ?? "", vOther ?? "", provider ?? "openai", appId ?? ""); } catch { }
#endif
    }
}