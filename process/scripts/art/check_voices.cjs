const fs = require("fs");
const src = fs.readFileSync(process.env.TEMP + "\\toy_app.js", "utf8");
const all = [...src.matchAll(/\{id:"([^"]+)",displayName:"([^"]+)",subtitle/g)].map(m => m[1] + "|" + m[2]);
console.log("all count:", all.length);
const ids = all.map(s => s.split("|")[0]);
const nonStd = all.filter(s => !/^[a-z]+_\d+\|/.test(s));
console.log("non-std:", nonStd);
// 看以 other 开头的对象
let i = src.indexOf('element:"other"');
console.log("element other idx:", i);
if (i >= 0) console.log(src.slice(Math.max(0, i - 500), i + 300));
// 找不在 voices.json 里的
const cur = JSON.parse(fs.readFileSync(process.argv[2], "utf8")).map(v => v.id);
const missing = ids.filter(x => !cur.includes(x));
console.log("missing:", missing.length, missing.slice(0, 10));
