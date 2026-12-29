// 重载页面并等待 Unity 重新加载完成（use3D 存在 PlayerPrefs/IndexedDB 里，会保留）
import fs from 'node:fs';
const port = process.argv[2] || '9223';
const waitMs = parseInt(process.argv[3] || '20000', 10);
const sleep = (ms) => new Promise(r => setTimeout(r, ms));
const targets = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
const page = targets.find(t => t.type === 'page' && (t.url || '').includes('index.html')) || targets.find(t => t.type === 'page');
const ws = new WebSocket(page.webSocketDebuggerUrl);
let msgId = 0; const pending = new Map(); const logs = [];
function send(method, params = {}) {
  const id = ++msgId;
  return new Promise((resolve, reject) => { pending.set(id, {resolve, reject}); ws.send(JSON.stringify({id, method, params})); });
}
ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pending.has(m.id)) { const p = pending.get(m.id); pending.delete(m.id); m.error ? p.reject(new Error(JSON.stringify(m.error))) : p.resolve(m.result); return; }
  if (m.method === 'Runtime.consoleAPICalled') {
    const txt = (m.params.args || []).map(a => (a.value !== undefined ? String(a.value) : (a.description || ''))).join(' ');
    if (txt.includes('[Flow]') || txt.includes('[Boot]')) logs.push(txt.trim());
  }
};
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
await send('Runtime.enable');
await send('Page.enable');
await send('Page.reload', { ignoreCache: false });
await sleep(waitMs);
console.log('LOGS: ' + logs.join(' | ').slice(0, 400));
const s = await send('Page.captureScreenshot', { format: 'png' });
fs.writeFileSync('D:\\galagame\\_art\\web_reloaded.png', Buffer.from(s.data, 'base64'));
console.log('SHOT web_reloaded.png');
ws.close(); process.exit(0);