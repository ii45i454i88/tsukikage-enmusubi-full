/*
 * 月影缘结 · 浏览器端情感语音合成 Worker
 * 引擎：CosyVoice3-0.5B（ONNX：Q8 LLM 解码器 + Q8 DiT + FP32 HiFT 声码器）
 * 特点：
 *   - 按需从模型仓库（默认魔搭 ModelScope）流式拉取约 1.1GB 模型分片，校验 SHA-256 后写入浏览器 CacheStorage，之后离线复用；
 *   - 优先使用 WebGPU 推理，失败自动降级到 WASM（单线程 asyncify）并在合成中途失败时自动重试；
 *   - 接收主线程传来的声线特征（SJVF 解析后的 promptToken / promptFeat / speaker），支持语气指令 instruct。
 * 本文件为独立实现，输入输出协议与公开的 CosyVoice3 ONNX 推理流程一致。
 */

const DEFAULT_MODEL_BASE = 'https://modelscope.cn/models/HZYgrandma/cosyvoice3-0.5b-zh-v1/resolve/master/';
const CACHE_NAME = 'tsukikage-cosyvoice3-v1';
const MODEL_ORIGIN = 'https://cosyvoice3.tsukikage.local/model/';
const realFetch = self.fetch.bind(self);

let ort = null;
let manifest = null;
let cfg = null;
let tokenizer = null;
let speechEmb = null;
let store = null;
let sessDecoder = null, sessPre = null, sessDit = null, sessHift = null;
let backend = null;            // 'webgpu' | 'wasm'
let busy = false;
let currentJob = null;
let cancelled = false;

// ---------------------------------------------------------------------------
// 小工具
// ---------------------------------------------------------------------------
function fail(code, msg) {
  const e = new Error(msg);
  e.code = code;
  return e;
}
function post(m) { self.postMessage(m); }

function makeRandom(seed) {
  let s = ((seed === undefined || seed === null ? (Date.now() ^ Math.floor(Math.random() * 4294967295)) : seed) >>> 0) || 42;
  return function () {
    s = (Math.imul(1664525, s) + 1013904223) >>> 0;
    return s / 4294967296;
  };
}
function makeGaussian(rng) {
  let spare = null;
  return function () {
    if (spare !== null) { const v = spare; spare = null; return v; }
    const u = Math.max(1e-12, rng());
    const v = rng();
    const r = Math.sqrt(-2 * Math.log(u));
    spare = r * Math.sin(2 * Math.PI * v);
    return r * Math.cos(2 * Math.PI * v);
  };
}

// IEEE754 半精度 → 单精度
const _hfBuf = new ArrayBuffer(4);
const _hfF = new Float32Array(_hfBuf);
const _hfU = new Uint32Array(_hfBuf);
function halfToFloat(h) {
  const sign = (h & 0x8000) << 16;
  const exp = (h & 0x7c00) >>> 10;
  let frac = h & 0x03ff;
  if (exp === 0) {
    if (frac === 0) { _hfU[0] = sign; return _hfF[0]; }
    let e = -14;
    while ((frac & 0x0400) === 0) { frac <<= 1; e -= 1; }
    _hfU[0] = sign | ((e + 127) << 23) | ((frac & 0x03ff) << 13);
    return _hfF[0];
  }
  if (exp === 31) { _hfU[0] = sign | 0x7f800000 | (frac << 13); return _hfF[0]; }
  _hfU[0] = sign | ((exp + 112) << 23) | (frac << 13);
  return _hfF[0];
}

async function sha256Hex(u8) {
  if (!(self.crypto && crypto.subtle)) return null;
  const d = await crypto.subtle.digest('SHA-256', u8);
  const b = new Uint8Array(d);
  let s = '';
  for (let i = 0; i < b.length; i++) s += b[i].toString(16).padStart(2, '0');
  return s;
}

// ---------------------------------------------------------------------------
// 文本规范化与切分
// ---------------------------------------------------------------------------
const DIG = ['零', '一', '二', '三', '四', '五', '六', '七', '八', '九'];
const UNITS = ['', '十', '百', '千'];
const BIG = ['', '万', '亿', '兆'];
function digitStr(s) {
  let o = '';
  for (const ch of s) { const d = DIG[Number(ch)]; o += d !== undefined ? d : ch; }
  return o;
}
function sec4(n) {
  let t = '', zero = false;
  for (let p = 0; p < 4 && n > 0; p++) {
    const d = n % 10;
    if (d === 0) { if (t) zero = true; }
    else { t = DIG[d] + UNITS[p] + (zero ? '零' : '') + t; zero = false; }
    n = Math.floor(n / 10);
  }
  return t;
}
function intCn(s) {
  if (!/^\d+$/.test(s)) return s;
  if ((s.length > 1 && s.startsWith('0')) || s.length > 12) return digitStr(s);
  let t = Number(s);
  if (t === 0) return '零';
  if (t >= 10 && t < 20) return '十' + (t % 10 ? DIG[t % 10] : '');
  let out = '', g = 0, needZero = false;
  while (t > 0) {
    const a = t % 10000;
    if (a === 0) { if (out) needZero = true; }
    else {
      const z = needZero ? '零' : '';
      out = sec4(a) + BIG[g] + z + out;
      needZero = a < 1000;
    }
    t = Math.floor(t / 10000);
    g += 1;
  }
  return out.replace(/^一十/u, '十');
}
function numCn(x) {
  const neg = x.startsWith('-');
  const s = neg ? x.slice(1) : x;
  const dot = s.indexOf('.');
  const ip = dot >= 0 ? s.slice(0, dot) : s;
  const fp = dot >= 0 ? s.slice(dot + 1) : '';
  return (neg ? '负' : '') + intCn(ip || '0') + (fp ? '点' + digitStr(fp) : '');
}

function normalizeText(e) {
  let t = String(e == null ? '' : e).replace(/\r\n?/gu, '\n')
    .replace(/[０-９]/gu, (s) => String.fromCharCode(s.charCodeAt(0) - 65248))
    .replace(/％/gu, '%').trim();
  t = t.replace(/(?<!\d)(\d{4})[-/](\d{1,2})[-/](\d{1,2})(?!\d)/gu, (s, y, m, d) => digitStr(y) + '年' + intCn(String(Number(m))) + '月' + intCn(String(Number(d))) + '日');
  t = t.replace(/(?<!\d)(\d{4})年/gu, (s, y) => digitStr(y) + '年');
  t = t.replace(/(?<!\d)(\d{1,2}):(\d{2})(?::(\d{2}))?(?!\d)/gu, (s, h, m, sec) => {
    const hh = Number(h), mm = Number(m), ss = sec === undefined ? 0 : Number(sec);
    if (hh > 23 || mm > 59 || ss > 59) return s;
    const head = intCn(String(hh)) + '点';
    if (mm === 0 && sec === undefined) return head + '整';
    const mid = mm < 10 ? '零' + intCn(String(mm)) + '分' : intCn(String(mm)) + '分';
    const tail = sec === undefined ? '' : (ss < 10 ? '零' + intCn(String(ss)) + '秒' : intCn(String(ss)) + '秒');
    return head + mid + tail;
  });
  t = t.replace(/(-?\d+(?:\.\d+)?)%/gu, (s, n) => '百分之' + numCn(n));
  t = t.replace(/(?<![A-Za-z\d_-])(-?\d+(?:\.\d+)?)(?![A-Za-z\d_-])/gu, (s) => (!s.includes('.') && !s.startsWith('-') && s.length >= 9 ? digitStr(s) : numCn(s)));
  t = t.replace(/\d+(?:\.\d+)?/gu, (s) => (!s.includes('.') && s.length >= 6 ? digitStr(s) : numCn(s)));
  return t.replace(/[ \t]+/gu, ' ').trim();
}
function hasReadable(e) { return /[\p{L}\p{N}]/u.test(String(e == null ? '' : e)); }

function splitSegments(e, maxLen = 48, mergeLimit = maxLen) {
  const s = String(e == null ? '' : e).trim();
  if (!s) return [];
  const parts = [];
  let cur = '';
  for (const ch of s) {
    if (ch === '\n') { if (cur.trim()) parts.push(cur.trim()); cur = ''; continue; }
    cur += ch;
    if ('。！？!?；;'.includes(ch)) { if (cur.trim()) parts.push(cur.trim()); cur = ''; }
  }
  if (cur.trim()) parts.push(cur.trim());
  const chunks = [];
  const canMerge = mergeLimit < maxLen;
  for (const p of parts) {
    let d = p;
    const last = chunks[chunks.length - 1];
    if (canMerge && last && Array.from(last).length < 12 && hasReadable(last)) d = chunks.pop() + ' ' + d;
    while (d) {
      const lim = chunks.length === 0 ? mergeLimit : maxLen;
      const chars = Array.from(d);
      if (chars.length <= lim) { chunks.push(d); break; }
      const head = chars.slice(0, lim);
      let cut = -1;
      for (let i = head.length - 1; i >= Math.floor(lim * 0.35); i--) {
        if ('，,、：:'.includes(head[i])) { cut = i + 1; break; }
      }
      if (cut < 0) cut = lim;
      const first = chars.slice(0, cut).join('').trim();
      if (first) chunks.push(first);
      d = chars.slice(cut).join('').trim();
    }
  }
  const out = [];
  for (const c of chunks) {
    const lim = out.length === 1 ? mergeLimit : maxLen;
    const nextLen = out.length ? Array.from(out[out.length - 1]).length + Array.from(c).length : 0;
    if (out.length && (!hasReadable(c) || Array.from(c).length <= 3) && nextLen <= lim + 8) out[out.length - 1] += c;
    else if (hasReadable(c)) out.push(c);
  }
  return out;
}

// ---------------------------------------------------------------------------
// Qwen 字节级 BPE 分词器
// ---------------------------------------------------------------------------
const PRETOK_RE = /'(?:[sStTmMdD]|[rR][eE]|[vV][eE]|[lL][lL])|[^\r\n\p{L}\p{N}]?\p{L}+|\p{N}| ?[^\s\p{L}\p{N}]+[\r\n]*|\s*[\r\n]+|\s+(?!\S)|\s+/gu;
const UTF8_ENC = new TextEncoder();

function buildByteEncoder() {
  const bs = [];
  for (let i = 33; i <= 126; i++) bs.push(i);
  for (let i = 161; i <= 172; i++) bs.push(i);
  for (let i = 174; i <= 255; i++) bs.push(i);
  const cs = bs.slice();
  let n = 0;
  for (let b = 0; b < 256; b++) {
    if (bs.indexOf(b) < 0) { bs.push(b); cs.push(256 + n); n += 1; }
  }
  const enc = new Array(256);
  for (let i = 0; i < bs.length; i++) enc[bs[i]] = String.fromCharCode(cs[i]);
  return enc;
}
const BYTE_ENC = buildByteEncoder();

class BpeTokenizer {
  constructor(vocab, merges, specialDecoder, unkToken = '<|endoftext|>') {
    this.encoder = vocab instanceof Map ? vocab : new Map(Object.entries(vocab));
    this.specialTokens = new Map();
    if (specialDecoder && typeof specialDecoder === 'object') {
      for (const [k, v] of Object.entries(specialDecoder)) {
        const content = v && v.content;
        const id = Number(k);
        if (typeof content === 'string' && content && Number.isInteger(id)) this.specialTokens.set(content, id);
      }
    }
    this.unkId = this.encoder.get(unkToken) !== undefined ? this.encoder.get(unkToken) : (this.specialTokens.get(unkToken) !== undefined ? this.specialTokens.get(unkToken) : 151643);
    if (this.specialTokens.size > 0) {
      const keys = Array.from(this.specialTokens.keys()).sort((a, b) => b.length - a.length);
      this.specialRegex = new RegExp(keys.map((k) => k.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('|'), 'gu');
    } else this.specialRegex = null;
    this.ranks = new Map();
    const lines = merges.split(/\r?\n/u);
    let rank = 0;
    for (let i = 0; i < lines.length; i++) {
      const line = lines[i].trim();
      if (!line || (i === 0 && line.startsWith('#version:'))) continue;
      const sp = line.indexOf(' ');
      if (sp <= 0) continue;
      const a = line.slice(0, sp), b = line.slice(sp + 1);
      let m = this.ranks.get(a);
      if (!m) { m = new Map(); this.ranks.set(a, m); }
      m.set(b, rank);
      rank += 1;
    }
    this.cache = new Map();
  }
  static fromFiles(vocabTxt, mergesTxt, configTxt) {
    let dec = null;
    if (configTxt) { try { const c = JSON.parse(configTxt); dec = c && c.added_tokens_decoder ? c.added_tokens_decoder : null; } catch (e) { dec = null; } }
    return new BpeTokenizer(JSON.parse(vocabTxt), mergesTxt, dec);
  }
  _bpe(token) {
    const hit = this.cache.get(token);
    if (hit) return hit;
    let parts = Array.from(token);
    if (parts.length <= 1) return parts;
    while (parts.length > 1) {
      let best = Infinity, a = '', b = '';
      for (let i = 0; i < parts.length - 1; i++) {
        const x = parts[i], y = parts[i + 1];
        const mr = this.ranks.get(x);
        const r = mr !== undefined ? mr.get(y) : undefined;
        if (r !== undefined && r < best) { best = r; a = x; b = y; }
      }
      if (best === Infinity) break;
      const merged = [];
      for (let i = 0; i < parts.length;) {
        if (i < parts.length - 1 && parts[i] === a && parts[i + 1] === b) { merged.push(a + b); i += 2; }
        else { merged.push(parts[i]); i += 1; }
      }
      parts = merged;
    }
    if (this.cache.size > 50000) this.cache.clear();
    this.cache.set(token, parts);
    return parts;
  }
  _encodePlain(text, out) {
    if (!text) return;
    for (const m of text.matchAll(PRETOK_RE)) {
      const bytes = UTF8_ENC.encode(m[0]);
      let s = '';
      for (let i = 0; i < bytes.length; i++) s += BYTE_ENC[bytes[i]];
      for (const piece of this._bpe(s)) {
        const id = this.encoder.get(piece);
        out.push(id !== undefined ? id : this.unkId);
      }
    }
  }
  encode(text) {
    if (!text) return [];
    const out = [];
    if (!this.specialRegex) { this._encodePlain(text, out); return out; }
    this.specialRegex.lastIndex = 0;
    let last = 0;
    for (const m of text.matchAll(this.specialRegex)) {
      const idx = m.index;
      if (idx > last) this._encodePlain(text.slice(last, idx), out);
      out.push(this.specialTokens.get(m[0]));
      last = idx + m[0].length;
    }
    if (last < text.length) this._encodePlain(text.slice(last), out);
    return out;
  }
}

// ---------------------------------------------------------------------------
// 模型分片仓库（CacheStorage → 内存回退）
// ---------------------------------------------------------------------------
class AssetStore {
  constructor(cache) { this.cache = cache; this.mem = new Map(); }
  url(path) { return MODEL_ORIGIN + path; }
  async blob(path) {
    let b = this.mem.get(path);
    if (b) return b;
    if (this.cache) {
      const res = await this.cache.match(this.url(path));
      if (res) { b = await res.blob(); this.mem.set(path, b); return b; }
    }
    throw fail('PACK_NOT_FOUND', '语音模型分片缺失：' + path + '，请重新加载模型。');
  }
  async buffer(path) { return await (await this.blob(path)).arrayBuffer(); }
  async text(path) { return await (await this.blob(path)).text(); }
  async f32(path) { return new Float32Array(await this.buffer(path)); }
}

function installFetchBridge() {
  self.fetch = async function (input, init) {
    const u = typeof input === 'string' ? input : ((input && input.url) || String(input));
    if (!u.startsWith(MODEL_ORIGIN)) return realFetch(input, init);
    const path = u.slice(MODEL_ORIGIN.length);
    try {
      const b = await store.blob(path);
      return new Response(b, { headers: { 'Content-Type': 'application/octet-stream', 'Content-Length': String(b.size) } });
    } catch (e) {
      return new Response(null, { status: 404 });
    }
  };
}

async function ensureModel(modelBase, onProgress) {
  let cache = null;
  if (typeof caches !== 'undefined') { try { cache = await caches.open(CACHE_NAME); } catch (e) { cache = null; } }
  const s = new AssetStore(cache);
  const base = String(modelBase || DEFAULT_MODEL_BASE);
  const absBase = base.endsWith('/') ? base : base + '/';
  let mres;
  try { mres = await realFetch(absBase + 'manifest.json', { cache: 'no-store' }); }
  catch (e) { throw fail('DOWNLOAD_FAILED', '无法连接语音模型仓库（' + absBase + '）：' + String(e && e.message || e)); }
  if (!mres.ok) throw fail('DOWNLOAD_FAILED', '读取语音模型清单失败：HTTP ' + mres.status);
  const m = await mres.json();
  if (!m || !m.files || !m.config) throw fail('DOWNLOAD_FAILED', '语音模型清单格式不正确。');
  const entries = Object.entries(m.files);
  const total = entries.reduce((a, kv) => a + (kv[1].bytes || 0), 0);
  let done = 0;
  const missing = [];
  for (const [path, meta] of entries) {
    let ok = false;
    if (cache) {
      try {
        const r = await cache.match(s.url(path));
        if (r) { const b = await r.blob(); ok = (b.size === meta.bytes); }
      } catch (e) { ok = false; }
    }
    if (ok) done += meta.bytes; else missing.push(path);
  }
  const cached = missing.length === 0;
  let lastPost = 0;
  function report(force) {
    const now = performance.now();
    if (!force && now - lastPost < 250) return;
    lastPost = now;
    onProgress(done / total, done, total);
  }
  report(true);
  let idx = 0;
  async function workerLoop() {
    for (;;) {
      if (cancelled) throw fail('CANCELLED', '已取消。');
      const my = idx++;
      if (my >= missing.length) return;
      const path = missing[my];
      const meta = m.files[path];
      let ok = false, lastErr = null;
      for (let attempt = 0; attempt < 3 && !ok; attempt++) {
        let countThisFile = 0;
        try {
          const res = await realFetch(absBase + path);
          if (!res.ok) throw new Error('HTTP ' + res.status);
          let buf;
          if (res.body && res.body.getReader) {
            const reader = res.body.getReader();
            const chunks = [];
            let got = 0;
            for (;;) {
              const { done: fin, value } = await reader.read();
              if (fin) break;
              chunks.push(value);
              got += value.byteLength;
              countThisFile += value.byteLength;
              if (!cache) done += value.byteLength;
              report(false);
            }
            buf = new Uint8Array(got);
            let off = 0;
            for (const c of chunks) { buf.set(c, off); off += c.byteLength; }
          } else {
            buf = new Uint8Array(await res.arrayBuffer());
            countThisFile = buf.byteLength;
          }
          if (buf.byteLength !== meta.bytes) throw new Error('分片大小不一致（' + buf.byteLength + '/' + meta.bytes + '）');
          if (meta.sha256) {
            const hex = await sha256Hex(buf);
            if (hex && hex !== String(meta.sha256).toLowerCase()) throw new Error('分片 SHA-256 校验不一致');
          }
          const blob = new Blob([buf], { type: 'application/octet-stream' });
          if (cache) {
            let stored = false;
            try {
              await cache.put(s.url(path), new Response(buf, { headers: { 'Content-Type': 'application/octet-stream', 'Content-Length': String(buf.byteLength) } }));
              stored = true;
            } catch (e) { stored = false; }
            if (!stored) s.mem.set(path, blob);
            done += meta.bytes;
          }
          ok = true;
        } catch (e) {
          lastErr = e;
          if (!cache) done = Math.max(0, done - countThisFile);
        }
      }
      if (!ok) throw fail('DOWNLOAD_FAILED', '下载语音模型分片失败：' + path + '（' + String(lastErr && lastErr.message || lastErr) + '）');
      report(true);
    }
  }
  if (missing.length) {
    const conc = Math.min(4, missing.length);
    const loops = [];
    for (let i = 0; i < conc; i++) loops.push(workerLoop());
    await Promise.all(loops);
  }
  report(true);
  return { store: s, manifest: m, cached };
}

// ---------------------------------------------------------------------------
// ONNX 会话
// ---------------------------------------------------------------------------
async function createSession(graph, extList, ep, kvLayers) {
  const opts = { executionProviders: [ep], enableMemPattern: false };
  if (ep === 'webgpu' && kvLayers > 0) {
    const pol = {};
    for (let i = 0; i < kvLayers; i++) {
      pol['present_key_' + i] = 'gpu-buffer';
      pol['present_value_' + i] = 'gpu-buffer';
    }
    opts.preferredOutputLocation = pol;
  }
  if (extList && extList.length) {
    const dir = graph.slice(0, graph.lastIndexOf('/') + 1);
    const arr = [];
    for (const d of extList) {
      const data = new Uint8Array(await store.buffer(d));
      arr.push({ path: d.startsWith(dir) ? d.slice(dir.length) : d, data });
    }
    opts.externalData = arr;
  }
  return await ort.InferenceSession.create(MODEL_ORIGIN + graph, opts);
}

async function releaseSessions() {
  const all = [sessDecoder, sessPre, sessDit, sessHift];
  sessDecoder = null; sessPre = null; sessDit = null; sessHift = null;
  for (const s of all) { if (s) { try { await s.release(); } catch (e) { /* ignore */ } } }
}

async function loadAssets() {
  cfg = manifest.config;
  const tk = manifest.tokenizer;
  const [vocabTxt, mergesTxt, confTxt] = await Promise.all([
    store.text(tk.vocab), store.text(tk.merges), tk.config ? store.text(tk.config) : Promise.resolve(null),
  ]);
  tokenizer = BpeTokenizer.fromFiles(vocabTxt, mergesTxt, confTxt);
  speechEmb = await store.f32(manifest.models.decoder.speechEmbedding);
  rowCache.clear();
}

async function startBackend(ep) {
  const md = manifest.models;
  sessDecoder = await createSession(md.decoder.graph, md.decoder.externalData, ep, ep === 'webgpu' ? cfg.layers : 0);
  post({ type: 'progress', stage: '正在初始化声学模块（Flow / DiT / HiFT）…' });
  sessPre = await createSession(md.flow.pre.graph, md.flow.pre.externalData || [], ep, 0);
  sessDit = await createSession(md.flow.dit.graph, md.flow.dit.externalData || [], ep, 0);
  sessHift = await createSession(md.flow.hift.graph, md.flow.hift.externalData || [], ep, 0);
}

// ---------------------------------------------------------------------------
// 文本嵌入查找（分片 fp16 行）
// ---------------------------------------------------------------------------
const rowCache = new Map();
async function lookupRows(ids) {
  const H = cfg.hiddenSize;
  const rowsPerShard = cfg.embedRowsPerShard;
  const vocab = cfg.vocabSize;
  const out = new Float32Array(ids.length * H);
  const need = new Map();
  for (let i = 0; i < ids.length; i++) {
    const id = ids[i];
    if (id < 0 || id >= vocab) throw fail('INFERENCE_ERROR', '文本 token 超出词表范围：' + id);
    const hit = rowCache.get(id);
    if (hit) { out.set(hit, i * H); continue; }
    const sh = Math.floor(id / rowsPerShard), row = id % rowsPerShard;
    let list = need.get(sh);
    if (!list) { list = []; need.set(sh, list); }
    list.push({ idx: i, row, id });
  }
  const rowBytes = H * 2;
  for (const [sh, list] of need) {
    const blob = await store.blob(manifest.llm.embedShards[sh]);
    for (const it of list) {
      const ab = await blob.slice(it.row * rowBytes, (it.row + 1) * rowBytes).arrayBuffer();
      const u16 = new Uint16Array(ab);
      const f = new Float32Array(H);
      for (let k = 0; k < H; k++) f[k] = halfToFloat(u16[k]);
      rowCache.set(it.id, f);
      out.set(f, it.idx * H);
    }
  }
  return out;
}

// ---------------------------------------------------------------------------
// 1) 文本 → 预填充嵌入
// ---------------------------------------------------------------------------
const EMPTY_I32 = new Int32Array(0);
async function buildPrefill(text, role, instruct) {
  const H = cfg.hiddenSize;
  const ins = String(instruct == null ? '' : instruct).trim();
  const promptStr = ins ? ('You are a helpful assistant. ' + ins + '<|endofprompt|>') : (cfg.promptPrefix + role.promptText);
  const promptIds = tokenizer.encode(promptStr);
  const textIds = tokenizer.encode(text);
  if (!textIds.length) throw fail('EMPTY_AUDIO', '这段文字没有可读内容。');
  const promptSpeech = ins ? EMPTY_I32 : role.promptToken;
  const ids = promptIds.concat(textIds);
  const emb = await lookupRows(ids);
  const L = 1 + ids.length + 1 + promptSpeech.length;
  const S = new Float32Array(L * H);
  let off = 0;
  S.set(speechEmb.subarray(cfg.sosTokenId * H, (cfg.sosTokenId + 1) * H), off); off += H;
  S.set(emb, off); off += emb.length;
  S.set(speechEmb.subarray(cfg.taskIdTokenId * H, (cfg.taskIdTokenId + 1) * H), off); off += H;
  for (let j = 0; j < promptSpeech.length; j++) {
    const base = promptSpeech[j] * H;
    S.set(speechEmb.subarray(base, base + H), off); off += H;
  }
  return { prefill: S, targetTokenCount: textIds.length };
}

// ---------------------------------------------------------------------------
// 2) 语音 token 采样与自回归解码
// ---------------------------------------------------------------------------
function sampleToken(logits, excluded, limit, rng) {
  let mx = -Infinity;
  for (let i = 0; i < limit; i++) {
    const v = logits[i];
    if (!Number.isFinite(v)) throw fail('INFERENCE_ERROR', '语音 token logits 无效。');
    if (v > mx) mx = v;
  }
  const probs = new Float64Array(limit);
  let sum = 0;
  for (let i = 0; i < limit; i++) { const e = Math.exp(logits[i] - mx); probs[i] = e; sum += e; }
  if (!Number.isFinite(sum) || sum <= 0) throw fail('INFERENCE_ERROR', '语音采样概率分布无效。');
  const TOP = Math.min(25, limit);
  const topIdx = new Int32Array(TOP);
  const topVal = new Float64Array(TOP).fill(-Infinity);
  for (let i = 0; i < limit; i++) {
    const v = logits[i];
    if (v <= topVal[TOP - 1]) continue;
    let m = TOP - 1;
    while (m > 0 && v > topVal[m - 1]) { topVal[m] = topVal[m - 1]; topIdx[m] = topIdx[m - 1]; m -= 1; }
    topVal[m] = v; topIdx[m] = i;
  }
  const pool = [];
  let acc = 0;
  for (let i = 0; i < TOP; i++) {
    const id = topIdx[i];
    pool.push(id);
    acc += probs[id];
    if (acc >= sum * 0.8) break;
  }
  let r = rng() * acc;
  let pick = pool[pool.length - 1];
  for (const id of pool) { r -= probs[id]; if (r <= 0) { pick = id; break; } }
  if (!excluded.includes(pick)) return pick;
  let rest = 0;
  for (let i = 0; i < limit; i++) if (!excluded.includes(i)) rest += probs[i];
  if (rest <= 0) return pick;
  let r2 = rng() * rest;
  for (let i = 0; i < limit; i++) {
    if (excluded.includes(i)) continue;
    r2 -= probs[i];
    if (r2 <= 0) return i;
  }
  return pick;
}

async function decode(prefill, targetCount, seed, onTok) {
  const hidden = cfg.hiddenSize, layers = cfg.layers, kvHeads = cfg.kvHeads, headSize = cfg.headSize, maxCtx = cfg.maxContext;
  const empty = new Float32Array(0);
  const names = [];
  for (let i = 0; i < layers; i++) names.push('key_' + i, 'value_' + i);
  const makePast = () => {
    const o = {};
    for (const n of names) o['past_' + n] = new ort.Tensor('float32', empty, [1, kvHeads, 0, headSize]);
    return o;
  };
  let past = makePast();
  let cur = prefill;
  let len = prefill.length / hidden;
  const startLen = len;
  const tokens = [];
  const maxNew = Math.min(maxCtx - startLen - 1, Math.max(24, targetCount * 20));
  const early = Math.max(2, targetCount * 2);
  const rng = makeRandom(seed);
  const limEarly = cfg.speechVocabSize != null ? cfg.speechVocabSize : cfg.speechTokens; // 6561
  const limAll = cfg.speechTokens; // 6761
  let firstMs = 0;
  try {
    while (tokens.length < maxNew && len <= maxCtx) {
      if (cancelled) throw fail('CANCELLED', '已取消生成。');
      const t0 = performance.now();
      const feeds = Object.assign({}, past, {
        embeddings: new ort.Tensor('float32', cur, [1, cur.length / hidden, hidden]),
        last_position: new ort.Tensor('int32', Int32Array.of(len - 1), [1]),
        total_length: new ort.Tensor('int32', Int32Array.of(len), []),
      });
      const out = await sessDecoder.run(feeds);
      if (!firstMs) firstMs = performance.now() - t0;
      for (const k of Object.keys(past)) { try { past[k].dispose(); } catch (e) { /* ignore */ } }
      past = {};
      for (const n of names) past['past_' + n] = out['present_' + n];
      const logits = out.logits.data.subarray(-limAll);
      const tok = sampleToken(logits, tokens.slice(-10), tokens.length < early ? limEarly : limAll, rng);
      out.logits.dispose();
      if (tok >= limEarly) break;
      tokens.push(tok);
      if (onTok && (tokens.length === 1 || tokens.length % 10 === 0)) onTok(tokens.length);
      const base = tok * hidden;
      cur = speechEmb.subarray(base, base + hidden);
      len += 1;
    }
  } finally {
    for (const k of Object.keys(past)) { try { past[k].dispose(); } catch (e) { /* ignore */ } }
  }
  if (!tokens.length) throw fail('INFERENCE_ERROR', '语音解码没有得到有效的语音 token。');
  return { tokens, firstMs };
}

// ---------------------------------------------------------------------------
// 3) Flow（flow_pre → DiT 10 步 CFG → 截去 prompt → 调速重采样）→ HiFT 声码器
// ---------------------------------------------------------------------------
function resampleMel(src, ch, from, to) {
  if (from === to) return src;
  const out = new Float32Array(ch * to);
  const step = to > 1 ? (from - 1) / (to - 1) : 0;
  for (let i = 0; i < to; i++) {
    const pos = i * step;
    const i0 = Math.floor(pos);
    const i1 = Math.min(from - 1, i0 + 1);
    const frac = pos - i0;
    const w0 = 1 - frac;
    for (let c = 0; c < ch; c++) {
      const base = c * from;
      out[c * to + i] = src[base + i0] * w0 + src[base + i1] * frac;
    }
  }
  return out;
}

async function runFlow(tokens, role, speed, seed) {
  const rng = makeRandom(((seed == null ? 42 : seed) + 997) >>> 0);
  const gauss = makeGaussian(rng);
  const tf0 = performance.now();
  const pre = await sessPre.run({
    token: new ort.Tensor('int64', BigInt64Array.from(tokens, (v) => BigInt(v)), [1, tokens.length]),
    prompt_token: new ort.Tensor('int64', BigInt64Array.from(role.promptToken, (v) => BigInt(v)), role.promptTokenShape),
    embedding: new ort.Tensor('float32', role.speaker, role.speakerShape),
  });
  const mu = pre.mu, spks = pre.spks;
  const A = mu.dims[2];
  const L = role.promptFeatShape[1];
  let x = new Float32Array(80 * A);
  for (let i = 0; i < x.length; i++) x[i] = gauss();
  const X2 = new Float32Array(160 * A);
  const M2 = new Float32Array(160 * A);
  const S2 = new Float32Array(160);
  const C2 = new Float32Array(160 * A);
  const tArr = new Float32Array(2);
  const maskArr = new Float32Array(2 * A).fill(1);
  M2.set(mu.data, 0);
  S2.set(spks.data, 0);
  const feat = role.promptFeat;
  const ee = Math.min(L, A);
  for (let c = 0; c < 80; c++) {
    const off = c * A;
    for (let f = 0; f < ee; f++) C2[off + f] = feat[f * 80 + c];
  }
  mu.dispose(); spks.dispose();
  const maskT = new ort.Tensor('float32', maskArr, [2, 1, A]);
  const muT = new ort.Tensor('float32', M2, [2, 80, A]);
  const spksT = new ort.Tensor('float32', S2, [2, 80]);
  const condT = new ort.Tensor('float32', C2, [2, 80, A]);
  const ditOutName = sessDit.outputNames[0];
  const steps = cfg.ditSteps != null ? cfg.ditSteps : 10;
  const cfgRate = cfg.cfgRate != null ? cfg.cfgRate : 0.7;
  const tf1 = performance.now();
  const stepsMs = [];
  try {
    for (let s = 0; s < steps; s++) {
      if (cancelled) throw fail('CANCELLED', '已取消生成。');
      const stepT0 = performance.now();
      const tc = 1 - Math.cos((s / steps) * 0.5 * Math.PI);
      const dt = 1 - Math.cos(((s + 1) / steps) * 0.5 * Math.PI) - tc;
      X2.set(x, 0);
      X2.set(x, 80 * A);
      tArr[0] = tc; tArr[1] = tc;
      const out = await sessDit.run({
        x: new ort.Tensor('float32', X2, [2, 80, A]),
        mask: maskT, mu: muT,
        t: new ort.Tensor('float32', tArr, [2]),
        spks: spksT, cond: condT,
      });
      const est = out[ditOutName].data;
      const half = 80 * A;
      for (let i = 0; i < half; i++) x[i] += dt * ((1 + cfgRate) * est[i] - cfgRate * est[half + i]);
      out[ditOutName].dispose();
      stepsMs.push(Math.round(performance.now() - stepT0));
    }
  } finally {
    try { maskT.dispose(); } catch (e) { /* ignore */ }
    try { muT.dispose(); } catch (e) { /* ignore */ }
    try { spksT.dispose(); } catch (e) { /* ignore */ }
    try { condT.dispose(); } catch (e) { /* ignore */ }
  }
  if (cancelled) throw fail('CANCELLED', '已取消生成。');
  const gen = Math.max(1, A - L);
  let mel = new Float32Array(80 * gen);
  for (let c = 0; c < 80; c++) mel.set(x.subarray(c * A + L, c * A + A), c * gen);
  let frames = gen;
  if (Math.abs(speed - 1) > 0.01) {
    frames = Math.max(4, Math.round(gen / speed));
    mel = resampleMel(mel, 80, gen, frames);
  }
  const noise = new Float32Array(frames * 480 * 9);
  for (let i = 0; i < noise.length; i++) noise[i] = rng();
  const tf2 = performance.now();
  const out = await sessHift.run({
    mel: new ort.Tensor('float32', mel, [1, 80, frames]),
    noise: new ort.Tensor('float32', noise, [1, frames * 480, 9]),
  });
  const wave = out[sessHift.outputNames[0]];
  try {
    const src = wave.data;
    let mx = 0;
    for (let i = 0; i < src.length; i++) {
      const v = src[i];
      if (!Number.isFinite(v)) throw fail('INVALID_PCM', '声码器输出了无效采样值。');
      const a = v < 0 ? -v : v;
      if (a > mx) mx = a;
    }
    if (mx < 0.001) throw fail('INVALID_PCM', '声码器输出的音频为静音。');
    const tf3 = performance.now();
    return { pcm: new Float32Array(src), t: { preMs: Math.round(tf1 - tf0), stepsMs, hiftMs: Math.round(tf3 - tf2), seqFrames: A } };
  } finally {
    try { wave.dispose(); } catch (e) { /* ignore */ }
  }
}

// ---------------------------------------------------------------------------
// 合成入口
// ---------------------------------------------------------------------------
async function doSynth(msg) {
  const jobId = msg.jobId;
  const role = msg.role;
  const text = normalizeText(msg.text);
  if (!hasReadable(text)) throw fail('EMPTY_AUDIO', '这段文字没有可读内容。');
  const segs = splitSegments(text, backend === 'webgpu' ? 30 : 200, backend === 'webgpu' ? 24 : undefined);
  if (!segs.length) throw fail('EMPTY_AUDIO', '这段文字没有可读内容。');
  const speed = Math.min(1.6, Math.max(0.6, Number(msg.speed) || 1));
  const t0 = performance.now();
  let samples = 0, count = 0, tokensTotal = 0;
  const sr = manifest.sampleRate || 24000;
  const timings = [];
  for (let i = 0; i < segs.length; i++) {
    if (cancelled) throw fail('CANCELLED', '已取消生成。');
    post({ type: 'synthProgress', jobId, index: i + 1, total: segs.length, phase: 'prefill' });
    const ts = performance.now();
    const { prefill, targetTokenCount } = await buildPrefill(segs[i], role, msg.instruct || '');
    const tPre = performance.now();
    post({ type: 'synthProgress', jobId, index: i + 1, total: segs.length, phase: 'decode', tokens: 0 });
    const segSeed = msg.seed !== undefined && msg.seed !== null ? msg.seed + i : undefined;
    const det = await decode(prefill, targetTokenCount, segSeed, (n) => {
      post({ type: 'synthProgress', jobId, index: i + 1, total: segs.length, phase: 'decode', tokens: n });
    });
    const tDec = performance.now();
    tokensTotal += det.tokens.length;
    post({ type: 'synthProgress', jobId, index: i + 1, total: segs.length, phase: 'flow', tokens: det.tokens.length });
    const flowRes = await runFlow(det.tokens, role, speed, segSeed);
    const pcm = flowRes.pcm;
    const tFlow = performance.now();
    timings.push({
      seg: i + 1, chars: Array.from(segs[i]).length, tokens: det.tokens.length,
      prefillMs: Math.round(tPre - ts), firstTokenMs: Math.round(det.firstMs), decodeMs: Math.round(tDec - tPre), flowMs: Math.round(tFlow - tDec),
      flow: flowRes.t,
      audioSec: +(pcm.length / sr).toFixed(2)
    });
    count += 1; samples += pcm.length;
    post({ type: 'audio', jobId, pcm: pcm.buffer, count, total: segs.length, sampleRate: sr }, [pcm.buffer]);
  }
  post({ type: 'done', jobId, samples, count, sampleRate: sr, tokens: tokensTotal, elapsedMs: performance.now() - t0, backend, timings });
}

// ---------------------------------------------------------------------------
// 初始化
// ---------------------------------------------------------------------------
async function doInit(msg) {
  if (backend && sessDecoder) {
    post({ type: 'ready', backend, cached: true, fallback: '', initMs: 0 });
    return;
  }
  const t0 = performance.now();
  if (!ort) {
    const ortUrl = new URL('./ort/ort.webgpu.bundle.min.mjs', import.meta.url).href;
    ort = await import(ortUrl);
    ort.env.wasm.numThreads = 1;
    ort.env.wasm.proxy = false;
    ort.env.wasm.wasmPaths = {
      mjs: new URL('./ort/ort-wasm-simd-threaded.asyncify.mjs', import.meta.url).href,
      wasm: new URL('./ort/ort-wasm-simd-threaded.asyncify.wasm', import.meta.url).href,
    };
  }
  const res = await ensureModel(msg.modelBase, (ratio, loaded, total) => {
    post({ type: 'progress', stage: '正在下载并校验语音模型（首次约 1.1GB，之后走浏览器缓存）', ratio, loaded, total });
  });
  manifest = res.manifest;
  store = res.store;
  installFetchBridge();
  post({ type: 'progress', stage: '正在加载词表、语音嵌入与文本分词器…' });
  await loadAssets();

  let adapter = null, fallbackReason = '';
  if (!msg.forceWasm) {
    try { adapter = navigator.gpu && navigator.gpu.requestAdapter ? await navigator.gpu.requestAdapter({ powerPreference: 'high-performance' }) : null; }
    catch (e) { fallbackReason = String(e && e.message || e); adapter = null; }
  }
  if (adapter) {
    try {
      try { if (ort.env.webgpu) ort.env.webgpu.adapter = adapter; } catch (e) { /* ignore */ }
      post({ type: 'progress', stage: '正在把语音模型载入显卡并启动 WebGPU 引擎…' });
      await startBackend('webgpu');
      backend = 'webgpu';
    } catch (e) {
      fallbackReason = String(e && e.message || e);
      await releaseSessions();
      backend = null;
    }
  } else if (!msg.forceWasm) {
    if (!fallbackReason) fallbackReason = '浏览器未提供 WebGPU 适配器';
  }
  if (!backend) {
    try {
      post({ type: 'progress', stage: '正在启动 CPU（WASM）语音引擎…' });
      await startBackend('wasm');
      backend = 'wasm';
    } catch (e) {
      await releaseSessions();
      backend = null;
      throw fail('INFERENCE_ERROR', '语音引擎初始化失败：' + String(e && e.message || e));
    }
  }
  post({ type: 'ready', backend, cached: res.cached, fallback: fallbackReason, initMs: performance.now() - t0 });
}

self.onmessage = async (ev) => {
  const msg = ev.data;
  if (!msg || typeof msg !== 'object') return;
  if (msg.type === 'cancel') {
    if (currentJob !== null && String(msg.jobId) === String(currentJob)) cancelled = true;
    return;
  }
  if (busy) {
    post({ type: 'error', jobId: msg.jobId, code: 'WORKER_BUSY', detail: '上一段语音还在合成，请稍候。' });
    return;
  }
  busy = true;
  currentJob = msg.jobId !== undefined && msg.jobId !== null ? msg.jobId : null;
  cancelled = false;
  try {
    if (msg.type === 'init') {
      try { await doInit(msg); }
      catch (e) { await releaseSessions(); backend = null; throw e; }
    } else if (msg.type === 'synth') {
      if (!backend || !sessDecoder) throw fail('NOT_READY', '语音模型尚未加载。');
      try {
        await doSynth(msg);
      } catch (e) {
        if (backend === 'webgpu' && e && e.code !== 'CANCELLED' && e.code !== 'EMPTY_AUDIO' && e.code !== 'PACK_NOT_FOUND') {
          // WebGPU 推理中途失败：自动降级到 WASM 重试一次
          await releaseSessions();
          backend = 'wasm';
          cancelled = false;
          post({ type: 'progress', stage: 'WebGPU 推理失败，已切换到 CPU 引擎重试…' });
          await startBackend('wasm');
          backend = 'wasm';
          await doSynth(msg);
        } else throw e;
      }
    } else if (msg.type === 'dispose') {
      await releaseSessions();
      backend = null;
    }
  } catch (e) {
    if (e && e.code === 'CANCELLED') post({ type: 'cancelled', jobId: msg.jobId });
    else {
      const detail = String(e && e.message || e);
      const code = (e && e.code) || (/out of memory|allocation failed|oom|lost/i.test(detail) ? 'OUT_OF_MEMORY' : 'INFERENCE_ERROR');
      post({ type: 'error', jobId: msg.jobId, code, detail });
    }
  } finally {
    busy = false;
    currentJob = null;
  }
};