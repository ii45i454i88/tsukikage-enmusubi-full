import { spawn } from "node:child_process";
import http from "node:http";
const edge = process.argv[2];
const port = 9334;
const srv = http.createServer((req, res) => { res.writeHead(200, { "content-type": "text/html" }); res.end("<html><body>wgpu-test</body></html>"); });
await new Promise(r => srv.listen(8799, "127.0.0.1", r));
const p = spawn(edge, ["--headless=new", "--remote-debugging-port=" + port, "--user-data-dir=" + process.argv[3], "--no-first-run", "--enable-unsafe-webgpu", "http://127.0.0.1:8799/"], { stdio: "ignore" });
await new Promise(r => setTimeout(r, 3000));
const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
const page = list.find(t => t.type === "page");
const ws = new WebSocket(page.webSocketDebuggerUrl);
let id = 0; const pend = new Map();
ws.onmessage = ev => { const m = JSON.parse(ev.data); if (m.id && pend.has(m.id)) { pend.get(m.id)(m); pend.delete(m.id); } };
await new Promise(r => ws.onopen = r);
const send = (method, params) => new Promise(res => { const i = ++id; pend.set(i, res); ws.send(JSON.stringify({ id: i, method, params })); });
const expr = `(async () => {
  const out = { secure: isSecureContext, gpu: !!navigator.gpu, cores: navigator.hardwareConcurrency, mem: navigator.deviceMemory };
  try {
    if (navigator.gpu) {
      let a = await navigator.gpu.requestAdapter();
      out.adapter = a ? JSON.stringify({vendor:a.info?.vendor, arch:a.info?.architecture, desc:a.info?.description, fallback:a.info?.isFallbackAdapter}) : null;
    }
  } catch (e) { out.err = String(e); }
  return JSON.stringify(out);
})()`;
const r = await send("Runtime.evaluate", { expression: expr, awaitPromise: true, returnByValue: true });
console.log(r.result?.result?.value ?? JSON.stringify(r));
p.kill(); srv.close();
setTimeout(() => process.exit(0), 300);
