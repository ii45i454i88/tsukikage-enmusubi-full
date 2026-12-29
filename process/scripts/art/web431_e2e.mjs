// V4.3.1 网页版端到端冒烟：本地静态服务 WebPkg_431 → 无头 Edge → 探针 + edge 回归 + 五家云端 API（mock）切换/合成/错误路径 + 实机逐句朗读
import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { spawn } from "node:child_process";

const ROOT = "D:\\galagame\\WebPkg_431";
const PORT = 8136, CDP = 9346;
const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const PROFILE = "D:\\galagame\\_art\\edge_web431_profile";
const OUT = "D:\\galagame\\_art";
const MOCK_LOG = "D:\\galagame\\_art\\mock_providers.log";
const WS_LOG = "D:\\galagame\\_art\\mock_qwen_ws.log";
const MOCK_BASE = "http://127.0.0.1:8792";
const PY_EMB = "D:\\galagame\\VoiceTool\\EdgeRuntime\\python\\python.exe";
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
const mock = spawn("python", ["D:\\galagame\\_art\\mock_providers.py", "8792"], { stdio: "ignore", detached: false });
const mockWs = spawn(PY_EMB, ["D:\\galagame\\_art\\mock_qwen_ws.py", "8793"], { stdio: "ignore", detached: false });
await sleep(1500);
const proc = spawn(EDGE, ["--headless=new", "--remote-debugging-port=" + CDP, "--user-data-dir=" + PROFILE, "--no-first-run", "--no-default-browser-check", "--ignore-gpu-blocklist", "--autoplay-policy=no-user-gesture-required", "--disable-background-timer-throttling", "--disable-renderer-backgrounding", "--disable-features=CalculateNativeWinOcclusion", "--window-size=1280,900", "http://127.0.0.1:" + PORT + "/index.html"], { stdio: "ignore", detached: true });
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
if (!page) { console.log("NO_PAGE"); try { mock.kill(); } catch (e) { } try { mockWs.kill(); } catch (e) { } srv.close(); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map(); const logs = []; const errors = [];
ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); return; }
  if (m.method === "Runtime.consoleAPICalled") {
    const txt = (m.params.args || []).map((a) => (a.value !== undefined ? String(a.value) : (a.description || ""))).join(" ");
    if (txt.trim() && !/AudioContext|GPU stall/.test(txt) && !/UnityLoader|WebGL: INVALID/.test(txt)) logs.push(txt.trim().slice(0, 260));
  } else if (m.method === "Runtime.exceptionThrown") {
    const d = m.params.exceptionDetails; errors.push(((d.exception && d.exception.description) || d.text || "exception").slice(0, 300));
  }
};
await new Promise((r) => (ws.onopen = r));
const send = (method, params) => new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
const evalJs = async (expr, awaitPromise = true) => { const r = await send("Runtime.evaluate", { expression: expr, awaitPromise, returnByValue: true }); if (r.result && r.result.exceptionDetails) return "__ERR__" + JSON.stringify(r.result.exceptionDetails).slice(0, 300); return r.result && r.result.result ? r.result.result.value : undefined; };
const shot = async (name) => { const s = await send("Page.captureScreenshot", { format: "png" }); fs.writeFileSync(path.join(OUT, name), Buffer.from(s.result.data, "base64")); console.log("SHOT", name); };
const mockLines = () => { try { return fs.readFileSync(MOCK_LOG, "utf8").trim().split(/\r?\n/).filter(Boolean); } catch (e) { return []; } };
const mockObjs = () => mockLines().map((l) => { try { return JSON.parse(l); } catch (e) { return {}; } });
const fill = (sel, val) => `(()=>{const el=document.querySelector('${sel}');el.value=${JSON.stringify(val)};el.dispatchEvent(new Event('change',{bubbles:true}));return el.value})()`;
const stateExpr = "JSON.stringify((s=>({engine:s.activeEngine,provider:s.cloudProvider,ep:s.cloudEndpoint,problem:s.cloudProblem,speaking:s.speaking,synthesizing:s.synthesizing,err:s.cloudLastError,cur:s.current}))(window.TsukiTTS.getState()))";
const panelExpr = "JSON.stringify({badge:document.getElementById('tts-badge').textContent,eng:document.getElementById('tts-engine').value,edgeHidden:document.getElementById('tts-edge-box').hidden,cloudHidden:document.getElementById('tts-cloud-box').hidden,provider:document.getElementById('tts-cloud-provider').value,appidHidden:document.getElementById('tts-cloud-appid-field').hidden,fmtHidden:document.getElementById('tts-cloud-fmt-field').hidden,modelLabel:document.getElementById('tts-cloud-model-label').textContent,note:(document.getElementById('tts-cloud-note').textContent||'').slice(0,44),status:(document.getElementById('tts-status').textContent||'').slice(0,110),vals:['tts-cloud-url','tts-cloud-model','tts-cloud-v0','tts-cloud-v1','tts-cloud-v2','tts-cloud-v3','tts-cloud-v4'].map(id=>document.getElementById(id).value)})";
const waitSynthIdle = async (maxMs = 12000) => { const t = Date.now(); while (Date.now() - t < maxMs) { const st = JSON.parse(await evalJs(stateExpr)); if (!st.synthesizing) return st; await sleep(300); } return JSON.parse(await evalJs(stateExpr)); };
await send("Runtime.enable"); await send("Page.enable");

const t0 = Date.now();
let ready = false;
for (let i = 0; i < 180; i++) { await sleep(1000); if ((await evalJs("!!window.__unityInstance")) === true) { ready = true; break; } }
console.log("UNITY_READY", ready, "after", ((Date.now() - t0) / 1000).toFixed(1) + "s");
await sleep(5000);

console.log("TITLE_PROBE", await evalJs(`JSON.stringify({title:document.title,build:(document.querySelector('#unity-build-title')||{}).textContent,ver:window.TsukiTTS?window.TsukiTTS.version:null,voices:window.TsukiTTS?window.TsukiTTS.getVoices().length:0,footer:Array.from(document.querySelectorAll('#unity-footer button')).map(b=>b.id+':'+b.textContent)})`));
await shot("v431_web_title.png");

// —— edge 引擎回归：直连合成一次（真实微软服务）
const edgeBytes = await evalJs(`window.TsukiTTS._synth('你好呀，我是小穗。','zh-CN-XiaoyiNeural','+0%','+0Hz').then(n=>'bytes='+n).catch(e=>'ERR '+e)`);
console.log("EDGE_SYNTH", edgeBytes);

// —— 打开语音面板（edge 默认）
await evalJs("document.querySelector('#unity-tts-btn').click(),'ok'");
await sleep(1200);
console.log("PANEL_EDGE", await evalJs(`JSON.stringify({open:!document.querySelector('.tts-panel').hidden,badge:(document.getElementById('tts-badge')||{}).textContent,engine:(document.getElementById('tts-engine')||{}).value,edgeHidden:document.getElementById('tts-edge-box').hidden,cloudHidden:document.getElementById('tts-cloud-box').hidden,selects:Array.from(document.querySelectorAll('#tts-edge-box select')).map(s=>s.id+':'+s.options.length+':'+s.value),providers:Array.from(document.querySelectorAll('#tts-cloud-provider option')).map(o=>o.value+'='+o.textContent)})`));
await shot("v431_web_panel_edge.png");

// 清空缓存避免旧结果命中
await evalJs("document.getElementById('tts-clear').click(),'ok'");
await sleep(800);

// —— 切到云端 API 引擎
await evalJs(`(()=>{const el=document.getElementById('tts-engine');el.value='cloud';el.dispatchEvent(new Event('change',{bubbles:true}));return el.value})()`);
await sleep(500);
console.log("CLOUD_DEFAULT", await evalJs(panelExpr));

// ========== ① OpenAI 兼容 ==========
let before = mockLines().length;
await evalJs(fill("#tts-cloud-url", MOCK_BASE + "/openai/v1")); await sleep(250);
await evalJs(fill("#tts-cloud-key", "sk-test")); await sleep(250);
await evalJs(fill("#tts-cloud-model", "tts-1")); await sleep(250);
await evalJs(fill("#tts-cloud-fmt", "wav")); await sleep(250);
for (const [i, v] of [[0, "nova"], [1, "shimmer"], [2, "alloy"], [3, "alloy"], [4, "nova"]]) { await evalJs(fill("#tts-cloud-v" + i, v)); await sleep(150); }
await sleep(400);
console.log("PANEL_OPENAI", await evalJs(panelExpr));
console.log("STATE_OPENAI", await evalJs(stateExpr));
await shot("v431_web_panel_openai.png");
await evalJs("document.getElementById('tts-test').click(),'ok'");
await sleep(1200);
let st = await waitSynthIdle(6000);
console.log("OPENAI_TEST", JSON.stringify(st));
let lines = mockObjs().slice(before);
console.log("OPENAI_MOCK", lines.length, JSON.stringify(lines[lines.length - 1] || null));
console.log("OPENAI_GPT4O", await evalJs(`window.TsukiTTS._synthCloud('今天的海风真舒服呀！','nova','happy').then(n=>'bytes='+n).catch(e=>'ERR '+e)`));
await sleep(300);
lines = mockObjs(); console.log("OPENAI_GPT4O_MOCK", JSON.stringify(lines[lines.length - 1] || null));
console.log("OPENAI_BADVOICE_FAIL", await evalJs(`window.TsukiTTS._synthCloud('测试一句。','bad-voice','neutral').then(n=>'bytes='+n).catch(e=>'ERR '+e)`));

// ========== ② Azure OpenAI ==========
await evalJs(fill("#tts-cloud-provider", "azure")); await sleep(700);
console.log("PANEL_AZURE_PRESET", await evalJs(panelExpr));
await evalJs(fill("#tts-cloud-url", MOCK_BASE + "/azure")); await sleep(250);
await evalJs(fill("#tts-cloud-key", "azure-key")); await sleep(250);
await evalJs(fill("#tts-cloud-model", "my-tts")); await sleep(250);
await evalJs(fill("#tts-cloud-fmt", "wav")); await sleep(250);
await sleep(500);
console.log("PANEL_AZURE_FILLED", await evalJs(panelExpr));
await shot("v431_web_panel_azure.png");
before = mockLines().length;
console.log("AZURE_SYNTH", await evalJs(`window.TsukiTTS._synthCloud('今天的海风真舒服呀！','zh-CN-XiaoyiNeural','happy').then(n=>'bytes='+n).catch(e=>'ERR '+e)`));
lines = mockObjs().slice(before); console.log("AZURE_MOCK", lines.length, JSON.stringify(lines[lines.length - 1] || null));
console.log("AZURE_BADKEY_FAIL", await evalJs(`(()=>{const el=document.getElementById('tts-cloud-key');el.value='wrong-key';el.dispatchEvent(new Event('change',{bubbles:true}));return window.TsukiTTS._synthCloud('换错误Key测试','zh-CN-XiaoyiNeural','neutral').then(n=>'bytes='+n).catch(e=>'ERR '+e)})()`));
await evalJs(fill("#tts-cloud-key", "azure-key")); await sleep(300);

// ========== ③ 阿里云 · Qwen-TTS（SSE 流式）==========
await evalJs(fill("#tts-cloud-provider", "qwen-tts")); await sleep(700);
console.log("PANEL_QWEN_PRESET", await evalJs(panelExpr));
await evalJs(fill("#tts-cloud-url", MOCK_BASE + "/qwen")); await sleep(250);
await evalJs(fill("#tts-cloud-key", "qwen-key")); await sleep(250);
await evalJs(fill("#tts-cloud-model", "qwen3-tts-flash")); await sleep(250);
await sleep(500);
console.log("PANEL_QWEN_FILLED", await evalJs(panelExpr));
await shot("v431_web_panel_qwen.png");
before = mockLines().length;
console.log("QWEN_SYNTH", await evalJs(`window.TsukiTTS._synthCloud('今天的海风真舒服呀！','Cherry','gentle').then(n=>'bytes='+n).catch(e=>'ERR '+e)`));
lines = mockObjs().slice(before); console.log("QWEN_MOCK", lines.length, JSON.stringify(lines[lines.length - 1] || null));
console.log("QWEN_BADKEY_FAIL", await evalJs(`(()=>{const el=document.getElementById('tts-cloud-key');el.value='bad-qwen-key';el.dispatchEvent(new Event('change',{bubbles:true}));return window.TsukiTTS._synthCloud('换错误Key测试','Cherry','neutral').then(n=>'bytes='+n).catch(e=>'ERR '+e)})()`));
await evalJs(fill("#tts-cloud-key", "qwen-key")); await sleep(300);

// ========== ④ 火山引擎 · 豆包语音 ==========
await evalJs(fill("#tts-cloud-provider", "volcengine")); await sleep(700);
console.log("PANEL_VOLC_PRESET", await evalJs(panelExpr));
await evalJs(fill("#tts-cloud-url", MOCK_BASE + "/volc")); await sleep(250);
await evalJs(fill("#tts-cloud-key", "volc-token")); await sleep(250);
await evalJs(fill("#tts-cloud-appid", "volc-app")); await sleep(250);
await sleep(500);
console.log("PANEL_VOLC_FILLED", await evalJs(panelExpr));
await shot("v431_web_panel_volc.png");
before = mockLines().length;
console.log("VOLC_SYNTH", await evalJs(`window.TsukiTTS._synthCloud('今天的海风真舒服呀！','zh_female_vv_moon_bigtts','happy').then(n=>'bytes='+n).catch(e=>'ERR '+e)`));
lines = mockObjs().slice(before); console.log("VOLC_MOCK", lines.length, JSON.stringify(lines[lines.length - 1] || null));
console.log("VOLC_NOAPPID", await evalJs(`(()=>{const el=document.getElementById('tts-cloud-appid');el.value='';el.dispatchEvent(new Event('change',{bubbles:true}));return JSON.stringify({rdy:!window.TsukiTTS.getState().cloudProblem,prob:window.TsukiTTS.getState().cloudProblem,syn:window.TsukiTTS._synthCloud('x','zh_female_vv_moon_bigtts','neutral').then(n=>'bytes='+n).catch(e=>'ERR '+e)})})()`));
await evalJs(fill("#tts-cloud-appid", "volc-app")); await sleep(300);

// ========== ⑤ 阿里云 · Qwen 实时（网页端应给出说明）==========
await evalJs(fill("#tts-cloud-provider", "qwen-realtime")); await sleep(700);
console.log("PANEL_QWEN_RT_PRESET", await evalJs(panelExpr));
console.log("STATE_QWEN_RT", await evalJs(stateExpr));
await shot("v431_web_panel_qwen_rt.png");
before = mockLines().length;
await evalJs("document.getElementById('tts-test').click(),'ok'");
await sleep(2500);
st = await waitSynthIdle(6000);
console.log("QWEN_RT_SPEAK_FALLBACK", JSON.stringify(st));
console.log("QWEN_RT_PANEL_AFTER", await evalJs(panelExpr));
await shot("v431_web_panel_qwen_rt_msg.png");

// ========== 失败路径（OpenAI 不可达）==========
await evalJs(fill("#tts-cloud-provider", "openai")); await sleep(700);
await evalJs(fill("#tts-cloud-url", "http://127.0.0.1:1/v1")); await sleep(250);
await evalJs(fill("#tts-cloud-key", "sk-test")); await sleep(250);
await evalJs(fill("#tts-cloud-model", "tts-1")); await sleep(250);
await evalJs(fill("#tts-cloud-fmt", "wav")); await sleep(250);
await sleep(400);
console.log("OPENAI_UNREACH_FILLED", await evalJs(panelExpr));
await evalJs("document.getElementById('tts-test').click(),'ok'");
await sleep(1500);
st = await waitSynthIdle(8000);
console.log("OPENAI_UNREACH_RESULT", JSON.stringify(st));
console.log("OPENAI_UNREACH_PANEL", await evalJs(panelExpr));
await shot("v431_web_panel_cloud_err.png");

// 恢复 mock（给实机逐句朗读用）
await evalJs(fill("#tts-cloud-url", MOCK_BASE + "/openai/v1")); await sleep(500);
console.log("FINAL_STATE", await evalJs(stateExpr));
await evalJs("document.querySelector('.tts-close').click(),'ok'");
await sleep(500);

// —— 点「开始游戏」→ 逐句朗读走云端 API（mock）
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
  console.log("GAME_STEP" + step, await evalJs(stateExpr));
  await shot("v431_web_play" + step + ".png");
  if (step < 3) { await send("Input.dispatchMouseEvent", { type: "mousePressed", x: rect.x + rect.w * 0.5, y: rect.y + rect.h * 0.8, button: "left", clickCount: 1 }); await sleep(60); await send("Input.dispatchMouseEvent", { type: "mouseReleased", x: rect.x + rect.w * 0.5, y: rect.y + rect.h * 0.8, button: "left", clickCount: 1 }); }
}
console.log("MOCK_REQS_PLAY", mockLines().length - beforePlay);
console.log("MOCK_LAST2", mockLines().slice(-2).join("\n"));
console.log("--- TTS LOGS ---");
for (const l of logs.filter((l) => /TsukiTTS|cloud|edge-tts|qwen|volc/i.test(l)).slice(-40)) console.log(l);
console.log("--- EXCEPTIONS (" + errors.length + ") ---");
for (const e of errors.slice(0, 8)) console.log(e);
ws.close();
try { process.kill(proc.pid); } catch (e) { }
try { mock.kill(); } catch (e) { }
try { mockWs.kill(); } catch (e) { }
srv.close();
process.exit(0);