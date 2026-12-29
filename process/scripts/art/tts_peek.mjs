const list = await (await fetch("http://127.0.0.1:9335/json/list")).json();
const page = list.find(t => t.type === "page" && !String(t.url).startsWith("chrome-extension"));
if (!page) { console.log("no page"); process.exit(0); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
await new Promise(r => ws.onopen = r);
ws.onmessage = ev => { const m = JSON.parse(ev.data); if (m.id === 1) { console.log(JSON.stringify(m.result && m.result.result && m.result.result.value)); ws.close(); process.exit(0); } };
ws.send(JSON.stringify({ id: 1, method: "Runtime.evaluate", params: { expression: "JSON.stringify({state: window.TsukiTTS.state, live: document.getElementById('tts-live') && document.getElementById('tts-live').textContent, probe: window.__ttsProbe, logs: (window.__logs||[]).slice(-8)})", returnByValue: true } }));
setTimeout(() => { console.log("timeout"); process.exit(0); }, 8000);

