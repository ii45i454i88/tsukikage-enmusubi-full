// 多尺寸 CDP 测试：node web_cdp_size.mjs <port> <actionsJson>
// actions:
//   {t:'metrics', w, h, dpr, mobile}   模拟屏幕尺寸
//   {t:'reload'}                       刷新页面
//   {t:'waitboot', timeout}            等待 __unityInstance 就绪
//   {t:'wait', ms}
//   {t:'shot', path}
//   {t:'click', x, y}                  canvas 归一化坐标
//   {t:'info'}                         打印页面几何信息
//   {t:'log', n}
import fs from 'node:fs';

const port = process.argv[2] || '9223';
const actions = JSON.parse(fs.readFileSync(process.argv[3], 'utf8'));
const sleep = (ms) => new Promise(r => setTimeout(r, ms));

const targets = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
const page = targets.find(t => t.type === 'page' && (t.url || '').includes('index.html'));
if (!page) { console.error('NO_PAGE_TARGET', targets.map(t => t.url)); process.exit(2); }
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
    if (!txt.includes('GPU stall') && !txt.includes('AudioContext was not allowed')) { if (txt.trim()) logs.push(`[${m.params.type}] ${txt.trim()}`); }
  } else if (m.method === 'Runtime.exceptionThrown') {
    logs.push('[EXC] ' + ((m.params.exceptionDetails.exception && m.params.exceptionDetails.exception.description) || m.params.exceptionDetails.text));
  }
};
await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });
await send('Runtime.enable');
await send('Page.enable');
await send('DOM.enable');

async function evalJs(expr) {
  const res = await send('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true });
  if (res.exceptionDetails) throw new Error(JSON.stringify(res.exceptionDetails).slice(0, 400));
  return res.result.value;
}
function getRect() {
  return evalJs(`(()=>{const c=document.querySelector('#unity-canvas');const r=c.getBoundingClientRect();return JSON.stringify({x:r.x,y:r.y,w:r.width,h:r.height})})()`).then(JSON.parse);
}

for (const a of actions) {
  if (a.t === 'clearlog') { logs.length = 0; }
  else if (a.t === 'metrics') {
    await send('Emulation.setDeviceMetricsOverride', { width: a.w, height: a.h, deviceScaleFactor: a.dpr || 1, mobile: !!a.mobile, screenWidth: a.w, screenHeight: a.h });
    if (a.mobile) await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 });
    else await send('Emulation.setTouchEmulationEnabled', { enabled: false });
    console.log(`METRICS ${a.w}x${a.h} dpr=${a.dpr || 1} mobile=${!!a.mobile}`);
  } else if (a.t === 'reload') {
    await send('Page.reload', { ignoreCache: true });
    await sleep(600);
  } else if (a.t === 'waitboot') {
    const t0 = Date.now(); let ok = false;
    while (Date.now() - t0 < (a.timeout || 60000)) {
      try { if (await evalJs('!!window.__unityInstance')) { ok = true; break; } } catch (e) { }
      await sleep(500);
    }
    console.log(`BOOT ${ok ? 'ok' : 'TIMEOUT'} after ${Date.now() - t0} ms`);
  } else if (a.t === 'waitlog') {
    const t0 = Date.now(); let ok = false;
    while (Date.now() - t0 < (a.timeout || 30000)) {
      if (logs.some(l => l.includes(a.sub))) { ok = true; break; }
      await sleep(300);
    }
    console.log(`WAITLOG "${a.sub}" ${ok ? 'found' : 'TIMEOUT'} after ${Date.now() - t0} ms`);
  } else if (a.t === 'wait') {
    await sleep(a.ms);
  } else if (a.t === 'info') {
    const info = await evalJs(`(()=>{const c=document.querySelector('#unity-canvas');const r=c.getBoundingClientRect();const st=document.querySelector('#unity-stage').getBoundingClientRect();return JSON.stringify({iw:innerWidth,ih:innerHeight,dpr:window.devicePixelRatio,canvasCss:[Math.round(r.x),Math.round(r.y),Math.round(r.width),Math.round(r.height)],canvasBuf:[c.width,c.height],stage:[Math.round(st.x),Math.round(st.y),Math.round(st.width),Math.round(st.height)],docScroll:[document.documentElement.scrollWidth,document.documentElement.scrollHeight],bodyScroll:[document.body.scrollWidth,document.body.scrollHeight],hint:getComputedStyle(document.querySelector('#rotate-hint')).display})})()`);
    console.log('INFO ' + info);
  } else if (a.t === 'shot') {
    const s = await send('Page.captureScreenshot', { format: 'png' });
    fs.writeFileSync(a.path, Buffer.from(s.data, 'base64'));
    console.log('SHOT ' + a.path + ' ' + fs.statSync(a.path).size);
  } else if (a.t === 'click') {
    const r = await getRect();
    const x = r.x + r.w * a.x, y = r.y + r.h * a.y;
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y });
    await sleep(40);
    await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 });
    await sleep(150);
    await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 });
    await sleep(60);
    console.log(`CLICK nx=${a.x} ny=${a.y} -> screen(${x.toFixed(0)},${y.toFixed(0)})`);
  } else if (a.t === 'key') {
    const km = { Escape: 27, Enter: 13, ' ': 32, F5: 116, F9: 120, Tab: 9, Backspace: 8 }[a.key] || (a.key.length === 1 ? a.key.toUpperCase().charCodeAt(0) : 0);
    const code = a.key === ' ' ? 'Space' : (a.key.length === 1 ? (/[0-9]/.test(a.key) ? 'Digit' + a.key : 'Key' + a.key.toUpperCase()) : a.key);
    const downType = a.mode === 'rawKeyDown' ? 'rawKeyDown' : 'keyDown';
    await send('Input.dispatchKeyEvent', { type: downType, key: a.key, code, windowsVirtualKeyCode: km, nativeVirtualKeyCode: km });
    await sleep(a.hold || 140);
    await send('Input.dispatchKeyEvent', { type: 'keyUp', key: a.key, code, windowsVirtualKeyCode: km, nativeVirtualKeyCode: km });
    console.log(`KEY ${a.key}`);
  } else if (a.t === 'tap') {
    const r = await getRect();
    const x = r.x + r.w * a.x, y = r.y + r.h * a.y;
    await send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y, id: 1 }] });
    await sleep(90);
    await send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await sleep(60);
    console.log(`TAP nx=${a.x} ny=${a.y} -> screen(${x.toFixed(0)},${y.toFixed(0)})`);
  } else if (a.t === 'drag') {
    const r = await getRect();
    const x1 = r.x + r.w * a.x1, y1 = r.y + r.h * a.y1, x2 = r.x + r.w * a.x2, y2 = r.y + r.h * a.y2;
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: x1, y: y1 });
    await sleep(80);
    await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: x1, y: y1, button: 'left', clickCount: 1 });
    await sleep(120);
    const n = a.steps || 8;
    for (let i = 1; i <= n; i++) {
      await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: x1 + (x2 - x1) * i / n, y: y1 + (y2 - y1) * i / n, button: 'left', buttons: 1 });
      await sleep(70);
    }
    await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: x2, y: y2, button: 'left', clickCount: 1 });
    await sleep(80);
    console.log(`DRAG (${a.x1},${a.y1}) -> (${a.x2},${a.y2}) screen(${x1.toFixed(0)},${y1.toFixed(0)})->(${x2.toFixed(0)},${y2.toFixed(0)})`);
  } else if (a.t === 'download') {
    await send('Browser.setDownloadBehavior', { behavior: 'allow', downloadPath: a.path, eventsEnabled: false });
    fs.mkdirSync(a.path, { recursive: true });
    console.log('DOWNLOAD_DIR ' + a.path);
  } else if (a.t === 'setfile') {
    const doc = await send('DOM.getDocument', { depth: 1 });
    const node = await send('DOM.querySelector', { nodeId: doc.root.nodeId, selector: a.selector || '#unity-save-file' });
    await send('DOM.setFileInputFiles', { files: [a.path], nodeId: node.nodeId });
    console.log('SETFILE ' + a.path + ' node=' + node.nodeId);
  } else if (a.t === 'log') {
    console.log('--- LOGS ---'); for (const l of logs.slice(-(a.n || 25))) console.log(l.slice(0, 300)); logs.length = 0;
  } else if (a.t === 'eval') {
    console.log('EVAL ' + JSON.stringify(await evalJs(a.js)));
  }
}
ws.close();
process.exit(0);