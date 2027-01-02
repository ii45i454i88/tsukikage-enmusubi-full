/*
 * 月影缘结 · 网页版情感语音合成（主线程控制 / 播放 / 设置面板）
 * 对外接口（Unity WebGL 通过 .jslib 调用）：
 *   window.TsukiCosy.speak(who, text, emo)   —— 朗读一句台词（会打断上一句）
 *   window.TsukiCosy.stop()                  —— 停止朗读
 *   window.TsukiCosy.setEnabled(bool)        —— 开关
 * 引擎：CosyVoice3-0.5B 在 Web Worker 中按需拉取并推理；模型未加载时自动退回浏览器 speechSynthesis。
 */
(function () {
  'use strict';

  var VERSION = '4.2.8';
  var ROOT = 'tts/';
  var STORE_KEY = 'tsuki_tts_settings_v1';
  var CACHE_NAME = 'tsukikage-cosyvoice3-v1';
  var MODEL_BASE = 'https://modelscope.cn/models/HZYgrandma/cosyvoice3-0.5b-zh-v1/resolve/master/';

  // V4.2.8：角色声线固定为 CosyVoice3 的三条声线（芭芭拉 / 哥伦比娅 / 派蒙），每个角色（含旁白）都可任选其一。
  var VOICE_CHOICES = [
    { id: 'hydro_083', key: 'barbara', label: '芭芭拉' },
    { id: 'hydro_022', key: 'columbia', label: '哥伦比娅' },
    { id: 'paimon', key: 'paimon', label: '派蒙' }
  ];
  var VOICE_IDS = VOICE_CHOICES.map(function (v) { return v.id; });
  // 浏览器自带朗读回退时的音高/语速模拟（CosyVoice3 未加载时使用）
  var VOICE_PROSODY = {
    hydro_083: { pitch: 1.22, rate: 1.02 },
    hydro_022: { pitch: 0.95, rate: 0.92 },
    paimon: { pitch: 1.5, rate: 1.12 }
  };
  var DEFAULT_SETTINGS = {
    enabled: true,
    autoLoad: false,
    readNarration: true,
    speed: 1.0,
    volume: 0.85,
    voices: { '小穗': 'hydro_083', '悠': 'hydro_022', '小汐': 'paimon', '旁白': 'hydro_022', '*': 'hydro_083' }
  };

  var ELEMENT_LABEL = { pyro: '火', hydro: '水', anemo: '风', electro: '雷', dendro: '草', cryo: '冰', geo: '岩', other: '其他' };
  var EMO_INSTRUCT = {
    smile: '用开心、温柔的语气说',
    happy: '用开心、明快的语气说',
    shy: '用害羞、轻声的语气说',
    sad: '用难过、失落的语气说',
    surprise: '用惊讶的语气说',
    angry: '用有点生气的语气说',
    gentle: '用温柔、柔和的语气说',
    neutral: '用自然、口语化的语气说'
  };

  // ------------------------------------------------------------------ 设置
  function loadSettings() {
    var s = JSON.parse(JSON.stringify(DEFAULT_SETTINGS));
    try {
      var raw = localStorage.getItem(STORE_KEY);
      if (raw) {
        var o = JSON.parse(raw);
        if (o && typeof o === 'object') {
          if (typeof o.enabled === 'boolean') s.enabled = o.enabled;
          if (typeof o.autoLoad === 'boolean') s.autoLoad = o.autoLoad;
          if (typeof o.readNarration === 'boolean') s.readNarration = o.readNarration;
          if (typeof o.speed === 'number' && isFinite(o.speed)) s.speed = Math.min(1.4, Math.max(0.7, o.speed));
          if (typeof o.volume === 'number' && isFinite(o.volume)) s.volume = Math.min(1, Math.max(0, o.volume));
          if (o.voices && typeof o.voices === 'object') {
            // 旧版存的是 122 声线里的任意 id；V4.2.8 起只接受三条声线，其余自动回到该角色默认声线
            for (var k in s.voices) if (VOICE_IDS.indexOf(o.voices[k]) >= 0) s.voices[k] = o.voices[k];
          }
        }
      }
    } catch (e) { /* ignore */ }
    return s;
  }
  var settings = loadSettings();
  function saveSettings() { try { localStorage.setItem(STORE_KEY, JSON.stringify(settings)); } catch (e) { /* ignore */ } }

  // ------------------------------------------------------------------ 状态
  var voicesMeta = null;       // 数组
  var voicesById = {};
  var voicesMetaPromise = null;
  var roleCache = new Map();
  var worker = null;
  var workerReady = false;
  var modelState = 'idle';     // idle | loading | ready | error
  var backend = '';            // webgpu | wasm
  var modelInfo = null;
  var progressStage = '';
  var progressRatio = 0;
  var lastError = '';
  var jobSeq = 0;
  var activeJob = null;
  var jobInfo = null;
  var synthBusy = false;
  var queue = [];
  var speakEpoch = 0;
  var audioCtx = null;
  var sources = new Set();
  var gains = new Set();
  var playCursor = 0;
  var speaking = false;
  var fallbackHintShown = false;
  var liveInfo = '';
  var panelOpen = false;

  // ------------------------------------------------------------------ 工具
  function $(id) { return document.getElementById(id); }
  function toast(msg, ms) {
    if (typeof window.showWebToast === 'function') window.showWebToast(msg, ms);
    else console.log('[TsukiTTS] ' + msg);
  }
  var _hfBuf = new ArrayBuffer(4), _hfF = new Float32Array(_hfBuf), _hfU = new Uint32Array(_hfBuf);
  function hfToF32(h) {
    var sign = (h & 0x8000) << 16, exp = (h & 0x7c00) >>> 10, frac = h & 0x03ff;
    if (exp === 0) {
      if (frac === 0) { _hfU[0] = sign; return _hfF[0]; }
      var e = -14, f = frac;
      while ((f & 0x0400) === 0) { f <<= 1; e -= 1; }
      _hfU[0] = sign | ((e + 127) << 23) | ((f & 0x03ff) << 13);
      return _hfF[0];
    }
    if (exp === 31) { _hfU[0] = sign | 0x7f800000 | (frac << 13); return _hfF[0]; }
    _hfU[0] = sign | ((exp + 112) << 23) | (frac << 13);
    return _hfF[0];
  }

  // ------------------------------------------------------------------ 声线库
  function loadVoicesMeta() {
    if (voicesMetaPromise) return voicesMetaPromise;
    voicesMetaPromise = fetch(ROOT + 'voices/voices.json')
      .then(function (r) { if (!r.ok) throw new Error('HTTP ' + r.status); return r.json(); })
      .then(function (list) {
        if (!Array.isArray(list)) throw new Error('voices.json 格式不正确');
        voicesMeta = list;
        voicesById = {};
        list.forEach(function (v) { voicesById[v.id] = v; });
        return list;
      })
      .catch(function (e) {
        console.warn('[TsukiTTS] 读取声线清单失败：', e);
        voicesMetaPromise = null;
        return null;
      });
    return voicesMetaPromise;
  }

  function parseRoleBin(buf, meta) {
    var dv = new DataView(buf);
    var magic = String.fromCharCode(dv.getUint8(0), dv.getUint8(1), dv.getUint8(2), dv.getUint8(3));
    if (magic !== 'SJVF') throw new Error('声线特征文件格式不正确');
    var tokenCount = dv.getUint32(8, true);
    var featFrames = dv.getUint32(12, true);
    var speaker = new Float32Array(buf.slice(16, 16 + 192 * 4));
    var ptOff = 16 + 192 * 4;
    var promptToken = new Int32Array(buf.slice(ptOff, ptOff + tokenCount * 4));
    var pfOff = ptOff + tokenCount * 4;
    var half = new Uint16Array(buf.slice(pfOff, pfOff + featFrames * 80 * 2));
    var promptFeat = new Float32Array(featFrames * 80);
    for (var i = 0; i < promptFeat.length; i++) promptFeat[i] = hfToF32(half[i]);
    return {
      id: meta.id,
      promptText: meta.promptText || '',
      promptToken: promptToken,
      promptFeat: promptFeat,
      speaker: speaker,
      promptTokenShape: [1, tokenCount],
      promptFeatShape: [1, featFrames, 80],
      speakerShape: [1, 192]
    };
  }

  function getRole(voiceId) {
    if (!voiceId) voiceId = 'aether';
    if (roleCache.has(voiceId)) return Promise.resolve(roleCache.get(voiceId));
    var p = loadVoicesMeta().then(function () {
      var meta = voicesById[voiceId] || voicesById['aether'];
      if (!meta) throw new Error('未知声线：' + voiceId);
      return fetch(ROOT + 'voices/roles/' + encodeURIComponent(meta.id) + '.bin').then(function (r) {
        if (!r.ok) throw new Error('HTTP ' + r.status);
        return r.arrayBuffer();
      }).then(function (ab) {
        var role = parseRoleBin(ab, meta);
        roleCache.set(role.id, role);
        if (roleCache.size > 20) { var firstKey = roleCache.keys().next().value; if (firstKey !== role.id) roleCache.delete(firstKey); }
        return role;
      });
    });
    return p;
  }

  function pickVoice(who) {
    var v = (who && settings.voices[who]) || (who === '小穗' || who === '悠' || who === '小汐' || who === '旁白' ? DEFAULT_SETTINGS.voices[who] : settings.voices['*'] || DEFAULT_SETTINGS.voices['*']);
    return VOICE_IDS.indexOf(v) >= 0 ? v : DEFAULT_SETTINGS.voices['*'];
  }
  function voiceKeyOf(who) { var id = pickVoice(who); for (var i = 0; i < VOICE_CHOICES.length; i++) if (VOICE_CHOICES[i].id === id) return VOICE_CHOICES[i].key; return 'columbia'; }
  function pickInstruct(emo, text, who) {
    var isNarr = !who || who === '旁白';
    var k = String(emo || '').toLowerCase();
    if (isNarr) {
      var ni = EMO_INSTRUCT[k] || '';
      if (!ni) {
        if (/[！!]+[」”"』）)]*$/.test(text)) ni = '用轻快、带笑意的旁白语气说';
        else if (/^(呜|唉|……她笑着|眼泪)/.test(text) || /(眼泪|哭了|永别|再也)/.test(text)) ni = '用低沉、感伤的旁白语气说';
        else ni = '用平静、柔和的旁白语气说';
      }
      return ni;
    }
    var ins = EMO_INSTRUCT[k] || '';
    if (!ins) {
      if (/[！!]+[」”"』）)]?$/.test(text) && /(吧|呀|哦|啦|呢|嘛)[！!]+[」”"』）)]?$/.test(text)) ins = '用轻快、活泼的语气说';
      else if (/^(呜|唉|唉…|……)/.test(text)) ins = '用略带感伤的语气说';
    }
    return ins;
  }

  // ------------------------------------------------------------------ 文本切块（逐句送入引擎，边合成边播放）
  function splitForSpeech(text) {
    var MAX = 64;
    var parts = [], cur = '';
    var arr = Array.from(String(text || '').trim());
    for (var i = 0; i < arr.length; i++) {
      var ch = arr[i];
      cur += ch;
      if ('。！？!?…；;\n'.indexOf(ch) >= 0) { if (cur.trim()) parts.push(cur.trim()); cur = ''; }
    }
    if (cur.trim()) parts.push(cur.trim());
    var chunks = [], buf = '';
    function flushBuf() { if (buf.trim()) { chunks.push(buf.trim()); buf = ''; } }
    parts.forEach(function (p) {
      var chars = Array.from(p);
      if (chars.length > MAX) {
        flushBuf();
        var rest = chars;
        while (rest.length > 0) {
          if (rest.length <= MAX) { var s = rest.join('').trim(); if (s) chunks.push(s); break; }
          var cut = -1;
          for (var j = MAX - 1; j >= Math.floor(MAX * 0.4); j--) { if ('，,、：:'.indexOf(rest[j]) >= 0) { cut = j + 1; break; } }
          if (cut < 0) cut = MAX;
          var head = rest.slice(0, cut).join('').trim();
          if (head) chunks.push(head);
          rest = rest.slice(cut);
        }
      } else if (Array.from(buf).length + chars.length > MAX) {
        flushBuf(); buf = p;
      } else {
        buf += p;
      }
    });
    flushBuf();
    return chunks.length ? chunks : [String(text || '').trim()];
  }

  // ------------------------------------------------------------------ 音频播放
  function getCtx() {
    if (!audioCtx) {
      var AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return null;
      audioCtx = new AC();
    }
    return audioCtx;
  }
  function unlockAudio() {
    try {
      var ctx = getCtx();
      if (ctx && ctx.state === 'suspended') ctx.resume().catch(function () { });
    } catch (e) { /* ignore */ }
  }
  // 去掉首尾静音（保留少量余量）
  function trimPcm(pcm) {
    var sr = 24000, thr = 0.004;
    var a = 0, b = pcm.length - 1;
    while (a < b && Math.abs(pcm[a]) < thr) a++;
    while (b > a && Math.abs(pcm[b]) < thr) b--;
    a = Math.max(0, a - 600); b = Math.min(pcm.length, b + 600);
    if (b - a < sr * 0.1) return pcm;
    return pcm.subarray(a, b);
  }
  function scheduleAudio(pcm, sr, epoch) {
    if (epoch !== speakEpoch) return;
    var ctx = getCtx();
    if (!ctx) return;
    if (ctx.state === 'suspended') { ctx.resume().catch(function () { }); }
    var trimmed = trimPcm(pcm);
    var buf = ctx.createBuffer(1, trimmed.length, sr);
    buf.copyToChannel(trimmed, 0);
    var src = ctx.createBufferSource();
    src.buffer = buf;
    var gain = ctx.createGain();
    gain.gain.value = Math.min(1, Math.max(0, Number(settings.volume)));
    src.connect(gain); gain.connect(ctx.destination);
    gains.add(gain);
    var now = ctx.currentTime;
    var startAt = Math.max(now + 0.05, playCursor || 0);
    try { src.start(startAt); } catch (e) { try { src.start(); } catch (e2) { gains.delete(gain); return; } }
    playCursor = startAt + buf.duration;
    sources.add(src);
    setSpeaking(true);
    src.onended = function () {
      sources.delete(src); gains.delete(gain);
      if (sources.size === 0) setSpeaking(false);
    };
  }
  function applyGain() {
    var v = Math.min(1, Math.max(0, Number(settings.volume)));
    gains.forEach(function (g) { try { g.gain.value = v; } catch (e) { /* ignore */ } });
  }
  function stopAudio() {
    sources.forEach(function (s) { try { s.stop(); } catch (e) { /* ignore */ } });
    sources.clear(); gains.clear();
    if (audioCtx) { playCursor = 0; }
    playCursor = 0;
    setSpeaking(false);
  }
  function setSpeaking(v) {
    if (speaking === v) return;
    speaking = v;
    var el = $('tts-live');
    if (el) el.textContent = v ? '正在朗读…' : '';
  }
  function interrupt() {
    stopAudio();
    queue = [];
    speakEpoch++;
    if (activeJob && worker) { try { worker.postMessage({ type: 'cancel', jobId: activeJob }); } catch (e) { /* ignore */ } }
    if (window.speechSynthesis) { try { speechSynthesis.cancel(); } catch (e) { /* ignore */ } }
  }

  // ------------------------------------------------------------------ 系统朗读回退
  var sysVoices = [];
  function refreshSysVoices() {
    try { sysVoices = window.speechSynthesis ? speechSynthesis.getVoices() : []; } catch (e) { sysVoices = []; }
  }
  if (window.speechSynthesis) {
    try { refreshSysVoices(); speechSynthesis.onvoiceschanged = refreshSysVoices; } catch (e) { /* ignore */ }
  }
  function fallbackSpeak(who, text, emo) {
    if (!('speechSynthesis' in window)) return;
    try {
      speechSynthesis.cancel();
      var u = new SpeechSynthesisUtterance(String(text || ''));
      u.lang = 'zh-CN';
      var pr = VOICE_PROSODY[pickVoice(who === '旁白' || !who ? '旁白' : who)] || { pitch: 1.0, rate: 1.0 };
      var ek = String(emo || '').toLowerCase();
      var emoMul = ek === 'smile' || ek === 'happy' ? 1.06 : ek === 'sad' ? 0.94 : ek === 'angry' ? 1.04 : 1.0;
      u.pitch = Math.max(0.5, Math.min(2, pr.pitch * (ek === 'smile' || ek === 'happy' ? 1.05 : 1.0)));
      u.rate = Math.min(1.6, Math.max(0.6, settings.speed * pr.rate * emoMul));
      u.volume = Math.min(1, Math.max(0, Number(settings.volume)));
      var zh = sysVoices.filter(function (v) { return /zh|cmn|yue/i.test(v.lang || ''); });
      if (zh.length) u.voice = zh[0];
      u.onend = function () { setSpeaking(false); };
      u.onerror = function () { setSpeaking(false); };
      setSpeaking(true);
      speechSynthesis.speak(u);
    } catch (e) { /* ignore */ }
  }
  function hintEngineNotReady() {
    if (fallbackHintShown) return;
    fallbackHintShown = true;
    toast('语音模型尚未加载：先用浏览器自带朗读。点底部「语音」→「加载 CosyVoice3 语音模型」可启用高音质情感语音（首次约 1.1GB，之后自动缓存）。', 9000);
  }

  // ------------------------------------------------------------------ Worker 通信
  function ensureWorker() {
    if (worker) return worker;
    worker = new Worker(new URL(ROOT + 'cosyvoice3.worker.js', location.href).href, { type: 'module' });
    worker.onmessage = onWorkerMessage;
    worker.onerror = function (ev) {
      console.warn('[TsukiTTS] worker error', ev);
      workerReady = false;
      if (modelState === 'loading') { modelState = 'error'; lastError = '语音引擎脚本出错：' + (ev.message || ev.type || '未知错误'); updatePanel(); }
    };
    return worker;
  }

  function loadModel(forceWasm) {
    if (modelState === 'loading' || modelState === 'ready') return;
    modelState = 'loading';
    progressStage = '准备语音引擎…';
    progressRatio = 0;
    lastError = '';
    updatePanel();
    try {
      ensureWorker().postMessage({ type: 'init', modelBase: MODEL_BASE, forceWasm: !!forceWasm });
    } catch (e) {
      modelState = 'error'; lastError = String(e && e.message || e); updatePanel();
    }
  }

  function synthDirect(text, voiceId, instruct, speed) {
    return new Promise(function (resolve, reject) {
      if (modelState !== 'ready') { reject(new Error('语音模型尚未加载')); return; }
      interrupt();
      var epoch = ++speakEpoch;
      queue = [{ text: text, who: '', emo: '', epoch: epoch, voiceId: voiceId, instruct: instruct, speed: speed, direct: true, resolve: resolve, reject: reject, pcmParts: [] }];
      pumpQueue();
    });
  }

  function pumpQueue() {
    if (synthBusy) return;
    var item = queue.shift();
    if (!item || item.epoch !== speakEpoch) return;
    synthBusy = true;
    getRole(item.voiceId || pickVoice(item.who)).then(function (role) {
      if (item.epoch !== speakEpoch) { synthBusy = false; return; }
      var jobId = 'j' + (++jobSeq);
      activeJob = jobId;
      jobInfo = item;
      liveInfo = '合成中…';
      var instruct = item.instruct !== undefined ? item.instruct : pickInstruct(item.emo, item.text, item.who || (item.direct ? '' : ''));
      var speed = item.speed !== undefined ? item.speed : settings.speed;
      worker.postMessage({
        type: 'synth', jobId: jobId, text: item.text, speed: speed, instruct: instruct, seed: undefined,
        role: {
          promptText: role.promptText, promptToken: role.promptToken, promptFeat: role.promptFeat, speaker: role.speaker,
          promptTokenShape: role.promptTokenShape, promptFeatShape: role.promptFeatShape, speakerShape: role.speakerShape
        }
      });
    }).catch(function (e) {
      synthBusy = false; activeJob = null;
      console.warn('[TsukiTTS] 准备声线失败：', e);
      if (item.direct) { if (item.reject) item.reject(e); }
      else { fallbackSpeak(item.who, item.text, item.emo); }
      pumpQueue();
    });
  }

  function onWorkerMessage(ev) {
    var m = ev.data;
    if (!m || typeof m !== 'object') return;
    if (m.type === 'progress') {
      progressStage = m.stage || progressStage;
      if (typeof m.ratio === 'number') progressRatio = Math.max(0, Math.min(1, m.ratio));
      updatePanel();
    } else if (m.type === 'ready') {
      workerReady = true;
      modelState = 'ready';
      backend = m.backend || 'wasm';
      modelInfo = m;
      progressRatio = 1;
      progressStage = '';
      settings.autoLoad = true; saveSettings();
      updatePanel();
      toast('CosyVoice3 语音引擎已就绪（' + (backend === 'webgpu' ? 'WebGPU 加速' : 'CPU 兼容模式') + (m.cached ? '，读取本地缓存' : '，已缓存到浏览器') + '）。现在开始逐句朗读角色台词。', 6500);
    } else if (m.type === 'synthProgress') {
      window.__ttsProbe = { phase: m.phase, index: m.index, total: m.total, tokens: m.tokens || 0, ts: Date.now() };
      if (m.jobId === activeJob) {
        if (m.phase === 'decode') liveInfo = '正在生成语音（第 ' + m.index + '/' + m.total + ' 句，已生成 ' + (m.tokens || 0) + ' 个音节）…';
        else if (m.phase === 'flow') liveInfo = '正在合成声波（' + (m.tokens || 0) + ' 个音节）…';
        else liveInfo = '正在准备语音（第 ' + m.index + '/' + m.total + ' 句）…';
        var el = $('tts-live');
        if (el && panelOpen) el.textContent = liveInfo;
      }
    } else if (m.type === 'audio') {
      if (m.jobId === activeJob && jobInfo) {
        var pcm = new Float32Array(m.pcm);
        if (jobInfo.direct) { jobInfo.pcmParts.push(pcm); }
        scheduleAudio(pcm, m.sampleRate || 24000, jobInfo.epoch);
      }
    } else if (m.type === 'done') {
      if (m.jobId === activeJob) {
        var item = jobInfo;
        synthBusy = false; activeJob = null; jobInfo = null; liveInfo = '';
        if (item && item.direct) {
          var total = 0, k;
          for (k = 0; k < item.pcmParts.length; k++) total += item.pcmParts[k].length;
          var all = new Float32Array(total), off = 0;
          for (k = 0; k < item.pcmParts.length; k++) { all.set(item.pcmParts[k], off); off += item.pcmParts[k].length; }
          if (item.resolve) item.resolve({ pcm: all, samples: m.samples, elapsedMs: m.elapsedMs, tokens: m.tokens, count: m.count, sampleRate: m.sampleRate, backend: m.backend, timings: m.timings });
        }
        pumpQueue();
      }
    } else if (m.type === 'cancelled') {
      if (m.jobId === activeJob) {
        var ci = jobInfo;
        synthBusy = false; activeJob = null; jobInfo = null; liveInfo = '';
        if (ci && ci.direct && ci.reject) ci.reject(new Error('cancelled'));
        pumpQueue();
      }
    } else if (m.type === 'error') {
      if (m.jobId === undefined || m.jobId === null || m.jobId === activeJob) {
        var ei = jobInfo;
        synthBusy = false; activeJob = null; jobInfo = null; liveInfo = '';
        console.warn('[TsukiTTS] worker error:', m.code, m.detail);
        if (m.code === 'OUT_OF_MEMORY' || /out of memory|allocation/i.test(String(m.detail || ''))) {
          lastError = '显存/内存不足：' + m.detail;
        } else if (modelState === 'loading' || m.code === 'DOWNLOAD_FAILED' || m.code === 'PACK_NOT_FOUND') {
          modelState = 'error'; lastError = String(m.detail || m.code || '加载失败');
        }
        updatePanel();
        if (ei && ei.direct) { if (ei.reject) ei.reject(new Error(String(m.detail || m.code || '语音合成失败'))); }
        else if (ei) { fallbackSpeak(ei.who, ei.text, ei.emo); }
        pumpQueue();
      }
    }
  }

  // ------------------------------------------------------------------ 对外朗读 API
  function speak(who, text, emo, force) {
    try {
      if (!settings.enabled && !force) return;
      who = String(who == null ? '' : who).trim();
      text = String(text == null ? '' : text).trim();
      if (!text) return;
      var isNarration = (!who || who === '旁白');
      if (isNarration && !settings.readNarration && !force) return;
      if (isNarration) who = '旁白';
      interrupt();
      var epoch = ++speakEpoch;
      if (modelState === 'ready' && workerReady) {
        var chunks = splitForSpeech(text);
        queue = chunks.map(function (t) { return { text: t, who: who, emo: emo, epoch: epoch }; });
        if (!panelOpen) { var lv = $('tts-live'); if (lv) lv.textContent = ''; }
        pumpQueue();
      } else {
        fallbackSpeak(who, text, emo);
        hintEngineNotReady();
      }
    } catch (e) { console.warn('[TsukiTTS] speak error', e); }
  }

  // ------------------------------------------------------------------ 面板
  function voiceOptionsHtml(selected) {
    // V4.2.8：只提供三条 CosyVoice3 声线
    if (VOICE_IDS.indexOf(selected) < 0) selected = VOICE_IDS[0];
    var html = '';
    VOICE_CHOICES.forEach(function (c) {
      var meta = voicesById && voicesById[c.id];
      var sub = meta && meta.subtitle ? meta.subtitle : (c.id === 'paimon' ? '最好的伙伴 · 应急食品' : 'CosyVoice3 声线');
      html += '<option value="' + c.id + '"' + (c.id === selected ? ' selected' : '') + '>' + escapeHtml(c.label + ' · ' + sub) + '</option>';
    });
    return html;
  }
  function escapeHtml(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }

  function buildPanel() {
    if ($('tsuki-tts-panel')) return;
    var panel = document.createElement('div');
    panel.id = 'tsuki-tts-panel';
    panel.className = 'tts-panel';
    panel.setAttribute('hidden', '');
    panel.innerHTML = [
      '<div class="tts-head">',
      '  <div class="tts-title">语音朗读 <span class="tts-badge" id="tts-badge">未加载</span></div>',
      '  <button class="tts-close" id="tts-close" type="button" title="收起">×</button>',
      '</div>',
      '<div class="tts-row"><label class="tts-switch"><input type="checkbox" id="tts-enabled"><span>开启台词语音朗读</span></label></div>',
      '<div class="tts-note" id="tts-status-text"></div>',
      '<div class="tts-progress"><div class="tts-progress-fill" id="tts-progress-fill"></div></div>',
      '<div class="tts-row tts-btns">',
      '  <button id="tts-load" class="tts-btn primary" type="button">加载 CosyVoice3 语音模型</button>',
      '  <button id="tts-test" class="tts-btn" type="button">试听</button>',
      '</div>',
      '<div class="tts-sec-title">角色声线（芭芭拉 / 哥伦比娅 / 派蒙）</div>',
      '<label class="tts-field"><span>小穗</span><select id="tts-voice-shio"></select></label>',
      '<label class="tts-field"><span>悠</span><select id="tts-voice-yu"></select></label>',
      '<label class="tts-field"><span>小汐</span><select id="tts-voice-xi"></select></label>',
      '<label class="tts-field"><span>旁白</span><select id="tts-voice-narr"></select></label>',
      '<div class="tts-sec-title">朗读参数</div>',
      '<label class="tts-field"><span>角色音量 <b id="tts-volume-val">85%</b></span><input type="range" id="tts-volume" min="0" max="1" step="0.05"></label>',
      '<label class="tts-field"><span>语速 <b id="tts-speed-val">1.00×</b></span><input type="range" id="tts-speed" min="0.7" max="1.4" step="0.05"></label>',
      '<div class="tts-row"><label class="tts-switch"><input type="checkbox" id="tts-narration"><span>朗读旁白（旁白也使用上面选中的声线）</span></label></div>',
      '<div class="tts-live" id="tts-live"></div>',
      '<div class="tts-foot"><span id="tts-engine-info">引擎：CosyVoice3</span><button class="tts-link" id="tts-reset" type="button">恢复默认</button></div>'
    ].join('');
    document.body.appendChild(panel);

    $('tts-close').addEventListener('click', function () { togglePanel(false); });
    $('tts-enabled').addEventListener('change', function (e) {
      settings.enabled = !!e.target.checked; saveSettings();
      if (!settings.enabled) interrupt();
    });
    $('tts-narration').addEventListener('change', function (e) { settings.readNarration = !!e.target.checked; saveSettings(); });
    $('tts-speed').addEventListener('input', function (e) {
      settings.speed = Math.min(1.4, Math.max(0.7, parseFloat(e.target.value) || 1)); saveSettings();
      $('tts-speed-val').textContent = settings.speed.toFixed(2) + '×';
    });
    $('tts-volume').addEventListener('input', function (e) {
      settings.volume = Math.min(1, Math.max(0, parseFloat(e.target.value)));
      if (!isFinite(settings.volume)) settings.volume = 0.85;
      saveSettings(); applyGain();
      $('tts-volume-val').textContent = Math.round(settings.volume * 100) + '%';
    });
    $('tts-load').addEventListener('click', function () { loadModel(false); });
    $('tts-test').addEventListener('click', function () {
      var line = '你好呀，我是小穗。今天的海风很温柔，要不要一起去海边走走？';
      speak('小穗', line, 'smile', true);
    });
    $('tts-reset').addEventListener('click', function () {
      settings = JSON.parse(JSON.stringify(DEFAULT_SETTINGS));
      settings.autoLoad = (modelState === 'ready');
      saveSettings(); applyGain(); syncPanel();
    });
    function bindSelect(id, key) {
      $(id).addEventListener('change', function (e) {
        if (VOICE_IDS.indexOf(e.target.value) < 0) return;
        settings.voices[key] = e.target.value; saveSettings();
      });
    }
    bindSelect('tts-voice-shio', '小穗'); bindSelect('tts-voice-yu', '悠'); bindSelect('tts-voice-xi', '小汐'); bindSelect('tts-voice-narr', '旁白');
    loadVoicesMeta().then(function () { if (voicesMeta) { fillVoiceSelects(); } });
    fillVoiceSelects();
  }

  function fillVoiceSelects() {
    var map = { 'tts-voice-shio': '小穗', 'tts-voice-yu': '悠', 'tts-voice-xi': '小汐', 'tts-voice-narr': '旁白' };
    Object.keys(map).forEach(function (id) {
      var el = $(id); if (!el) return;
      var want = settings.voices[map[id]];
      el.innerHTML = voiceOptionsHtml(want);
      el.value = VOICE_IDS.indexOf(want) >= 0 ? want : VOICE_IDS[0];
    });
  }

  function togglePanel(force) {
    buildPanel();
    var panel = $('tsuki-tts-panel');
    panelOpen = force === undefined ? !panelOpen : !!force;
    if (panelOpen) panel.removeAttribute('hidden'); else panel.setAttribute('hidden', '');
    var btn = $('unity-tts-btn');
    if (btn) btn.classList.toggle('active', panelOpen);
    if (panelOpen) { unlockAudio(); loadVoicesMeta(); syncPanel(); updatePanel(); }
  }

  function syncPanel() {
    var e = $('tts-enabled'); if (e) e.checked = !!settings.enabled;
    var n = $('tts-narration'); if (n) n.checked = !!settings.readNarration;
    var sp = $('tts-speed'); if (sp) sp.value = settings.speed;
    var spv = $('tts-speed-val'); if (spv) spv.textContent = Number(settings.speed).toFixed(2) + '×';
    var vo = $('tts-volume'); if (vo) vo.value = settings.volume;
    var vov = $('tts-volume-val'); if (vov) vov.textContent = Math.round(Number(settings.volume) * 100) + '%';
    fillVoiceSelects();
  }

  function updatePanel() {
    var badge = $('tts-badge'), st = $('tts-status-text'), fill = $('tts-progress-fill'), loadBtn = $('tts-load'), info = $('tts-engine-info');
    if (!badge) return;
    badge.className = 'tts-badge';
    if (modelState === 'idle') {
      badge.textContent = '未加载'; badge.classList.add('idle');
      st.textContent = '当前使用浏览器自带朗读（音色较机械、部分设备没有中文语音）。点下方按钮加载 CosyVoice3 情感语音模型：首次约需下载 1.1GB（约 1~3 分钟，视网速而定），完成后缓存在浏览器里，之后自动复用。';
      fill.style.width = '0%';
      if (loadBtn) { loadBtn.disabled = false; loadBtn.textContent = '加载 CosyVoice3 语音模型'; }
      if (info) info.textContent = '引擎：CosyVoice3-0.5B（WebGPU / CPU 自适应）';
    } else if (modelState === 'loading') {
      badge.textContent = '加载中 ' + Math.round(progressRatio * 100) + '%'; badge.classList.add('loading');
      var txt = progressStage || '正在加载…';
      if (progressRatio > 0 && /下载/.test(txt)) txt += '　' + Math.round(progressRatio * 100) + '%';
      st.textContent = txt;
      fill.style.width = Math.round(progressRatio * 100) + '%';
      if (loadBtn) { loadBtn.disabled = true; loadBtn.textContent = '正在加载语音模型…'; }
    } else if (modelState === 'ready') {
      badge.textContent = backend === 'webgpu' ? '就绪 · WebGPU' : '就绪 · CPU'; badge.classList.add('ready');
      st.textContent = 'CosyVoice3 已就绪' + (backend === 'wasm' ? '（当前为 CPU 兼容模式，合成较慢）' : '（显卡加速）') + '。进入剧情后，每一句台词（含旁白）都会按所选声线与情绪朗读；小穗 / 悠 / 小汐 / 旁白可分别挑选芭芭拉、哥伦比娅、派蒙三条声线。';
      fill.style.width = '100%';
      if (loadBtn) { loadBtn.disabled = true; loadBtn.textContent = '语音模型已加载'; }
      if (info) {
        var ms = modelInfo && modelInfo.initMs ? ' · 初始化 ' + Math.round(modelInfo.initMs / 1000) + 's' : '';
        info.textContent = '引擎：CosyVoice3-0.5B · ' + (backend === 'webgpu' ? 'WebGPU' : 'CPU') + (modelInfo && modelInfo.fallback ? '（WebGPU 回退：' + modelInfo.fallback + '）' : '') + ms;
      }
    } else {
      badge.textContent = '加载失败'; badge.classList.add('error');
      st.textContent = '语音模型加载失败：' + (lastError || '未知错误') + '　请检查网络后重试（模型来自公开仓库，需能访问 modelscope.cn）。';
      fill.style.width = '0%';
      if (loadBtn) { loadBtn.disabled = false; loadBtn.textContent = '重新加载 CosyVoice3 语音模型'; }
    }
  }

  function bindGlobal() {
    buildPanel();
    var resume = function () { unlockAudio(); };
    document.addEventListener('pointerdown', resume, true);
    document.addEventListener('keydown', resume, true);
    document.addEventListener('touchstart', resume, true);
    syncPanel(); updatePanel();
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', bindGlobal);
  else bindGlobal();

  // ------------------------------------------------------------------ 启动时自动加载（用户曾成功加载过则自动复用缓存）
  (function autoBoot() {
    var wants = !!settings.autoLoad;
    if (!wants) {
      // 即使 autoLoad 为 false，也探测一次缓存：如果模型分片完整在浏览器里，就直接加载
      (async function () {
        try {
          if (typeof caches === 'undefined') return;
          var cache = await caches.open(CACHE_NAME);
          var r = await cache.match(new URL('f/manifest.json', 'https://cosyvoice3.tsukikage.local/model/').href);
          if (r && settings.enabled) loadModel(false);
        } catch (e) { /* ignore */ }
      })();
    } else if (settings.enabled) {
      // 等 loadVoicesMeta 完成再开始也不迟；这里稍作延迟避免抢占首屏带宽
      /* V5.1.0: 自动加载已禁用（改为面板手动加载） */
    }
  })();

  // ------------------------------------------------------------------ 导出
  window.TsukiCosy = {
    version: VERSION,
    speak: function (who, text, emo) { speak(who, text, emo, false); },
    stop: function () { interrupt(); },
    setEnabled: function (v) { settings.enabled = !!v; saveSettings(); syncPanel(); },
    // V4.2.8：供 Unity 设置界面同步「角色音量」与「四角色声线」
    setVolume: function (v) { v = Number(v); if (!isFinite(v)) return; settings.volume = Math.min(1, Math.max(0, v)); saveSettings(); applyGain(); syncPanel(); },
    setRoleVoice: function (who, id) {
      // id 可为 CosyVoice3 声线 id（hydro_083/hydro_022/paimon）或短名（barbara/columbia/paimon）
      var vid = id;
      for (var i = 0; i < VOICE_CHOICES.length; i++) if (VOICE_CHOICES[i].key === id) vid = VOICE_CHOICES[i].id;
      if (VOICE_IDS.indexOf(vid) < 0) return false;
      var k = (who === '小穗' || who === '悠' || who === '小汐' || who === '旁白') ? who : '*';
      settings.voices[k] = vid; saveSettings(); fillVoiceSelects();
      return true;
    },
    getVoices: function () { return VOICE_CHOICES.map(function (v) { return { id: v.id, key: v.key, label: v.label }; }); },
    loadModel: function (forceWasm) { loadModel(forceWasm); },
    openPanel: function () { togglePanel(true); },
    _synth: synthDirect,
    _splitForSpeech: splitForSpeech,
    _pickInstruct: pickInstruct,
    get state() {
      return {
        version: VERSION, modelState: modelState, backend: backend, workerReady: workerReady,
        settings: JSON.parse(JSON.stringify(settings)), speaking: speaking, activeJob: activeJob,
        progressStage: progressStage, progressRatio: progressRatio, lastError: lastError,
        voicesCount: voicesMeta ? voicesMeta.length : 0
      };
    }
  };
})();