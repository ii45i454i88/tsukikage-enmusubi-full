// 快速读取网页版 TsukiTTS 运行状态并测试 setVolume / setRoleVoice
const targets = await (await fetch("http://127.0.0.1:9338/json")).json();
const page = targets.find((t) => t.type === "page" && (t.url || "").includes("index.html"));
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map();
ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
await new Promise((r) => (ws.onopen = r));
const ev = (expr) => new Promise((res) => { const i = ++id; pend.set(i, (m) => res(m.result && m.result.result ? m.result.result.value : m)); ws.send(JSON.stringify({ id: i, method: "Runtime.evaluate", params: { expression: expr, returnByValue: true, awaitPromise: true } })); });
console.log("STATE", await ev("JSON.stringify({v:TsukiTTS.version, s:TsukiTTS.state, api:Object.keys(TsukiTTS).filter(k=>typeof TsukiTTS[k]==='function')})"));
console.log("SETVOL", await ev("(()=>{TsukiTTS.setVolume(0.5); const a=TsukiTTS.state.settings.volume; TsukiTTS.setRoleVoice('旁白','paimon'); const b=TsukiTTS.state.settings.voices['旁白']; TsukiTTS.setVolume(0.85); TsukiTTS.setRoleVoice('旁白','hydro_022'); return JSON.stringify({a,b,back:TsukiTTS.state.settings.voices['旁白']})})()"));
ws.close(); process.exit(0);