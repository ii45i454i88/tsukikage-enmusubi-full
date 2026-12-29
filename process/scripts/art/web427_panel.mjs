// 连接正在运行的 V4.2.7 测试页：截图标题 → 打开语音面板检查 → 截图；可选驱动进游戏
// 用法: node web427_panel.mjs [port] [mode: panel|story]
import fs from "node:fs";
const PORT = process.argv[2] || "9337";
const MODE = process.argv[3] || "panel";
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
const page = list.find((t) => t.type === "page" && String(t.url).includes("index.html"));
if (!page) { console.log("NO_PAGE"); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map(); const logs = [];
ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pend.has(m.id)) { pend.get(m.id)(m.result); pend.delete(m.id); return; }
  if (m.method === "Runtime.consoleAPICalled") {
    const txt = (m.params.args || []).map((a) => (a.value !== undefined ? String(a.value) : (a.description || ""))).join(" ");
    if (txt.trim() && !/AudioContext|GPU stall/.test(txt)) logs.push(`[${m.params.type}] ${txt.trim().slice(0, 260)}`);
  } else if (m.method === "Runtime.exceptionThrown") {
    const d = m.params.exceptionDetails;
    logs.push("[EXC] " + (((d.exception && d.exception.description) || d.text || "").slice(0, 300)));
  }
};
await new Promise((r) => (ws.onopen = r));
const send = (method, params) => new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
await send("Runtime.enable");
await send("Page.enable");
async function evalJs(expression) {
  const r = await send("Runtime.evaluate", { expression, awaitPromise: true, returnByValue: true });
  if (r.exceptionDetails) return { __err: JSON.stringify(r.exceptionDetails).slice(0, 400) };
  return r.result ? r.result.value : undefined;
}
async function shot(path) {
  const s = await send("Page.captureScreenshot", { format: "png" });
  fs.writeFileSync(path, Buffer.from(s.data, "base64"));
  console.log("SHOT", path, fs.statSync(path).size);
}
const rect = JSON.parse(await evalJs(`(()=>{const c=document.querySelector('#unity-canvas');const r=c.getBoundingClientRect();return JSON.stringify({x:r.x,y:r.y,w:r.width,h:r.height})})()`));
console.log("CANVAS", JSON.stringify(rect));
async function click(nx, ny) {
  const x = rect.x + rect.w * nx, y = rect.y + rect.h * ny;
  await send("Input.dispatchMouseEvent", { type: "mouseMoved", x, y });
  await send("Input.dispatchMouseEvent", { type: "mousePressed", x, y, button: "left", clickCount: 1 });
  await sleep(80);
  await send("Input.dispatchMouseEvent", { type: "mouseReleased", x, y, button: "left", clickCount: 1 });
  console.log(`CLICK ${nx},${ny}`);
}
if (MODE === "panel") {
  await shot("D:\\galagame\\_art\\v427_title.png");
  await evalJs("document.querySelector('#unity-tts-btn').click(), 'ok'");
  await sleep(2500);
  const panel = await evalJs(`JSON.stringify({
    open: !document.getElementById('tsuki-tts-panel').hasAttribute('hidden'),
    badge: (document.getElementById('tts-badge')||{}).textContent,
    status: ((document.getElementById('tts-status-text')||{}).textContent||'').slice(0,100),
    btnActive: document.getElementById('unity-tts-btn').classList.contains('active'),
    options: ['tts-voice-shio','tts-voice-yu','tts-voice-xi','tts-voice-other'].map(id=>{const e=document.getElementById(id);return e?{id, n:e.options.length, sel:e.value}:null}),
    speed: (document.getElementById('tts-speed')||{}).value,
    enabled: (document.getElementById('tts-enabled')||{}).checked,
    panelRect: (()=>{const p=document.getElementById('tsuki-tts-panel').getBoundingClientRect();return {x:Math.round(p.x),y:Math.round(p.y),w:Math.round(p.width),h:Math.round(p.height)}})(),
    viewport: {w: innerWidth, h: innerHeight}
  })`);
  console.log("PANEL", panel);
  await shot("D:\\galagame\\_art\\v427_panel.png");
  // 修改设置：关掉再打开面板验证状态可保存（先不改 enabled）
  await evalJs("document.querySelector('#tts-close').click(), 'ok'");
  await shot("D:\\galagame\\_art\\v427_title2.png");
  console.log("--- LOGS ---"); for (const l of logs.slice(-30)) console.log(l);
}
if (MODE === "story") {
  // 挂探针：记录 Unity → TsukiTTS.speak 的每一次调用，以及每次 toast
  await evalJs(`(()=>{ if (!window.__speakLog) { window.__speakLog = []; const o = window.TsukiTTS.speak; window.TsukiTTS.speak = function(w,t,e){ window.__speakLog.push([String(w), String(t).slice(0,40), String(e)]); return o.apply(this, arguments); }; } const t = window.showWebToast; if (!window.__toastLog) { window.__toastLog = []; window.showWebToast = function(m, ms){ window.__toastLog.push(String(m).slice(0,60)); return t.apply(this, arguments); }; } return 'ok'; })()`);
  // 进入剧情：点标题界面「开始游戏 · 原篇」
  await click(0.135, 0.521);
  await sleep(4000);
  await shot("D:\\galagame\\_art\\v427_story1.png");
  for (let i = 0; i < 8; i++) { await click(0.5, 0.5); await sleep(2400); }
  await shot("D:\\galagame\\_art\\v427_story2.png");
  const ttsState = await evalJs("JSON.stringify({state: window.TsukiTTS.state, probe: window.__ttsProbe || null, speakLog: window.__speakLog, toastLog: window.__toastLog, toastNow: (document.getElementById('web-toast')||{}).textContent})");
  console.log("TTS_STATE", ttsState);
  console.log("--- LOGS ---"); for (const l of logs.slice(-40)) console.log(l);
}
ws.close();
process.exit(0);