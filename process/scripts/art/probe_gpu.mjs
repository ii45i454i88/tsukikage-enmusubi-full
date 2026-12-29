import { spawn } from "node:child_process";
import http from "node:http";
const edge = "C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe";
const port = 9342 + Math.floor(Math.random() * 200);
const srv = http.createServer((req, res) => { res.writeHead(200, { "content-type": "text/html" }); res.end("<html><body>wgpu-test</body></html>"); });
await new Promise(r => srv.listen(0, "127.0.0.1", r));
const httpPort = srv.address().port;
const headed = process.argv.includes("--headed");
const flags = process.argv.slice(2).filter(x => x !== "--headed");
const profile = "D:\\galagame\\_art\\edge_probe_p" + Date.now();
const modeFlag = headed ? "--new-window" : "--headless=new";
const p = spawn(edge, [modeFlag, "--remote-debugging-port=" + port, "--user-data-dir=" + profile, "--no-first-run", "--no-default-browser-check", ...flags, "about:blank"], { stdio: "ignore" });
const sleep = (ms) => new Promise(r => setTimeout(r, ms));
let ws = null;
for (let i = 0; i < 40; i++) {
  await sleep(400);
  try {
    const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
    if (list.length) { ws = new WebSocket(list[0].webSocketDebuggerUrl); break; }
  } catch (e) { }
}
if (!ws) { console.log("NO_TARGET"); p.kill(); srv.close(); process.exit(1); }
let id = 0; const pend = new Map();
ws.onmessage = ev => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
await new Promise(r => ws.onopen = r);
const send = (method, params) => new Promise(res => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params })); });
await send("Page.enable");
await send("Page.navigate", { url: `http://localhost:${httpPort}/` });
await sleep(2000);
const expr = `(async () => {
  const out = { href: location.href, secure: isSecureContext, gpu: !!navigator.gpu, ua: navigator.userAgent };
  try { if (navigator.gpu) { const a = await navigator.gpu.requestAdapter(); out.adapter = a ? JSON.stringify({vendor:a.info?.vendor, arch:a.info?.architecture, desc:a.info?.description}) : null; } } catch(e) { out.err = String(e); }
  return JSON.stringify(out);
})()`;
const r = await send("Runtime.evaluate", { expression: expr, awaitPromise: true, returnByValue: true });
console.log(r.result?.result?.value ?? JSON.stringify(r).slice(0, 600));
try { await send("Browser.close"); } catch (e) { }
await sleep(400);
try { p.kill(); } catch (e) { }
srv.close();
setTimeout(() => process.exit(0), 300);