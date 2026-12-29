// 解析 Unity WebGL data.unityweb 的内部文件表，看体积构成
import fs from 'node:fs';
import zlib from 'node:zlib';

const p = process.argv[2];
const br = fs.readFileSync(p);
const raw = zlib.brotliDecompressSync(br);
console.log('compressed', (br.length/1048576).toFixed(2), 'MB  -> decompressed', (raw.length/1048576).toFixed(2), 'MB');
const magic = 'UnityWebData1.0\0';
console.log('magic ok:', raw.subarray(0, magic.length).toString('latin1') === magic);
let pos = magic.length;
const entries = [];
const headerEnd = raw.readUInt32LE(pos); pos += 4;
while (pos < headerEnd) {
  const offset = raw.readUInt32LE(pos); pos += 4;
  const size = raw.readUInt32LE(pos); pos += 4;
  const pathLen = raw.readUInt32LE(pos); pos += 4;
  const path = raw.subarray(pos, pos + pathLen).toString('utf8');
  pos += pathLen;
  entries.push({ path, offset, size });
}
entries.sort((a, b) => b.size - a.size);
for (const e of entries.slice(0, 25)) {
  console.log((e.size/1048576).toFixed(2).padStart(8), 'MB ', e.path);
}
console.log('total files', entries.length, 'sum', (entries.reduce((s,e)=>s+e.size,0)/1048576).toFixed(2), 'MB');
// 对前 5 大文件看看头部魔数（判断是不是 PNG/OGG/UnityFS/WEBP 等）
for (const e of entries.slice(0, 8)) {
  const b = raw.subarray(e.offset, e.offset + 16);
  console.log('head', e.path, '=>', b.subarray(0,8).toString('hex'), JSON.stringify(b.subarray(0,8).toString('latin1')));
}