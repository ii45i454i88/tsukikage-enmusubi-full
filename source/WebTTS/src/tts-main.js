/*!
 * 月影缘结 V5.1.0 网页版 · 逐句语音（双引擎 · 云端五家服务商）
 * ------------------------------------------------------------------
 * · 引擎一（默认）edge-tts：微软 Edge 在线朗读服务的社区客户端（@andresaya/edge-tts 浏览器 ESM 构建），
 *   全部 309 条声线可选。微软只放行 User-Agent 带 Edg/ 的浏览器（Microsoft Edge 可直连）；
 *   Chrome / Firefox / Safari 会被拒绝（403），自动回退浏览器自带 speechSynthesis 朗读。
 * · 引擎二云端 API（V5.1.0 五家服务商）：
 *     openai        OpenAI 兼容 POST {接口地址}/audio/speech（OpenAI / 硅基流动 / one-api / new-api / 302.AI…）
 *     azure         Azure OpenAI POST {endpoint}/openai/deployments/{部署名}/audio/speech?api-version=2024-10-21（api-key 头）
 *     qwen-tts      阿里云百炼 Qwen-TTS 原生 HTTP（SSE 流式返回 output.audio.data base64 PCM；需百炼按量付费 Key）
 *     qwen-realtime 阿里云百炼 Qwen-Audio-Realtime WebSocket（浏览器无法给 WebSocket 带 Authorization 头，仅 Windows 版可用）
 *     volcengine    火山引擎豆包语音 HTTP（AppID + Access Token + cluster + voice_type，返回 base64 mp3）
 *   按情绪调整 speed / instructions；需要对应接口允许浏览器跨域（CORS）。
 * · 逐句合成结果缓存在 IndexedDB（以 cloud| / voice| 前缀区分引擎），再次播放即时出声。
 * · 与 Unity 端桥接：window.TsukiTTS.{speak,stop,setVolume,setRoleVoice,setEngine,setCloudConfig,...}（见 MoonTTS.jslib）
 */
(function () {
  'use strict';

  var VERSION = '5.1.0';
  var ROLE_KEYS = ['小穗', '悠', '小汐', '旁白'];
  var CLOUD_ROLE_KEYS = ['小穗', '悠', '小汐', '旁白', '*'];
  var CLOUD_PROVIDERS = ['openai', 'azure', 'qwen-tts', 'qwen-realtime', 'volcengine'];
  var CLOUD_PROVIDER_LABELS = {
    openai: 'OpenAI 兼容', azure: 'Azure OpenAI', 'qwen-tts': '阿里云 · Qwen-TTS',
    'qwen-realtime': '阿里云 · Qwen 实时', volcengine: '火山引擎 · 豆包'
  };
  var CLOUD_PROVIDER_SHORT = { openai: 'OpenAI 兼容', azure: 'Azure', 'qwen-tts': 'Qwen-TTS', 'qwen-realtime': 'Qwen 实时', volcengine: '火山豆包' };
  var CLOUD_DEFAULT_VOICES = {
    openai: { '小穗': 'nova', '悠': 'shimmer', '小汐': 'alloy', '旁白': 'alloy', '*': 'nova' },
    azure: { '小穗': 'zh-CN-XiaoyiNeural', '悠': 'zh-CN-XiaoxiaoNeural', '小汐': 'zh-CN-YunxiaNeural', '旁白': 'zh-CN-XiaoxiaoNeural', '*': 'zh-CN-XiaoyiNeural' },
    'qwen-tts': { '小穗': 'Cherry', '悠': 'Serena', '小汐': 'Chelsie', '旁白': 'Cherry', '*': 'Ethan' },
    'qwen-realtime': { '小穗': 'longanqian_v3.1', '悠': 'longanqian_v3.1', '小汐': 'longanqian_v3.1', '旁白': 'longanqian_v3.1', '*': 'longanqian_v3.1' },
    volcengine: { '小穗': 'zh_female_shuangkuaisisi_moon_bigtts', '悠': 'zh_female_vv_moon_bigtts', '小汐': 'zh_female_cancan_mars_bigtts', '旁白': 'zh_female_cancan_mars_bigtts', '*': 'zh_male_M392_conversation_wvae_bigtts' }
  };
  var CLOUD_PRESETS = {
    openai: { url: 'https://api.openai.com/v1', model: 'tts-1', format: 'mp3' },
    azure: { url: 'https://你的资源名.openai.azure.com', model: 'tts', format: 'mp3' },
    'qwen-tts': { url: 'https://dashscope.aliyuncs.com', model: 'qwen3-tts-flash', format: 'wav' },
    'qwen-realtime': { url: 'wss://dashscope.aliyuncs.com/api-ws/v1/realtime', model: 'qwen-audio-3.1-realtime-flash', format: 'wav' },
    volcengine: { url: 'https://openspeech.bytedance.com/api/v1/tts', model: 'volcano_tts', format: 'mp3' }
  };
  var CLOUD_NOTES = {
    openai: 'OpenAI 兼容 POST {接口地址}/audio/speech：OpenAI / 硅基流动（FunAudioLLM/CosyVoice2-0.5B）/ one-api / new-api / 302.AI 等。填接口地址、API Key、模型、输出格式与五位角色 voice；模型名含 gpt-4o 时附带情感 instructions，其余按情绪调 speed。需要接口允许跨域（CORS）。',
    azure: 'Azure OpenAI TTS：接口地址填资源终结点（https://你的资源名.openai.azure.com），「模型」填部署名（deployment，如 tts），实际请求 {终结点}/openai/deployments/{部署名}/audio/speech?api-version=2024-10-21，请求头 api-key。voice 用 Azure 声线名（如 zh-CN-XiaoyiNeural）。',
    'qwen-tts': '阿里云百炼 Qwen-TTS 原生 HTTP：POST {接口地址}/api/v1/services/aigc/multimodal-generation/generation，SSE 流式返回 output.audio.data（base64 PCM 24kHz）并自动合成音频。模型如 qwen3-tts-flash / qwen3-tts-plus / qwen-tts，音色如 Cherry / Serena / Ethan / Chelsie；需百炼按量付费 API Key（sk- 开头），北京 Key 用北京节点、新加坡 Key 用 dashscope-intl。',
    'qwen-realtime': '阿里云百炼 Qwen-Audio-Realtime 使用 WebSocket 协议且需要 Authorization 请求头，浏览器 WebSocket API 无法携带鉴权头（实测 401），因此网页端不能直连；请在 Windows 版「设置 → 云端 API 语音」里使用，或网页端改用「阿里云 · Qwen-TTS（HTTP）」。',
    volcengine: '火山引擎豆包语音合成 HTTP：POST https://openspeech.bytedance.com/api/v1/tts，Authorization: Bearer;<Access Token>，body 携带 appid / cluster（模型填 cluster，默认 volcano_tts）/ voice_type / encoding=mp3，返回 base64 mp3。需在 AppID 栏填火山引擎 AppID；若浏览器被跨域拦截（CORS），请改用 Windows 版。'
  };
  var DEFAULT_CLOUD_VOICES = CLOUD_DEFAULT_VOICES.openai;
  var DEFAULT_VOICES = {
    '小穗': 'zh-CN-XiaoyiNeural',
    '悠': 'zh-CN-XiaoxiaoNeural',
    '小汐': 'zh-CN-YunxiaNeural',
    '旁白': 'zh-CN-XiaoxiaoNeural',
    '*': 'zh-CN-XiaoyiNeural'
  };
  // 旧版（CosyVoice3）声线 id / 短名 → edge-tts 默认声线，兼容旧存档
  var LEGACY_VOICES = {
    hydro_083: 'zh-CN-XiaoyiNeural', hydro_022: 'zh-CN-XiaoxiaoNeural', paimon: 'zh-CN-YunxiaNeural',
    barbara: 'zh-CN-XiaoyiNeural', columbia: 'zh-CN-XiaoxiaoNeural'
  };
  var STORE_KEY = 'tsuki_tts_settings_v5';
  var OLD_STORE_KEYS = ['tsuki_tts_settings_v4', 'tsuki_tts_settings_v3', 'tsuki_tts_settings_v2', 'tsuki_tts_settings_v1'];
  var IDB_NAME = 'tsuki_edge_tts_v1', IDB_STORE = 'clips';
  var EMO_PROSODY = {
    happy: { rate: 6, pitch: 10 }, gentle: { rate: -4, pitch: -2 }, shy: { rate: -6, pitch: 6 },
    sad: { rate: -8, pitch: -10 }, surprise: { rate: 5, pitch: 14 }, angry: { rate: 4, pitch: 5 }, neutral: { rate: 0, pitch: 0 }
  };
  var CLOUD_EMO_INSTR = {
    happy: '请用轻快、开心、带笑意的语气朗读，富有感情。', gentle: '请用温柔、柔和的语气朗读，富有感情。',
    shy: '请用害羞、轻声、有点不好意思的语气朗读。', sad: '请用低落、难过的语气朗读。',
    surprise: '请用惊讶、语气上扬的方式朗读。', angry: '请用有点生气、语气偏重的口吻朗读。',
    neutral: '请用自然、平静、富有感情的语气朗读。'
  };
  var SCRIPT_URL = (document.currentScript && document.currentScript.src) || (location.href);
  var BASE = SCRIPT_URL.replace(/[^\/]*$/, '');
  var IS_EDGE = /Edg\//.test(navigator.userAgent || '');

  // ------------------------------------------------------------------ 运行状态
  var settings = defaultSettings();
  var voices = [];            // edge_voices.json 的全部声线
  var voiceMap = {};
  var edgeInst = null, edgeLoadPromise = null;
  var edgeBroken = false, cloudLastError = '', lastError = '';
  var audioCtx = null, masterGain = null;
  var activeSources = [];
  var playCursor = 0;
  var speakEpoch = 0;
  var abortCtrl = null;
  var speaking = false, synthesizing = false;
  var currentInfo = '';
  var memCache = new Map();
  var idbPromise = null;
  var ui = null;
  var initDone = false;

  function defaultCloud() {
    return {
      provider: 'openai', url: 'https://api.openai.com/v1', key: '', appId: '', model: 'tts-1', format: 'mp3',
      voices: { '小穗': DEFAULT_CLOUD_VOICES['小穗'], '悠': DEFAULT_CLOUD_VOICES['悠'], '小汐': DEFAULT_CLOUD_VOICES['小汐'], '旁白': DEFAULT_CLOUD_VOICES['旁白'], '*': DEFAULT_CLOUD_VOICES['*'] }
    };
  }

  function defaultSettings() {
    return {
      enabled: true, readNarration: true, speed: 1.0, volume: 0.85, engine: 'edge',
      voices: { '小穗': DEFAULT_VOICES['小穗'], '悠': DEFAULT_VOICES['悠'], '小汐': DEFAULT_VOICES['小汐'], '旁白': DEFAULT_VOICES['旁白'], '*': DEFAULT_VOICES['*'] },
      cloud: defaultCloud()
    };
  }

  function loadSettings() {
    var s = defaultSettings();
    var raw = null;
    try { raw = localStorage.getItem(STORE_KEY); } catch (e) { }
    if (!raw) {
      for (var i = 0; i < OLD_STORE_KEYS.length && !raw; i++) {
        try { raw = localStorage.getItem(OLD_STORE_KEYS[i]); } catch (e) { }
      }
    }
    if (raw) {
      try {
        var o = JSON.parse(raw);
        if (typeof o.enabled === 'boolean') s.enabled = o.enabled;
        if (typeof o.readNarration === 'boolean') s.readNarration = o.readNarration;
        if (typeof o.speed === 'number' && isFinite(o.speed)) s.speed = Math.max(0.6, Math.min(1.5, o.speed));
        if (typeof o.volume === 'number' && isFinite(o.volume)) s.volume = Math.max(0, Math.min(1, o.volume));
        if (o.engine === 'cloud' || o.engine === 'edge') s.engine = o.engine;
        if (o.voices && typeof o.voices === 'object') {
          Object.keys(s.voices).forEach(function (k) {
            var v = o.voices[k];
            if (typeof v === 'string' && v) s.voices[k] = LEGACY_VOICES[v] || v;
          });
        }
        if (o.cloud && typeof o.cloud === 'object') {
          var c = o.cloud;
          if (typeof c.provider === 'string' && CLOUD_PROVIDERS.indexOf(c.provider.trim().toLowerCase()) >= 0) s.cloud.provider = c.provider.trim().toLowerCase();
          if (typeof c.url === 'string') s.cloud.url = c.url;
          if (typeof c.key === 'string') s.cloud.key = c.key;
          if (typeof c.appId === 'string') s.cloud.appId = c.appId;
          if (typeof c.model === 'string') s.cloud.model = c.model;
          if (c.format === 'wav' || c.format === 'mp3') s.cloud.format = c.format;
          if (c.voices && typeof c.voices === 'object') {
            CLOUD_ROLE_KEYS.forEach(function (k) { if (typeof c.voices[k] === 'string') s.cloud.voices[k] = c.voices[k]; });
          }
          // 旧版 v4 存档没有 provider 字段：按 openai 兼容处理（声线 / 地址保持原样）
        }
      } catch (e) { }
    }
    settings = s;
  }

  function saveSettings() {
    try { localStorage.setItem(STORE_KEY, JSON.stringify(settings)); } catch (e) { }
  }

  function saveSettingsDebounced() {
    clearTimeout(saveSettingsDebounced._t);
    saveSettingsDebounced._t = setTimeout(saveSettings, 300);
  }

  // ------------------------------------------------------------------ 小工具
  function activeEngine() { return settings.engine === 'cloud' ? 'cloud' : (settings.engine === 'cosy' ? 'cosy' : 'edge'); }
  function roleKeyOf(who) {
    if (!who || who === '旁白') return '旁白';
    if (who === '小穗' || who === '悠' || who === '小汐') return who;
    return '*';
  }
  function normalizeVoiceId(id) {
    if (!id) return null;
    var k = LEGACY_VOICES[id] || id;
    if (!voices.length) return (k.indexOf('Neural') > 0 || k.indexOf('-') > 0) ? k : null;
    return voiceMap[k] ? k : null;
  }
  function voiceOf(who) {
    var rk = roleKeyOf(who);
    var v = normalizeVoiceId(settings.voices[rk]) || DEFAULT_VOICES[rk] || DEFAULT_VOICES['小穗'];
    return v;
  }
  function voiceLabel(id) {
    var v = voiceMap[id];
    return v ? v.label : id;
  }
  function normProvider(p) {
    p = String(p || '').trim().toLowerCase();
    return CLOUD_PROVIDERS.indexOf(p) >= 0 ? p : 'openai';
  }
  function cloudProvider() { return normProvider(settings.cloud.provider); }
  function cloudVoiceOf(who) {
    var rk = roleKeyOf(who), p = cloudProvider();
    var defs = CLOUD_DEFAULT_VOICES[p] || CLOUD_DEFAULT_VOICES.openai;
    var v = settings.cloud.voices[rk];
    return (v && String(v).trim()) || defs[rk] || defs['*'] || 'nova';
  }
  function cloudEndpoint(base) {
    var b = String(base || '').trim().replace(/\/+$/, '');
    if (!b) return '';
    var low = b.toLowerCase();
    if (/\/audio\/speech$/.test(low)) return b;
    if (low.indexOf('/v1') >= 0) return b + '/audio/speech';
    return b + '/v1/audio/speech';
  }
  function azureEndpoint(base, deployment) {
    var b = String(base || '').trim().replace(/\/+$/, '');
    if (!b) return '';
    var low = b.toLowerCase();
    if (low.indexOf('/audio/speech') >= 0) return low.indexOf('api-version') >= 0 ? b : (b + (b.indexOf('?') >= 0 ? '&' : '?') + 'api-version=2024-10-21');
    var dep = String(deployment || '').trim();
    return b + '/openai/deployments/' + encodeURIComponent(dep) + '/audio/speech?api-version=2024-10-21';
  }
  function qwenTtsEndpoint(base) {
    var b = String(base || '').trim().replace(/\/+$/, '') || 'https://dashscope.aliyuncs.com';
    var low = b.toLowerCase();
    if (/\/multimodal-generation\/generation$/.test(low)) return b;
    if (/\/api\/v1$/.test(low)) return b + '/services/aigc/multimodal-generation/generation';
    return b + '/api/v1/services/aigc/multimodal-generation/generation';
  }
  function qwenRealtimeUrl(base, model) {
    var b = String(base || '').trim();
    if (!b) b = 'wss://dashscope.aliyuncs.com/api-ws/v1/realtime';
    var low = b.toLowerCase();
    if (low.indexOf('https://') === 0) b = 'wss://' + b.slice(8);
    else if (low.indexOf('http://') === 0) b = 'ws://' + b.slice(7);
    var q = b.indexOf('?'); if (q >= 0) b = b.slice(0, q);
    b = b.replace(/\/+$/, '');
    if (!/\/realtime$/i.test(b)) b += '/api-ws/v1/realtime';
    var m = String(model || '').trim();
    return b + (m ? '?model=' + encodeURIComponent(m) : '');
  }
  function volcEndpoint(base) {
    var b = String(base || '').trim().replace(/\/+$/, '');
    if (!b) b = 'https://openspeech.bytedance.com/api/v1/tts';
    var low = b.toLowerCase();
    if (/\/api\/v1\/tts$/.test(low)) return b;
    if (/\/api\/v1$/.test(low)) return b + '/tts';
    return b + '/api/v1/tts';
  }
  function cloudFullEndpoint() {
    var p = cloudProvider(), b = String(settings.cloud.url || '').trim(), m = String(settings.cloud.model || '').trim();
    if (p === 'azure') return azureEndpoint(b, m);
    if (p === 'qwen-tts') return qwenTtsEndpoint(b);
    if (p === 'qwen-realtime') return b ? qwenRealtimeUrl(b, m) : '';
    if (p === 'volcengine') return volcEndpoint(b);
    return cloudEndpoint(b);
  }
  // 返回空串 = 配置完整；否则返回缺失/不可用原因（qwen-realtime 在网页端不可用也会在此说明）
  function cloudProblem() {
    var p = cloudProvider();
    var url = String(settings.cloud.url || '').trim(), model = String(settings.cloud.model || '').trim();
    var key = String(settings.cloud.key || '').trim(), appId = String(settings.cloud.appId || '').trim();
    if (!url) return '未填写接口地址';
    if (!model) return '未填写模型';
    if (p === 'azure' && !key) return '未填写 Azure API Key';
    if ((p === 'qwen-tts' || p === 'qwen-realtime') && !key) return '未填写百炼 API Key';
    if (p === 'volcengine') {
      if (!key) return '未填写火山引擎 Access Token';
      if (!appId) return '未填写火山引擎 AppID';
    }
    if (p === 'qwen-realtime') return 'Qwen 实时语音使用 WebSocket，需要 Authorization 请求头，浏览器无法携带（实测 401），仅 Windows 版可用；网页端请改用「阿里云 · Qwen-TTS（HTTP）」或 OpenAI 兼容接口';
    return '';
  }
  function cloudReady() { return !cloudProblem(); }
  function providerPlaceholders(p) {
    if (p === 'azure') return { url: 'https://你的资源名.openai.azure.com', model: '部署名，如 tts / gpt-4o-mini-tts', key: 'Azure api-key' };
    if (p === 'qwen-tts') return { url: 'https://dashscope.aliyuncs.com（新加坡：https://dashscope-intl.aliyuncs.com）', model: 'qwen3-tts-flash / qwen3-tts-plus / qwen-tts', key: '百炼按量付费 Key（sk-…）' };
    if (p === 'qwen-realtime') return { url: 'wss://dashscope.aliyuncs.com/api-ws/v1/realtime', model: 'qwen-audio-3.1-realtime-flash', key: '百炼 Key（sk-… / sk-ws-…）' };
    if (p === 'volcengine') return { url: 'https://openspeech.bytedance.com/api/v1/tts', model: '集群 cluster：volcano_tts', key: 'Access Token' };
    return { url: 'https://api.openai.com/v1', model: 'tts-1 / gpt-4o-mini-tts', key: 'sk-…（本地网关可留空）' };
  }
  // 切换服务商并套用该家推荐的 接口地址 / 模型 / 格式 / 五条默认声线（保留已填 Key 与 AppID；与 Unity 端一致）
  function applyCloudProviderPreset(p) {
    p = normProvider(p);
    var pre = CLOUD_PRESETS[p], defs = CLOUD_DEFAULT_VOICES[p];
    settings.cloud.provider = p;
    settings.cloud.url = pre.url;
    settings.cloud.model = pre.model;
    settings.cloud.format = pre.format;
    CLOUD_ROLE_KEYS.forEach(function (k) { settings.cloud.voices[k] = defs[k]; });
    settings.engine = 'cloud';
    cloudLastError = '';
    saveSettings();
    refreshUI();
    log('云端服务商切换为 ' + p + ' → ' + pre.url + ' | ' + pre.model);
  }
  var cosyReady = null;
  var cosyTimer = null;
  function ensureCosy() {
    if (window.TsukiCosy) return Promise.resolve(window.TsukiCosy);
    if (cosyReady) return cosyReady;
    cosyReady = new Promise(function (resolve, reject) {
      var sc = document.createElement('script');
      sc.src = BASE + 'cosy-main.js';
      sc.onload = function () { resolve(window.TsukiCosy); };
      sc.onerror = function () { reject(new Error('CosyVoice3 模块加载失败')); };
      document.head.appendChild(sc);
    });
    return cosyReady;
  }
  function startCosyProgress() {
    if (cosyTimer) return;
    cosyTimer = setInterval(function () {
      var lg = window.TsukiCosy;
      if (!lg) { clearInterval(cosyTimer); cosyTimer = null; return; }
      var st = lg.state || (lg.state && lg.state());
      if (!st) return;
      if (st.modelState === 'loading') {
        var pct = Math.round((st.progressRatio || 0) * 100);
        showToast('CosyVoice3 模型加载中 ' + pct + '%　' + (st.progressStage || ''), 1200);
      } else { clearInterval(cosyTimer); cosyTimer = null; }
    }, 600);
  }
  function loadCosyModel() {
    ensureCosy().then(function (lg) {
      lg.loadModel(false);
      startCosyProgress();
      showToast('开始按需拉取 CosyVoice3 模型（约 1.1GB，缓存到浏览器后自动复用）', 6000);
    }).catch(function (e) { showToast('CosyVoice3 加载失败：' + e.message, 5000); });
  }
  function showToast(msg, ms) {
    try {
      var el = document.getElementById('web-toast');
      if (!el) { el = document.createElement('div'); el.id = 'web-toast'; document.body.appendChild(el); }
      el.textContent = msg; el.style.display = 'block';
      clearTimeout(showToast._t);
      showToast._t = setTimeout(function () { el.style.display = 'none'; }, ms || 3600);
    } catch (e) { }
  }
  function log() {
    try { if (window.console && console.log) console.log.apply(console, ['[TsukiTTS]'].concat([].slice.call(arguments))); } catch (e) { }
  }

  // 情绪推断（与 Unity VoicePlayer.InferEmotion 的规则保持一致；edge-tts 用 rate/pitch，云端 API 用 speed/instructions）
  function inferEmotion(who, rawEmo, text) {
    var e = String(rawEmo || '').trim().toLowerCase();
    if (e === 'smile' || e === 'happy') return 'happy';
    if (e === 'shy') return 'shy';
    if (e === 'sad') return 'sad';
    if (e === 'surprise') return 'surprise';
    if (e === 'angry') return 'angry';
    if (e === 'blink' || e === 'gentle') return 'gentle';
    if (e === 'neutral') return 'neutral';
    var t = String(text || '');
    if (/笨蛋|混蛋|讨厌死了|烦死|闭嘴|可恶|气死|过分|太过分|不许|不准|哼[！!]/.test(t)) return 'angry';
    if (/呜|呜呜|对不起|抱歉|难过|想哭|寂寞|舍不得|不要走|别走|永别|眼泪|哭了|伤心|孤单|再也见不到|离开我/.test(t)) return 'sad';
    if (/？！|\?!|诶[？?]|欸[？?]|咦[？?]|哎[？?]|真的吗|怎么会|不会吧|竟然|居然|骗人|骗人的吧|怎么会这样/.test(t)) return 'surprise';
    if (/才不是|才没有|别说了|不许看|不准看|好害羞|好难为情|脸红|（脸红|人家才|别、别/.test(t)) return 'shy';
    if (/哈哈|嘿嘿|嘻嘻|太好了|好开心|开心|高兴|太棒|真棒|干杯|万岁|呀呼|好耶/.test(t)) return 'happy';
    if (/[！!]/.test(t) && /(吧|呀|哦|啦|呢|嘛|啊|哟|咯)[！!]+[」”"』）)]*$/.test(t)) return 'happy';
    if (!who || who === '旁白') return 'gentle';
    if (/谢谢|拜托|请问|辛苦了|加油|没关系|慢点|小心|保重|晚安|早上好|早安/.test(t)) return 'gentle';
    return 'neutral';
  }

  function prosodyFor(emoKey) {
    var e = EMO_PROSODY[emoKey] || EMO_PROSODY.neutral;
    var speedPct = Math.round((settings.speed - 1) * 100);
    var rate = Math.max(-50, Math.min(100, e.rate + speedPct));
    return { rate: (rate >= 0 ? '+' : '') + rate + '%', pitch: (e.pitch >= 0 ? '+' : '') + e.pitch + 'Hz' };
  }

  // 长句按标点切分（每段 10~64 字）后逐段合成，首段更快出声
  function splitForSpeech(text) {
    var t = String(text || '').replace(/\r/g, '').trim();
    if (!t) return [];
    if (t.length <= 64) return [t];
    var parts = t.match(/[^。！？!?…；;，,、\n]+[。！？!?…；;，,、\n]*/g) || [t];
    var out = [], buf = '';
    for (var i = 0; i < parts.length; i++) {
      var p = parts[i];
      if ((buf + p).length > 64 && buf.length >= 10) { out.push(buf); buf = p; }
      else buf += p;
      while (buf.length > 64) { out.push(buf.slice(0, 64)); buf = buf.slice(64); }
    }
    if (buf.trim()) out.push(buf);
    return out.map(function (x) { return x.trim(); }).filter(function (x) { return x.length > 0; });
  }

  // ------------------------------------------------------------------ IndexedDB 语音缓存
  function idbOpen() {
    if (!idbPromise) {
      idbPromise = new Promise(function (resolve, reject) {
        try {
          var req = indexedDB.open(IDB_NAME, 1);
          req.onupgradeneeded = function () { try { req.result.createObjectStore(IDB_STORE); } catch (e) { } };
          req.onsuccess = function () { resolve(req.result); };
          req.onerror = function () { reject(req.error); };
        } catch (e) { reject(e); }
      }).catch(function () { return null; });
    }
    return idbPromise;
  }
  function idbGet(key) {
    return idbOpen().then(function (db) {
      if (!db) return null;
      return new Promise(function (resolve) {
        try {
          var tx = db.transaction(IDB_STORE, 'readonly');
          var rq = tx.objectStore(IDB_STORE).get(key);
          rq.onsuccess = function () { resolve(rq.result || null); };
          rq.onerror = function () { resolve(null); };
        } catch (e) { resolve(null); }
      });
    }).catch(function () { return null; });
  }
  function idbPut(key, buf) {
    return idbOpen().then(function (db) {
      if (!db) return;
      try {
        var tx = db.transaction(IDB_STORE, 'readwrite');
        tx.objectStore(IDB_STORE).put(buf, key);
      } catch (e) { }
    }).catch(function () { });
  }
  function idbClear() {
    return idbOpen().then(function (db) {
      if (!db) return;
      return new Promise(function (resolve) {
        try {
          var tx = db.transaction(IDB_STORE, 'readwrite');
          tx.objectStore(IDB_STORE).clear();
          tx.oncomplete = resolve; tx.onerror = resolve; tx.onabort = resolve;
        } catch (e) { resolve(); }
      });
    }).catch(function () { });
  }

  // ------------------------------------------------------------------ AudioContext
  function ensureCtx() {
    if (!audioCtx) {
      var AC = window.AudioContext || window.webkitAudioContext;
      audioCtx = new AC();
      masterGain = audioCtx.createGain();
      masterGain.gain.value = settings.volume;
      masterGain.connect(audioCtx.destination);
    }
    return audioCtx;
  }
  function unlockAudio() {
    try { var c = ensureCtx(); if (c.state === 'suspended') c.resume(); } catch (e) { }
  }
  ['pointerdown', 'keydown', 'touchstart'].forEach(function (ev) {
    window.addEventListener(ev, unlockAudio, { passive: true });
  });

  // ------------------------------------------------------------------ edge-tts 模块与合成
  function ensureEdge() {
    if (edgeInst) return Promise.resolve(edgeInst);
    if (!edgeLoadPromise) {
      edgeLoadPromise = import(BASE + 'edge/edge-tts.esm.min.js').then(function (mod) {
        var C = mod.EdgeTTS || (mod.default && mod.default.EdgeTTS);
        if (!C) throw new Error('edge-tts 模块缺少 EdgeTTS 导出');
        edgeInst = new C();
        log('edge-tts 浏览器模块已加载');
        return edgeInst;
      }).catch(function (e) {
        edgeLoadPromise = null;
        throw e;
      });
    }
    return edgeLoadPromise;
  }

  function synthChunk(chunk, voice, pr, signal) {
    var key = voice + '|' + pr.rate + '|' + pr.pitch + '|' + chunk;
    if (memCache.has(key)) return Promise.resolve(memCache.get(key));
    return idbGet(key).then(function (cached) {
      if (cached && cached.byteLength > 512) { memCache.set(key, cached); return cached; }
      return ensureEdge().then(function (inst) {
        return inst.generate(chunk, voice, { rate: pr.rate, pitch: pr.pitch, volume: 0, timeout: 20000, signal: signal });
      }).then(function (res) {
        var data = (res && res.audio) ? res.audio : (instGetAudioData());
        if (!data || data.length < 512) throw new Error('NO_AUDIO');
        var buf = data.buffer.slice(data.byteOffset, data.byteOffset + data.byteLength);
        if (memCache.size > 400) { var k0 = memCache.keys().next().value; memCache.delete(k0); }
        memCache.set(key, buf);
        idbPut(key, buf);
        return buf;
      });
    });
  }
  function instGetAudioData() {
    try { return edgeInst && edgeInst.getAudioData ? edgeInst.getAudioData() : null; } catch (e) { return null; }
  }

  // ------------------------------------------------------------------ 云端 API 合成（V5.1.0：五家服务商）
  function b64ToBytes(b64) {
    var bin = atob(String(b64 || '').replace(/\s+/g, ''));
    var out = new Uint8Array(bin.length);
    for (var i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
    return out;
  }
  function concatBytes(list) {
    var n = 0, i;
    for (i = 0; i < list.length; i++) n += list[i].length;
    var out = new Uint8Array(n), off = 0;
    for (i = 0; i < list.length; i++) { out.set(list[i], off); off += list[i].length; }
    return out;
  }
  function wrapPcmWav(pcm, sampleRate) {
    var sr = sampleRate || 24000, len = pcm.length;
    var buf = new ArrayBuffer(44 + len), dv = new DataView(buf), u8 = new Uint8Array(buf);
    function ws(off, s) { for (var i = 0; i < s.length; i++) u8[off + i] = s.charCodeAt(i); }
    ws(0, 'RIFF'); dv.setUint32(4, 36 + len, true); ws(8, 'WAVE'); ws(12, 'fmt ');
    dv.setUint32(16, 16, true); dv.setUint16(20, 1, true); dv.setUint16(22, 1, true);
    dv.setUint32(24, sr, true); dv.setUint32(28, sr * 2, true); dv.setUint16(32, 2, true); dv.setUint16(34, 16, true);
    ws(36, 'data'); dv.setUint32(40, len, true); u8.set(pcm, 44);
    return buf;
  }
  function sliceBuf(bytes) { return bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset + bytes.byteLength); }
  // 识别 WAV / MP3 / FLAC 容器则原样返回；否则按 24kHz 单声道 16bit PCM 包成 WAV
  function audioBytesToBuffer(bytes) {
    if (bytes.length > 4 && bytes[0] === 0x52 && bytes[1] === 0x49 && bytes[2] === 0x46 && bytes[3] === 0x46) return sliceBuf(bytes);
    if (bytes.length > 3 && bytes[0] === 0x49 && bytes[1] === 0x44 && bytes[2] === 0x33) return sliceBuf(bytes);
    if (bytes.length > 2 && bytes[0] === 0xFF && (bytes[1] & 0xE0) === 0xE0) return sliceBuf(bytes);
    if (bytes.length > 4 && bytes[0] === 0x66 && bytes[1] === 0x4C && bytes[2] === 0x61 && bytes[3] === 0x43) return sliceBuf(bytes);
    return wrapPcmWav(bytes, 24000);
  }
  function cloudSpeedFor(emoKey) {
    var er = (EMO_PROSODY[emoKey] || EMO_PROSODY.neutral).rate || 0;
    return Math.max(0.25, Math.min(4, Math.round((settings.speed || 1) * (1 + er / 100) * 100) / 100));
  }
  function makeReqId() {
    try { if (window.crypto && crypto.randomUUID) return crypto.randomUUID(); } catch (e) { }
    return 'req-' + Date.now() + '-' + Math.floor(Math.random() * 1e9);
  }
  function cloudErrText(r, t) {
    var msg = String(t || '').replace(/\s+/g, ' ').slice(0, 220);
    try {
      var j = JSON.parse(t);
      if (j) {
        if (j.error && j.error.message) msg = j.error.message;
        else if (j.message) msg = j.message + (j.code ? ' (' + j.code + ')' : '');
      }
    } catch (e) { }
    return 'HTTP ' + r.status + ' ' + msg;
  }
  function postJson(url, headers, body, signal) {
    return fetch(url, { method: 'POST', headers: headers, body: JSON.stringify(body), signal: signal });
  }
  // ① OpenAI 兼容 /audio/speech
  function synthCloudOpenAI(url, chunk, voice, model, fmt, speed, instr, key, signal) {
    var headers = { 'Content-Type': 'application/json', 'Accept': '*/*' };
    if (key) headers['Authorization'] = 'Bearer ' + key;
    var body = { model: model, input: chunk, voice: voice, response_format: fmt, speed: speed };
    if (instr && /gpt-4o/i.test(model)) body.instructions = instr;
    log('cloud-req [openai] ' + model + '|' + voice + '|' + fmt + '|speed=' + speed + ' len=' + chunk.length + (body.instructions ? ' +instructions' : ''));
    return postJson(url, headers, body, signal).then(function (r) {
      if (!r.ok) return r.text().then(function (t) { throw new Error(cloudErrText(r, t)); });
      return r.arrayBuffer();
    });
  }
  // ② Azure OpenAI TTS（api-key 头，body 不带 model）
  function synthCloudAzure(url, chunk, voice, model, fmt, speed, instr, key, signal) {
    var headers = { 'Content-Type': 'application/json', 'Accept': '*/*', 'api-key': key };
    var body = { input: chunk, voice: voice, response_format: fmt, speed: speed };
    if (instr && /gpt-4o/i.test(model)) body.instructions = instr;
    log('cloud-req [azure] ' + model + '|' + voice + '|' + fmt + '|speed=' + speed + ' len=' + chunk.length);
    return postJson(url, headers, body, signal).then(function (r) {
      if (!r.ok) return r.text().then(function (t) { throw new Error(cloudErrText(r, t)); });
      return r.arrayBuffer();
    });
  }
  // ③ 阿里云百炼 Qwen-TTS（原生 HTTP + SSE 流式）
  function parseQwenJson(t, signal) {
    var j = null;
    try { j = JSON.parse(t); } catch (e) { throw new Error('qwen-tts 返回非 JSON：' + String(t || '').slice(0, 120)); }
    if (j && j.code) throw new Error('qwen-tts ' + j.code + ': ' + (j.message || ''));
    var au = (j && j.output && j.output.audio) || {};
    if (au.data) return Promise.resolve(audioBytesToBuffer(b64ToBytes(au.data)));
    if (au.url) return fetch(au.url, { signal: signal }).then(function (r2) {
      if (!r2.ok) throw new Error('下载 qwen-tts 音频失败 HTTP ' + r2.status);
      return r2.arrayBuffer();
    }).catch(function (e) {
      if (e && e.name === 'AbortError') throw e;
      throw new Error('qwen-tts 返回音频 URL 但浏览器跨域读取失败（' + (e && e.message ? e.message : e) + '）；可改用 Windows 版或允许跨域的网关');
    });
    throw new Error('qwen-tts 未返回音频：' + ((j && j.message) || 'empty audio'));
  }
  function readSseQwen(r, signal) {
    var reader = r.body.getReader();
    var dec = new TextDecoder('utf-8');
    var bufText = '', parts = [], lastUrl = '', lastErr = '', chunks = 0;
    function handleLine(line) {
      line = line.trim();
      if (!line || line.indexOf('data:') !== 0) return;
      var payload = line.slice(5).trim();
      if (!payload || payload === '[DONE]') return;
      var j; try { j = JSON.parse(payload); } catch (e) { return; }
      if (j && j.code && j.code !== 200) { lastErr = j.code + ': ' + (j.message || ''); return; }
      var au = (j && j.output && j.output.audio) || {};
      if (au.data) { parts.push(b64ToBytes(au.data)); chunks++; }
      if (au.url) lastUrl = au.url;
    }
    function finish() {
      if (parts.length) {
        var all = concatBytes(parts);
        log('qwen-tts sse chunks=' + chunks + ' pcm=' + all.length + 'B');
        return wrapPcmWav(all, 24000);
      }
      if (lastErr) throw new Error('qwen-tts ' + lastErr);
      if (lastUrl) {
        return fetch(lastUrl, { signal: signal }).then(function (r2) {
          if (!r2.ok) throw new Error('下载 qwen-tts 音频失败 HTTP ' + r2.status);
          return r2.arrayBuffer();
        }).catch(function (e) {
          if (e && e.name === 'AbortError') throw e;
          throw new Error('qwen-tts 流式响应无内嵌音频且音频 URL 跨域读取失败（' + (e && e.message ? e.message : e) + '）');
        });
      }
      throw new Error('qwen-tts 流式响应未包含音频数据');
    }
    function pump() {
      return reader.read().then(function (res) {
        if (res.done) {
          bufText += dec.decode();
          String(bufText).split(/\r?\n/).forEach(handleLine);
          return finish();
        }
        bufText += dec.decode(res.value, { stream: true });
        var lines = bufText.split(/\r?\n/);
        bufText = lines.pop();
        lines.forEach(handleLine);
        return pump();
      });
    }
    return pump();
  }
  function synthCloudQwenTts(url, chunk, voice, model, key, signal) {
    var headers = { 'Content-Type': 'application/json', 'Accept': 'text/event-stream, application/json', 'X-DashScope-SSE': 'enable', 'Authorization': 'Bearer ' + key };
    var body = { model: model, input: { text: chunk, voice: voice, language_type: 'Chinese' } };
    log('cloud-req [qwen-tts] ' + model + '|' + voice + ' len=' + chunk.length + ' sse');
    return postJson(url, headers, body, signal).then(function (r) {
      if (!r.ok) return r.text().then(function (t) { throw new Error(cloudErrText(r, t)); });
      var ct = String(r.headers.get('Content-Type') || '').toLowerCase();
      if (ct.indexOf('text/event-stream') >= 0) return readSseQwen(r, signal);
      return r.text().then(function (t) { return parseQwenJson(t, signal); });
    });
  }
  // ④ 火山引擎豆包语音（HTTP v1，JSON 返回 base64 mp3）
  function synthCloudVolc(url, chunk, voice, model, key, appId, speed, signal) {
    var headers = { 'Content-Type': 'application/json', 'Accept': '*/*', 'Authorization': 'Bearer;' + key };
    var sp = Math.max(0.1, Math.min(2, Math.round(speed * 100) / 100));
    var body = {
      app: { appid: appId, token: key, cluster: model || 'volcano_tts' },
      user: { uid: 'tsukikage-web' },
      audio: { voice_type: voice, encoding: 'mp3', speed_ratio: sp },
      request: { reqid: makeReqId(), text: chunk, operation: 'query' }
    };
    log('cloud-req [volcengine] ' + model + '|' + voice + '|speed=' + sp + ' len=' + chunk.length);
    return postJson(url, headers, body, signal).then(function (r) {
      if (!r.ok) return r.text().then(function (t) { throw new Error(cloudErrText(r, t)); });
      return r.text().then(function (t) {
        var j; try { j = JSON.parse(t); } catch (e) { throw new Error('volcengine 返回非 JSON：' + String(t || '').slice(0, 120)); }
        if (j.code !== 3000) throw new Error('volcengine code=' + j.code + ' ' + (j.message || ''));
        if (!j.data) throw new Error('volcengine 返回空音频');
        return sliceBuf(b64ToBytes(j.data));
      });
    });
  }
  function synthCloud(chunk, voice, emoKey, signal) {
    var p = cloudProvider();
    var problem = cloudProblem();
    if (problem) return Promise.reject(new Error(problem));
    var url = cloudFullEndpoint();
    var model = String(settings.cloud.model || '').trim();
    var fmt = settings.cloud.format === 'wav' ? 'wav' : 'mp3';
    var speed = cloudSpeedFor(emoKey);
    var instr = CLOUD_EMO_INSTR[emoKey] || CLOUD_EMO_INSTR.neutral;
    var key = String(settings.cloud.key || '').trim();
    var appId = String(settings.cloud.appId || '').trim();
    var cacheKey = 'cloud|' + p + '|' + url + '|' + model + '|' + fmt + '|' + voice + '|' + speed + '|' + instr + '|' + appId + '|' + chunk;
    if (memCache.has(cacheKey)) return Promise.resolve(memCache.get(cacheKey));
    return idbGet(cacheKey).then(function (cached) {
      if (cached && cached.byteLength > 512) { memCache.set(cacheKey, cached); return cached; }
      var job;
      if (p === 'azure') job = synthCloudAzure(url, chunk, voice, model, fmt, speed, instr, key, signal);
      else if (p === 'qwen-tts') job = synthCloudQwenTts(url, chunk, voice, model, key, signal);
      else if (p === 'volcengine') job = synthCloudVolc(url, chunk, voice, model, key, appId, speed, signal);
      else job = synthCloudOpenAI(url, chunk, voice, model, fmt, speed, instr, key, signal);
      return job.then(function (buf) {
        if (!buf || buf.byteLength < 512) throw new Error('云端返回的音频为空或过短');
        if (memCache.size > 400) { var k0 = memCache.keys().next().value; memCache.delete(k0); }
        memCache.set(cacheKey, buf);
        idbPut(cacheKey, buf);
        log('cloud-ok [' + p + '] ' + model + '|' + voice + ' ' + buf.byteLength + 'B');
        return buf;
      });
    });
  }

  // ------------------------------------------------------------------ 播放
  function stopSources() {
    for (var i = 0; i < activeSources.length; i++) { try { activeSources[i].stop(); } catch (e) { } }
    activeSources = [];
    playCursor = 0;
  }

  function interrupt() {
    speakEpoch++;
    if (abortCtrl) { try { abortCtrl.abort(); } catch (e) { } abortCtrl = null; }
    stopSources();
    try { if (window.speechSynthesis) window.speechSynthesis.cancel(); } catch (e) { }
    speaking = false; synthesizing = false;
    refreshLive();
  }

  function scheduleMp3(buf, epoch) {
    var ctx = ensureCtx();
    var resumeP = (ctx.state === 'suspended') ? ctx.resume().catch(function () { }) : Promise.resolve();
    return resumeP.then(function () {
      return new Promise(function (resolve, reject) {
        var copy = buf.slice(0);
        ctx.decodeAudioData(copy, resolve, reject);
      });
    }).then(function (ab) {
      if (epoch !== speakEpoch) return;
      var src = ctx.createBufferSource();
      src.buffer = ab;
      src.connect(masterGain);
      var start = Math.max(ctx.currentTime + 0.03, playCursor || 0);
      playCursor = start + ab.duration;
      src.onended = function () {
        var idx = activeSources.indexOf(src);
        if (idx >= 0) activeSources.splice(idx, 1);
        if (epoch === speakEpoch && activeSources.length === 0 && !synthesizing) {
          speaking = false; refreshLive();
        }
      };
      activeSources.push(src);
      src.start(start);
    });
  }

  // 浏览器自带朗读兜底（非 Edge 浏览器 / 断网 / 合成失败 / 云端 API 失败）
  function pickSynthVoice(voiceId) {
    if (!window.speechSynthesis) return null;
    var list = [];
    try { list = window.speechSynthesis.getVoices() || []; } catch (e) { }
    var zh = list.filter(function (v) { return /^zh/i.test(v.lang || ''); });
    if (!zh.length) zh = list;
    if (!zh.length) return null;
    var name = String(voiceId || '');
    var wantFemale = !/Yun|Xiaobei|WanLung|Yunjian|Yunyang|Yunxi|YunJhe/.test(name);
    var pick = zh.filter(function (v) { return wantFemale ? /xiaoxiao|huihui|yaoyao|female|女/i.test(v.name) : /kangkang|yunxi|yunyang|male|男/i.test(v.name); });
    return pick[0] || zh[0];
  }
  function speakFallback(text, voiceId, emoKey, epoch) {
    if (!window.speechSynthesis) { speaking = false; refreshLive(); return; }
    try { window.speechSynthesis.cancel(); } catch (e) { }
    var u = new SpeechSynthesisUtterance(text);
    var v = pickSynthVoice(voiceId);
    if (v) { u.voice = v; u.lang = v.lang || 'zh-CN'; }
    var emo = EMO_PROSODY[emoKey] || EMO_PROSODY.neutral;
    var name = String(voiceId || '');
    var basePitch = /Xiaoyi/.test(name) ? 1.35 : /Yunxia/.test(name) ? 1.45 : /Xiaoxiao/.test(name) ? 1.08 : /Yun|Xiaobei|WanLung|Yunjian|Yunyang/.test(name) ? 0.85 : 1.05;
    u.pitch = Math.max(0.4, Math.min(2, basePitch + emo.pitch * 0.012));
    u.rate = Math.max(0.5, Math.min(2, (settings.speed || 1) * (1 + emo.rate * 0.01)));
    u.volume = settings.volume;
    u.onstart = function () { if (epoch === speakEpoch) { speaking = true; refreshLive(); } };
    u.onend = function () { if (epoch === speakEpoch) { speaking = false; refreshLive(); } };
    u.onerror = function () { if (epoch === speakEpoch) { speaking = false; refreshLive(); } };
    speaking = true; refreshLive();
    window.speechSynthesis.speak(u);
  }

  function handleSynthFailure(e, epoch, fullText, voiceId, emoKey, engine) {
    var msg = (e && (e.code || e.name) ? (e.code || e.name) + ': ' : '') + (e && e.message ? e.message : String(e));
    lastError = msg;
    if (engine === 'cloud') {
      cloudLastError = msg;
      log('云端 API 合成失败：' + msg);
      showToast('云端 API 合成失败：' + msg + '。本句改用浏览器自带朗读。', 6500);
    } else {
      edgeBroken = true;
      log('edge-tts 合成失败：' + msg);
      var hint = IS_EDGE ? '' : '（当前浏览器不是 Microsoft Edge，微软拒绝网页直连 edge-tts）';
      showToast('edge-tts 在线合成失败' + hint + '：' + msg + '。本句改用浏览器自带朗读。', 6000);
    }
    refreshUI();
    if (epoch === speakEpoch) speakFallback(fullText, voiceId, emoKey, epoch);
  }

  function runLine(fullText, voiceId, emoKey, epoch, engine) {
    var pr = prosodyFor(emoKey);
    var chunks = splitForSpeech(fullText);
    if (!chunks.length) { speaking = false; refreshLive(); return; }
    synthesizing = true; refreshLive();
    var i = 0;
    function next() {
      if (epoch !== speakEpoch) return;
      if (i >= chunks.length) { synthesizing = false; refreshLive(); return; }
      var chunk = chunks[i++];
      var ctrl = new AbortController();
      abortCtrl = ctrl;
      var job = engine === 'cloud'
        ? synthCloud(chunk, voiceId, emoKey, ctrl.signal)
        : synthChunk(chunk, voiceId, pr, ctrl.signal);
      job.then(function (buf) {
        if (epoch !== speakEpoch) return;
        synthesizing = false; speaking = true; refreshLive();
        return scheduleMp3(buf, epoch).then(next);
      }).catch(function (e) {
        if (epoch !== speakEpoch) return;
        if (e && (e.name === 'AbortError' || /abort/i.test(String(e)))) return;
        synthesizing = false;
        handleSynthFailure(e, epoch, chunks.slice(i - 1).join(''), voiceId, emoKey, engine);
      });
    }
    next();
  }

  function speak(who, text, emo, force) {
    return ready().then(function () {
      if (!force && !settings.enabled) return;
      var t = String(text || '').trim();
      if (!t) return;
      var rk = roleKeyOf(who);
      if (!force && rk === '旁白' && !settings.readNarration) return;
      interrupt();
      var epoch = speakEpoch;
      var emoKey = inferEmotion(who, emo, t);
      var engine = activeEngine();

      if (engine === 'cloud') {
        var cv = cloudVoiceOf(who);
        var cprov = cloudProvider();
        currentInfo = (who || '旁白') + ' · 云端 API（' + CLOUD_PROVIDER_SHORT[cprov] + '）· ' + (String(settings.cloud.model || '').trim() || '未设置模型') + ' · ' + cv + ' · ' + emoKey;
        cloudLastError = '';
        var cproblem = cloudProblem();
        if (cproblem) {
          handleSynthFailure(new Error(cproblem), epoch, t, cv, emoKey, 'cloud');
          return;
        }
        runLine(t, cv, emoKey, epoch, 'cloud');
        return;
      }

      if (engine === 'cosy') {
        ensureCosy().then(function () {
          var roleMap = { '小穗': 'barbara', '悠': 'columbia', '小汐': 'paimon', '旁白': 'columbia' };
          var rk = roleMap[who] || roleMap['*'] || 'barbara';
          try { window.TsukiCosy.setRoleVoice(who || '旁白', rk); } catch (e) { }
          try { window.TsukiCosy.setVolume(settings.volume); } catch (e) { }
          currentInfo = (who || '旁白') + ' · CosyVoice3（' + rk + '）· ' + emoKey;
          window.TsukiCosy.speak(who || '旁白', t, emoKey);
          startCosyProgress();
        }).catch(function (e) { log('cosy speak error', e); });
        return;
      }
      var voiceId = voiceOf(who);
      currentInfo = (who || '旁白') + ' · ' + voiceLabel(voiceId) + ' · ' + emoKey;
      // 手动「试听」时允许重试之前失败过的 edge-tts 直连
      if (force && edgeBroken) { edgeBroken = false; lastError = ''; refreshUI(); }
      // 非 Edge 浏览器：微软会拒绝直连，直接走浏览器自带朗读，避免每句白等一次失败
      if (!IS_EDGE || edgeBroken) {
        speakFallback(t, voiceId, emoKey, epoch);
        return;
      }
      runLine(t, voiceId, emoKey, epoch, 'edge');
    }).catch(function (e) { log('speak error', e); });
  }

  function stop() {
    interrupt();
    try { if (window.TsukiCosy) window.TsukiCosy.stop(); } catch (e) { }
  }

  function setEnabled(v) {
    settings.enabled = !!v; saveSettings(); if (!settings.enabled) interrupt(); refreshUI();
  }
  function setVolume(v) {
    v = Number(v);
    if (!isFinite(v)) return;
    settings.volume = Math.max(0, Math.min(1, v));
    if (masterGain) masterGain.gain.value = settings.volume;
    if (settings.volume <= 0.001) { stop(); }
    saveSettingsDebounced(); refreshUI();
  }
  function setRoleVoice(who, id) {
    var rk = roleKeyOf(who);
    return ready().then(function () {
      var v = normalizeVoiceId(id);
      if (!v) return; // 未知声线忽略（例如旧版存档里的旧 id 已由 LEGACY_VOICES 迁移）
      settings.voices[rk] = v;
      saveSettings(); refreshUI();
    });
  }
  function setEngine(e) {
    var v = e === 'cloud' ? 'cloud' : 'edge';
    if (settings.engine === v) { refreshUI(); return; }
    settings.engine = v;
    saveSettings(); interrupt(); refreshUI();
    log('引擎切换为 ' + v);
  }
  // Unity（游戏内 设置 → 云端 API 语音）通过 jslib 同步过来的云端配置（V5.1.0 起含 provider / appId）
  function setCloudConfig(o) {
    if (!o || typeof o !== 'object') return;
    if (typeof o.provider === 'string') settings.cloud.provider = normProvider(o.provider);
    if (typeof o.url === 'string') settings.cloud.url = o.url;
    if (typeof o.key === 'string') settings.cloud.key = o.key;
    if (typeof o.appId === 'string') settings.cloud.appId = o.appId;
    if (typeof o.model === 'string') settings.cloud.model = o.model;
    if (o.format === 'wav' || o.format === 'mp3') settings.cloud.format = o.format;
    if (o.voices && typeof o.voices === 'object') {
      CLOUD_ROLE_KEYS.forEach(function (k) { if (typeof o.voices[k] === 'string') settings.cloud.voices[k] = o.voices[k]; });
    }
    cloudLastError = '';
    saveSettings(); refreshUI();
  }

  // ------------------------------------------------------------------ 面板 UI
  function buildPanel() {
    if (document.querySelector('.tts-panel')) return;
    var zhCount = voices.filter(function (v) { return v.cn; }).length;
    var otherCount = voices.length - zhCount;
    var panel = document.createElement('div');
    panel.className = 'tts-panel';
    panel.hidden = true;

    var head = document.createElement('div');
    head.className = 'tts-head';
    head.innerHTML = '<div class="tts-title">语音朗读 <span class="tts-badge" id="tts-badge">edge-tts</span></div><button class="tts-close" type="button" title="关闭">×</button>';
    panel.appendChild(head);

    var row1 = document.createElement('div');
    row1.className = 'tts-row';
    row1.style.gap = '14px';
    row1.innerHTML = '<label class="tts-switch"><input type="checkbox" id="tts-enabled"> 开启语音朗读</label><label class="tts-switch"><input type="checkbox" id="tts-narr"> 朗读旁白</label>';
    var cosyBtn = document.createElement('button');
    cosyBtn.className = 'tts-mini-btn';
    cosyBtn.type = 'button';
    cosyBtn.id = 'tts-cosy-load';
    cosyBtn.textContent = '加载 CosyVoice3 模型（按需）';
    cosyBtn.addEventListener('click', loadCosyModel);
    panel.appendChild(cosyBtn);
    panel.appendChild(row1);

    // 引擎选择（V4.3.0）
    var engField = document.createElement('div');
    engField.className = 'tts-field';
    engField.innerHTML = '<span>语音引擎</span><select id="tts-engine"><option value="edge">edge-tts（微软在线 · 全部声线）</option><option value="cloud">云端 API（五家服务商 · 自定义）</option><option value="cosy">CosyVoice3（按需拉取 · 浏览器本地合成）</option></select>';
    panel.appendChild(engField);

    var prog = document.createElement('div');
    prog.className = 'tts-progress';
    prog.innerHTML = '<div class="tts-progress-fill" id="tts-prog"></div>';
    panel.appendChild(prog);

    var note = document.createElement('div');
    note.className = 'tts-note';
    note.id = 'tts-status';
    panel.appendChild(note);

    // —— edge-tts 区块
    var edgeBox = document.createElement('div');
    edgeBox.id = 'tts-edge-box';
    var sec = document.createElement('div');
    sec.className = 'tts-sec-title';
    sec.textContent = '角色声线 · edge-tts 全部 ' + voices.length + ' 条（中文 ' + zhCount + ' + 其他语言 ' + otherCount + '）';
    edgeBox.appendChild(sec);

    var selIds = [];
    ['小穗', '悠', '小汐', '旁白'].forEach(function (role, idx) {
      var field = document.createElement('div');
      field.className = 'tts-field';
      var span = document.createElement('span');
      span.textContent = role;
      var sel = document.createElement('select');
      sel.id = 'tts-voice-' + idx;
      var gZh = document.createElement('optgroup'); gZh.label = '中文声线（' + zhCount + '）';
      var gOther = document.createElement('optgroup'); gOther.label = '其他语言声线（' + otherCount + '）';
      voices.forEach(function (v) {
        var op = document.createElement('option');
        op.value = v.name;
        op.textContent = v.label + '  ·  ' + v.name;
        (v.cn ? gZh : gOther).appendChild(op);
      });
      sel.appendChild(gZh); sel.appendChild(gOther);
      sel.addEventListener('change', function () {
        settings.voices[role] = sel.value;
        saveSettings(); refreshUI();
        var sample = role === '小穗' ? '你好呀，我是小穗。今天的海风很温柔，要不要一起去海边走走？'
          : role === '悠' ? '……你来了。今天的夜色，和那天一样温柔。'
          : role === '小汐' ? '「你好呀！我是小汐，今天也要一起玩哦！」'
          : '海风轻轻吹过，夜色温柔地落了下来。';
        speak(role, sample, 'smile', true);
      });
      selIds.push(sel);
      field.appendChild(span); field.appendChild(sel);
      edgeBox.appendChild(field);
    });
    panel.appendChild(edgeBox);

    // —— 云端 API 区块（V4.3.0）
    var cloudBox = document.createElement('div');
    cloudBox.id = 'tts-cloud-box';
    cloudBox.hidden = true;
    cloudBox.innerHTML =
      '<div class="tts-sec-title" id="tts-cloud-title">云端 API · 五家服务商（OpenAI 兼容 / Azure / Qwen-TTS / 火山引擎 / Qwen 实时）</div>' +
      '<div class="tts-field"><span>服务商</span><select id="tts-cloud-provider">' +
        '<option value="openai">OpenAI 兼容（OpenAI / 硅基流动 / one-api / 302.AI…）</option>' +
        '<option value="azure">Azure OpenAI（api-key + 部署名）</option>' +
        '<option value="qwen-tts">阿里云 · Qwen-TTS（百炼原生 HTTP，网页可用）</option>' +
        '<option value="qwen-realtime">阿里云 · Qwen 实时（WebSocket，仅 Windows 版可用）</option>' +
        '<option value="volcengine">火山引擎 · 豆包语音（AppID + Access Token）</option>' +
      '</select></div>' +
      '<div class="tts-field"><span>接口地址</span><input type="text" id="tts-cloud-url" placeholder="https://api.openai.com/v1" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-field"><span>API Key</span><input type="password" id="tts-cloud-key" placeholder="sk-…（本地网关可留空）" autocomplete="off"></div>' +
      '<div class="tts-field" id="tts-cloud-appid-field" hidden><span>AppID</span><input type="text" id="tts-cloud-appid" placeholder="仅火山引擎需要（AppID）" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-field"><span id="tts-cloud-model-label">模型</span><input type="text" id="tts-cloud-model" placeholder="tts-1 / gpt-4o-mini-tts / …" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-field" id="tts-cloud-fmt-field"><span>输出格式</span><select id="tts-cloud-fmt"><option value="mp3">mp3</option><option value="wav">wav</option></select></div>' +
      '<div class="tts-field"><span>小穗</span><input type="text" id="tts-cloud-v0" placeholder="voice 名，如 nova" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-field"><span>悠</span><input type="text" id="tts-cloud-v1" placeholder="voice 名，如 shimmer" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-field"><span>小汐</span><input type="text" id="tts-cloud-v2" placeholder="voice 名，如 alloy" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-field"><span>旁白</span><input type="text" id="tts-cloud-v3" placeholder="voice 名，如 alloy" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-field"><span>其他</span><input type="text" id="tts-cloud-v4" placeholder="其余配角的 voice" autocomplete="off" spellcheck="false"></div>' +
      '<div class="tts-note" id="tts-cloud-note"></div>';
    panel.appendChild(cloudBox);

    var volField = document.createElement('div');
    volField.className = 'tts-field';
    volField.innerHTML = '<span>角色音量</span><input type="range" id="tts-vol" min="0" max="1" step="0.01"><span id="tts-vol-val" style="flex:0 0 40px;text-align:right">85%</span>';
    panel.appendChild(volField);

    var spdField = document.createElement('div');
    spdField.className = 'tts-field';
    spdField.innerHTML = '<span>朗读语速</span><input type="range" id="tts-speed" min="0.6" max="1.5" step="0.05"><span id="tts-speed-val" style="flex:0 0 40px;text-align:right">1.00x</span>';
    panel.appendChild(spdField);

    var btns = document.createElement('div');
    btns.className = 'tts-row tts-btns';
    btns.innerHTML = '<button class="tts-btn primary" type="button" id="tts-test">试听小穗</button><button class="tts-btn" type="button" id="tts-clear">清空本地语音缓存</button>';
    panel.appendChild(btns);

    var live = document.createElement('div');
    live.className = 'tts-live';
    live.id = 'tts-live';
    panel.appendChild(live);

    var foot = document.createElement('div');
    foot.className = 'tts-foot';
    foot.innerHTML = '<span id="tts-foot-text"></span>';
    panel.appendChild(foot);

    document.body.appendChild(panel);
    ui = {
      panel: panel, badge: panel.querySelector('#tts-badge'), enabled: panel.querySelector('#tts-enabled'),
      narr: panel.querySelector('#tts-narr'), prog: panel.querySelector('#tts-prog'), status: panel.querySelector('#tts-status'),
      engine: panel.querySelector('#tts-engine'), edgeBox: edgeBox, cloudBox: cloudBox, sels: selIds,
      vol: panel.querySelector('#tts-vol'), volVal: panel.querySelector('#tts-vol-val'),
      speed: panel.querySelector('#tts-speed'), speedVal: panel.querySelector('#tts-speed-val'),
      live: live, footText: panel.querySelector('#tts-foot-text'),
      cUrl: panel.querySelector('#tts-cloud-url'), cKey: panel.querySelector('#tts-cloud-key'),
      cModel: panel.querySelector('#tts-cloud-model'), cFmt: panel.querySelector('#tts-cloud-fmt'),
      cProvider: panel.querySelector('#tts-cloud-provider'), cAppId: panel.querySelector('#tts-cloud-appid'),
      cAppIdField: panel.querySelector('#tts-cloud-appid-field'), cFmtField: panel.querySelector('#tts-cloud-fmt-field'),
      cModelLabel: panel.querySelector('#tts-cloud-model-label'), cNote: panel.querySelector('#tts-cloud-note'),
      cVoices: [0, 1, 2, 3, 4].map(function (i) { return panel.querySelector('#tts-cloud-v' + i); })
    };
    panel.querySelector('.tts-close').addEventListener('click', function () { panel.hidden = true; syncFooterBtn(); });
    ui.enabled.addEventListener('change', function () { setEnabled(ui.enabled.checked); });
    ui.narr.addEventListener('change', function () { settings.readNarration = ui.narr.checked; saveSettings(); });
    ui.engine.addEventListener('change', function () { setEngine(ui.engine.value); });
    ui.vol.addEventListener('input', function () { setVolume(parseFloat(ui.vol.value)); });
    ui.speed.addEventListener('input', function () {
      settings.speed = Math.max(0.6, Math.min(1.5, parseFloat(ui.speed.value) || 1));
      saveSettingsDebounced(); refreshUI();
    });
    // 云端配置输入框：change（失焦 / 回车）即保存并启用云端 API
    function bindCloudText(el, apply) {
      if (!el) return;
      el.addEventListener('change', function () {
        apply(el.value);
        settings.engine = 'cloud';
        cloudLastError = '';
        saveSettings(); refreshUI();
      });
    }
    bindCloudText(ui.cUrl, function (v) { settings.cloud.url = String(v || '').trim(); });
    bindCloudText(ui.cKey, function (v) { settings.cloud.key = String(v || '').trim(); });
    if (ui.cAppId) bindCloudText(ui.cAppId, function (v) { settings.cloud.appId = String(v || '').trim(); });
    bindCloudText(ui.cModel, function (v) { settings.cloud.model = String(v || '').trim(); });
    if (ui.cProvider) ui.cProvider.addEventListener('change', function () { applyCloudProviderPreset(ui.cProvider.value); });
    [0, 1, 2, 3, 4].forEach(function (i) {
      bindCloudText(ui.cVoices[i], function (v) { settings.cloud.voices[CLOUD_ROLE_KEYS[i]] = String(v || '').trim(); });
    });
    ui.cFmt.addEventListener('change', function () {
      settings.cloud.format = ui.cFmt.value === 'wav' ? 'wav' : 'mp3';
      settings.engine = 'cloud';
      cloudLastError = '';
      saveSettings(); refreshUI();
    });
    panel.querySelector('#tts-test').addEventListener('click', function () {
      speak('小穗', '你好呀，我是小穗。今天的海风很温柔，要不要一起去海边走走？', 'smile', true);
    });
    panel.querySelector('#tts-clear').addEventListener('click', function () {
      memCache.clear();
      idbClear().then(function () { showToast('已清空本地语音缓存（edge-tts 与云端 API）', 2500); });
    });
    var btn = document.getElementById('unity-tts-btn');
    if (btn) btn.addEventListener('click', function () {
      panel.hidden = !panel.hidden;
      syncFooterBtn();
      if (!panel.hidden) refreshUI();
    });
    syncFooterBtn();
  }

  function syncFooterBtn() {
    var btn = document.getElementById('unity-tts-btn');
    if (btn && ui) btn.classList.toggle('active', !ui.panel.hidden);
  }

  function setInputVal(el, v) {
    if (el && document.activeElement !== el && el.value !== v) el.value = v;
  }

  function refreshUI() {
    if (!ui) return;
    ui.enabled.checked = !!settings.enabled;
    ui.narr.checked = !!settings.readNarration;
    if (document.activeElement !== ui.vol) ui.vol.value = String(settings.volume);
    ui.volVal.textContent = Math.round(settings.volume * 100) + '%';
    if (document.activeElement !== ui.speed) ui.speed.value = String(settings.speed);
    ui.speedVal.textContent = Number(settings.speed).toFixed(2) + 'x';

    var cloud = activeEngine() === 'cloud';
    var cprov = cloudProvider();
    if (ui.engine && document.activeElement !== ui.engine) ui.engine.value = cloud ? 'cloud' : 'edge';
    if (ui.edgeBox) ui.edgeBox.hidden = cloud;
    if (ui.cloudBox) ui.cloudBox.hidden = !cloud;
    if (ui.cProvider && document.activeElement !== ui.cProvider) ui.cProvider.value = cprov;
    if (ui.cAppIdField) ui.cAppIdField.hidden = cprov !== 'volcengine';
    if (ui.cFmtField) ui.cFmtField.hidden = !(cprov === 'openai' || cprov === 'azure');
    if (ui.cModelLabel) ui.cModelLabel.textContent = cprov === 'azure' ? '部署名' : '模型';
    if (ui.cNote) ui.cNote.textContent = CLOUD_NOTES[cprov] || '';
    var cph = providerPlaceholders(cprov);
    if (ui.cUrl && document.activeElement !== ui.cUrl) ui.cUrl.placeholder = cph.url;
    if (ui.cKey && document.activeElement !== ui.cKey) ui.cKey.placeholder = cph.key;
    if (ui.cModel && document.activeElement !== ui.cModel) ui.cModel.placeholder = cph.model;
    setInputVal(ui.cUrl, settings.cloud.url || '');
    setInputVal(ui.cKey, settings.cloud.key || '');
    if (ui.cAppId) setInputVal(ui.cAppId, settings.cloud.appId || '');
    setInputVal(ui.cModel, settings.cloud.model || '');
    if (ui.cFmt && document.activeElement !== ui.cFmt) ui.cFmt.value = settings.cloud.format === 'wav' ? 'wav' : 'mp3';
    for (var ci = 0; ci < 5; ci++) setInputVal(ui.cVoices[ci], settings.cloud.voices[CLOUD_ROLE_KEYS[ci]] || '');
    for (var i = 0; i < ui.sels.length; i++) {
      var role = ['小穗', '悠', '小汐', '旁白'][i];
      var v = voiceOf(role);
      if (ui.sels[i].value !== v) ui.sels[i].value = v;
    }

    // 徽标 / 状态说明 / 页脚
    ui.badge.className = 'tts-badge';
    if (cloud) {
      var cprob = cloudProblem();
      var cmodel = String(settings.cloud.model || '').trim();
      if (cloudLastError) {
        ui.badge.classList.add('error'); ui.badge.textContent = '云端 API 失败';
        ui.status.textContent = '云端 API（' + CLOUD_PROVIDER_SHORT[cprov] + '）合成失败：' + cloudLastError + '。已回退浏览器自带朗读；检查服务商 / 接口地址 / API Key / 模型 / 跨域(CORS) 后点「试听小穗」重试。';
      } else if (cprob) {
        if (cprov === 'qwen-realtime') {
          ui.badge.classList.add('loading'); ui.badge.textContent = 'Qwen 实时 · 仅 Windows 版';
          ui.status.textContent = cprob;
        } else {
          ui.badge.classList.add('loading'); ui.badge.textContent = '云端 API 未配置';
          ui.status.textContent = '已选择云端 API 引擎（' + CLOUD_PROVIDER_SHORT[cprov] + '）：' + cprob + '。请补全后点「试听小穗」。';
        }
      } else {
        ui.badge.classList.add('ready'); ui.badge.textContent = '云端 API · ' + CLOUD_PROVIDER_SHORT[cprov];
        ui.status.textContent = '当前服务商：' + CLOUD_PROVIDER_LABELS[cprov] + ' · 请求地址 ' + cloudFullEndpoint() + ' · model=' + cmodel + '。四位角色各用自己填写的 voice；按情绪调整 speed / instructions；结果缓存在本机。需要该接口允许浏览器跨域（CORS）。';
      }
      ui.footText.textContent = '引擎：云端 API（' + CLOUD_PROVIDER_SHORT[cprov] + ' · ' + (cmodel || '未设置模型') + ' · 需联网）';
    } else if (!IS_EDGE) {
      ui.badge.classList.add('loading'); ui.badge.textContent = '需 Edge 浏览器';
      ui.status.textContent = '当前浏览器（' + (navigator.userAgent.indexOf('Chrome') >= 0 ? 'Chrome / Chromium 内核' : '非 Edge') + '）不是 Microsoft Edge：微软只放行 Edge 的页面直连 edge-tts，这里每句会改用浏览器自带朗读。用 Microsoft Edge 打开本页，或在「语音引擎」里改用云端 API。';
      ui.footText.textContent = '引擎：edge-tts（微软在线语音 · ' + voices.length + ' 条声线 · 需联网）';
    } else if (edgeBroken) {
      ui.badge.classList.add('error'); ui.badge.textContent = '合成失败';
      ui.status.textContent = 'edge-tts 在线合成失败（' + lastError + '），已回退浏览器自带朗读；检查网络后点「试听小穗」重试。';
      ui.footText.textContent = '引擎：edge-tts（微软在线语音 · ' + voices.length + ' 条声线 · 需联网）';
    } else {
      ui.badge.classList.add('ready'); ui.badge.textContent = 'edge-tts · ' + voices.length + ' 声线';
      ui.status.textContent = '浏览器内直连微软 edge-tts 在线合成（免费 · 需联网 · 约 1~5 秒/句，合成结果缓存在本机，再次播放即时出声）。四位角色可各选全部 ' + voices.length + ' 条声线（含 14 条中文）。';
      ui.footText.textContent = '引擎：edge-tts（微软在线语音 · ' + voices.length + ' 条声线 · 需联网）';
    }
    refreshLive();
  }

  function refreshLive() {
    if (!ui) return;
    if (speaking || synthesizing) {
      ui.prog.style.width = '100%';
      ui.live.textContent = (synthesizing ? '正在合成' : '正在朗读') + '：' + currentInfo;
    } else {
      ui.prog.style.width = '0%';
      var err = activeEngine() === 'cloud' ? cloudLastError : (edgeBroken ? lastError : '');
      ui.live.textContent = err ? ('最近错误：' + err) : '';
    }
  }

  // ------------------------------------------------------------------ 初始化
  var initPromise = null;
  function ready() {
    if (initDone) return Promise.resolve();
    return initPromise || (initPromise = doInit());
  }

  function doInit() {
    loadSettings();
    var p = fetch(BASE + 'edge_voices.json', { cache: 'force-cache' }).then(function (r) { return r.json(); }).then(function (doc) {
      voices = (doc && doc.voices) || [];
      voices.forEach(function (v) { voiceMap[v.name] = v; });
      log('声线目录 ' + voices.length + ' 条（中文 ' + voices.filter(function (v) { return v.cn; }).length + '）');
    }).catch(function (e) {
      log('声线目录加载失败，将只用默认声线', e);
      voices = [];
    }).then(function () {
      buildPanel();
      refreshUI();
      initDone = true;
      // 预加载 edge 模块并做一次极小预热（缩短第一句台词的等待；仅 Edge 浏览器且引擎为 edge-tts 时需要）
      if (IS_EDGE && activeEngine() === 'edge') {
        ensureEdge().then(function () {
          return synthChunk('嗯。', voiceOf('小穗'), { rate: '+0%', pitch: '+0Hz' });
        }).then(function () { edgeBroken = false; refreshUI(); }).catch(function (e) { log('edge-tts 预热失败（稍后试听时会重试）', e); });
      }
      // 语音列表变化（部分浏览器异步加载）时无需处理
      if (window.speechSynthesis && window.speechSynthesis.onvoiceschanged !== undefined) {
        window.speechSynthesis.onvoiceschanged = function () { };
      }
    });
    return p;
  }

  // 立即暴露桥接 API（Unity 可能在初始化完成前调用，所有函数内部都等 ready()）
  window.TsukiTTS = {
    __ensureCosy: function () { return ensureCosy(); },

    version: VERSION,
    engine: 'edge-tts',
    engines: ['edge-tts', 'cloud-api'],
    speak: speak,
    stop: stop,
    setEnabled: setEnabled,
    setVolume: setVolume,
    setRoleVoice: setRoleVoice,
    setEngine: setEngine,
    setCloudConfig: setCloudConfig,
    getEngine: function () { return activeEngine(); },
    getVoices: function () { return voices.map(function (v) { return { id: v.name, key: v.name, label: v.label, name: v.name, locale: v.locale, cn: !!v.cn }; }); },
    getSettings: function () { return JSON.parse(JSON.stringify(settings)); },
    getState: function () {
      return {
        version: VERSION, engine: 'edge-tts', activeEngine: activeEngine(), isEdge: IS_EDGE, voiceCount: voices.length,
        speaking: speaking, synthesizing: synthesizing, broken: edgeBroken, lastError: lastError,
        cloudLastError: cloudLastError, cloudProvider: cloudProvider(), cloudEndpoint: cloudFullEndpoint(),
        cloudProblem: cloudProblem(),
        cloud: { provider: settings.cloud.provider, url: settings.cloud.url, model: settings.cloud.model, format: settings.cloud.format, appId: settings.cloud.appId, hasKey: !!String(settings.cloud.key || '').trim(), hasAppId: !!String(settings.cloud.appId || '').trim(), voices: JSON.parse(JSON.stringify(settings.cloud.voices)) },
        current: currentInfo, voices: JSON.parse(JSON.stringify(settings.voices)),
        volume: settings.volume, speed: settings.speed, enabled: settings.enabled
      };
    },
    // 调试 / 自动化测试用
    _synth: function (text, voice, rate, pitch) {
      return ready().then(function () { return synthChunk(String(text), voice, { rate: rate || '+0%', pitch: pitch || '+0Hz' }, undefined); })
        .then(function (buf) { return buf.byteLength; });
    },
    _synthCloud: function (text, voice, emo) {
      return ready().then(function () { return synthCloud(String(text), voice || cloudVoiceOf('小穗'), emo || 'gentle', undefined); })
        .then(function (buf) { return buf.byteLength; });
    },
    _speak: function (who, text, emo) { speak(String(who || '小穗'), String(text || ''), String(emo || 'gentle')); },
    _labels: function () { return voices.map(function (v) { return v.label + ' | ' + v.name; }); }
  };

  // 启动
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', function () { ready(); });
  else ready();
})();