// v1.9：CosyVoice3（提瓦特神之嘴 122 角色音色）网页端控制器。
// 设计要点：
//  - 不在游戏包里内置任何模型权重 / ORT / 角色音色特征；全部在用户选中 CosyVoice3 并首次发言时按需拉取。
//  - 推理 worker、ORT 与角色特征通过同源 /api/toy/* 代理获取（静态服务器需带代理，见 tools/serve-webgl.ps1）；
//    CosyVoice3 0.5B 量化 ONNX（约 1.18GB）由 worker 从 ModelScope 拉取并写入浏览器 Cache Storage（缓存名 teyvat-gramophone-cosyvoice3-v1）。
//  - 角色 .bin 特征（SJVF 格式，几十 KB）由本控制器拉取后缓存到 Cache Storage（jmm-cosy-roles-v1），下次免下载。
//  - 任意失败（无 WebGPU、无代理、离线、内存不足……）自动回退到 v1.8 的内置声线/浏览器语音，绝不静音。
mergeInto(LibraryManager.library, {
  // C# WebSpeechBridge 在调用 Status/Start/Speak/Stop 前会先调用 JMM_WebCosy_Init。
  JMM_WebCosy_Init: function () {
    try {
      if (window.__jmmCosyLib) return;
    var JmmCosy = {
        instance: null,
        TOY: '/api/toy/',
        MODEL_ID: 'cosyvoice3-0.5b-zh-dit-q8-v1',
        MODEL_BASE: 'https://modelscope.cn/models/HZYgrandma/cosyvoice3-0.5b-zh-v1/resolve/master/',
        ROLE_CACHE: 'jmm-cosy-roles-v1',
    
        get: function () {
          if (!JmmCosy.instance) JmmCosy.instance = JmmCosy.create();
          return JmmCosy.instance;
        },
    
        create: function () {
          var C = {
            worker: null,
            state: 1, // 1 未加载 / 2 加载中 / 3 已就绪 / 4 失败
            backend: '',
            modelCached: false,
            error: '',
            roleCache: {},
            currentRoleId: '',
            job: null,
            jobSeq: 0,
            audioEl: null,
            audioUrl: '',
            ctx: null,
            src: null,
            // v2.0.1：进度阶段 / 错误类型 / 播放状态 / 看门狗（用于 UI 实时状态与无 WebGPU 快速失败）
            stage: '',
            stageAt: 0,
            ratio: 0,
            doneSeq: 0,
            playing: false,
            errorKind: 0,
            watchTimer: 0
          };
    
          C.status = function () {
            try {
              if (typeof Worker === 'undefined' || typeof fetch === 'undefined') return 0;
              return C.state;
            } catch (e) { return 0; }
          };
    
          C.log = function () {
            try {
              if (window.console && console.info) console.info.apply(console, ['[JmmCosy]'].concat(Array.prototype.slice.call(arguments)));
            } catch (e) {}
          };
    
          C.stopAudio = function () {
            C.playing = false;
            try { if (C.src) { C.src.onended = null; C.src.stop(); } } catch (e) {}
            C.src = null;
            try { if (C.audioEl) { C.audioEl.onended = null; C.audioEl.pause(); } } catch (e2) {}
            C.audioEl = null;
            try { if (C.audioUrl) URL.revokeObjectURL(C.audioUrl); } catch (e3) {}
            C.audioUrl = '';
          };
    
          C.cancelJob = function () {
            var j = C.job;
            C.job = null;
            if (!j) return;
            try { if (C.worker) C.worker.postMessage({ type: 'cancel', jobId: j.id }); } catch (e) {}
          };
    
          C.resetWorker = function () {
            try { if (C.watchTimer) { clearInterval(C.watchTimer); } } catch (eT) {}
            C.watchTimer = 0;
            C.playing = false;
            try { if (C.worker) { C.worker.onmessage = null; C.worker.onerror = null; C.worker.terminate(); } } catch (e) {}
            C.worker = null;
            C.currentRoleId = '';
          };
    
          C.fail = function (msg, kind) {
            C.error = String(msg || '未知错误');
            C.errorKind = kind || 4;
            C.state = 4;
            C.log('failed: ' + C.error);
          };

          C.timeoutFail = function (msg, kind) {
            var job = C.job;
            C.job = null;
            C.fail(msg, kind);
            C.resetWorker();
            if (job) C.fallback(job.text);
          };

          // v2.0.1：看门狗——无 WebGPU 时 worker 的 CPU 预热在 8 核 CPU 上 14 分钟仍未完成，
          // 不能无限转圈：CPU 自检超过 90 秒或引擎预热超过 5 分钟就快速失败并回退内置声线。
          C.tick = function () {
            try {
              var now = Date.now();
              if (C.state === 2) {
                var s = C.stage || '';
                var since = now - (C.stageAt || now);
                if (s.indexOf('CPU') >= 0 && since > 90000) {
                  C.timeoutFail('当前设备没有可用的 WebGPU，CosyVoice3 的 CPU 推理过慢，已自动回退内置声线。', 1);
                } else if ((s.indexOf('预热') >= 0 || s.indexOf('初始化') >= 0) && since > 300000) {
                  C.timeoutFail('CosyVoice3 引擎预热超时，已自动回退内置声线。', 3);
                }
              } else if (C.state === 3 && C.job && C.job.sent) {
                var idle = now - (C.job.lastAt || C.job.sentAt || now);
                if (idle > 600000) {
                  C.timeoutFail('CosyVoice3 合成超时，已自动回退内置声线。', 3);
                }
              }
            } catch (e) {}
          };

          // v2.0.1：供 Unity 设置页实时显示的状态码：
          // 0 未开始 / 1 连接推理线程 / 2 下载校验模型 / 3 加载词表与角色特征 / 4 初始化声学模块 /
          // 5 预热试音 / 6 已就绪 / 7 合成中 / 8 播放中 / 9 试听完成 / 10 失败
          C.uiStage = function () {
            if (C.state === 4) return 10;
            if (C.state === 1) return 0;
            if (C.state === 2) {
              var s = C.stage || '';
              if (s.indexOf('下载') >= 0) return 2;
              if (s.indexOf('词表') >= 0 || s.indexOf('角色特征') >= 0) return 3;
              if (s.indexOf('初始化') >= 0) return 4;
              if (s.indexOf('预热') >= 0 || s.indexOf('验证') >= 0) return 5;
              return 1;
            }
            if (C.state === 3) {
              if (C.playing) return 8;
              if (C.job) return 7;
              if (C.doneSeq > 0) return 9;
              return 6;
            }
            return 0;
          };

          C.uiProgress = function () {
            try { return Math.round(Math.max(0, Math.min(1, C.ratio || 0)) * 100); } catch (e) { return 0; }
          };
    
          C.fallback = function (text) {
            try {
              var A = window.__jmmAudio;
              if (A && typeof A.builtinSpeak === 'function') {
                A.builtinSpeak(text || '', 70, 185, 'f2', 0.01, 5.5, 0, 1.0, 1.12, 1.12);
                return;
              }
              if (A && typeof A.browserSpeak === 'function') {
                A.browserSpeak(text || '', 1.0, 1.12);
                return;
              }
              if (window.speechSynthesis && window.SpeechSynthesisUtterance) {
                var u = new SpeechSynthesisUtterance(text || '');
                u.lang = 'zh-CN';
                window.speechSynthesis.speak(u);
              }
            } catch (e) {}
          };
    
          C.start = function () {
            try {
              if (typeof Worker === 'undefined' || typeof fetch === 'undefined') { C.state = 0; return; }
              if (C.state === 2 || C.state === 3) return;
              // v2.0.1 BUG 修复：加载失败（state=4）后允许再次点击“检测 / 试听”重试，不必刷新页面。
              if (C.state === 4) { C.resetWorker(); C.state = 1; }
              try { if (window.__jmmAudio && window.__jmmAudio.installUnlock) window.__jmmAudio.installUnlock(); } catch (e0) {}
              C.state = 2;
              C.error = '';
              C.errorKind = 0;
              C.stage = '正在检查 WebGPU 支持';
              C.stageAt = Date.now();
              C.ratio = 0;
              C.doneSeq = 0;
              try { if (C.watchTimer) clearInterval(C.watchTimer); } catch (eT) {}
              C.watchTimer = setInterval(function () { C.tick(); }, 1000);

              var failNoGpu = function () {
                var gj = C.job;
                C.job = null;
                C.fail('当前浏览器没有可用的 WebGPU，CosyVoice3 在线语音已自动回退内置声线。', 1);
                C.resetWorker();
                if (gj) C.fallback(gj.text);
              };

              var beginWorker = function () {
                try {
                  if (C.state !== 2) return;
                  C.stage = '正在连接 CosyVoice3 推理线程';
                  C.stageAt = Date.now();
                  var workerUrl = location.origin + JmmCosy.TOY + 'assets/engine.worker-z3sAJ6qF.js';
                  C.worker = new Worker(workerUrl, { type: 'module' });
                  C.worker.onmessage = function (ev) { C.onMessage(ev && ev.data ? ev.data : {}); };
                  C.worker.onerror = function (ev) {
                    var detail = (ev && (ev.message || ev.filename)) ? (ev.message || ev.filename) : 'worker 启动失败（可能是服务器未配置 /api/toy 代理）';
                    var wj = C.job;
                    C.job = null;
                    C.fail('推理线程错误：' + detail, 2);
                    C.resetWorker();
                    if (wj) C.fallback(wj.text);
                  };
                  C.worker.postMessage({
                    type: 'init',
                    restoreOnly: false,
                    modelBaseUrl: JmmCosy.MODEL_BASE,
                    modelId: JmmCosy.MODEL_ID,
                    expectedModelId: JmmCosy.MODEL_ID,
                    pageUrl: location.origin + JmmCosy.TOY,
                    forceWasm: false
                  });
                  C.log('worker started, model=' + JmmCosy.MODEL_ID);
                } catch (eBW) {
                  var ej = C.job;
                  C.job = null;
                  C.fail('无法启动 CosyVoice3：' + (eBW && eBW.message ? eBW.message : eBW), 4);
                  C.resetWorker();
                  if (ej) C.fallback(ej.text);
                }
              };

              // v2.0.1 BUG 修复：无 WebGPU 时 worker 会走 CPU WASM，1.18GB 下载完后卡在
              // “正在验证 CPU 推理引擎”十几分钟不返回；这里先异步探测适配器，没有就立即失败回退。
              var gpu = (typeof navigator !== 'undefined') ? navigator.gpu : null;
              if (!gpu || typeof gpu.requestAdapter !== 'function') { failNoGpu(); return; }
              try {
                gpu.requestAdapter().then(function (adapter) {
                  if (C.state !== 2) return;
                  if (!adapter) { failNoGpu(); return; }
                  beginWorker();
                }, function () { if (C.state === 2) failNoGpu(); });
              } catch (eG) { failNoGpu(); }
            } catch (e) {
              C.fail('无法启动 CosyVoice3：' + (e && e.message ? e.message : e), 4);
            }
          };
    
          C.onMessage = function (m) {
            try {
              if (m.type === 'progress') {
                C.stage = m.stage || C.stage;
                C.stageAt = Date.now();
                C.ratio = (typeof m.ratio === 'number' && isFinite(m.ratio)) ? Math.max(0, Math.min(1, m.ratio)) : 0;
                return;
              }
              if (m.type === 'synthProgress') {
                if (C.job) { C.job.lastAt = Date.now(); C.job.phase = m.phase || ''; }
                return;
              }
              if (m.type === 'ready') {
                C.state = 3;
                C.backend = m.backend || '';
                C.modelCached = !!m.cached;
                C.error = '';
                C.errorKind = 0;
                C.stage = '就绪';
                C.stageAt = Date.now();
                C.ratio = 1;
                C.log('ready backend=' + C.backend + ' cached=' + C.modelCached);
                if (C.job && !C.job.sent) C.dispatch(C.job);
                return;
              }
              if (m.type === 'error') {
                var detail = m.detail || m.code || '';
                var errJob = C.job;
                C.job = null;
                C.fail((m.code || 'ERROR') + (detail ? ('：' + detail) : ''), 2);
                C.resetWorker();
                if (errJob) C.fallback(errJob.text);
                return;
              }
              if (m.type === 'audio') {
                var j = C.job;
                if (!j || m.jobId !== j.id) return;
                j.lastAt = Date.now();
                if (m.pcm && m.pcm.length) j.chunks.push(m.pcm);
                return;
              }
              if (m.type === 'done') {
                var d = C.job;
                if (!d || m.jobId !== d.id) return;
                C.job = null;
                var total = 0;
                for (var i = 0; i < d.chunks.length; i++) total += d.chunks[i].length;
                if (!total) { C.fallback(d.text); return; }
                var pcm = new Float32Array(total);
                var off = 0;
                for (var k = 0; k < d.chunks.length; k++) { pcm.set(d.chunks[k], off); off += d.chunks[k].length; }
                var wav = C.encodeWav(pcm, 24000);
                C.doneSeq++;
                C.playWav(wav, d.text);
                return;
              }
              if (m.type === 'cancelled') {
                return;
              }
            } catch (e) {
              C.fail('处理推理结果失败：' + (e && e.message ? e.message : e), 4);
            }
          };
    
          C.base64 = function (u8) {
            var s = '';
            var step = 0x8000;
            for (var i = 0; i < u8.length; i += step) {
              s += String.fromCharCode.apply(null, u8.subarray(i, Math.min(i + step, u8.length)));
            }
            return btoa(s);
          };
    
          C.encodeWav = function (pcm, sampleRate) {
            var bytes = pcm.length * 2;
            var buf = new ArrayBuffer(44 + bytes);
            var dv = new DataView(buf);
            var w = function (o, s) { for (var i = 0; i < s.length; i++) dv.setUint8(o + i, s.charCodeAt(i)); };
            w(0, 'RIFF'); dv.setUint32(4, 36 + bytes, true); w(8, 'WAVE');
            w(12, 'fmt '); dv.setUint32(16, 16, true); dv.setUint16(20, 1, true); dv.setUint16(22, 1, true);
            dv.setUint32(24, sampleRate, true); dv.setUint32(28, sampleRate * 2, true); dv.setUint16(32, 2, true); dv.setUint16(34, 16, true);
            w(36, 'data'); dv.setUint32(40, bytes, true);
            var p = 44;
            for (var i = 0; i < pcm.length; i++) {
              var v = pcm[i];
              if (v > 1) v = 1; else if (v < -1) v = -1;
              dv.setInt16(p, v < 0 ? v * 0x8000 : v * 0x7fff, true);
              p += 2;
            }
            return new Uint8Array(buf);
          };
    
          C.playWav = function (u8, text) {
            C.stopAudio();
            var tryBlob = function () {
              try {
                var blob = new Blob([u8], { type: 'audio/wav' });
                C.audioUrl = URL.createObjectURL(blob);
                C.audioEl = new Audio(C.audioUrl);
                C.audioEl.volume = 0.9;
                C.audioEl.onended = function () { C.playing = false; };
                C.playing = true;
                var p = C.audioEl.play();
                if (p && p.catch) p.catch(function () { C.playing = false; C.fallback(text); });
              } catch (e) { C.playing = false; C.fallback(text); }
            };
            try {
              var AC = window.AudioContext || window.webkitAudioContext;
              if (!AC) { tryBlob(); return; }
              if (!C.ctx) C.ctx = new AC();
              if (C.ctx.state === 'suspended') { try { C.ctx.resume(); } catch (eR) {} }
              var ab = u8.buffer.slice(u8.byteOffset, u8.byteOffset + u8.byteLength);
              C.ctx.decodeAudioData(ab, function (audioBuf) {
                try {
                  C.src = C.ctx.createBufferSource();
                  C.src.buffer = audioBuf;
                  C.src.connect(C.ctx.destination);
                  C.src.onended = function () { if (C.src === this || C.src) { C.src = null; C.playing = false; } };
                  C.playing = true;
                  C.src.start(0);
                } catch (eS) { tryBlob(); }
              }, function () { tryBlob(); });
            } catch (e) { tryBlob(); }
          };
    
          C.parseRole = function (buf, meta) {
            var dv = new DataView(buf);
            if (buf.byteLength < 784 || dv.getUint8(0) !== 83 || dv.getUint8(1) !== 74 || dv.getUint8(2) !== 86 || dv.getUint8(3) !== 70) {
              throw new Error('音色特征格式无效：' + meta.displayName);
            }
            var tokenCount = dv.getUint32(8, true);
            var featFrames = dv.getUint32(12, true);
            var speakerOff = 16;
            var tokenOff = speakerOff + 768;
            var featOff = tokenOff + tokenCount * 4;
            var expect = featOff + featFrames * 80 * 2;
            if (buf.byteLength !== expect) throw new Error('音色特征长度不匹配：' + meta.displayName);
            var speaker = new Float32Array(buf.slice(speakerOff, tokenOff));
            var promptToken = new Int32Array(buf.slice(tokenOff, tokenOff + tokenCount * 4));
            var half = new Uint16Array(buf.slice(featOff, featOff + featFrames * 80 * 2));
            var promptFeat = new Float32Array(half.length);
            for (var i = 0; i < half.length; i++) {
              var h = half[i];
              var s = (h & 0x8000) ? -1 : 1;
              var e = (h >> 10) & 0x1f;
              var f = h & 0x3ff;
              var v;
              if (e === 0) v = s * Math.pow(2, -14) * (f / 1024);
              else if (e === 31) v = f ? NaN : s * Infinity;
              else v = s * Math.pow(2, e - 15) * (1 + f / 1024);
              promptFeat[i] = v;
            }
            return {
              engine: 'cosyvoice3',
              id: meta.id,
              displayName: meta.displayName,
              promptText: meta.promptText || '',
              promptToken: promptToken,
              promptFeat: promptFeat,
              speaker: speaker,
              promptTokenShape: [1, tokenCount],
              promptFeatShape: [1, featFrames, 80],
              speakerShape: [1, 192]
            };
          };
    
          C.loadRole = function (roleId, promptText, cb) {
            var key = roleId || 'dendro_077';
            if (C.roleCache[key]) { cb(null, C.roleCache[key]); return; }
            // v2.0：角色音色数据随包内置（voices/roles/*.bin，122 个约 5MB），优先同源本地读取；
            // 只有本地缺失时才回退到 /api/toy 代理，纯静态托管也能直接使用全部角色音色。
            var localUrl = location.origin + '/voices/roles/' + encodeURIComponent(key) + '.bin';
            var remoteUrl = location.origin + JmmCosy.TOY + 'voices/roles/' + encodeURIComponent(key) + '.bin';
            var meta = { id: key, displayName: key, promptText: promptText || '' };
            var fetchBest = function () {
              return fetch(localUrl, { cache: 'default' }).then(function (resp) {
                if (resp && resp.ok) return resp;
                return fetch(remoteUrl, { cache: 'default' }).then(function (r2) {
                  if (!r2.ok) throw new Error('角色音色拉取失败 HTTP ' + r2.status + '（本地 voices/roles 与 /api/toy 代理均不可用）');
                  return r2;
                });
              });
            };
            var finish = function (buf) {
              var role = C.parseRole(buf, meta);
              C.roleCache[key] = role;
              return role;
            };
            var fetchAndParse = function () {
              return fetchBest().then(function (resp) { return resp.arrayBuffer(); }).then(finish);
            };
            var p;
            if (typeof caches !== 'undefined' && caches.open) {
              p = caches.open(JmmCosy.ROLE_CACHE).then(function (cache) {
                return cache.match(localUrl).then(function (hit) {
                  if (hit) return hit.arrayBuffer().then(finish);
                  return fetchBest().then(function (resp) {
                    return resp.clone().arrayBuffer().then(function (buf) {
                      try { cache.put(localUrl, resp); } catch (eP) {}
                      return finish(buf);
                    });
                  });
                });
              }).catch(function () { return fetchAndParse(); });
            } else {
              p = fetchAndParse();
            }
            p.then(function (role) { cb(null, role); }, function (err) { cb(err || new Error('角色音色加载失败')); });
          };
    
          C.dispatch = function (job) {
            job.sent = true;
            job.sentAt = Date.now();
            job.lastAt = job.sentAt;
            C.worker.postMessage({
              type: 'synthesize',
              jobId: job.id,
              text: job.text,
              speed: job.speed,
              instruct: job.instruct,
              role: job.role
            });
          };
    
          C.speak = function (text, roleId, promptText, instruct, speed) {
            try {
              text = String(text || '').trim();
              if (!text) return;
              C.stopAudio();
              C.cancelJob();
              C.doneSeq = 0;
              var job = {
                id: ++C.jobSeq,
                text: text,
                roleId: roleId || 'dendro_077',
                promptText: promptText || '',
                instruct: instruct || '',
                speed: (typeof speed === 'number' && isFinite(speed) && speed > 0.2) ? speed : 1.0,
                chunks: [],
                sent: false,
                sentAt: 0,
                lastAt: 0
              };
              C.job = job;
              if (C.state === 1 || C.state === 4) C.start();
              if (C.state === 4 || C.state === 0) { C.job = null; C.fallback(text); return; }
              if (C.state !== 3) return; // 加载中：ready 后自动 dispatch
              C.loadRole(job.roleId, job.promptText, function (err, role) {
                if (C.job !== job) return;
                if (err || !role) {
                  var msg = err && err.message ? err.message : '角色音色加载失败';
                  C.fail(msg);
                  C.job = null;
                  C.fallback(text);
                  return;
                }
                job.role = role;
                if (C.state === 3 && C.worker) C.dispatch(job);
              });
            } catch (e) {
              C.fail('合成失败：' + (e && e.message ? e.message : e));
              C.fallback(text);
            }
          };
    
          C.stop = function () {
            C.cancelJob();
            C.stopAudio();
          };
    
          try { window.__jmmCosy = C; } catch (eW) {}
          return C;
        }
      };
      window.__jmmCosyLib = JmmCosy;
    } catch (e) {}
  },

  JMM_WebCosy_Status: function () {
    try {
      var L = window.__jmmCosyLib;
      return L ? L.get().status() : 1;
    } catch (e) { return 0; }
  },

  // v2.0.1：设置页实时状态用——阶段码（0~10）、下载进度（0~100）、错误类型（1 无 WebGPU / 2 线程或网络 / 3 超时 / 4 其他）。
  JMM_WebCosy_Stage: function () {
    try {
      var L = window.__jmmCosyLib;
      return L ? L.get().uiStage() : 0;
    } catch (e) { return 0; }
  },

  JMM_WebCosy_Progress: function () {
    try {
      var L = window.__jmmCosyLib;
      return L ? L.get().uiProgress() : 0;
    } catch (e) { return 0; }
  },

  JMM_WebCosy_ErrorKind: function () {
    try {
      var L = window.__jmmCosyLib;
      return L ? (L.get().errorKind || 0) : 0;
    } catch (e) { return 0; }
  },

  JMM_WebCosy_Start: function () {
    try {
      var L = window.__jmmCosyLib;
      if (L) L.get().start();
    } catch (e) {}
  },

  JMM_WebCosy_Speak: function (textPtr, roleIdPtr, promptTextPtr, instructPtr, speed) {
    try {
      var L = window.__jmmCosyLib;
      if (!L) return;
      var C = L.get();
      C.start();
      C.speak(UTF8ToString(textPtr) || '', UTF8ToString(roleIdPtr) || '', UTF8ToString(promptTextPtr) || '',
        UTF8ToString(instructPtr) || '', speed);
    } catch (e) {}
  },

  JMM_WebCosy_Stop: function () {
    try {
      var L = window.__jmmCosyLib;
      if (L && L.instance && L.instance.stop) L.instance.stop();
    } catch (e) {}
  }
});
