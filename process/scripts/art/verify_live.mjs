// 线上启动验证：node verify_live.mjs <port> <url> <waitSec> <shotPath>
const port = process.argv[2];
const url = process.argv[3];
const waitSec = parseInt(process.argv[4] || '150', 10);
const shot = process.argv[5] || '';
const sleep = (ms) => new Promise(r => setTimeout(r, ms));

let page = null;
for (let i = 0; i < 30 && !page; i++) {
  try {
    const t = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
    page = t.find(x => x.type === 'page');
  } catch (e) { }
  if (!page) await sleep(500);
}
if (!page) { console.log('NO_PAGE'); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map(); const logs = [];
const send = (method, params = {}) => new Promise((res, rej) => { const i = ++id; pend.set(i, { res, rej }); ws.send(JSON.stringify({ id: i, method, params })); });
ws.onmessage = (ev) => {
  const m = JSON.parse(ev.data);
  if (m.id && pend.has(m.id)) { const p = pend.get(m.id); pend.delete(m.id); m.error ? p.rej(new Error(JSON.stringify(m.error))) : p.res(m.result); return; }
  if (m.method === 'Runtime.consoleAPICalled') {
    const txt = (m.params.args || []).map(a => a.value !== undefined ? String(a.value) : (a.description || '')).join(' ');
    logs.push(`[${m.params.type}] ${txt.slice(0, 300)}`);
  }
  if (m.method === 'Runtime.exceptionThrown') {
    const d = m.params.exceptionDetails;
    logs.push(`[EXCEPTION] ${(d.exception && d.exception.description || d.text || '').slice(0, 300)}`);
  }
};
await new Promise((r, j) => { ws.onopen = r; ws.onerror = j; });
await send('Runtime.enable');
await send('Page.enable');
await send('Page.navigate', { url });
const ev = async (expr) => {
  try {
    const r = await send('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true });
    if (r.exceptionDetails) return 'EXC ' + (r.exceptionDetails.exception && r.exceptionDetails.exception.description || '').slice(0, 200);
    return r.result.value;
  } catch (e) { return 'ERR ' + e.message; }
};
const t0 = Date.now();
let booted = false, lastPct = '';
for (let i = 0; i < waitSec; i++) {
  const st = await ev(`(()=>{
    const c = document.querySelector('#unity-canvas');
    const p = document.querySelector('#unity-progress-bar-full');
    const loaded = (typeof window.unityInstance !== 'undefined') || (window.gameInstance && window.gameInstance.Module);
    const gone = !document.querySelector('#unity-loading-bar') || getComputedStyle(document.querySelector('#unity-loading-bar')).display === 'none';
    return JSON.stringify({ canvas: !!c, cw: c?c.width:0, ch: c?c.height:0, bar: p?p.style.width:'', loaded: !!loaded, loadingHidden: gone, title: document.title });
  })()`);
  const o = JSON.parse(st);
  if (o.bar !== lastPct) { lastPct = o.bar; console.log(`[${((Date.now()-t0)/1000).toFixed(0)}s] bar=${o.bar} canvas=${o.cw}x${o.ch} loaded=${o.loaded}`); }
  if (o.loaded && o.loadingHidden) { booted = true; console.log(`[${((Date.now()-t0)/1000).toFixed(0)}s] 启动完成 canvas=${o.cw}x${o.ch}`); break; }
  await sleep(1000);
}
await sleep(3000);
const finalState = await ev(`JSON.stringify({title:document.title, canvas:(()=>{const c=document.querySelector('#unity-canvas');return c?c.width+'x'+c.height:'none'})(), toast:(document.querySelector('#web-toast')||{}).textContent||''})`);
console.log('FINAL', finalState);
const bad = logs.filter(l => /abort|failed to fetch|wasm|NetworkError|Uncaught|EXCEPTION/i.test(l));
console.log('BOOTED', booted);
console.log('--- 关键日志 ---');
if (bad.length === 0) console.log('(无 abort / wasm / 网络错误)');
else bad.slice(0, 20).forEach(l => console.log(l));
if (shot) {
  const img = await send('Page.captureScreenshot', { format: 'png' });
  const fs = await import('node:fs');
  fs.writeFileSync(shot, Buffer.from(img.data, 'base64'));
  console.log('SHOT', shot);
}
ws.close();
process.exit(0);