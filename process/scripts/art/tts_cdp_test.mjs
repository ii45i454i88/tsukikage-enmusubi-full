// 通过 CDP 驱动 Edge 测试网页版 CosyVoice3 语音引擎（首次加载 / 合成）
// 用法: node tts_cdp_test.mjs <load|synth|state> [text] [voiceId] [instruct] [maxWaitSec] [headed]
import { spawn } from "node:child_process";
import fs from "node:fs";

const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const PORT = 9335;
const PROFILE = "D:\\galagame\\_art\\edge_tts_profile";
const URL = process.argv[6] || "http://127.0.0.1:8123/tts-selftest.html";
const mode = process.argv[2] || "state";
const text = process.argv[3] || "你好呀，今天的海风很温柔。";
const voice = process.argv[4] || "pyro_037";
const instruct = process.argv[5] === undefined || process.argv[5] === "-" ? "" : process.argv[5];
const maxWait = Number(process.argv[7] || 240);
const headed = process.argv[8] === "headed";

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const args = [
  headed ? "--new-window" : "--headless=new",
  "--remote-debugging-port=" + PORT,
  "--user-data-dir=" + PROFILE,
  "--no-first-run", "--no-default-browser-check",
  "--enable-unsafe-webgpu", "--ignore-gpu-blocklist",
  "--autoplay-policy=no-user-gesture-required",
  "--disable-background-timer-throttling", "--disable-renderer-backgrounding",
  "--disable-features=CalculateNativeWinOcclusion",
  "--window-size=1280,800",
  "--disable-extensions",
  "about:blank",
];
const proc = spawn(EDGE, args, { stdio: "ignore" });
let ws = null;
let id = 0;
const pend = new Map();
function send(method, params) {
  return new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
}
async function evalJs(expression, awaitPromise = true) {
  const r = await send("Runtime.evaluate", { expression, awaitPromise, returnByValue: true });
  if (r.result && r.result.exceptionDetails) {
    return { __err: JSON.stringify(r.result.exceptionDetails).slice(0, 800) };
  }
  return r.result && r.result.result ? r.result.result.value : undefined;
}

async function main() {
  // 等调试端口
  let page = null;
  for (let i = 0; i < 60; i++) {
    await sleep(500);
    try {
      const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
      page = list.find((t) => t.type === "page" && !String(t.url).startsWith("chrome-extension")) || null;
      if (page) break;
    } catch (e) { /* retry */ }
  }
  if (!page) { console.log("NO_PAGE"); proc.kill(); process.exit(1); }
  ws = new WebSocket(page.webSocketDebuggerUrl);
  ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
  await new Promise((r) => (ws.onopen = r));
  await send("Runtime.enable");
  await send("Page.enable");
  await send("Page.navigate", { url: URL });
  await sleep(1500);
  for (let i = 0; i < 40; i++) {
    const ready = await evalJs("!!(window.TsukiTTS && document.readyState === 'complete')");
    if (ready === true) break;
    await sleep(500);
  }

  const boot = await evalJs(`JSON.stringify({has: !!window.TsukiTTS, state: window.TsukiTTS ? window.TsukiTTS.state : null, gpu: !!navigator.gpu, logs: window.__logs || []})`);
  console.log("BOOT", boot);

  if (mode === "state") {
    console.log(JSON.stringify(await evalJs("JSON.stringify(window.TsukiTTS.state)")));
  } else if (mode === "load") {
    console.log("LOAD_START", JSON.stringify(await evalJs("window.TsukiTTS.loadModel(false), 'ok'")));
    const t0 = Date.now();
    let lastLine = "";
    for (;;) {
      await sleep(2500);
      const st = await evalJs("JSON.stringify({s: window.TsukiTTS.state, logs: (window.__logs||[]).slice(-6)})");
      let o; try { o = JSON.parse(st); } catch (e) { console.log("raw", st); continue; }
      const s = o.s;
      const line = `${s.modelState} | ${s.progressStage} | ${(s.progressRatio * 100).toFixed(1)}% | backend=${s.backend} | err=${s.lastError}`;
      if (line !== lastLine) { console.log(`[${((Date.now() - t0) / 1000).toFixed(1)}s]`, line); lastLine = line; }
      if (s.modelState === "ready" || s.modelState === "error") { console.log("LOGS", JSON.stringify(o.logs)); break; }
      if ((Date.now() - t0) / 1000 > maxWait) { console.log("TIMEOUT_WAIT"); break; }
    }
  } else if (mode === "synth") {
    // 等就绪
    const t0 = Date.now();
    for (;;) {
      const s = JSON.parse(await evalJs("JSON.stringify(window.TsukiTTS.state)"));
      if (s.modelState === "ready") break;
      if (s.modelState === "idle" && Date.now() - t0 > 3000) { await evalJs("window.TsukiTTS.loadModel(false), 'ok'"); }
      if (s.modelState === "error") { console.log("MODEL_ERROR", s.lastError); proc.kill(); process.exit(2); }
      if ((Date.now() - t0) / 1000 > maxWait) { console.log("TIMEOUT_WAIT_READY", JSON.stringify(s)); proc.kill(); process.exit(3); }
      await sleep(2000);
    }
    console.log("READY after", ((Date.now() - t0) / 1000).toFixed(1), "s:", JSON.stringify(JSON.parse(await evalJs("JSON.stringify(window.TsukiTTS.state)"))));
    const expr = `(async () => {
      try {
        const r = await window.TsukiTTS._synth(${JSON.stringify(text)}, ${JSON.stringify(voice)}, ${JSON.stringify(instruct)}, 1.0);
        let rms = 0, mx = 0;
        for (let i = 0; i < r.pcm.length; i++) { const v = r.pcm[i]; rms += v * v; const a = v < 0 ? -v : v; if (a > mx) mx = a; }
        rms = Math.sqrt(rms / r.pcm.length);
        window.__lastPcm = r.pcm;
        return JSON.stringify({ ok: true, samples: r.samples, sec: +(r.samples / r.sampleRate).toFixed(2), elapsedMs: Math.round(r.elapsedMs), tokens: r.tokens, count: r.count, backend: r.backend, rms: +rms.toFixed(4), max: +mx.toFixed(4) });
      } catch (e) { return JSON.stringify({ ok: false, err: String(e && e.message || e), logs: window.__logs || [] }); }
    })()`;
    const t1 = Date.now();
    const res = await evalJs(expr, true);
    console.log("SYNTH", ((Date.now() - t1) / 1000).toFixed(1) + "s", res);
    console.log("STATE", await evalJs("JSON.stringify(window.TsukiTTS.state)"));
    console.log("LOGS", await evalJs("JSON.stringify((window.__logs||[]).slice(-10))"));
  } else if (mode === "bench") {
    // 连续合成长度不同的多段台词，测首次编译开销与稳态速度
    const t0 = Date.now();
    for (;;) {
      const s = JSON.parse(await evalJs("JSON.stringify(window.TsukiTTS.state)"));
      if (s.modelState === "ready") break;
      if (s.modelState === "idle" && Date.now() - t0 > 3000) { await evalJs("window.TsukiTTS.loadModel(false), 'ok'"); }
      if (s.modelState === "error") { console.log("MODEL_ERROR", s.lastError); proc.kill(); process.exit(2); }
      if ((Date.now() - t0) / 1000 > maxWait) { console.log("TIMEOUT_WAIT_READY", JSON.stringify(s)); proc.kill(); process.exit(3); }
      await sleep(2000);
    }
    console.log("READY after", ((Date.now() - t0) / 1000).toFixed(1), "s");
    const cases = [
      ["short", "你好呀。", "pyro_037", ""],
      ["main", text, voice, instruct],
      ["other", "早上好，悠。今天也要一起加油哦！", "cryo_074", "用开心的语气说"],
    ];
    for (const [name, tx, vc, ins] of cases) {
      const expr = `(async () => {
        try {
          const r = await window.TsukiTTS._synth(${JSON.stringify(tx)}, ${JSON.stringify(vc)}, ${JSON.stringify(ins)}, 1.0);
          let rms = 0, mx = 0;
          for (let i = 0; i < r.pcm.length; i++) { const v = r.pcm[i]; rms += v * v; const a = v < 0 ? -v : v; if (a > mx) mx = a; }
          rms = Math.sqrt(rms / r.pcm.length);
          return JSON.stringify({ ok: true, samples: r.samples, sec: +(r.samples / r.sampleRate).toFixed(2), elapsedMs: Math.round(r.elapsedMs), tokens: r.tokens, count: r.count, backend: r.backend, rms: +rms.toFixed(4), max: +mx.toFixed(4), timings: r.timings });
        } catch (e) { return JSON.stringify({ ok: false, err: String(e && e.message || e), logs: window.__logs || [] }); }
      })()`;
      const t1 = Date.now();
      const res = await evalJs(expr, true);
      console.log("BENCH", name, ((Date.now() - t1) / 1000).toFixed(1) + "s", res);
    }
    console.log("LOGS", await evalJs("JSON.stringify((window.__logs||[]).slice(-10))"));
  }
  try { await send("Browser.close"); } catch (e) { }
  await sleep(500);
  try { proc.kill(); } catch (e) { }
  setTimeout(() => process.exit(0), 400);
}
main().catch((e) => { console.log("FATAL", e && e.stack || e); try { proc.kill(); } catch (_) { } process.exit(1); });