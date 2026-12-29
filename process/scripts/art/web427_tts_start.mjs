const PORT = "9337";
const sleep = (ms) => new Promise(r => setTimeout(r, ms));
const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
const page = list.find(t => t.type === "page" && String(t.url).includes("index.html"));
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map();
ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m.result); pend.delete(m.id); } };
await new Promise(r => ws.onopen = r);
const send = (method, params) => new Promise(res => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
await send("Runtime.enable");
const evalJs = async (expression) => { const r = await send("Runtime.evaluate", { expression, awaitPromise: true, returnByValue: true }); return r.result ? r.result.value : JSON.stringify(r).slice(0,300); };
console.log("click load:", await evalJs("document.querySelector('#unity-tts-btn').click(); document.getElementById('tts-load').click(); 'clicked'"));
for (let i = 0; i < 9; i++) {
  await sleep(5000);
  const st = await evalJs("JSON.stringify({m: TsukiTTS.state.modelState, stage: TsukiTTS.state.progressStage, ratio: +TsukiTTS.state.progressRatio.toFixed(4), err: TsukiTTS.state.lastError, badge: (document.getElementById('tts-badge')||{}).textContent})");
  console.log(`[${(i+1)*5}s]`, st);
  if (/error/i.test(st)) break;
}
await evalJs("document.querySelector('#tts-close').click(), 'ok'");
ws.close(); process.exit(0);
