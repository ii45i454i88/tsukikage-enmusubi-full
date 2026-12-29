// V4.2.9 网页版端到端冒烟：本地静态服务 WebPkg_429 → 无头 Edge 启动 → 探针 + 语音面板 + 开始游戏 + 逐句语音状态
import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { spawn } from "node:child_process";

const ROOT = "D:\\galagame\\WebPkg_429";
const PORT = 8134, CDP = 9344;
const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const PROFILE = "D:\\galagame\\_art\\edge_web429_profile";
const OUT = "D:\\galagame\\_art";
const MIME = { ".html": "text/html; charset=utf-8", ".js": "application/javascript; charset=utf-8", ".css": "text/css; charset=utf-8", ".json": "application/json; charset=utf-8", ".ico": "image/x-icon", ".png": "image/png", ".unityweb": "application/octet-stream" };
const srv = http.createServer((req, res) => {
  let u = decodeURIComponent(req.url.split("?")[0]); if (u === "/") u = "/index.html";
  const p = path.join(ROOT, u);
  fs.readFile(p, (e, b) => {
    if (e) { res.statusCode = 404; res.end("nf"); return; }
    res.setHeader("Content-Type", MIME[path.extname(p)] || "application/octet-stream");
    res.end(b);
  });
});
await new Promise((r) => srv.listen(PORT, "127.0.0.1", r));
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const proc = spawn(EDGE, ["--headless=new", "--remote-debugging-port=" + CDP, "--user-data-dir=" + PROFILE, "--no-first-run", "--no-default-browser-check", "--ignore-gpu-blocklist", "--autoplay-policy=no-user-gesture-required", "--disable-background-timer-throttling", "--disable-renderer-backgrounding", "--disable-features=CalculateNativeWinOcclusion", "--window-size=1280,800", "http://127.0.0.1:" + PORT + "/index.html"], { stdio: "ignore", detached: true });
proc.unref();
let page = null;
for (let i = 0; i < 60; i++) {
  await sleep(500);
  try {
    const list = await (await fetch(`http://127.0.0.1:${CDP}/json/list`)).json();
    page = list.find((t) => t.type === "page" && String(t.url).includes("index.html"));
    if (page) break;
  } catch (e) { }
}
if (!page) { console.log("NO_PAGE"); srv.close(); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map(); const logs = []; const errors = [];
ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); return; }
  if (m.method === "Runtime.consoleAPICalled") {
    const txt = (m.params.args || []).map((a) => (a.value !== undefined ? String(a.value) : (a.description || ""))).join(" ");
    if (txt.trim() && !/AudioContext|GPU stall/.test(txt) && !/UnityLoader|WebGL: INVALID/.test(txt)) logs.push(txt.trim().slice(0, 220));
  } else if (m.method === "Runtime.exceptionThrown") {
    const d = m.params.exceptionDetails; errors.push(((d.exception && d.exception.description) || d.text || "exception").slice(0, 300));
  }
};
await new Promise((r) => (ws.onopen = r));
const send = (method, params) => new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
const evalJs = async (expr, awaitPromise = true) => { const r = await send("Runtime.evaluate", { expression: expr, awaitPromise, returnByValue: true }); if (r.result && r.result.exceptionDetails) return "__ERR__" + JSON.stringify(r.result.exceptionDetails).slice(0, 300); return r.result && r.result.result ? r.result.result.value : undefined; };
const shot = async (name) => { const s = await send("Page.captureScreenshot", { format: "png" }); fs.writeFileSync(path.join(OUT, name), Buffer.from(s.result.data, "base64")); console.log("SHOT", name); };
await send("Runtime.enable"); await send("Page.enable");

const t0 = Date.now();
let ready = false;
for (let i = 0; i < 150; i++) { await sleep(1000); if ((await evalJs("!!window.__unityInstance")) === true) { ready = true; break; } }
console.log("UNITY_READY", ready, "after", ((Date.now() - t0) / 1000).toFixed(1) + "s");
await sleep(5000);

console.log("TITLE_PROBE", await evalJs(`JSON.stringify({title:document.title,build:(document.querySelector('#unity-build-title')||{}).textContent,tts:window.TsukiTTS?window.TsukiTTS.getState():null, voices: window.TsukiTTS?window.TsukiTTS.getVoices().length:0, panel:!!document.getElementById('tsuki-tts-panel'), footer:Array.from(document.querySelectorAll('#unity-footer button')).map(b=>b.id+':'+b.textContent)})`));
await shot("v429_web_title.png");

// 打开语音面板
await evalJs("document.querySelector('#unity-tts-btn').click(),'ok'");
await sleep(2500);
console.log("PANEL", await evalJs(`JSON.stringify({open:!document.getElementById('tsuki-tts-panel').hasAttribute('hidden'),badge:(document.getElementById('tts-badge')||{}).textContent,status:((document.getElementById('tts-status-text')||{}).textContent||'').slice(0,90),volume:(document.getElementById('tts-volume')||{}).value,volumeText:(document.getElementById('tts-volume-val')||{}).textContent,selects:Array.from(document.querySelectorAll('#tsuki-tts-panel select')).map(s=>s.id+':'+s.options.length+':'+s.value)})`));
await shot("v429_web_panel.png");
// 在面板里切一个小穗的声线：下一项（验证 309 声线可选 + 面板写回）
console.log("CHANGE_VOICE", await evalJs(`(()=>{const s=document.querySelector('#tsuki-tts-panel select');const before=s.value;s.selectedIndex=(s.selectedIndex+1)%s.options.length;s.dispatchEvent(new Event('change',{bubbles:true}));return before+' -> '+s.value+' opt='+s.options.length})()`));
await sleep(1500);
console.log("STATE_AFTER_CHANGE", await evalJs("JSON.stringify(window.TsukiTTS.getState())"));
// 恢复为默认声线：选回 zh-CN-XiaoyiNeural
console.log("RESTORE_VOICE", await evalJs(`(()=>{const s=document.querySelector('#tsuki-tts-panel select');const idx=Array.from(s.options).findIndex(o=>o.value==='zh-CN-XiaoyiNeural');if(idx>=0){s.selectedIndex=idx;s.dispatchEvent(new Event('change',{bubbles:true}));}return s.value})()`));
await sleep(800);
await evalJs("document.querySelector('#tts-close').click(),'ok'");
await sleep(500);

// 点击 开始游戏
const rect = JSON.parse(await evalJs(`(()=>{const c=document.querySelector('#unity-canvas');const r=c.getBoundingClientRect();return JSON.stringify({x:r.x,y:r.y,w:r.width,h:r.height})})()`));
console.log("CANVAS", JSON.stringify(rect));
const nx = 0.139, ny = 0.479;
const x = rect.x + rect.w * nx, y = rect.y + rect.h * ny;
await send("Input.dispatchMouseEvent", { type: "mouseMoved", x, y });
await send("Input.dispatchMouseEvent", { type: "mousePressed", x, y, button: "left", clickCount: 1 });
await sleep(80);
await send("Input.dispatchMouseEvent", { type: "mouseReleased", x, y, button: "left", clickCount: 1 });
console.log("CLICKED start at", x.toFixed(0), y.toFixed(0));

for (let step = 1; step <= 3; step++) {
  await sleep(9000);
  console.log("GAME_STEP" + step, await evalJs("JSON.stringify(window.TsukiTTS.getState())"));
  await shot("v429_web_play" + step + ".png");
  if (step < 3) { await send("Input.dispatchMouseEvent", { type: "mousePressed", x: rect.x + rect.w * 0.5, y: rect.y + rect.h * 0.8, button: "left", clickCount: 1 }); await sleep(60); await send("Input.dispatchMouseEvent", { type: "mouseReleased", x: rect.x + rect.w * 0.5, y: rect.y + rect.h * 0.8, button: "left", clickCount: 1 }); }
}
console.log("--- TTS LOGS ---");
for (const l of logs.filter((l) => /TsukiTTS|\[TTS\]|edge|synth/i.test(l)).slice(-25)) console.log(l);
console.log("--- EXCEPTIONS (" + errors.length + ") ---");
for (const e of errors.slice(0, 8)) console.log(e);
ws.close();
try { process.kill(proc.pid); } catch (e) { }
srv.close();
process.exit(0);