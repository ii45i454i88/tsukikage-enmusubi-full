// 在已加载的网页版里模拟点击：进入 DLC → 推进几句 → 截图，验证 3D 模型/着色器在 WebGL 下能渲染。
import fs from 'node:fs';

const port = process.argv[2] || '9223';
const sleep = (ms) => new Promise(r => setTimeout(r, ms));

const r = await fetch(`http://127.0.0.1:${port}/json`);
const targets = await r.json();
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
    if (!txt.includes('AudioContext') && !txt.includes('GPU stall')) logs.push(`[${m.params.type}] ${txt}`);
  } else if (m.method === 'Runtime.exceptionThrown') {
    logs.push('[EXC] ' + ((m.params.exceptionDetails.exception && m.params.exceptionDetails.exception.description) || m.params.exceptionDetails.text));
  }
};
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
await send('Runtime.enable');

async function evalJs(expr) {
  const res = await send('Runtime.evaluate', { expression: expr, returnByValue: true });
  if (!res || !res.result) { console.log('EVAL RAW ' + JSON.stringify(res)); return undefined; }
  if (res.exceptionDetails) { console.log('EVAL EXC ' + JSON.stringify(res.exceptionDetails).slice(0, 500)); return undefined; }
  return res.result.value;
}
async function click(x, y) {
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 });
  await sleep(80);
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 });
}
async function shot(path) {
  const s = await send('Page.captureScreenshot', { format: 'png' });
  fs.writeFileSync(path, Buffer.from(s.data, 'base64'));
  console.log('SHOT ' + path + ' ' + fs.statSync(path).size);
}

const rect = JSON.parse(await evalJs(`(()=>{const c=document.querySelector('#unity-canvas');const r=c.getBoundingClientRect();return JSON.stringify({x:r.x,y:r.y,w:r.width,h:r.height})})()`));
console.log('CANVAS ' + JSON.stringify(rect));

// 1) 点击 DLC 按钮（左侧按钮列第二个，按画布比例）
await click(rect.x + rect.w * 0.205, rect.y + rect.h * 0.435);
await sleep(4000);
await shot('D:\\galagame\\_art\\web_cdp_dlc1.png');

// 2) 点击画面中心推进几次
for (let i = 0; i < 4; i++) { await click(rect.x + rect.w * 0.5, rect.y + rect.h * 0.5); await sleep(2200); }
await shot('D:\\galagame\\_art\\web_cdp_dlc2.png');

console.log('--- NEW LOGS ---');
for (const l of logs.slice(-40)) console.log(l.slice(0, 300));
ws.close();
process.exit(0);