using System;

namespace JiaoMeiMei.Core
{
    /// <summary>v2.0：更多 OpenAI 兼容模型提供商预设（纯 C#，可被核心单测编译）。</summary>
    public static class ProviderCatalog
    {
        public const int Count = 9;

        public static readonly string[] Labels =
        {
            "DeepSeek", "通义千问", "豆包方舟", "智谱 GLM", "硅基流动",
            "Kimi 月之暗面", "OpenAI", "Groq", "Ollama 本地"
        };

        public static readonly string[] Names =
        {
            "PresetDeepSeek", "PresetQwen", "PresetArk", "PresetZhipu", "PresetSilicon",
            "PresetMoonshot", "PresetOpenAI", "PresetGroq", "PresetOllama"
        };

        public static string Endpoint(int index)
        {
            switch (Clamp(index))
            {
                case 0: return "https://api.deepseek.com/v1/chat/completions";
                case 1: return "https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions";
                case 2: return "https://ark.cn-beijing.volces.com/api/v3/chat/completions";
                case 3: return "https://open.bigmodel.cn/api/paas/v4/chat/completions";
                case 4: return "https://api.siliconflow.cn/v1/chat/completions";
                case 5: return "https://api.moonshot.cn/v1/chat/completions";
                case 6: return "https://api.openai.com/v1/chat/completions";
                case 7: return "https://api.groq.com/openai/v1/chat/completions";
                default: return "http://127.0.0.1:11434/v1/chat/completions";
            }
        }

        public static string Model(int index)
        {
            switch (Clamp(index))
            {
                case 0: return "deepseek-chat";
                case 1: return "qwen-plus";
                case 2: return "doubao-1-5-lite-32k-250115";
                case 3: return "glm-4-flash";
                case 4: return "Qwen/Qwen2.5-7B-Instruct";
                case 5: return "moonshot-v1-8k";
                case 6: return "gpt-4o-mini";
                case 7: return "llama-3.3-70b-versatile";
                default: return "qwen2.5:7b";
            }
        }

        public static string Tip(int index)
        {
            switch (Clamp(index))
            {
                case 0: return "已填入 DeepSeek 预设，请填写你的 API Key。";
                case 1: return "已填入通义千问预设，请填写 DashScope 的 API Key。";
                case 2: return "已填入豆包方舟预设：模型名可改成你的接入点 ID（ep-…）。";
                case 3: return "已填入智谱 GLM 预设，请填写智谱开放平台的 API Key。";
                case 4: return "已填入硅基流动预设，请填写 SiliconFlow 的 API Key。";
                case 5: return "已填入 Kimi 预设，请填写 Moonshot 的 API Key。";
                case 6: return "已填入 OpenAI 预设：如使用代理/中转，请把接口地址换成对应地址。";
                case 7: return "已填入 Groq 预设，请填写 Groq Console 的 API Key。";
                default: return "已填入 Ollama 本地预设：先运行 ollama serve 并拉取模型；本地地址无需 API Key。";
            }
        }

        public static int Clamp(int index)
        {
            if (index < 0) return 0;
            if (index >= Count) return Count - 1;
            return index;
        }

        /// <summary>本机 / 局域网地址（Ollama、llama.cpp、LM Studio 等）允许不填 API Key。</summary>
        public static bool IsLocalEndpoint(string endpoint)
        {
            string s = (endpoint ?? "").Trim();
            Uri uri;
            if (!Uri.TryCreate(s, UriKind.Absolute, out uri)) return false;
            string host = (uri.Host ?? "").ToLowerInvariant();
            if (host == "localhost" || host == "127.0.0.1" || host == "::1" || host == "0.0.0.0") return true;
            if (host.StartsWith("192.168.") || host.StartsWith("10.") || host.StartsWith("172.16.") ||
                host.StartsWith("172.17.") || host.StartsWith("172.18.") || host.StartsWith("172.19.")) return true;
            return false;
        }

        public static bool RequiresApiKey(string endpoint)
        {
            return !IsLocalEndpoint(endpoint);
        }

        /// <summary>在线模型配置是否可用：本地地址可不填 Key，其余必须填 Key。</summary>
        public static bool IsReady(string endpoint, string model, string apiKey)
        {
            if (string.IsNullOrEmpty((endpoint ?? "").Trim())) return false;
            if (string.IsNullOrEmpty((model ?? "").Trim())) return false;
            if (!RequiresApiKey(endpoint)) return true;
            return !string.IsNullOrEmpty((apiKey ?? "").Trim());
        }
    }
}