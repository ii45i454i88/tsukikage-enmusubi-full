// V4.2.8 网页版实机冒烟：无头 Edge 打开发布包 → 等 Unity 启动 → 检查页面/语音模块 → 截图 → 保持浏览器开启供后续驱动
// 用法: node web427_boot.mjs [url] [port] [profileDir]
import { spawn } from "node:child_process";
import fs from "node:fs";

const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const URL = process.argv[2] || "http://127.0.0.1:8128/index.html";
const PORT = process.argv[3] || "9338";
const PROFILE = process.argv[4] || "D:\\galagame\\_art\\edge_web428_profile";
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const args = [
  "--headless=new",
  "--remote-debugging-port=" + PORT,
  "--user-data-dir=" + PROFILE,
  "--no-first-run", "--no-default-browser-check",
  "--enable-unsafe-webgpu", "--ignore-gpu-blocklist",
  "--autoplay-policy=no-user-gesture-required",
  "--disable-background-timer-throttling", "--disable-renderer-backgrounding",
  "--disable-features=CalculateNativeWinOcclusion",
  "--window-size=1280,800",
  "--disable-extensions",
  URL,
];
const proc = spawn(EDGE, args, { stdio: "ignore", detached: true });
proc.unref();
let ws = null, id = 0;
const pend = new Map();
const logs = [], errors = [];
function send(method, params) {
  return new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
}
async function evalJs(expression, awaitPromise = true) {
  const r = await send("Runtime.evaluate", { expression, awaitPromise, returnByValue: true });
  if (r.result && r.result.exceptionDetails) return { __err: JSON.stringify(r.result.exceptionDetails).slice(0, 500) };
  return r.result && r.result.result ? r.result.result.value : undefined;
}
let page = null;
for (let i = 0; i < 80; i++) {
  await sleep(500);
  try {
    const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
    page = list.find((t) => t.type === "page" && String(t.url).includes("index.html")) || null;
    if (page) break;
  } catch (e) { /* retry */ }
}
if (!page) { console.log("NO_PAGE"); process.exit(1); }
console.log("PAGE", page.url);
ws = new WebSocket(page.webSocketDebuggerUrl);
ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); return; }
  if (m.method === "Runtime.consoleAPICalled") {
    const txt = (m.params.args || []).map((a) => (a.value !== undefined ? String(a.value) : (a.description || ""))).join(" ");
    if (txt.trim() && !/AudioContext|GPU stall/.test(txt)) logs.push(`[${m.params.type}] ${txt.trim().slice(0, 240)}`);
  } else if (m.method === "Runtime.exceptionThrown") {
    const d = m.params.exceptionDetails;
    errors.push((d.exception && d.exception.description) || d.text || "exception");
  }
};
await new Promise((r) => (ws.onopen = r));
await send("Runtime.enable");
await send("Page.enable");
await send("Log.enable");

const t0 = Date.now();
let ready = false;
for (let i = 0; i < 150; i++) {
  await sleep(1000);
  const v = await evalJs("!!window.__unityInstance");
  if (v === true) { ready = true; break; }
}
console.log("UNITY_READY", ready, "after", ((Date.now() - t0) / 1000).toFixed(1) + "s");
await sleep(4000);
const probe = await evalJs(`JSON.stringify({
  title: document.title,
  buildTitle: (document.querySelector('#unity-build-title')||{}).textContent,
  loadingBar: (()=>{const l=document.querySelector('#unity-loading-bar');return l?getComputedStyle(l).display:'?'})(),
  canvas: (()=>{const c=document.querySelector('#unity-canvas');return {w:c.width,h:c.height,cw:c.clientWidth,ch:c.clientHeight}})(),
  footerButtons: Array.from(document.querySelectorAll('#unity-footer button')).map(b=>b.id+':'+b.textContent),
  tts: window.TsukiTTS ? {ver: window.TsukiTTS.version, state: window.TsukiTTS.state} : null,
  panelExists: !!document.getElementById('tsuki-tts-panel')
})`);
console.log("PROBE", probe);
let shot = await send("Page.captureScreenshot", { format: "png" });
fs.writeFileSync("D:\\galagame\\_art\\v428_title.png", Buffer.from(shot.result.data, "base64"));
console.log("SHOT D:\\galagame\\_art\\v428_title.png");

// 打开语音面板
await evalJs("document.querySelector('#unity-tts-btn').click(), 'ok'");
await sleep(2500);
const panel = await evalJs(`JSON.stringify({
  open: !document.getElementById('tsuki-tts-panel').hasAttribute('hidden'),
  badge: (document.getElementById('tts-badge')||{}).textContent,
  status: ((document.getElementById('tts-status-text')||{}).textContent||'').slice(0,80),
  btnActive: document.getElementById('unity-tts-btn').classList.contains('active'),
  options: ['tts-voice-shio','tts-voice-yu','tts-voice-xi','tts-voice-narr'].map(id=>{const e=document.getElementById(id);return e?{id, n:e.options.length, sel:e.value, opts:Array.from(e.options).map(o=>o.textContent.split(' ')[0])}:null}),
  volume: (document.getElementById('tts-volume')||{}).value, volumeText: (document.getElementById('tts-volume-val')||{}).textContent,
  narrationChecked: (document.getElementById('tts-narration')||{}).checked, hasOtherSelect: !!document.getElementById('tts-voice-other'),
  speed: (document.getElementById('tts-speed')||{}).value,
  enabled: (document.getElementById('tts-enabled')||{}).checked
})`);
console.log("PANEL", panel);
shot = await send("Page.captureScreenshot", { format: "png" });
fs.writeFileSync("D:\\galagame\\_art\\v428_panel.png", Buffer.from(shot.result.data, "base64"));
console.log("SHOT D:\\galagame\\_art\\v428_panel.png");
// 关掉面板，保持浏览器运行
await evalJs("document.querySelector('#tts-close').click(), 'ok'");
console.log("--- CONSOLE (" + logs.length + ") ---");
for (const l of logs.slice(-40)) console.log(l);
console.log("--- EXCEPTIONS (" + errors.length + ") ---");
for (const e of errors.slice(0, 10)) console.log(e.slice(0, 400));
ws.close();
process.exit(0);
