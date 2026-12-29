// 通用 CDP 驱动：node web_cdp_drive.mjs <port> <actionsJson>
// actions: [{t:'click', x:0.5, y:0.5} | {t:'wait', ms:2000} | {t:'shot', path:'...'} | {t:'log'}]
import fs from 'node:fs';

const port = process.argv[2] || '9223';
const actions = JSON.parse(fs.readFileSync(process.argv[3], 'utf8'));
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
    if (!txt.includes('AudioContext') && !txt.includes('GPU stall') && txt.trim()) logs.push(`[${m.params.type}] ${txt.trim()}`);
  } else if (m.method === 'Runtime.exceptionThrown') {
    logs.push('[EXC] ' + ((m.params.exceptionDetails.exception && m.params.exceptionDetails.exception.description) || m.params.exceptionDetails.text));
  }
};
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
await send('Runtime.enable');

async function evalJs(expr) {
  const res = await send('Runtime.evaluate', { expression: expr, returnByValue: true });
  if (res.exceptionDetails) throw new Error(JSON.stringify(res.exceptionDetails).slice(0, 400));
  return res.result.value;
}
const rect = JSON.parse(await evalJs(`(()=>{const c=document.querySelector('#unity-canvas');const r=c.getBoundingClientRect();return JSON.stringify({x:r.x,y:r.y,w:r.width,h:r.height})})()`));
console.log('CANVAS ' + JSON.stringify(rect));

async function click(nx, ny) {
  const x = rect.x + rect.w * nx, y = rect.y + rect.h * ny;
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 });
  await sleep(70);
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 });
  console.log(`CLICK nx=${nx} ny=${ny} -> screen(${x.toFixed(0)},${y.toFixed(0)})`);
}

for (const a of actions) {
  if (a.t === 'click') { await click(a.x, a.y); }
  else if (a.t === 'wait') { await sleep(a.ms); }
  else if (a.t === 'shot') {
    const s = await send('Page.captureScreenshot', { format: 'png' });
    fs.writeFileSync(a.path, Buffer.from(s.data, 'base64'));
    console.log('SHOT ' + a.path + ' ' + fs.statSync(a.path).size);
  } else if (a.t === 'log') { console.log('--- LOGS ---'); for (const l of logs.slice(-a.n || -25)) console.log(l.slice(0, 260)); logs.length = 0; }
}
ws.close();
process.exit(0);