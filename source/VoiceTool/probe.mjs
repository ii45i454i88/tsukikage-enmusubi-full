// 读取正在运行的渲染窗口状态：node probe.mjs [port]
const port = process.argv[2] || "9336";
const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
const page = list.find((t) => t.type === "page" && !String(t.url).startsWith("chrome-extension")) || list[0];
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map();
ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
await new Promise((r) => (ws.onopen = r));
const send = (method, params) => new Promise((res) => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params: params || {} })); });
const r = await send("Runtime.evaluate", { expression: "JSON.stringify({state: window.TsukiTTS && window.TsukiTTS.state, probe: window.__ttsProbe, logs: (window.__logs||[]).slice(-5)})", returnByValue: true });
console.log(r.result && r.result.result ? r.result.result.value : JSON.stringify(r).slice(0, 400));
process.exit(0);