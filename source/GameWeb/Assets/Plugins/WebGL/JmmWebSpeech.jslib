// JmmWebSpeech.jslib
// 《教妹妹写作业》WebGL 端浏览器语音能力封装：
//   语音识别：Web Speech API (SpeechRecognition / webkitSpeechRecognition)
//   语音合成：Web Speech API (speechSynthesis) + 可选 MamboTTS 本地 AI 配音（v1.7）
// 事件通过 Unity SendMessage 回传给 GameApp 上的 VoiceInputService.OnWebSpeechEvent，
// 载荷格式为 "TAG|base64(UTF8)"，TAG 含义与桌面版 SpeechBridge 保持一致：
//   P = 临时识别结果, F = 最终结果, X = 错误信息, D = 识别结束（无最终结果时用最后临时结果兜底）
//
// 重要（v1.7 BUG 修复）：Unity 的 jslib 合并器只会把被 C# DllImport 引用的函数输出到 framework.js，
// 外层 var 辅助函数或 $helper 都不会被输出，之前会在浏览器里报 "jmmStopAudio is not defined"。
// 因此这里只导出 JMM_WebSpeech_* 入口，所有共享状态/工具函数在第一次调用 JMM_WebSpeech_Init 时
// 挂到 window.__jmmAudio 上；C# 端 WebSpeechBridge 在每次调用前都会先 EnsureInit()。

mergeInto(LibraryManager.library, {
  JMM_WebSpeech_Init: function () {
    try {
      if (window.__jmmAudio) return;
      var A = {};
      A.state = { seq: 0, source: null, ctx: null, unlocked: false };

      A.b64 = function (str) {
        try {
          if (typeof TextEncoder !== 'undefined') {
            var bytes = new TextEncoder().encode(str || '');
            var bin = '';
            for (var i = 0; i < bytes.length; i++) bin += String.fromCharCode(bytes[i]);
            return btoa(bin);
          }
          return btoa(unescape(encodeURIComponent(str || '')));
        } catch (e) {
          return '';
        }
      };

      A.ensureCtx = function () {
        try {
          if (!A.state.ctx) {
            var AC = window.AudioContext || window.webkitAudioContext;
            if (AC) A.state.ctx = new AC();
          }
          if (A.state.ctx && A.state.ctx.state === 'suspended') {
            try { A.state.ctx.resume(); } catch (e) {}
          }
        } catch (e) {}
        return A.state.ctx;
      };

      A.installUnlock = function () {
        if (A.state.unlocked) return;
        A.state.unlocked = true;
        try {
          window.addEventListener('pointerdown', function () { A.ensureCtx(); }, { passive: true });
        } catch (e) {}
      };

      A.stopAudio = function () {
        A.state.seq++;
        try { if (window.speechSynthesis) window.speechSynthesis.cancel(); } catch (e0) {}
        try {
          if (A.state.source) {
            A.state.source.onended = null;
            A.state.source.stop();
          }
        } catch (e1) {}
        A.state.source = null;
      };

      A.browserSpeak = function (text, rate, pitch) {
        try {
          if (!window.speechSynthesis || !window.SpeechSynthesisUtterance) return;
          if (!text) return;
          var synth = window.speechSynthesis;
          try { synth.cancel(); } catch (eCancel) {}
          var u = new SpeechSynthesisUtterance(text);
          u.lang = 'zh-CN';
          var r = (typeof rate === 'number' && isFinite(rate)) ? rate : 1;
          var p = (typeof pitch === 'number' && isFinite(pitch)) ? pitch : 1.12;
          u.rate = Math.max(0.6, Math.min(1.8, r));
          u.pitch = Math.max(0.5, Math.min(1.8, p));
          u.volume = 1.0;
          var voices = [];
          try { voices = synth.getVoices() || []; } catch (eV) {}
          var chosen = null;
          for (var i = 0; i < voices.length; i++) {
            var v = voices[i];
            var lang = (v.lang || '').toLowerCase();
            if (lang.indexOf('zh') === 0 && /xiaoxiao|huihui|yaoyao|tingting|xiaoyi|female|女/i.test(v.name || '')) { chosen = v; break; }
          }
          if (!chosen) {
            for (var j = 0; j < voices.length; j++) {
              var v2 = voices[j];
              if ((v2.lang || '').toLowerCase().indexOf('zh-cn') === 0) { chosen = v2; break; }
            }
          }
          if (!chosen) {
            for (var k = 0; k < voices.length; k++) {
              var v3 = voices[k];
              if ((v3.lang || '').toLowerCase().indexOf('zh') === 0) { chosen = v3; break; }
            }
          }
          if (chosen) u.voice = chosen;
          try { if (synth.paused) synth.resume(); } catch (eResume) {}
          synth.speak(u);
        } catch (e) {}
      };

      A.mamboTtsSpeak = function (text, baseUrl, speed, fallbackRate, fallbackPitch, onFail) {
        var seq = A.state.seq;
        var failed = false;
        var fallback = function (why) {
          if (failed) return;
          failed = true;
          if (seq !== A.state.seq) return;
          try { console.warn('[JmmWebSpeech] MamboTTS fallback to browser TTS: ' + why); } catch (e) {}
          if (onFail) onFail();
        };
        try {
          if (typeof fetch !== 'function') { fallback('fetch unavailable'); return; }
          var ctx0 = A.ensureCtx();
          if (!ctx0) { fallback('WebAudio unavailable'); return; }
          var payload = {
            text: text,
            text_language: 'zh',
            speed: Math.max(0.1, Math.min(3.0, (typeof speed === 'number' && isFinite(speed)) ? speed : 1)),
            cut_punc: '，。？！；：、…,.;?!',
            top_k: 15,
            top_p: 0.8,
            temperature: 0.8
          };
          var timer = setTimeout(function () { fallback('timeout'); }, 20000);
          fetch((baseUrl || 'http://127.0.0.1:9880') + '/', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
          }).then(function (resp) {
            if (!resp.ok) throw new Error('HTTP ' + resp.status);
            return resp.arrayBuffer();
          }).then(function (buf) {
            if (seq !== A.state.seq) { clearTimeout(timer); return; }
            if (!buf || buf.byteLength < 44) throw new Error('empty wav');
            var ctx = A.ensureCtx();
            if (!ctx) { clearTimeout(timer); fallback('WebAudio unavailable'); return; }
            if (ctx.state === 'suspended') { try { ctx.resume(); } catch (eR) {} }
            ctx.decodeAudioData(buf.slice(0), function (audioBuf) {
              clearTimeout(timer);
              if (seq !== A.state.seq) return;
              try {
                try { if (window.speechSynthesis) window.speechSynthesis.cancel(); } catch (eC) {}
                var src = ctx.createBufferSource();
                src.buffer = audioBuf;
                src.connect(ctx.destination);
                A.state.source = src;
                src.start(0);
              } catch (ePlay) { fallback('play failed: ' + ePlay); }
            }, function (eDecode) { clearTimeout(timer); fallback('decode failed'); });
          }).catch(function (eFetch) {
            clearTimeout(timer);
            fallback(String(eFetch));
          });
        } catch (e) { fallback(String(e)); }
      };

      // v1.8：内置声线合成——用随包捆绑的 meSpeak.js（espeak 的 WebAssembly/JS 移植）离线合成中文 WAV，
      // 再交给 WebAudio 播放并施加颤音（playbackRate 曲线）与回声（DelayNode + 反馈），全程不联网。
      A.builtinSpeak = function (text, pitch, wpm, variant, wobble, wobbleHz, echo, rateScale, fallbackRate, fallbackPitch) {
        var seq = A.state.seq;
        var failed = false;
        var fallback = function (why) {
          if (failed) return;
          failed = true;
          if (seq !== A.state.seq) return;
          try { console.warn('[JmmWebSpeech] builtin TTS fallback to browser TTS: ' + why); } catch (e) {}
          A.browserSpeak(text, fallbackRate, fallbackPitch);
        };
        try {
          var ms = window.meSpeak;
          if (!ms || typeof ms.speak !== 'function') { fallback('meSpeak unavailable'); return; }
          if (!text) return;
          var rateScaleSafe = (typeof rateScale === 'number' && isFinite(rateScale)) ? Math.max(0.75, Math.min(1.4, rateScale)) : 1;
          var speed = Math.max(80, Math.min(320, Math.round((wpm || 175) * rateScaleSafe)));
          var opts = {
            voice: 'zh',
            variant: (variant || 'f2'),
            pitch: Math.max(0, Math.min(99, (pitch === undefined || pitch === null) ? 50 : pitch | 0)),
            speed: speed,
            amplitude: 100,
            rawdata: 'arraybuffer'
          };
          var buf = ms.speak(text, opts);
          if (!buf || !buf.byteLength || buf.byteLength < 44) { fallback('empty wav'); return; }
          var ctx = A.ensureCtx();
          if (!ctx) { fallback('WebAudio unavailable'); return; }
          if (ctx.state === 'suspended') { try { ctx.resume(); } catch (eR) {} }
          ctx.decodeAudioData(buf, function (audioBuf) {
            if (seq !== A.state.seq) return;
            try {
              try { if (window.speechSynthesis) window.speechSynthesis.cancel(); } catch (eC) {}
              var src = ctx.createBufferSource();
              src.buffer = audioBuf;
              var wob = (typeof wobble === 'number' && isFinite(wobble)) ? wobble : 0;
              var hz = (typeof wobbleHz === 'number' && isFinite(wobbleHz)) ? wobbleHz : 0;
              if (wob > 0.0005 && hz > 0.1 && audioBuf.duration > 0.08) {
                try {
                  var span = Math.min(audioBuf.duration, 30);
                  var points = 160;
                  var curve = new Float32Array(points);
                  for (var ci = 0; ci < points; ci++) {
                    var t = span * ci / (points - 1);
                    curve[ci] = Math.max(0.5, Math.min(2.0, 1 + wob * Math.sin(2 * Math.PI * hz * t)));
                  }
                  src.playbackRate.setValueCurveAtTime(curve, ctx.currentTime, span);
                } catch (eVib) {
                  try { src.playbackRate.value = 1; } catch (eVib2) {}
                }
              }
              src.connect(ctx.destination);
              var ec = (typeof echo === 'number' && isFinite(echo)) ? echo : 0;
              if (ec > 0.001) {
                try {
                  var delay = ctx.createDelay(0.5);
                  delay.delayTime.value = 0.095;
                  var fb = ctx.createGain();
                  fb.gain.value = Math.max(0, Math.min(0.45, ec));
                  var wet = ctx.createGain();
                  wet.gain.value = Math.max(0, Math.min(0.6, ec * 1.3));
                  src.connect(delay);
                  delay.connect(fb);
                  fb.connect(delay);
                  delay.connect(wet);
                  wet.connect(ctx.destination);
                } catch (eEcho) {}
              }
              A.state.source = src;
              src.start(0);
            } catch (ePlay) { fallback('play failed: ' + ePlay); }
          }, function (eDecode) { fallback('decode failed: ' + eDecode); });
        } catch (e) { fallback(String(e)); }
      };

      window.__jmmAudio = A;
    } catch (eInit) {
      try { console.warn('[JmmWebSpeech] init failed: ' + eInit); } catch (e2) {}
    }
  },

  JMM_WebSpeech_Supported: function () {
    try {
      return (window.SpeechRecognition || window.webkitSpeechRecognition) ? 1 : 0;
    } catch (e) {
      return 0;
    }
  },

  JMM_WebSpeech_TtsSupported: function () {
    try {
      var A = window.__jmmAudio;
      if (A) A.installUnlock();
      var browserTts = (window.speechSynthesis && window.SpeechSynthesisUtterance) ? 1 : 0;
      var builtinTts = (window.meSpeak && typeof window.meSpeak.speak === 'function') ? 1 : 0;
      return (browserTts || builtinTts) ? 1 : 0;
    } catch (e) {
      return 0;
    }
  },

  JMM_WebSpeech_Start: function (seconds, objPtr, methodPtr) {
    try {
      var SR = window.SpeechRecognition || window.webkitSpeechRecognition;
      if (!SR) return 0;
      var A = window.__jmmAudio;
      var objName = UTF8ToString(objPtr);
      var methodName = UTF8ToString(methodPtr);

      // 结束上一次识别，避免回调串台
      var prev = window.__jmmWebSpeech;
      if (prev) {
        prev.token++;
        try { clearTimeout(prev.timer); } catch (e0) {}
        try {
          if (prev.recognition) {
            prev.recognition.onresult = null;
            prev.recognition.onerror = null;
            prev.recognition.onend = null;
            prev.recognition.abort();
          }
        } catch (e1) {}
        window.__jmmWebSpeech = null;
      }

      var state = { token: 1, objName: objName, methodName: methodName, recognition: null, timer: 0, finalSent: false };
      window.__jmmWebSpeech = state;

      var post = function (tag, text) {
        try {
          if (!state.objName || !state.methodName) return;
          var encoded = A ? A.b64(text || '') : '';
          var payload = tag + '|' + encoded;
          if (typeof SendMessage === 'function') SendMessage(state.objName, state.methodName, payload);
        } catch (ePost) {}
      };

      var rec = new SR();
      state.recognition = rec;
      rec.lang = 'zh-CN';
      rec.continuous = false;
      rec.interimResults = true;
      // v2.0：一次拿 3 个候选，按置信度 + 完整度择优选最终结果，提高识别准确率
      rec.maxAlternatives = 3;

      var pickBest = function (r) {
        try {
          if (!r) return '';
          var best = '';
          var bestScore = -1;
          for (var j = 0; j < r.length; j++) {
            var alt = r[j];
            if (!alt || !alt.transcript) continue;
            var txt = String(alt.transcript).replace(/\s+/g, ' ').trim();
            if (!txt) continue;
            var conf = (typeof alt.confidence === 'number' && alt.confidence > 0) ? alt.confidence : 0.6;
            var score = conf + Math.min(0.12, txt.length * 0.002);
            if (score > bestScore) { bestScore = score; best = txt; }
          }
          if (best) return best;
          return (r[0] && r[0].transcript) ? String(r[0].transcript) : '';
        } catch (ePick) { return (r && r[0] && r[0].transcript) ? String(r[0].transcript) : ''; }
      };

      rec.onresult = function (ev) {
        if (window.__jmmWebSpeech !== state) return;
        var interim = '';
        var finalText = '';
        try {
          var start = (ev && typeof ev.resultIndex === 'number') ? ev.resultIndex : 0;
          for (var i = start; i < ev.results.length; i++) {
            var r = ev.results[i];
            var t = pickBest(r);
            if (r.isFinal) finalText += t; else interim += t;
          }
        } catch (eRes) {}
        finalText = (finalText || '').replace(/\s+/g, ' ').trim();
        interim = (interim || '').replace(/\s+/g, ' ').trim();
        if (finalText.length > 0) {
          state.finalSent = true;
          try { clearTimeout(state.timer); } catch (eT) {}
          post('F', finalText);
          try { rec.stop(); } catch (eS) {}
        } else if (interim.length > 0) {
          post('P', interim);
        }
      };

      rec.onerror = function (ev) {
        if (window.__jmmWebSpeech !== state) return;
        if (state.finalSent) return;
        var code = (ev && ev.error) ? String(ev.error) : 'unknown';
        var msg = '语音识别出错，请直接打字输入';
        if (code === 'not-allowed' || code === 'service-not-allowed') msg = '麦克风权限被拒绝，请在浏览器地址栏允许麦克风，或直接打字输入';
        else if (code === 'no-speech') msg = '没有听到清晰的语音，请靠近麦克风再试，或直接打字输入';
        else if (code === 'audio-capture') msg = '未找到可用的麦克风，请直接打字输入';
        else if (code === 'network') msg = '浏览器语音识别服务网络不可用，请直接打字输入';
        else if (code === 'aborted') msg = '语音识别已取消';
        else if (code === 'language-not-supported') msg = '当前浏览器不支持中文语音识别，请直接打字输入';
        try { clearTimeout(state.timer); } catch (eT) {}
        post('X', msg);
      };

      rec.onend = function () {
        if (window.__jmmWebSpeech !== state) return;
        try { clearTimeout(state.timer); } catch (eT) {}
        post('D', 'end');
      };

      var limitMs = Math.max(3, seconds | 0) * 1000 + 500;
      state.timer = setTimeout(function () {
        if (window.__jmmWebSpeech !== state) return;
        try { rec.stop(); } catch (eStop) {
          try { rec.abort(); } catch (eAbort) {}
        }
      }, limitMs);

      rec.start();
      return 1;
    } catch (e) {
      try { console.warn('[JmmWebSpeech] start failed: ' + e); } catch (e2) {}
      return 0;
    }
  },

  JMM_WebSpeech_Stop: function () {
    try {
      var st = window.__jmmWebSpeech;
      if (st) {
        st.token++;
        try { clearTimeout(st.timer); } catch (e0) {}
        try {
          if (st.recognition) {
            st.recognition.onresult = null;
            st.recognition.onerror = null;
            st.recognition.onend = null;
            st.recognition.abort();
          }
        } catch (e1) {}
        window.__jmmWebSpeech = null;
      }
    } catch (e) {}
  },

  JMM_WebSpeech_Speak: function (textPtr, rate) {
    try {
      var A = window.__jmmAudio;
      if (!A) return;
      var text = UTF8ToString(textPtr) || '';
      if (text) A.browserSpeak(text, rate, 1.12);
    } catch (e) {}
  },

  // v1.7：带配音风格与 MamboTTS 本地 AI 配音的朗读入口
  //   engine = 0 → 浏览器 Web Speech（rate/pitch 随配音风格变化）
  //   engine = 1 → 先尝试 POST {mambottsUrl}/（字段与 MamboTTS GSVHttpClient 一致，响应为 WAV），
  //                连接失败/跨域被拦/解码失败时自动回退浏览器语音，绝不静音。
  JMM_WebSpeech_SpeakEx: function (textPtr, rate, pitch, engine, mambottsUrlPtr, speed) {
    try {
      var A = window.__jmmAudio;
      if (!A) return;
      var text = UTF8ToString(textPtr) || '';
      if (!text) return;
      var r = (typeof rate === 'number' && isFinite(rate)) ? rate : 1;
      var p = (typeof pitch === 'number' && isFinite(pitch)) ? pitch : 1;
      var sp = (typeof speed === 'number' && isFinite(speed)) ? speed : 1;
      var base = (UTF8ToString(mambottsUrlPtr) || 'http://127.0.0.1:9880').replace(/\/+$/, '');
      A.stopAudio();
      if ((engine | 0) === 1) {
        A.mamboTtsSpeak(text, base, sp, r, p, function () { A.browserSpeak(text, r, p); });
        return;
      }
      A.browserSpeak(text, r, p);
    } catch (e) {}
  },

  // v1.8：内置声线合成入口（meSpeak.js 离线 WAV + WebAudio 颤音/回声）
  JMM_WebSpeech_SpeakBuiltin: function (textPtr, pitch, wpm, variantPtr, wobble, wobbleHz, echo, rateScale) {
    try {
      var A = window.__jmmAudio;
      if (!A) return;
      var text = UTF8ToString(textPtr) || '';
      if (!text) return;
      var variant = UTF8ToString(variantPtr) || 'f2';
      A.stopAudio();
      A.builtinSpeak(text, pitch, wpm, variant, wobble, wobbleHz, echo, rateScale, 1.12, 1.12);
    } catch (e) {}
  },

  // v1.8：打开隐藏的图片选择框（个性化弹窗「上传图片」按钮调用）
  JMM_OpenImagePicker: function () {
    try {
      var inp = document.getElementById('jmm-image-input');
      if (inp) {
        inp.value = '';
        inp.click();
      }
    } catch (e) {}
  },

  // v2.0：检测设备与语音能力（核数/内存/WebGPU/WebGL2/语音识别/浏览器语音/meSpeak/麦克风权限/显卡），
  // 结果 JSON 回传给 Unity 的 GameApp.OnWebDeviceProbe(string)，用于自动选择文本与语音模型档位。
  JMM_WebDevice_Probe: function (objPtr, methodPtr) {
    try {
      var obj = UTF8ToString(objPtr) || 'GameApp';
      var method = UTF8ToString(methodPtr) || 'OnWebDeviceProbe';
      var out = {
        cores: (navigator && navigator.hardwareConcurrency) ? navigator.hardwareConcurrency : 4,
        memoryGB: (navigator && navigator.deviceMemory) ? navigator.deviceMemory : 0,
        webgpu: !!(navigator && navigator.gpu),
        webgl2: false,
        speechRecognition: !!(window.SpeechRecognition || window.webkitSpeechRecognition),
        browserTts: !!window.speechSynthesis,
        meSpeak: !!(window.meSpeak || (window.__jmmAudio && window.__jmmAudio.hasMeSpeak)),
        browserVoices: 0,
        micPermission: 'unknown',
        gpu: ''
      };
      try {
        if (window.speechSynthesis && window.speechSynthesis.getVoices) out.browserVoices = window.speechSynthesis.getVoices().length;
      } catch (eV) {}
      try {
        var c = document.createElement('canvas');
        var gl = c.getContext('webgl2') || null;
        if (gl) {
          out.webgl2 = true;
          var ext = gl.getExtension('WEBGL_debug_renderer_info');
          if (ext) out.gpu = String(gl.getParameter(ext.UNMASKED_RENDERER_WEBGL) || '');
          var lose = gl.getExtension('WEBGL_lose_context');
          if (lose) lose.loseContext();
        }
      } catch (eGl) {}
      var send = function () { try { SendMessage(obj, method, JSON.stringify(out)); } catch (eS) {} };
      var done = false;
      var finish = function () { if (done) return; done = true; send(); };
      var pending = [];
      try {
        if (navigator.permissions && navigator.permissions.query) {
          pending.push(navigator.permissions.query({ name: 'microphone' }).then(function (p) { out.micPermission = p.state || 'unknown'; }).catch(function () {}));
        }
      } catch (eP) {}
      try {
        if (out.webgpu && navigator.gpu && navigator.gpu.requestAdapter) {
          pending.push(navigator.gpu.requestAdapter().then(function (ad) {
            if (!ad) { out.webgpu = false; return; }
            if (ad.info) out.gpu = String(ad.info.description || ad.info.vendor || out.gpu || '');
          }).catch(function () { out.webgpu = false; }));
        }
      } catch (eG) { out.webgpu = false; }
      if (pending.length > 0 && typeof Promise !== 'undefined') {
        var timer = setTimeout(finish, 1200);
        Promise.all(pending.map(function (p) { return p.catch(function () {}); })).then(function () { clearTimeout(timer); finish(); });
      } else finish();
    } catch (e) {
      try { SendMessage('GameApp', 'OnWebDeviceProbe', '{}'); } catch (e2) {}
    }
  },

  JMM_WebSpeech_StopSpeak: function () {
    try {
      var A = window.__jmmAudio;
      if (A) A.stopAudio();
    } catch (e) {}
  }
});