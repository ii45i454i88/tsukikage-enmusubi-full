// V4.2.8 网页语音面板自检（不加载模型）：只验证三条声线下拉、旁白声线、角色音量滑块、重置与同步 API
import { spawn } from "node:child_process";
import http from "node:http";
import fs from "node:fs";
import path from "node:path";

const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const ROOT = "D:\\galagame\\VoiceTool\\site";
const PROFILE = "D:\\galagame\\_art\\edge_voicepanel_profile";
const PORT = 8127, CDP = 9340;
const MIME = { ".html": "text/html; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".css": "text/css", ".json": "application/json", ".wasm": "application/wasm", ".bin": "application/octet-stream" };
const server = http.createServer((req, res) => {
  let u = decodeURIComponent(req.url.split("?")[0]); if (u === "/") u = "/selftest.html";
  const fp = path.join(ROOT, u);
  if (!fs.existsSync(fp) || fs.statSync(fp).isDirectory()) { res.writeHead(404); res.end("404"); return; }
  res.writeHead(200, { "Content-Type": MIME[path.extname(fp).toLowerCase()] || "application/octet-stream" });
  fs.createReadStream(fp).pipe(res);
});
await new Promise((r) => server.listen(PORT, "127.0.0.1", r));
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const proc = spawn(EDGE, ["--headless=new", "--remote-debugging-port=" + CDP, "--user-data-dir=" + PROFILE, "--no-first-run", "--no-default-browser-check", "--window-size=1280,900", "--disable-extensions", "about:blank"], { stdio: "ignore" });
let ws = null, id = 0; const pend = new Map();
const send = (method, params) => new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
async function ev(expression) { const r = await send("Runtime.evaluate", { expression, awaitPromise: true, returnByValue: true }); if (r.result && r.result.exceptionDetails) return { __err: JSON.stringify(r.result.exceptionDetails).slice(0, 500) }; return r.result && r.result.result ? r.result.result.value : undefined; }
let page = null;
for (let i = 0; i < 60; i++) { await sleep(500); try { const l = await (await fetch(`http://127.0.0.1:${CDP}/json/list`)).json(); page = l.find((t) => t.type === "page" && !String(t.url).startsWith("chrome-extension")); if (page) break; } catch (e) { } }
ws = new WebSocket(page.webSocketDebuggerUrl);
ws.onmessage = (e) => { const m = JSON.parse(e.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
await new Promise((r) => (ws.onopen = r));
await send("Runtime.enable"); await send("Page.enable");
await send("Page.navigate", { url: `http://127.0.0.1:${PORT}/selftest.html` });
for (let i = 0; i < 40; i++) { await sleep(400); if (await ev("!!window.TsukiTTS") === true) break; }
await ev("window.TsukiTTS.openPanel()");
await sleep(900);
const info = await ev(`JSON.stringify({
  version: window.TsukiTTS.version,
  state: window.TsukiTTS.state.settings,
  selects: ['tts-voice-shio','tts-voice-yu','tts-voice-xi','tts-voice-narr'].map(function(id){ var el = document.getElementById(id); return { id: id, n: el ? el.options.length : -1, value: el ? el.value : null, opts: el ? Array.prototype.map.call(el.options, function(o){return o.textContent;}) : [] }; }),
  hasOtherSelect: !!document.getElementById('tts-voice-other'),
  volume: (document.getElementById('tts-volume')||{}).value, volumeText: (document.getElementById('tts-volume-val')||{}).textContent,
  narrationChecked: (document.getElementById('tts-narration')||{}).checked,
  secTitle: (document.querySelectorAll('.tts-sec-title')[0]||{}).textContent
})`);
console.log("INFO", info);
// 同步 API 测试（Unity 设置界面 → 网页面板）
const sync1 = await ev(`JSON.stringify((function(){
  window.TsukiTTS.setRoleVoice('旁白', 'paimon');
  window.TsukiTTS.setRoleVoice('小穗', 'hydro_022');
  window.TsukiTTS.setVolume(0.4);
  return { s: window.TsukiTTS.state.settings, narr: document.getElementById('tts-voice-narr').value, shio: document.getElementById('tts-voice-shio').value, vol: document.getElementById('tts-volume').value, volText: document.getElementById('tts-volume-val').textContent };
})())`);
console.log("SYNC1", sync1);
const sync2 = await ev(`JSON.stringify((function(){
  window.TsukiTTS.setRoleVoice('小汐', 'bogus_id');
  var ok = window.TsukiTTS.setRoleVoice('悠', 'columbia');
  return { ok: ok, xi: window.TsukiTTS.state.settings.voices['小汐'], you: window.TsukiTTS.state.settings.voices['悠'] };
})())`);
console.log("SYNC2", sync2);
// 恢复默认按钮
await ev(`document.getElementById('tts-reset').click()`);
await sleep(300);
console.log("RESET", await ev(`JSON.stringify({s: window.TsukiTTS.state.settings, shio: document.getElementById('tts-voice-shio').value, narr: document.getElementById('tts-voice-narr').value, vol: document.getElementById('tts-volume').value})`));
// 未加载模型的回退朗读：不应抛异常
await ev(`window.TsukiTTS.speak('旁白','渡轮切开灰蓝色的海面。','')`);
await sleep(600);
console.log("LOGS", await ev(`JSON.stringify(window.__logs||[])`));
const shot = await send("Page.captureScreenshot", { format: "png" });
fs.writeFileSync("D:\\galagame\\_art\\v428_panel_selftest.png", Buffer.from(shot.result.data, "base64"));
console.log("SHOT saved");
try { await send("Browser.close"); } catch (e) { }
await sleep(400); try { proc.kill(); } catch (e) { }
server.close(); setTimeout(() => process.exit(0), 200);