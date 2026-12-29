const fs = require("fs");
const src = fs.readFileSync(process.argv[2], "utf8");
const re = /\{id:"([a-z]+_\d+)",displayName:"([^"]+)",subtitle:"([^"]*)",element:"([^"]*)",badge:"([^"]*)",avatar:"([^"]*)",roleFile:"([^"]*)",tokenCount:(\d+),featFrames:(\d+),readyVoice:(!0|!1),isDefault:(!0|!1),promptText:"((?:[^"\\]|\\.)*)",disclaimer:"([^"]*)"\}/g;
let m, list = [];
while ((m = re.exec(src))) {
  list.push({ id: m[1], displayName: m[2], subtitle: m[3], element: m[4], badge: m[5], avatar: m[6], roleFile: m[7], tokenCount: +m[8], featFrames: +m[9], readyVoice: m[10] === "!0", isDefault: m[11] === "!0", promptText: JSON.parse('"' + m[12] + '"'), disclaimer: m[13] });
}
console.log("解析到音色数:", list.length);
const byEl = {}; for (const v of list) byEl[v.element] = (byEl[v.element] || 0) + 1;
console.log("元素分布:", JSON.stringify(byEl));
fs.writeFileSync(process.argv[3], JSON.stringify(list, null, 1), "utf8");
console.log("前3个:", JSON.stringify(list.slice(0, 3), null, 1).slice(0, 600));
console.log("角色名(前40):", list.slice(0, 40).map(v => v.displayName).join("、"));
