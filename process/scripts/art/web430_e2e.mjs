// V4.3.0 网页版端到端冒烟：本地静态服务 WebPkg_430 → 无头 Edge → 探针 + edge 回归 + 云端 API（mock）面板与逐句朗读
import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { spawn } from "node:child_process";

const ROOT = "D:\\galagame\\WebPkg_430";
const PORT = 8135, CDP = 9345;
const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const PROFILE = "D:\\galagame\\_art\\edge_web430_profile";
const OUT = "D:\\galagame\\_art";
const MOCK_LOG = "D:\\galagame\\_art\\mock_cloud_tts.log";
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
const mock = spawn("python", ["D:\\galagame\\_art\\mock_cloud_tts.py"], { stdio: "ignore", detached: false });
await sleep(1200);
const proc = spawn(EDGE, ["--headless=new", "--remote-debugging-port=" + CDP, "--user-data-dir=" + PROFILE, "--no-first-run", "--no-default-browser-check", "--ignore-gpu-blocklist", "--autoplay-policy=no-user-gesture-required", "--disable-background-timer-throttling", "--disable-renderer-backgrounding", "--disable-features=CalculateNativeWinOcclusion", "--window-size=1280,860", "http://127.0.0.1:" + PORT + "/index.html"], { stdio: "ignore", detached: true });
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
if (!page) { console.log("NO_PAGE"); try { mock.kill(); } catch (e) { } srv.close(); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map(); const logs = []; const errors = [];
ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); return; }
  if (m.method === "Runtime.consoleAPICalled") {
    const txt = (m.params.args || []).map((a) => (a.value !== undefined ? String(a.value) : (a.description || ""))).join(" ");
    if (txt.trim() && !/AudioContext|GPU stall/.test(txt) && !/UnityLoader|WebGL: INVALID/.test(txt)) logs.push(txt.trim().slice(0, 240));
  } else if (m.method === "Runtime.exceptionThrown") {
    const d = m.params.exceptionDetails; errors.push(((d.exception && d.exception.description) || d.text || "exception").slice(0, 300));
  }
};
await new Promise((r) => (ws.onopen = r));
const send = (method, params) => new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
const evalJs = async (expr, awaitPromise = true) => { const r = await send("Runtime.evaluate", { expression: expr, awaitPromise, returnByValue: true }); if (r.result && r.result.exceptionDetails) return "__ERR__" + JSON.stringify(r.result.exceptionDetails).slice(0, 300); return r.result && r.result.result ? r.result.result.value : undefined; };
const shot = async (name) => { const s = await send("Page.captureScreenshot", { format: "png" }); fs.writeFileSync(path.join(OUT, name), Buffer.from(s.result.data, "base64")); console.log("SHOT", name); };
const mockLines = () => { try { return fs.readFileSync(MOCK_LOG, "utf8").trim().split(/\r?\n/).filter(Boolean); } catch (e) { return []; } };
await send("Runtime.enable"); await send("Page.enable");

const t0 = Date.now();
let ready = false;
for (let i = 0; i < 150; i++) { await sleep(1000); if ((await evalJs("!!window.__unityInstance")) === true) { ready = true; break; } }
console.log("UNITY_READY", ready, "after", ((Date.now() - t0) / 1000).toFixed(1) + "s");
await sleep(5000);

console.log("TITLE_PROBE", await evalJs(`JSON.stringify({title:document.title,build:(document.querySelector('#unity-build-title')||{}).textContent,tts:window.TsukiTTS?window.TsukiTTS.getState():null, voices: window.TsukiTTS?window.TsukiTTS.getVoices().length:0, panel:!!document.querySelector('.tts-panel'), footer:Array.from(document.querySelectorAll('#unity-footer button')).map(b=>b.id+':'+b.textContent)})`));
await shot("v430_web_title.png");

// —— edge 引擎回归：直连合成一次（真实微软服务）
const edgeBytes = await evalJs(`window.TsukiTTS._synth('你好呀，我是小穗。','zh-CN-XiaoyiNeural','+0%','+0Hz').then(n=>'bytes='+n).catch(e=>'ERR '+e)`);
console.log("EDGE_SYNTH", edgeBytes);

// —— 打开语音面板（edge 默认）
await evalJs("document.querySelector('#unity-tts-btn').click(),'ok'");
await sleep(1200);
console.log("PANEL_EDGE", await evalJs(`JSON.stringify({open:!document.querySelector('.tts-panel').hidden,badge:(document.getElementById('tts-badge')||{}).textContent,engine:(document.getElementById('tts-engine')||{}).value,edgeHidden:document.getElementById('tts-edge-box').hidden,cloudHidden:document.getElementById('tts-cloud-box').hidden,status:((document.getElementById('tts-status')||{}).textContent||'').slice(0,80),selects:Array.from(document.querySelectorAll('#tts-edge-box select')).map(s=>s.id+':'+s.options.length+':'+s.value),foot:(document.getElementById('tts-foot-text')||{}).textContent})`));
await shot("v430_web_panel_edge.png");

// —— 切到云端 API 引擎 + 填写 mock 配置
const fill = (sel, val) => `(()=>{const el=document.querySelector('${sel}');el.value=${JSON.stringify(val)};el.dispatchEvent(new Event('change',{bubbles:true}));return el.value})()`;
await evalJs(`(()=>{const el=document.getElementById('tts-engine');el.value='cloud';el.dispatchEvent(new Event('change',{bubbles:true}));return el.value})()`);
await sleep(400);
console.log("FILL", await evalJs(fill("#tts-cloud-url", "http://127.0.0.1:8791/v1")));
await sleep(200);
console.log("FILL", await evalJs(fill("#tts-cloud-key", "sk-test")));
await sleep(200);
console.log("FILL", await evalJs(fill("#tts-cloud-model", "tts-1")));
await sleep(200);
console.log("FILL", await evalJs(fill("#tts-cloud-fmt", "wav")));
await sleep(200);
for (const [i, v] of [[0, "nova"], [1, "shimmer"], [2, "alloy"], [3, "alloy"], [4, "nova"]]) { await evalJs(fill("#tts-cloud-v" + i, v)); await sleep(150); }
await sleep(600);
console.log("PANEL_CLOUD", await evalJs(`JSON.stringify({badge:(document.getElementById('tts-badge')||{}).textContent,engine:document.getElementById('tts-engine').value,edgeHidden:document.getElementById('tts-edge-box').hidden,cloudHidden:document.getElementById('tts-cloud-box').hidden,status:((document.getElementById('tts-status')||{}).textContent||'').slice(0,120),vals:['tts-cloud-url','tts-cloud-key','tts-cloud-model','tts-cloud-fmt','tts-cloud-v0','tts-cloud-v1','tts-cloud-v2','tts-cloud-v3','tts-cloud-v4'].map(id=>document.getElementById(id).value),foot:(document.getElementById('tts-foot-text')||{}).textContent})`));
console.log("STATE_CLOUD", await evalJs("JSON.stringify(window.TsukiTTS.getState())"));
await shot("v430_web_panel_cloud.png");

// —— 点「试听小穗」→ 云端 API 合成（mock）
const before = mockLines().length;
await evalJs("document.getElementById('tts-test').click(),'ok'");
await sleep(3500);
console.log("AFTER_TEST_CLOUD", await evalJs("JSON.stringify((s=>({speaking:s.speaking,synthesizing:s.synthesizing,cloudLastError:s.cloudLastError,current:s.current,cloudEndpoint:s.cloudEndpoint}))(window.TsukiTTS.getState()))"));
console.log("MOCK_REQS", mockLines().length - before, mockLines().slice(-2).join("\n"));

// —— 失败路径：不可达地址 → cloudLastError + 回退
await evalJs(fill("#tts-cloud-url", "http://127.0.0.1:1/v1"));
await sleep(400);
await evalJs("document.getElementById('tts-test').click(),'ok'");
await sleep(3000);
console.log("AFTER_TEST_FAIL", await evalJs("JSON.stringify((s=>({speaking:s.speaking,synthesizing:s.synthesizing,cloudLastError:s.cloudLastError,badge:document.getElementById('tts-badge').textContent,status:(document.getElementById('tts-status').textContent||'').slice(0,110)}))(window.TsukiTTS.getState()))"));
await shot("v430_web_panel_cloud_err.png");
// 恢复 mock 地址
await evalJs(fill("#tts-cloud-url", "http://127.0.0.1:8791/v1"));
await sleep(500);
// 直接调 _synthCloud 验证 happy 情绪 + gpt-4o instructions
await evalJs(fill("#tts-cloud-model", "gpt-4o-mini-tts"));
await sleep(300);
console.log("SYNTH_CLOUD_GPT4O", await evalJs(`window.TsukiTTS._synthCloud('今天的海风真舒服呀！','nova','happy').then(n=>'bytes='+n).catch(e=>'ERR '+e)`));
console.log("MOCK_LAST", mockLines().slice(-1).join(""));
await evalJs(fill("#tts-cloud-model", "tts-1"));
await sleep(300);
await evalJs("document.querySelector('.tts-close').click(),'ok'");
await sleep(500);

// —— 点「开始游戏」→ 逐句朗读走云端 API
const rect = JSON.parse(await evalJs(`(()=>{const c=document.querySelector('#unity-canvas');const r=c.getBoundingClientRect();return JSON.stringify({x:r.x,y:r.y,w:r.width,h:r.height})})()`));
const nx = 0.139, ny = 0.479;
const x = rect.x + rect.w * nx, y = rect.y + rect.h * ny;
await send("Input.dispatchMouseEvent", { type: "mouseMoved", x, y });
await send("Input.dispatchMouseEvent", { type: "mousePressed", x, y, button: "left", clickCount: 1 });
await sleep(80);
await send("Input.dispatchMouseEvent", { type: "mouseReleased", x, y, button: "left", clickCount: 1 });
console.log("CLICKED start at", x.toFixed(0), y.toFixed(0));
const beforePlay = mockLines().length;
for (let step = 1; step <= 3; step++) {
  await sleep(9000);
  console.log("GAME_STEP" + step, await evalJs("JSON.stringify((s=>({speaking:s.speaking,synthesizing:s.synthesizing,engine:s.activeEngine,current:s.current,cloudLastError:s.cloudLastError}))(window.TsukiTTS.getState()))"));
  await shot("v430_web_play" + step + ".png");
  if (step < 3) { await send("Input.dispatchMouseEvent", { type: "mousePressed", x: rect.x + rect.w * 0.5, y: rect.y + rect.h * 0.8, button: "left", clickCount: 1 }); await sleep(60); await send("Input.dispatchMouseEvent", { type: "mouseReleased", x: rect.x + rect.w * 0.5, y: rect.y + rect.h * 0.8, button: "left", clickCount: 1 }); }
}
console.log("MOCK_REQS_PLAY", mockLines().length - beforePlay);
console.log("MOCK_LAST2", mockLines().slice(-2).join("\n"));
console.log("--- TTS LOGS ---");
for (const l of logs.filter((l) => /TsukiTTS|\[TTS\]|cloud|edge|synth/i.test(l)).slice(-30)) console.log(l);
console.log("--- EXCEPTIONS (" + errors.length + ") ---");
for (const e of errors.slice(0, 8)) console.log(e);
ws.close();
try { process.kill(proc.pid); } catch (e) { }
try { mock.kill(); } catch (e) { }
srv.close();
process.exit(0);