const fs = require("fs"), path = require("path");
const src = fs.readFileSync(process.env.TEMP + "\\toy_app.js", "utf8");
const outDir = "D:\\galagame\\WebTTS\\voices";
const re = /\{id:"([^"]+)",displayName:"([^"]+)",subtitle:"([^"]*)",element:"([^"]*)",badge:"([^"]*)",avatar:"([^"]*)",roleFile:"([^"]*)",tokenCount:(\d+),featFrames:(\d+),readyVoice:(!0|!1),isDefault:(!0|!1),promptText:"((?:[^"\\]|\\.)*)",disclaimer:"([^"]*)"\}/g;
let m, list = [];
while ((m = re.exec(src))) {
  list.push({ id: m[1], displayName: m[2], subtitle: m[3], element: m[4], badge: m[5], avatar: m[6], roleFile: m[7], tokenCount: +m[8], featFrames: +m[9], readyVoice: m[10] === "!0", isDefault: m[11] === "!0", promptText: JSON.parse('"' + m[12] + '"'), disclaimer: m[13] });
}
console.log("total voices:", list.length);
fs.writeFileSync(path.join(outDir, "voices.json"), JSON.stringify(list, null, 1), "utf8");
// 把 roleFile 规范成相对路径 voices/roles/xxx.bin（去掉 ?v= 查询）
const base = "https://www.bilibilitoy.com/toy/tts/55476339604480-v63454/";
(async () => {
  const rolesDir = path.join(outDir, "roles");
  let ok = 0, fail = 0;
  const queue = [...list];
  async function worker() {
    while (queue.length) {
      const v = queue.shift();
      const rel = v.roleFile.replace(/^\.\//, "").split("?")[0]; // voices/roles/x.bin
      const dst = path.join(outDir, rel.replace(/^voices\//, ""));
      if (fs.existsSync(dst) && fs.statSync(dst).size > 1000) { ok++; continue; }
      try {
        const r = await fetch(base + v.roleFile, { headers: { "Referer": base, "User-Agent": "Mozilla/5.0" } });
        if (!r.ok) throw new Error("HTTP " + r.status);
        const buf = Buffer.from(await r.arrayBuffer());
        if (buf.subarray(0, 4).toString("ascii") !== "SJVF") throw new Error("bad magic " + buf.subarray(0,4).toString("hex"));
        const tokLen = buf.readUInt32LE(8), frames = buf.readUInt32LE(12);
        const expect = 784 + tokLen * 4 + frames * 80 * 2;
        if (buf.length !== expect) throw new Error(`size mismatch got ${buf.length} expect ${expect}`);
        if (tokLen !== v.tokenCount || frames !== v.featFrames) throw new Error("meta mismatch");
        fs.writeFileSync(dst, buf); ok++;
      } catch (e) { fail++; console.log("FAIL", v.id, v.displayName, e.message); }
    }
  }
  await Promise.all(Array.from({ length: 6 }, worker));
  console.log("roles ok:", ok, "fail:", fail);
  const total = fs.readdirSync(rolesDir).reduce((s, f) => s + fs.statSync(path.join(rolesDir, f)).size, 0);
  console.log("roles total MB:", (total / 1048576).toFixed(2));
})();
