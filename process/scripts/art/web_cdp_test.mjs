// WebGL 构建冒烟测试：通过 Chrome DevTools Protocol 真实等待加载完成，截图并收集控制台日志。
// 用法: node web_cdp_test.mjs <cdpPort> <waitMs> <shotPath>
import fs from 'node:fs';

const port = process.argv[2] || '9223';
const waitMs = parseInt(process.argv[3] || '25000', 10);
const shotPath = process.argv[4] || 'D:\\galagame\\_art\\web_cdp_shot.png';

const sleep = (ms) => new Promise(r => setTimeout(r, ms));

let targets = null;
for (let i = 0; i < 40; i++) {
  try {
    const r = await fetch(`http://127.0.0.1:${port}/json`);
    targets = await r.json();
    if (targets && targets.length) break;
  } catch (e) { /* retry */ }
  await sleep(500);
}
if (!targets || !targets.length) { console.error('NO_TARGETS'); process.exit(2); }

const page = targets.find(t => t.type === 'page') || targets[0];
console.log('TARGET url=' + page.url);
const ws = new WebSocket(page.webSocketDebuggerUrl);
let msgId = 0;
const pending = new Map();
const logs = [];
const errors = [];

function send(method, params = {}) {
  const id = ++msgId;
  return new Promise((resolve, reject) => {
    pending.set(id, { resolve, reject });
    ws.send(JSON.stringify({ id, method, params }));
  });
}

ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pending.has(m.id)) {
    const p = pending.get(m.id); pending.delete(m.id);
    if (m.error) p.reject(new Error(JSON.stringify(m.error))); else p.resolve(m.result);
    return;
  }
  if (m.method === 'Runtime.consoleAPICalled') {
    const txt = (m.params.args || []).map(a => (a.value !== undefined ? String(a.value) : (a.description || ''))).join(' ');
    logs.push(`[${m.params.type}] ${txt}`);
  } else if (m.method === 'Runtime.exceptionThrown') {
    const d = m.params.exceptionDetails;
    errors.push((d.exception && d.exception.description) || d.text || 'exception');
  } else if (m.method === 'Log.entryAdded') {
    logs.push(`[log:${m.params.entry.level}] ${m.params.entry.text}`);
  }
};

await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
await send('Runtime.enable');
await send('Log.enable');
await send('Page.enable');

// 等待真实时间：WASM 编译 + 77MB data 加载 + 标题界面
await sleep(waitMs);

let probe = {};
try {
  const r = await send('Runtime.evaluate', {
    expression: `JSON.stringify({
      title: document.title,
      hasUnity: typeof window.unityInstance !== 'undefined' && !!window.unityInstance,
      canvas: (()=>{const c=document.querySelector('#unity-canvas');return c?{w:c.width,h:c.height,cw:c.clientWidth,ch:c.clientHeight}:null})(),
      loadingVisible: (()=>{const l=document.querySelector('#unity-loading-bar');return l?getComputedStyle(l).display:'?'})(),
      bodyText: (document.body.innerText||'').slice(0,300)
    })`, returnByValue: true
  });
  probe = JSON.parse(r.result.value);
} catch (e) { probe = { evalError: String(e) }; }
console.log('PROBE ' + JSON.stringify(probe));

const shot = await send('Page.captureScreenshot', { format: 'png' });
fs.writeFileSync(shotPath, Buffer.from(shot.data, 'base64'));
console.log('SHOT ' + shotPath);

console.log('--- CONSOLE (' + logs.length + ') ---');
for (const l of logs.slice(-60)) console.log(l.slice(0, 300));
console.log('--- EXCEPTIONS (' + errors.length + ') ---');
for (const e of errors.slice(0, 20)) console.log(e.slice(0, 500));
ws.close();
process.exit(0);