// V4.2.8 CosyVoice3 批量预渲染器（复用网页版同款 ONNX 引擎，headless Edge + CDP）
// 用法: node render_batch.mjs --jobs <jsonl> --out <dir> [--port 8126] [--readyWait 480] [--limit N]
// 每行任务: {key, voice("barbara|columbia|paimon"), cosyId, instruct, text, ...}
// 输出: <out>/<voice>_<key>.wav (24kHz mono s16) 与 <out>/index.json {"voice|key": "<voice>_<key>"}
import { spawn } from "node:child_process";
import http from "node:http";
import fs from "node:fs";
import path from "node:path";

const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const ROOT = "D:\\galagame\\VoiceTool\\site";
const PROFILE = "D:\\galagame\\_art\\edge_tts_profile";

const argv = process.argv.slice(2);
function arg(name, def) { const i = argv.indexOf("--" + name); return i >= 0 ? argv[i + 1] : def; }
const jobsPath = arg("jobs");
const outDir = arg("out");
const port = Number(arg("port", "8126"));
const readyWait = Number(arg("readyWait", "480"));
const limit = Number(arg("limit", "0"));
if (!jobsPath || !outDir) { console.log("usage: node render_batch.mjs --jobs x.jsonl --out dir"); process.exit(1); }
fs.mkdirSync(outDir, { recursive: true });
const indexPath = path.join(outDir, "index.json");
let index = { version: "4.2.8", clips: {} };
if (fs.existsSync(indexPath)) { try { index = JSON.parse(fs.readFileSync(indexPath, "utf8")); if (!index.clips) index.clips = {}; } catch (e) { } }

const MIME = { ".html": "text/html; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".mjs": "text/javascript; charset=utf-8", ".css": "text/css", ".json": "application/json", ".wasm": "application/wasm", ".bin": "application/octet-stream", ".png": "image/png" };
const server = http.createServer((req, res) => {
  try {
    let u = decodeURIComponent(req.url.split("?")[0]); if (u === "/") u = "/selftest.html";
    const fp = path.join(ROOT, u);
    if (!fp.startsWith(ROOT) || !fs.existsSync(fp) || fs.statSync(fp).isDirectory()) { res.writeHead(404); res.end("404"); return; }
    res.writeHead(200, { "Content-Type": MIME[path.extname(fp).toLowerCase()] || "application/octet-stream", "Cache-Control": "no-store" });
    fs.createReadStream(fp).pipe(res);
  } catch (e) { res.writeHead(500); res.end("err"); }
});
await new Promise((r) => server.listen(port, "127.0.0.1", r));

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const edgeArgs = [
  "--headless=new", "--remote-debugging-port=9336", "--user-data-dir=" + PROFILE,
  "--no-first-run", "--no-default-browser-check", "--enable-unsafe-webgpu", "--ignore-gpu-blocklist",
  "--autoplay-policy=no-user-gesture-required", "--disable-background-timer-throttling", "--disable-renderer-backgrounding",
  "--disable-features=CalculateNativeWinOcclusion", "--window-size=1280,800", "--disable-extensions", "about:blank",
];
const proc = spawn(EDGE, edgeArgs, { stdio: "ignore" });
let ws = null, id = 0; const pend = new Map();
function send(method, params) { return new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); }); }
async function evalJs(expression, awaitPromise = true) {
  const r = await send("Runtime.evaluate", { expression, awaitPromise, returnByValue: true });
  if (r.result && r.result.exceptionDetails) return { __err: JSON.stringify(r.result.exceptionDetails).slice(0, 800) };
  return r.result && r.result.result ? r.result.result.value : undefined;
}
const t00 = Date.now();
const el = () => ((Date.now() - t00) / 1000).toFixed(1) + "s";
function writeWav(file, pcm, sr) {
  const data = Buffer.from(pcm.buffer, pcm.byteOffset, pcm.byteLength);
  const h = Buffer.alloc(44);
  h.write("RIFF", 0); h.writeUInt32LE(36 + data.length, 4); h.write("WAVE", 8); h.write("fmt ", 12);
  h.writeUInt32LE(16, 16); h.writeUInt16LE(1, 20); h.writeUInt16LE(1, 22); h.writeUInt32LE(sr, 24);
  h.writeUInt32LE(sr * 2, 28); h.writeUInt16LE(2, 32); h.writeUInt16LE(16, 34); h.write("data", 36); h.writeUInt32LE(data.length, 40);
  fs.writeFileSync(file, Buffer.concat([h, data]));
}

async function main() {
  let page = null;
  for (let i = 0; i < 60; i++) {
    await sleep(500);
    try { const list = await (await fetch("http://127.0.0.1:9336/json/list")).json(); page = list.find((t) => t.type === "page" && !String(t.url).startsWith("chrome-extension")) || null; if (page) break; } catch (e) { }
  }
  if (!page) throw new Error("NO_PAGE");
  ws = new WebSocket(page.webSocketDebuggerUrl);
  ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
  await new Promise((r) => (ws.onopen = r));
  await send("Runtime.enable"); await send("Page.enable");
  await send("Page.navigate", { url: `http://127.0.0.1:${port}/selftest.html` });
  await sleep(1500);
  for (let i = 0; i < 40; i++) { const ok = await evalJs("!!(window.TsukiTTS && document.readyState === 'complete')"); if (ok === true) break; await sleep(500); }
  const has = await evalJs("!!window.TsukiTTS");
  if (!has) throw new Error("TsukiTTS missing");
  console.log(`[${el()}] page ready, loading model...`);
  await evalJs("window.TsukiTTS.loadModel(false), 'ok'");
  let ready = false;
  for (;;) {
    const st = JSON.parse(await evalJs("JSON.stringify(window.TsukiTTS.state)"));
    if (st.modelState === "ready") { console.log(`[${el()}] model ready backend=${st.backend}`); ready = true; break; }
    if (st.modelState === "error") { console.log(`[${el()}] model error: ${st.lastError}`); break; }
    if ((Date.now() - t00) / 1000 > readyWait) { console.log(`[${el()}] model wait timeout state=${st.modelState} ${st.progressStage} ${(st.progressRatio * 100).toFixed(1)}%`); break; }
    await sleep(3000);
  }
  if (!ready) throw new Error("model not ready");

  const jobs = fs.readFileSync(jobsPath, "utf8").split(/\r?\n/).filter(Boolean).map((l) => JSON.parse(l));
  let done = 0, ok = 0, fail = 0; const log = [];
  for (const j of jobs) {
    if (limit && done >= limit) break;
    const ck = j.voice + "|" + j.key; const base = j.voice + "_" + j.key; const wav = path.join(outDir, base + ".wav");
    if (index.clips[ck] && fs.existsSync(wav)) { console.log(`[${el()}] skip(exist) ${j.chapter}:${j.line} ${j.who}/${j.voice} "${j.text.slice(0, 16)}"`); done++; ok++; continue; }
    done++;
    const expr = `(async () => {
      try {
        const r = await window.TsukiTTS._synth(${JSON.stringify(j.text)}, ${JSON.stringify(j.cosyId || j.voice)}, ${JSON.stringify(j.instruct || "")}, 1.0);
        const n = r.pcm.length; const i16 = new Int16Array(n); let rms = 0, mx = 0;
        for (let i = 0; i < n; i++) { let v = r.pcm[i]; if (v > 1) v = 1; else if (v < -1) v = -1; if (v < 0) mx = Math.max(mx, -v); else mx = Math.max(mx, v); rms += v * v; i16[i] = v < 0 ? Math.round(v * 32768) : Math.round(v * 32767); }
        const u8 = new Uint8Array(i16.buffer); let bin = ''; const CH = 0x8000;
        for (let o = 0; o < u8.length; o += CH) bin += String.fromCharCode.apply(null, u8.subarray(o, o + CH));
        return JSON.stringify({ ok: true, sr: r.sampleRate || 24000, samples: n, sec: +(n / (r.sampleRate || 24000)).toFixed(2), rms: +Math.sqrt(rms / n).toFixed(4), max: +mx.toFixed(3), elapsedMs: Math.round(r.elapsedMs), timings: r.timings || null, b64: btoa(bin) });
      } catch (e) { return JSON.stringify({ ok: false, err: String(e && e.message || e) }); }
    })()`;
    const t1 = Date.now(); const res = await evalJs(expr, true); const wall = ((Date.now() - t1) / 1000).toFixed(1);
    let o; try { o = JSON.parse(res); } catch (e) { o = { ok: false, err: "bad result " + String(res).slice(0, 200) }; }
    if (o.ok && o.b64) {
      const buf = Buffer.from(o.b64, "base64"); const pcm = new Int16Array(buf.buffer, buf.byteOffset, Math.floor(buf.byteLength / 2));
      writeWav(wav, pcm, o.sr);
      index.clips[ck] = base; fs.writeFileSync(indexPath, JSON.stringify(index, null, 1));
      ok++;
      console.log(`[${el()}] OK ${j.ph}${j.voice}/${j.emo} "${j.text.slice(0, 18)}" sec=${o.sec} rms=${o.rms} max=${o.max} wall=${wall}s t=${JSON.stringify(o.timings && { flow: o.timings.flowMs, pre: o.timings.prefillMs, dec: o.timings.decodeMs })}`);
      log.push({ key: j.key, voice: j.voice, ok: true, sec: o.sec, rms: o.rms, wall });
    } else {
      fail++;
      console.log(`[${el()}] FAIL ${j.voice} "${j.text.slice(0, 18)}" ${o.err} logs=${JSON.stringify((await evalJs("JSON.stringify((window.__logs||[]).slice(-4))")) || "").slice(0, 300)}`);
      log.push({ key: j.key, voice: j.voice, ok: false, err: o.err });
      if (/out of memory|OOM/i.test(String(o.err))) { await sleep(5000); }
    }
    fs.writeFileSync(path.join(outDir, "_render_log.json"), JSON.stringify({ last: j.key, done, ok, fail, jobs: jobs.length, log }, null, 1));
    await sleep(300);
  }
  console.log(`[${el()}] DONE jobs=${jobs.length} ok=${ok} fail=${fail}`);
  try { await send("Browser.close"); } catch (e) { }
  await sleep(500); try { proc.kill(); } catch (e) { }
  server.close(); setTimeout(() => process.exit(0), 300);
}
main().catch((e) => { console.log("FATAL", e && e.stack || e); try { proc.kill(); } catch (_) { } server.close(); setTimeout(() => process.exit(1), 300); });