// V4.3.1 网页端脚本补充验证（不加载 Unity）：setCloudConfig 的 provider/appId 透传、gpt-4o 情感 instructions、cloudProblem / cloudEndpoint 规则
import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { spawn } from "node:child_process";

const PKG = "D:\\galagame\\WebPkg_431";
const ART = "D:\\galagame\\_art";
const PORT = 8137, CDP = 9347;
const EDGE = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const PROFILE = "D:\\galagame\\_art\\edge_web431h_profile";
const MOCK_LOG = path.join(ART, "mock_providers.log");
const MIME = { ".html": "text/html; charset=utf-8", ".js": "application/javascript; charset=utf-8", ".css": "text/css; charset=utf-8", ".json": "application/json; charset=utf-8" };
const srv = http.createServer((req, res) => {
  let u = decodeURIComponent(req.url.split("?")[0]);
  if (u === "/") { res.setHeader("Content-Type", "text/html; charset=utf-8"); res.end(fs.readFileSync(path.join(ART, "tts_harness.html"))); return; }
  const p = path.join(PKG, u);
  fs.readFile(p, (e, b) => {
    if (e) { res.statusCode = 404; res.end("nf"); return; }
    res.setHeader("Content-Type", MIME[path.extname(p)] || "application/octet-stream");
    res.end(b);
  });
});
await new Promise((r) => srv.listen(PORT, "127.0.0.1", r));
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const mock = spawn("python", [path.join(ART, "mock_providers.py"), "8792"], { stdio: "ignore", detached: false });
await sleep(1200);
const proc = spawn(EDGE, ["--headless=new", "--remote-debugging-port=" + CDP, "--user-data-dir=" + PROFILE, "--no-first-run", "--no-default-browser-check", "--autoplay-policy=no-user-gesture-required", "--window-size=900,700", "http://127.0.0.1:" + PORT + "/"], { stdio: "ignore", detached: true });
proc.unref();
let page = null;
for (let i = 0; i < 60; i++) {
  await sleep(400);
  try {
    const list = await (await fetch(`http://127.0.0.1:${CDP}/json/list`)).json();
    page = list.find((t) => t.type === "page" && String(t.url).includes("127.0.0.1:" + PORT));
    if (page) break;
  } catch (e) { }
}
if (!page) { console.log("NO_PAGE"); srv.close(); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map();
ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
await new Promise((r) => (ws.onopen = r));
const send = (method, params) => new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
const evalJs = async (expr) => { const r = await send("Runtime.evaluate", { expression: expr, awaitPromise: true, returnByValue: true }); if (r.result && r.result.exceptionDetails) return "__ERR__" + JSON.stringify(r.result.exceptionDetails).slice(0, 300); return r.result && r.result.result ? r.result.result.value : undefined; };
const mockObjs = () => { try { return fs.readFileSync(MOCK_LOG, "utf8").trim().split(/\r?\n/).filter(Boolean).map((l) => JSON.parse(l)); } catch (e) { return []; } };
const cfg = (o) => `JSON.stringify((window.TsukiTTS.setCloudConfig(${JSON.stringify(o)}), (s=>({prov:s.cloudProvider,ep:s.cloudEndpoint,prob:s.cloudProblem,model:s.cloud.model,fmt:s.cloud.format,hasKey:s.cloud.hasKey,appId:s.cloud.appId}))(window.TsukiTTS.getState())))`;
await send("Runtime.enable");
let ok = false;
for (let i = 0; i < 40; i++) { if ((await evalJs("typeof window.TsukiTTS==='object' && !!window.TsukiTTS.getState")) === true) { ok = true; break; } await sleep(300); }
console.log("HARNESS_READY", ok, await evalJs("JSON.stringify((s=>({ver:s.version,edge:s.isEdge,cur:s.cloudProvider,ep:s.cloudEndpoint,prob:s.cloudProblem}))(window.TsukiTTS.getState()))"));

// 1) Unity → jslib → setCloudConfig：provider / appId 透传 + gpt-4o instructions
console.log("CFG_OPENAI_GPT4O", await evalJs(cfg({ provider: "openai", url: "http://127.0.0.1:8792/openai/v1", key: "sk-test", appId: "", model: "gpt-4o-mini-tts", format: "wav" })));
console.log("SYNTH_GPT4O", await evalJs("window.TsukiTTS._synthCloud('今天的海风真舒服呀！','nova','happy').then(n=>'bytes='+n).catch(e=>'ERR '+e)"));
console.log("MOCK_GPT4O", JSON.stringify(mockObjs().slice(-1)[0] || null));
console.log("SYNTH_GPT4O_NEUTRAL", await evalJs("window.TsukiTTS._synthCloud('这句是平静的。','nova','neutral').then(n=>'bytes='+n).catch(e=>'ERR '+e)"));
console.log("MOCK_GPT4O_NEUTRAL", JSON.stringify(mockObjs().slice(-1)[0] || null));

// 2) 配置校验规则（与 Unity 端 CloudConfigProblem 对齐）
console.log("CFG_QWEN_NOKEY", await evalJs(cfg({ provider: "qwen-tts", url: "https://dashscope.aliyuncs.com", key: "", appId: "", model: "qwen3-tts-flash", format: "wav" })));
console.log("CFG_QWEN_INTL", await evalJs(cfg({ provider: "qwen-tts", url: "https://dashscope-intl.aliyuncs.com", key: "sk-x", appId: "", model: "qwen3-tts-flash" })));
console.log("CFG_QWENRT", await evalJs(cfg({ provider: "qwen-realtime", url: "wss://dashscope.aliyuncs.com/api-ws/v1/realtime", key: "sk-ws-x", appId: "", model: "qwen-audio-3.1-realtime-flash" })));
console.log("CFG_VOLC_NOAPP", await evalJs(cfg({ provider: "volcengine", url: "https://openspeech.bytedance.com", key: "tok", appId: "", model: "volcano_tts" })));
console.log("CFG_VOLC_OK", await evalJs(cfg({ provider: "volcengine", url: "https://openspeech.bytedance.com", key: "tok", appId: "123456", model: "volcano_tts" })));
console.log("CFG_AZURE", await evalJs(cfg({ provider: "azure", url: "https://demo.openai.azure.com", key: "k", appId: "", model: "my-deploy", format: "mp3" })));
console.log("CFG_OPENAI_BACK", await evalJs(cfg({ provider: "openai", url: "https://api.siliconflow.cn/v1", key: "sk-sf", appId: "", model: "FunAudioLLM/CosyVoice2-0.5B", format: "mp3" })));
ws.close();
try { process.kill(proc.pid); } catch (e) { }
try { mock.kill(); } catch (e) { }
srv.close();
process.exit(0);