// 探测线上站点：node probe_live.mjs <port> <urlSubstr>
const port = process.argv[2] || '9224';
const sub = process.argv[3] || 'kesug';
const sleep = (ms) => new Promise(r => setTimeout(r, ms));
let page = null;
for (let i = 0; i < 40 && !page; i++) {
  try {
    const targets = await (await fetch(`http://127.0.0.1:${port}/json`)).json();
    page = targets.find(t => t.type === 'page' && (t.url || '').includes(sub));
  } catch (e) { }
  if (!page) await sleep(500);
}
if (!page) { console.log('NO_PAGE'); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map();
const send = (method, params = {}) => new Promise((res, rej) => { const i = ++id; pend.set(i, { res, rej }); ws.send(JSON.stringify({ id: i, method, params })); });
ws.onmessage = (ev) => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { const p = pend.get(m.id); pend.delete(m.id); m.error ? p.rej(new Error(JSON.stringify(m.error))) : p.res(m.result); } };
await new Promise((r, j) => { ws.onopen = r; ws.onerror = j; });
const ev = async (expr) => { try { const r = await send('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true }); if (r.exceptionDetails) return 'EXC ' + (r.exceptionDetails.exception && r.exceptionDetails.exception.description || r.exceptionDetails.text || '').slice(0, 200); return r.result.value; } catch (e) { return 'SENDERR ' + e.message; } };
for (let i = 0; i < 40; i++) {
  const st = await ev('location.href + " | " + document.readyState + " | " + document.title');
  if (i % 4 === 0) console.log('STATE', st);
  if (typeof st === 'string' && st.includes('| complete | ') && !st.endsWith('| complete | ')) break;
  await sleep(1000);
}
console.log('FINAL', await ev('location.href + " | " + document.readyState + " | " + document.title'));
console.log('COOKIE', await ev('document.cookie.slice(0,120)'));
const files = ['index.html', 'Build/Build_WebGL_426.loader.js', 'Build/Build_WebGL_426.framework.js', 'Build/Build_WebGL_426.data', 'Build/Build_WebGL_426.wasm'];
for (const f of files) {
  const js = `(async()=>{try{const u=location.origin+${JSON.stringify('/' + f)};const r=await fetch(u,{method:'GET',headers:{Range:'bytes=0-31'},cache:'no-store'});const b=new Uint8Array(await r.arrayBuffer());return JSON.stringify({status:r.status,ct:r.headers.get('content-type'),cr:r.headers.get('content-range'),cl:r.headers.get('content-length'),len:b.length,head:Array.from(b.slice(0,12))})}catch(e){return 'ERR '+e.message}})()`;
  console.log(f, '=>', await ev(js));
}
ws.close();
process.exit(0);