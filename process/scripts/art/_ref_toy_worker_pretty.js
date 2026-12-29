const he="cosyvoice3-0.5b-zh-dit-q8-v1",ie=Object.freeze({
"cosyvoice3-0.5b-zh-dit-q8-v1":Object.freeze({
id:"cosyvoice3-0.5b-zh-dit-q8-v1",label:"CosyVoice3",shortDesc:"Q8 DiT + FP32 HiFT + Q8 LLM",manifest:Object.freeze({
format:1,id:"cosyvoice3-0.5b-zh-dit-q8-v1",engine:"cosyvoice3",sampleRate:24e3,totalBytes:1182485223,config:{
hiddenSize:896,layers:24,kvHeads:2,headSize:64,speechTokens:6761,speechVocabSize:6561,sosTokenId:6561,eosTokenId:6562,taskIdTokenId:6563,maxContext:2048,vocabSize:151936,embedRowsPerShard:16384,embedDtype:"float16",promptPrefix:"You are a helpful assistant.<|endofprompt|>",ditSteps:10,cfgRate:.7
}
,models:{
decoder:{
graph:"decoder/decoder.onnx",externalData:["decoder/decoder-000.bin","decoder/decoder-001.bin","decoder/decoder-002.bin","decoder/decoder-003.bin","decoder/decoder-004.bin","decoder/decoder-005.bin","decoder/decoder-006.bin","decoder/decoder-007.bin","decoder/decoder-008.bin","decoder/decoder-009.bin","decoder/decoder-010.bin","decoder/decoder-011.bin","decoder/decoder-012.bin"],speechEmbedding:"decoder/speech-embedding.f32"
}
,flow:{
pre:{
graph:"flow/flow_pre.onnx",externalData:[]
}
,dit:{
graph:"flow/flow_dit_q8.onnx",externalData:["flow/flow_dit_q8-000.bin","flow/flow_dit_q8-001.bin","flow/flow_dit_q8-002.bin","flow/flow_dit_q8-003.bin","flow/flow_dit_q8-004.bin","flow/flow_dit_q8-005.bin","flow/flow_dit_q8-006.bin","flow/flow_dit_q8-007.bin","flow/flow_dit_q8-008.bin","flow/flow_dit_q8-009.bin","flow/flow_dit_q8-010.bin","flow/flow_dit_q8-011.bin"]
}
,hift:{
graph:"flow/hift_fp32.onnx",externalData:["flow/hift_fp32-000.bin","flow/hift_fp32-001.bin","flow/hift_fp32-002.bin"]
}

}

}
,llm:{
embedShards:["llm/embed-tokens-000.bin","llm/embed-tokens-001.bin","llm/embed-tokens-002.bin","llm/embed-tokens-003.bin","llm/embed-tokens-004.bin","llm/embed-tokens-005.bin","llm/embed-tokens-006.bin","llm/embed-tokens-007.bin","llm/embed-tokens-008.bin","llm/embed-tokens-009.bin"]
}
,tokenizer:{
vocab:"tokenizer/vocab.json",merges:"tokenizer/merges.txt",config:"tokenizer/tokenizer_config.json"
}
,defaultRole:{
manifest:"roles/aether/role.json",promptToken:"roles/aether/prompt-token.i32",promptFeat:"roles/aether/prompt-feat.f32",speaker:"roles/aether/speaker.f32"
}
,files:{
"decoder/decoder-000.bin":{
bytes:33549312,sha256:"122af88effaf5bc673ad1c5350333654201b8af7ea928fe9bb33dc8780da146e"
}
,"decoder/decoder-001.bin":{
bytes:29211648,sha256:"6f420e8d17c871c78fc62233f7d550eff3d689cdcad1058c2078f0448dae52fe"
}
,"decoder/decoder-002.bin":{
bytes:33025024,sha256:"2480f69a75fd1b3bc46c6ba6a26e115d7cbc4675dcbd8a07b7dcd538abf7295a"
}
,"decoder/decoder-003.bin":{
bytes:29211648,sha256:"e00ccfd07e8297e7744369cb41d75aeb7603618b518312b52bc645b6b1cd125a"
}
,"decoder/decoder-004.bin":{
bytes:33025024,sha256:"4351cbfb186dd29d0ee6d9cc38433ce603b4cb52179275fee02e871e88d17340"
}
,"decoder/decoder-005.bin":{
bytes:29211648,sha256:"6e64aadf62bd261a1592e374620770179d9d3bffcde798a8da41b43cbad34ff2"
}
,"decoder/decoder-006.bin":{
bytes:33465856,sha256:"0fea88be9105cade6b5a81b257df5b32923d3ec91beec768eba1f81d4270c38e"
}
,"decoder/decoder-007.bin":{
bytes:32766976,sha256:"c2f98f151901c1950bef915c1935960ba712f0915b7fe0fdda9e6658a4b9099b"
}
,"decoder/decoder-008.bin":{
bytes:33440256,sha256:"20d984617b841a827bb5aa8209ddd907ef71807d9b2e73ae4034bd4b6f31b8c3"
}
,"decoder/decoder-009.bin":{
bytes:33440256,sha256:"9cf07c7881b8d71e55da05f3477b3d0a5462a1cf2865252ab0619cd826f79eb9"
}
,"decoder/decoder-010.bin":{
bytes:33465856,sha256:"12c90f7f61eca48c4f70d100dc77bac2bafe9eb22f3f7e334f0cda4f3cda35fc"
}
,"decoder/decoder-011.bin":{
bytes:32766976,sha256:"31be6e5014856e5e7e6761aeca8abcb4cbbb499cddc39d8ebd7fc4d42db7e50f"
}
,"decoder/decoder-012.bin":{
bytes:28900608,sha256:"d5f676df5ddf79377f1b52c36547b0be65d64cbf110cbf0579d1b54928ef0ec5"
}
,"decoder/decoder.json":{
bytes:514,sha256:"6aa72b7f13a923ded52cb72371a5ae81f73347b304ba672105892b4876f5a2fe"
}
,"decoder/decoder.onnx":{
bytes:129083,sha256:"2000d213282dcde05841fd131554199a8fb6cb8023499df4b8cdaf0522a45747"
}
,"decoder/speech-embedding.f32":{
bytes:24231424,sha256:"e0eb7679d738bc9e28c6a29da7b089c9fbf5b754ef4f0840d62e8c4aa895863c"
}
,"flow/flow_dit_q8-000.bin":{
bytes:32776192,sha256:"b9be05cea0735196b8433d4c32bf911193dca6c9ae7c27d8df6cad216c7f8fb8"
}
,"flow/flow_dit_q8-001.bin":{
bytes:33030144,sha256:"4bb75fbb458331ff752bd925200378fc347ca6d3ed8d6a0fed5eb582c2faa9e3"
}
,"flow/flow_dit_q8-002.bin":{
bytes:33030144,sha256:"f7a0018a37d56cdfc892478abbdd9b02a8db0c4a2995eeb69c37792df1c4c659"
}
,"flow/flow_dit_q8-003.bin":{
bytes:33030144,sha256:"56e6a365233d3342086f338cba285ceb0e274f5f92c1428f191249adc46f9869"
}
,"flow/flow_dit_q8-004.bin":{
bytes:33030144,sha256:"5f7c59a8d10ac9dee903aa14f8beccb83cb4192fa567d7da7362908f6b799d5f"
}
,"flow/flow_dit_q8-005.bin":{
bytes:33030144,sha256:"d08fe6969e907c0952c78391b80c564316c7d129c2ffb37975183a8c3c011f92"
}
,"flow/flow_dit_q8-006.bin":{
bytes:33030144,sha256:"e28b36ce99350404c8bc8387cc0baf701e88ec45295ac4524ae2339c19970d63"
}
,"flow/flow_dit_q8-007.bin":{
bytes:33030144,sha256:"19a1712e64ae4a609604951d37b133dbcefd1371e14cf88bb69b41e124e452dd"
}
,"flow/flow_dit_q8-008.bin":{
bytes:33030144,sha256:"2413d14be5201410647cea88edd6cfecba175d667f0a787548c1d80dd29e227e"
}
,"flow/flow_dit_q8-009.bin":{
bytes:33030144,sha256:"64f92f3391614c3b46540ca2f7d58cb2d9dab96bd754b7511af0b7ae6da51703"
}
,"flow/flow_dit_q8-010.bin":{
bytes:33030144,sha256:"d41f919f78ff89bed0422ecfdc16ace3939fdb848b4b80e63ea52f287e4e3287"
}
,"flow/flow_dit_q8-011.bin":{
bytes:12664832,sha256:"bd231021bc9c55c977cb7aed91a2dd46473a7873683a67397571063ec8e9be90"
}
,"flow/flow_dit_q8.onnx":{
bytes:2336655,sha256:"754ade4296546a4915facf4041051697bd39e72f79530a06cf798a26b399347f"
}
,"flow/flow_pre.onnx":{
bytes:4466482,sha256:"5a8d33648de78d52a7d8ad6273b1a95165d3a585905a474f140746069c4814f0"
}
,"flow/hift_fp32-000.bin":{
bytes:32065536,sha256:"b0d23cea19af49eb109b94b12a8ba8a8a05e65ef1cf07191fd13a6397e18c301"
}
,"flow/hift_fp32-001.bin":{
bytes:31883264,sha256:"c8c92b3c34048b108a9f26a933b201b85443fad65dae08723b67fa3ad65a06ab"
}
,"flow/hift_fp32-002.bin":{
bytes:19004928,sha256:"1f0b46da719af7de9d4e7eb3746b34dc61027f26e8b92a7275f748a972bd3703"
}
,"flow/hift_fp32.onnx":{
bytes:527605,sha256:"05a4a189c8340aa545ed897bbeabbfbb0cd4bc40466c060dd72e0ef93ff45c6d"
}
,"llm/embed-tokens-000.bin":{
bytes:29360128,sha256:"7fbadace581fbfd865f8bda82b4637250d6cd059cd4a88d8830db4d9d05afda0"
}
,"llm/embed-tokens-001.bin":{
bytes:29360128,sha256:"f9e4c4ad0d2044ebadfa5072acf3299e537d586fd8b53efd6c11096f6a2e46a7"
}
,"llm/embed-tokens-002.bin":{
bytes:29360128,sha256:"c302f2319d07f08c980a4993f58046abe9c9787c2f51a6a2bc1ea84ca8613567"
}
,"llm/embed-tokens-003.bin":{
bytes:29360128,sha256:"145a3d5ecf5874e814cdbd5af478606e82eb5d9394eea631a8640102ff300d9f"
}
,"llm/embed-tokens-004.bin":{
bytes:29360128,sha256:"8a42b020985686e69d7135c674ad78580e48f209bbdc3f53ad5976ec23b48fce"
}
,"llm/embed-tokens-005.bin":{
bytes:29360128,sha256:"d6dc5a9b179edb673c4d66cb8e32a0e7e95720a93ba3a6f95352c13b5de6f08c"
}
,"llm/embed-tokens-006.bin":{
bytes:29360128,sha256:"368a991fb8c8b594b89be185561227d59cdfa8cf6f10329aa0bbcc0266af62ec"
}
,"llm/embed-tokens-007.bin":{
bytes:29360128,sha256:"162885ac12dc813670a1dc11f67e5cf7e07312058b6fb6544e58e354dcb8acff"
}
,"llm/embed-tokens-008.bin":{
bytes:29360128,sha256:"1152ba9b9f6c6da97554f6c3abd1b8c01c91a0a377058c980ca2fc650fefb313"
}
,"llm/embed-tokens-009.bin":{
bytes:8028160,sha256:"41d31844be07dfe1af4ef6581f3acac03f27048a74cd0565235991302cc186b3"
}
,"roles/aether/prompt-feat.f32":{
bytes:114560,sha256:"2389baab970fe121cfef85677d3ccd2d75d61f602493daa8f9fd8496a346f25e"
}
,"roles/aether/prompt-token.i32":{
bytes:716,sha256:"49aa9fc6d772e72c685dc0e03beb6afd31f69007c6f66b91c55a0e6eefc8ecca"
}
,"roles/aether/role.json":{
bytes:499,sha256:"9027fd663bdc884703dbdf5fb10e15f47a078de26112c66a181d0b99a4ca4984"
}
,"roles/aether/speaker.f32":{
bytes:768,sha256:"2be5ff9780b7150e2e2c993b88d0ebe1b4377af362b1d756571f61def740691a"
}
,"tokenizer/merges.txt":{
bytes:1402109,sha256:"ac8ff86a72bee70828fbc1119bc4398c6f3a9a6e490d7b0dbe917be025478bd0"
}
,"tokenizer/tokenizer_config.json":{
bytes:51383,sha256:"df613a4a554deffefa0d7c11281bbbb9d4059e268c33eaeaf4515508cdb1649c"
}
,"tokenizer/vocab.json":{
bytes:2776833,sha256:"ca10d7e9fb3ed18575dd1e277a2579c16d108e32f27439684afa0e10b1440910"
}

}

}
)
}
)
}
);
Object.freeze(Object.values(ie));
function ye(e){
return ie[e]??ie[he]
}
const Re=ie[he].manifest;
Re.files;
Re.totalBytes;
function C(e,t){
return Object.assign(new Error(t),{
code:e
}
)
}
function Oe(e){
return`teyvat-gramophone-${
ye(e).manifest.engine
}
-v1`
}
function q(e,t,s){
return new URL(`./__teyvat-gramophone-model__/${
t
}
/${
s
}
`,e).href
}
async function Ne(e){
const t=await crypto.subtle.digest("SHA-256",e);
return Array.from(new Uint8Array(t),s=>s.toString(16).padStart(2,"0")).join("")
}
async function Pe(e,t){
return e.byteLength===t.bytes&&await Ne(e)===t.sha256
}
async function Fe(e,t){
const s=await e.arrayBuffer();
try{
return await Pe(s,t)
}
finally{
s.transfer?.(0)
}

}
async function De(e,t,s){
let n=0;
const o=Math.min(t,e.length),a=Array.from({
length:o
}
,async()=>{
for(;
n<e.length;
){
const r=n;
n+=1,await s(e[r])
}

}
);
await Promise.all(a)
}
function $e(e,t=null){
const s=ie[e?.id];
if(!s||t&&e?.id!==t)throw C("PACK_UNSUPPORTED","不支持的模型包清单，请检查在线模型地址与版本。");
const n=s.manifest;
for(const o of["format","id","engine","sampleRate","totalBytes"])if(e?.[o]!==n[o])throw C("PACK_UNSUPPORTED",`模型清单字段不匹配：${
o
}
`);
if(Object.keys(e.files??{

}
).length!==Object.keys(n.files).length)throw C("PACK_INCOMPLETE","模型清单不完整。");
for(const[o,a]of Object.entries(n.files)){
const r=e.files[o];
if(!r)throw C("PACK_INCOMPLETE",`缺少 ${
o
}
`);
if(r.bytes!==a.bytes||r.sha256!==a.sha256)throw C("SHA_MISMATCH",`锁定的资产指纹不符：${
o
}
`)
}
return s
}
function je({
modelId:e,cache:t,pageUrl:s,memoryMap:n,verifyOnRead:o
}
){
async function a(c){
const i=n?.get(c);
if(i)return i;
const f=await t?.match(q(s,e,c));
if(f)return f;
throw C("PACK_NOT_FOUND",`模型分片缺失：${
c
}
`)
}
async function r(c){
const i=o?.get(c);
if(!i)return(await a(c)).arrayBuffer();
let f;
try{
if(f=await(await a(c)).arrayBuffer(),!await Pe(f,i))throw C("SHA_MISMATCH",`缓存分片校验不一致（${
c
}
），请点击“加载模型”修复分片。`);
return f
}
catch(d){
throw f?.transfer?.(0),await me(t,s,e,c),d?.code==="SHA_MISMATCH"?d:C("PACK_NOT_FOUND",`无法读取缓存分片（${
c
}
），请点击“加载模型”修复分片。`)
}

}
return{
modelId:e,async getBlob(c){
if(o?.has(c)){
const f=await r(c);
try{
return new Blob([f])
}
finally{
f.transfer?.(0)
}

}
const i=await a(c);
return i instanceof Blob?i:i.blob()
}
,getBuffer:r,release(c){
if(n)for(const i of c)n.delete(i)
}

}

}
function ze(e){
if(typeof e!="string"||!e.trim())throw C("PACK_NOT_FOUND","未配置在线模型仓库地址。");
const t=e.trim();
return t.endsWith("/")?t:`${
t
}
/`
}
async function Ue(e,t,s=void 0,n=3){
let o=null;
for(let a=0;
a<n;
a+=1){
try{
const r=await e(t,s);
if(r?.ok||r?.status&&r.status<500&&r.status!==429)return r;
o=new Error(`HTTP ${
r?.status??"error"
}
`)
}
catch(r){
o=r
}
a+1<n&&await new Promise(r=>setTimeout(r,250*(a+1)))
}
throw o??new Error("Network error")
}
async function qe(e,t,s,n=3){
let o=null;
for(let a=0;
a<n;
a+=1){
let r;
try{
r=await e(t)
}
catch{
if(o=C("PACK_NOT_FOUND",`模型分片拉取失败（网络或跨域限制）：${
s
}
`),a+1<n){
await new Promise(i=>setTimeout(i,300*(a+1)));
continue
}
throw o
}
if(!r?.ok){
const c=r?.status??"error";
if(c>=500||c===429){
if(o=C("PACK_INCOMPLETE",`模型分片服务繁忙（HTTP ${
c
}
）：${
s
}
`),a+1<n){
await new Promise(i=>setTimeout(i,300*(a+1)));
continue
}
throw o
}
throw C("PACK_INCOMPLETE",`缺少模型分片（HTTP ${
c
}
）：${
s
}
`)
}
try{
return await r.arrayBuffer()
}
catch{
if(o=C("PACK_NOT_FOUND",`模型分片读取中断：${
s
}
`),a+1<n){
await new Promise(i=>setTimeout(i,300*(a+1)));
continue
}
throw o
}

}
throw o??C("PACK_NOT_FOUND",`模型分片拉取失败：${
s
}
`)
}
async function He(e,t,s=()=>{

}
,n=null,o=fetch){
const a=ze(e),r=new URL("manifest.json",a).href;
let c;
try{
c=await Ue(o,r,{
cache:"no-store"
}
)
}
catch{
throw C("PACK_NOT_FOUND","无法拉取在线模型清单，请检查网络、魔搭直链配置或当前容器网络限制。")
}
if(!c?.ok)throw C("PACK_NOT_FOUND",`无法拉取在线模型清单（HTTP ${
c?.status??"error"
}
）。`);
let i,f;
try{
i=typeof c.text=="function"?await c.text():JSON.stringify(await c.json()),f=JSON.parse(i)
}
catch{
throw C("PACK_CORRUPT","在线模型清单格式无效。")
}
const d=$e(f,n),h=d.manifest.files,u=new Map;
let p=null,y=!!(globalThis.caches&&t),k=0;
try{
y&&(p=await caches.open(Oe(d.id)),await p.delete(q(t,d.id,"manifest.json")).catch(()=>{

}
))
}
catch{
y=!1,p=null
}
let R=0;
const l=d.manifest.totalBytes;
await De(Object.entries(h),3,async([m,g])=>{
const w=q(t,d.id,m);
if(y&&p)try{
const T=await p.match(w);
if(T){
if(await Fe(T,g)){
k+=1,R+=g.bytes,s(Math.min(1,R/l));
return
}
await p.delete(w).catch(()=>{

}
)
}

}
catch{

}
const I=new URL(m,a).href,_=await qe(o,I,m);
try{
if(_.byteLength!==g.bytes)throw C("SHA_MISMATCH",`模型分片大小不符：${
m
}
`);
if(await Ne(_)!==g.sha256)throw C("SHA_MISMATCH",`模型分片 SHA-256 校验不符：${
m
}
`);
let T=!1;
if(y&&p)try{
await p.put(w,new Response(_,{
headers:{
"Content-Type":"application/octet-stream"
}

}
)),k+=1,T=!0
}
catch{
y=!1
}
T||u.set(m,new Blob([_]))
}
finally{
_.transfer?.(0)
}
R+=g.bytes,s(Math.min(1,R/l))
}
);
let b=!1;
if(y&&p&&k===Object.keys(h).length)try{
await p.put(q(t,d.id,"manifest.json"),new Response(i,{
headers:{
"Content-Type":"application/json"
}

}
)),b=!0
}
catch{
b=!1
}
return{
modelId:d.id,manifest:d.manifest,store:je({
modelId:d.id,cache:k>0?p:null,pageUrl:t,memoryMap:u
}
),cached:b
}

}
async function me(e,t,s,n){
await e.delete(q(t,s,"manifest.json")).catch(()=>{

}
),await e.delete(q(t,s,n)).catch(()=>{

}
)
}
async function Ke(e,t=he,s=()=>{

}
,{
verifyWeightsOnRead:n=!1
}
={

}
){
const o=typeof t=="string"?t:he,a=typeof t=="function"?t:s;
if(!globalThis.caches)throw C("PACK_NOT_FOUND","当前浏览器不支持本地模型缓存，请点击“加载模型”在线拉取。");
const r=ye(o),c=await caches.open(Oe(r.id)),i=await c.match(q(e,r.id,"manifest.json"));
if(!i)throw C("PACK_NOT_FOUND",`模型 ${
r.label
}
 缓存不存在或已被清理，请点击“加载模型”重新拉取。`);
try{
$e(await i.json(),r.id)
}
catch{
throw await c.delete(q(e,r.id,"manifest.json")).catch(()=>{

}
),C("PACK_NOT_FOUND","缓存清单已过期或损坏，已移除失效清单，请点击“加载模型”重新拉取。")
}
let f=0;
const d=r.manifest.files,h=new Map;
if(n){
const{
decoder:y,flow:k
}
=r.manifest.models;
for(const{
externalData:R
}
of[y,...Object.values(k)])for(const l of R)h.set(l,d[l])
}
const u=Object.entries(d).filter(([y])=>!h.has(y)),p=u.reduce((y,[,k])=>y+k.bytes,0);
return await De(u,6,async([y,k])=>{
const R=q(e,r.id,y),l=await c.match(R);
if(!l)throw await me(c,e,r.id,y),C("PACK_NOT_FOUND",`缓存分片缺失（${
y
}
），请点击“加载模型”补齐分片。`);
if(!await Fe(l,k))throw await me(c,e,r.id,y),C("SHA_MISMATCH",`缓存分片校验不一致（${
y
}
），请点击“加载模型”修复分片。`);
f+=k.bytes,a(f/p)
}
),{
modelId:r.id,manifest:r.manifest,store:je({
modelId:r.id,cache:c,pageUrl:e,verifyOnRead:h
}
)
}

}
function We(e,t){
const s=e.audio;
if(!(s instanceof Float32Array)||!s.length||e.sampling_rate!==t)throw Object.assign(new Error("模型未返回有效的单声道 PCM。"),{
code:"INVALID_PCM"
}
);
let n=0;
for(const o of s){
if(!Number.isFinite(o))throw Object.assign(new Error("模型返回了非有限的音频采样值。"),{
code:"INVALID_PCM"
}
);
n=Math.max(n,Math.abs(o))
}
if(n<.001)throw Object.assign(new Error("模型返回的音频为静音。"),{
code:"INVALID_PCM"
}
);
return s
}
const ve=new ArrayBuffer(4),le=new Float32Array(ve),de=new Uint32Array(ve);
function Ve(e){
const t=(e&32768)<<16,s=(e&31744)>>>10,n=e&1023;
if(s===0){
if(n===0)return de[0]=t,le[0];
let o=n,a=-14;
for(;
(o&1024)===0;
)o<<=1,a-=1;
return de[0]=t|a+127<<23|(o&1023)<<13,le[0]
}
return s===31?(de[0]=t|2139095040|n<<13,le[0]):(de[0]=t|s+112<<23|n<<13,le[0])
}
const ge=["零","一","二","三","四","五","六","七","八","九"],Ye=["","十","百","千"],Ge=["","万","亿","兆"];
function Y(e){
return Array.from(e,t=>ge[Number(t)]??t).join("")
}
function Ze(e){
if(e===0)return"";
let t="",s=!1;
for(let n=0;
n<4&&e>0;
n+=1){
const o=e%10;
o===0?t&&(s=!0):(t=ge[o]+Ye[n]+(s?"零":"")+t,s=!1),e=Math.floor(e/10)
}
return t
}
function K(e){
if(!/^\d+$/.test(e))return e;
if(e.length>1&&e.startsWith("0")||e.length>12)return Y(e);
let t=Number(e);
if(t===0)return"零";
if(t>=10&&t<20)return`十${
t%10?ge[t%10]:""
}
`;
let s="",n=0,o=!1;
for(;
t>0;
){
const a=t%1e4;
if(a===0)s&&(o=!0);
else{
const r=o?"零":"";
s=Ze(a)+Ge[n]+r+s,o=a<1e3
}
t=Math.floor(t/1e4),n+=1
}
return s.replace(/^一十/u,"十")
}
function pe(e){
const t=e.startsWith("-"),s=t?e.slice(1):e,n=s.indexOf("."),o=n>=0?s.slice(0,n):s,a=n>=0?s.slice(n+1):"",r=K(o||"0"),c=a?`点${
Y(a)
}
`:"";
return`${
t?"负":""
}
${
r
}
${
c
}
`
}
function Je(e){
let t=String(e??"").replace(/\r\n?/gu,`
`).replace(/[０-９]/gu,s=>String.fromCharCode(s.charCodeAt(0)-65248)).replace(/％/gu,"%").trim();
return t=t.replace(/(?<!\d)(\d{
4
}
)[-/](\d{
1,2
}
)[-/](\d{
1,2
}
)(?!\d)/gu,(s,n,o,a)=>`${
Y(n)
}
年${
K(String(Number(o)))
}
月${
K(String(Number(a)))
}
日`),t=t.replace(/(?<!\d)(\d{
4
}
)年/gu,(s,n)=>`${
Y(n)
}
年`),t=t.replace(/(?<!\d)(\d{
1,2
}
):(\d{
2
}
)(?::(\d{
2
}
))?(?!\d)/gu,(s,n,o,a)=>{
const r=Number(n),c=Number(o),i=a===void 0?0:Number(a);
if(r>23||c>59||i>59)return s;
const f=`${
K(String(r))
}
点`;
if(c===0&&a===void 0)return`${
f
}
整`;
const d=c<10?`零${
K(String(c))
}
分`:`${
K(String(c))
}
分`,h=a===void 0?"":i<10?`零${
K(String(i))
}
秒`:`${
K(String(i))
}
秒`;
return f+d+h
}
),t=t.replace(/(-?\d+(?:\.\d+)?)%/gu,(s,n)=>`百分之${
pe(n)
}
`),t=t.replace(/(?<![A-Za-z\d_-])(-?\d+(?:\.\d+)?)(?![A-Za-z\d_-])/gu,s=>!s.includes(".")&&!s.startsWith("-")&&s.length>=9?Y(s):pe(s)),t=t.replace(/\d+(?:\.\d+)?/gu,s=>!s.includes(".")&&s.length>=6?Y(s):pe(s)),t.replace(/[ \t]+/gu," ").trim()
}
function be(e){
return/[\p{
L
}
\p{
N
}
]/u.test(String(e??""))
}
function Se(e,t=48,s=t){
const n=String(e??"").trim();
if(!n)return[];
const o=[];
let a="";
for(const f of n){
if(f===`
`){
a.trim()&&o.push(a.trim()),a="";
continue
}
a+=f,"。！？!?；;
".includes(f)&&(a.trim()&&o.push(a.trim()),a="")
}
a.trim()&&o.push(a.trim());
const r=[],c=s<t;
for(const f of o){
let d=f;
const h=r.at(-1);
for(c&&h&&Array.from(h).length<12&&be(h)&&(d=`${
r.pop()
}
 ${
d
}
`);
d;
){
const u=r.length===0?s:t,p=Array.from(d);
if(p.length<=u){
r.push(d);
break
}
const y=p.slice(0,u);
let k=-1;
for(let l=y.length-1;
l>=Math.floor(u*.35);
l-=1)if("，,、：:".includes(y[l])){
k=l+1;
break
}
k<0&&(k=u);
const R=p.slice(0,k).join("").trim();
R&&r.push(R),d=p.slice(k).join("").trim()
}

}
const i=[];
for(const f of r){
const d=i.length===1?s:t;
i.length&&(!be(f)||Array.from(f).length<=3)&&Array.from(i.at(-1)).length+Array.from(f).length<=d+8?i[i.length-1]+=f:be(f)&&i.push(f)
}
return i
}
const Qe=/'(?:[sStTmMdD]|[rR][eE]|[vV][eE]|[lL][lL])|[^\r\n\p{
L
}
\p{
N
}
]?\p{
L
}
+|\p{
N
}
| ?[^\s\p{
L
}
\p{
N
}
]+[\r\n]*|\s*[\r\n]+|\s+(?!\S)|\s+/gu;
function Xe(e){
return e.replace(/[.*+?^${

}
()|[\]\\]/g,"\\$&")
}
function et(){
const e=[];
for(let o=33;
o<=126;
o+=1)e.push(o);
for(let o=161;
o<=172;
o+=1)e.push(o);
for(let o=174;
o<=255;
o+=1)e.push(o);
const t=[...e];
let s=0;
for(let o=0;
o<256;
o+=1)e.includes(o)||(e.push(o),t.push(256+s),s+=1);
const n=new Array(256);
for(let o=0;
o<e.length;
o+=1)n[e[o]]=String.fromCharCode(t[o]);
return n
}
const tt=et(),nt=new TextEncoder;
class _e{
constructor(t,s,n=null,o="<|endoftext|>"){
if(this.encoder=t instanceof Map?t:new Map(Object.entries(t)),this.specialTokens=new Map,n&&typeof n=="object")for(const[c,i]of Object.entries(n)){
const f=i?.content,d=Number(c);
typeof f=="string"&&f&&Number.isInteger(d)&&this.specialTokens.set(f,d)
}
if(this.unkId=this.encoder.get(o)??this.specialTokens.get(o)??151643,this.specialTokens.size>0){
const c=[...this.specialTokens.keys()].sort((i,f)=>f.length-i.length);
this.specialRegex=new RegExp(c.map(Xe).join("|"),"gu")
}
else this.specialRegex=null;
this.ranks=new Map;
const a=s.split(/\r?\n/u);
let r=0;
for(let c=0;
c<a.length;
c+=1){
const i=a[c].trim();
if(!i||c===0&&i.startsWith("#version:"))continue;
const f=i.indexOf(" ");
if(f<=0)continue;
const d=i.slice(0,f),h=i.slice(f+1);
let u=this.ranks.get(d);
u||(u=new Map,this.ranks.set(d,u)),u.set(h,r),r+=1
}
this.cache=new Map
}
static fromFiles(t,s,n=null){
let o=null;
return n&&(o=JSON.parse(n)?.added_tokens_decoder??null),new _e(JSON.parse(t),s,o)
}
_bpe(t){
const s=this.cache.get(t);
if(s)return s;
let n=Array.from(t);
if(n.length<=1)return n;
for(;
n.length>1;
){
let o=1/0,a="",r="";
for(let i=0;
i<n.length-1;
i+=1){
const f=n[i],d=n[i+1],h=this.ranks.get(f)?.get(d);
h!==void 0&&h<o&&(o=h,a=f,r=d)
}
if(o===1/0)break;
const c=[];
for(let i=0;
i<n.length;
)i<n.length-1&&n[i]===a&&n[i+1]===r?(c.push(a+r),i+=2):(c.push(n[i]),i+=1);
n=c
}
return this.cache.size>5e4&&this.cache.clear(),this.cache.set(t,n),n
}
_encodePlain(t,s){
if(!t)return;
const n=t.matchAll(Qe);
for(const o of n){
const a=nt.encode(o[0]);
let r="";
for(let c=0;
c<a.length;
c+=1)r+=tt[a[c]];
for(const c of this._bpe(r))s.push(this.encoder.get(c)??this.unkId)
}

}
encode(t,{
parseSpecial:s=!0
}
={

}
){
if(!t)return[];
const n=[];
if(!s||!this.specialRegex)return this._encodePlain(t,n),n;
this.specialRegex.lastIndex=0;
let o=0;
for(const a of t.matchAll(this.specialRegex)){
const r=a.index;
r>o&&this._encodePlain(t.slice(o,r),n),n.push(this.specialTokens.get(a[0])),o=r+a[0].length
}
return o<t.length&&this._encodePlain(t.slice(o),n),n
}

}
function st(e,t,s,n){
if(s===n)return e;
const o=new Float32Array(t*n),a=n>1?(s-1)/(n-1):0;
for(let r=0;
r<n;
r+=1){
const c=r*a,i=Math.floor(c),f=Math.min(s-1,i+1),d=c-i,h=1-d;
for(let u=0;
u<t;
u+=1){
const p=u*s;
o[u*n+r]=e[p+i]*h+e[p+f]*d
}

}
return o
}
function ot(e,t,s,n,o){
let a=-1/0;
for(let l=0;
l<s;
l+=1){
const b=e[l];
if(!Number.isFinite(b))throw o("INFERENCE_ERROR","语音 token logits 无效。");
b>a&&(a=b)
}
const r=new Float64Array(s);
let c=0;
for(let l=0;
l<s;
l+=1){
const b=Math.exp(e[l]-a);
r[l]=b,c+=b
}
if(!Number.isFinite(c)||c<=0)throw o("INFERENCE_ERROR","语音采样概率分布无效。");
const i=Math.min(25,s),f=new Int32Array(i),d=new Float64Array(i);
d.fill(-1/0);
for(let l=0;
l<s;
l+=1){
const b=e[l];
if(b<=d[i-1])continue;
let m=i-1;
for(;
m>0&&b>d[m-1];
)d[m]=d[m-1],f[m]=f[m-1],m-=1;
d[m]=b,f[m]=l
}
const h=[];
let u=0;
for(let l=0;
l<i;
l+=1){
const b=f[l];
if(h.push(b),u+=r[b],u>=c*.8)break
}
let p=n()*u,y=h[h.length-1];
for(const l of h)if(p-=r[l],p<=0){
y=l;
break
}
if(!t.includes(y))return y;
let k=0;
for(let l=0;
l<s;
l+=1)t.includes(l)||(k+=r[l]);
if(k<=0)return y;
let R=n()*k;
for(let l=0;
l<s;
l+=1)if(!t.includes(l)&&(R-=r[l],R<=0))return l;
return y
}
function at(e,t){
const s=t.manifest,n=s.config,o=n.speechVocabSize??n.speechTokens,a=n.speechTokens;
let r=null,c=null,i=null,f=null,d=null,h=null,u=null;
async function p(){
const l=s.defaultRole,b=JSON.parse(await e.readTextAsset(l.manifest)),[m,g,w]=await Promise.all([e.readInt32Asset(l.promptToken),e.readFloat32Asset(l.promptFeat),e.readFloat32Asset(l.speaker)]);
return{
engine:b.engine||s.engine,id:b.id,displayName:b.displayName,disclaimer:b.disclaimer,promptText:b.promptText,sampleRate:b.sampleRate,promptToken:m,promptFeat:g,speaker:w,promptTokenShape:b.tensors.promptToken,promptFeatShape:b.tensors.promptFeat,speakerShape:b.tensors.speaker
}

}
async function y(l,b,m,g=""){
const w=n.hiddenSize,I=String(g??"").trim(),_=I?`You are a helpful assistant. ${
I
}
<|endofprompt|>`:n.promptPrefix?`${
n.promptPrefix
}
${
l
}
`:l,T=I?[]:m,P=d.encode(_),O=d.encode(b);
if(!O.length)throw e.fail("EMPTY_AUDIO","这段文字没有可读内容。");
const F=[...P,...O],A=await e.lookupFp16Rows(s.llm.embedShards,n.embedRowsPerShard,n.vocabSize,w,F),L=1+F.length+1+T.length,S=new Float32Array(L*w),N=h.subarray(n.sosTokenId*w,(n.sosTokenId+1)*w),$=h.subarray(n.taskIdTokenId*w,(n.taskIdTokenId+1)*w);
let M=0;
S.set(N,M),M+=w,S.set(A,M),M+=A.length,S.set($,M),M+=w;
for(let j=0;
j<T.length;
j+=1){
const B=T[j]*w;
S.set(h.subarray(B,B+w),M),M+=w
}
return{
prefill:S,targetTokenCount:O.length
}

}
async function k(l,b,m,g){
const{
layers:w,kvHeads:I,headSize:_,hiddenSize:T,maxContext:P
}
=n,{
ort:O
}
=e,F=Array.from({
length:w
}
,(D,z)=>[`key_${
z
}
`,`value_${
z
}
`]).flat(),A=new Float32Array(0),L=()=>new O.Tensor("float32",A,[1,I,0,_]);
let S=Object.fromEntries(F.map(D=>[`past_${
D
}
`,L()])),N=l,$=N.length/T;
const M=[],j=performance.now();
let v=0;
const B=e.makeRandom(m);
let Z=!1;
const ee=Math.max(2,b*2),H=Math.min(P-$-1,Math.max(24,b*20));
try{
for(;
M.length<H&&$<=P;
){
if(e.isCancelled())throw e.fail("CANCELLED","已取消生成。");
const D=await r.run({
...S,embeddings:new O.Tensor("float32",N,[1,N.length/T,T]),last_position:new O.Tensor("int32",Int32Array.of($-1),[1]),total_length:new O.Tensor("int32",Int32Array.of($),[])
}
);
v||(v=performance.now()-j);
for(const W of Object.values(S))W.dispose();
S=Object.fromEntries(F.map(W=>[`past_${
W
}
`,D[`present_${
W
}
`]]));
const z=D.logits.data.subarray(-a),J=ot(z,M.slice(-10),M.length<ee?o:a,B,e.fail);
if(D.logits.dispose(),J>=o){
Z=!0;
break
}
M.push(J),g&&(M.length===1||M.length%15===0)&&g(M.length);
const te=J*T;
N=h.subarray(te,te+T),$+=1
}

}
finally{
for(const D of Object.values(S))D.dispose()
}
if(e.isCancelled())throw e.fail("CANCELLED","已取消生成。");
if(!M.length||!Z&&M.length<4)throw e.fail("INFERENCE_ERROR",`解码未正常结束，仅生成 ${
M.length
}
 个语音 token。`);
return{
tokens:M,prefillMs:v,decodeMs:performance.now()-j
}

}
async function R(l,b,m,g){
const{
ort:w
}
=e,I=performance.now(),_=e.makeRandom((g??42)+997),T=e.makeGaussian(_),P=await c.run({
token:new w.Tensor("int64",BigInt64Array.from(l,S=>BigInt(S)),[1,l.length]),prompt_token:new w.Tensor("int64",BigInt64Array.from(b.promptToken,S=>BigInt(S)),b.promptTokenShape),embedding:new w.Tensor("float32",b.speaker,b.speakerShape)
}
);
let O=P.mu,F=P.spks;
const A=O.dims[2],L=b.promptFeatShape[1];
try{
const S=new Float32Array(80*A);
for(let E=0;
E<S.length;
E+=1)S[E]=T();
const N=new Float32Array(160*A),$=new Float32Array(2*A).fill(1),M=new Float32Array(160*A),j=new Float32Array(160),v=new Float32Array(160*A),B=new Float32Array(2);
M.set(O.data,0),j.set(F.data,0);
const Z=b.promptFeat,ee=Math.min(L,A);
for(let E=0;
E<80;
E+=1){
const oe=E*A;
for(let ae=0;
ae<ee;
ae+=1)v[oe+ae]=Z[ae*80+E]
}
O.dispose(),F.dispose(),O=null,F=null;
const H=n.ditSteps??10,D=n.cfgRate??.7,z=i.outputNames[0],J=new w.Tensor("float32",$,[2,1,A]),te=new w.Tensor("float32",M,[2,80,A]),W=new w.Tensor("float32",j,[2,80]),ke=new w.Tensor("float32",v,[2,80,A]);
try{
for(let E=0;
E<H;
E+=1){
if(e.isCancelled())throw e.fail("CANCELLED","已取消生成。");
const oe=1-Math.cos(E/H*.5*Math.PI),xe=1-Math.cos((E+1)/H*.5*Math.PI)-oe;
N.set(S,0),N.set(S,80*A),B[0]=oe,B[1]=oe;
const Ae=await i.run({
x:new w.Tensor("float32",N,[2,80,A]),mask:J,mu:te,t:new w.Tensor("float32",B,[2]),spks:W,cond:ke
}
),Me=Ae[z].data,Ee=80*A;
for(let re=0;
re<Ee;
re+=1)S[re]+=xe*((1+D)*Me[re]-D*Me[Ee+re]);
Ae[z].dispose()
}

}
finally{
J.dispose(),te.dispose(),W.dispose(),ke.dispose()
}
if(e.isCancelled())throw e.fail("CANCELLED","已取消生成。");
const ne=Math.max(1,A-L);
let fe=new Float32Array(80*ne);
for(let E=0;
E<80;
E+=1)fe.set(S.subarray(E*A+L,E*A+A),E*ne);
let se=ne;
Math.abs(m-1)>.01&&(se=Math.max(4,Math.round(ne/m)),fe=st(fe,80,ne,se));
const ue=new Float32Array(se*480*9);
for(let E=0;
E<ue.length;
E+=1)ue[E]=_();
const Te=(await f.run({
mel:new w.Tensor("float32",fe,[1,80,se]),noise:new w.Tensor("float32",ue,[1,se*480,9])
}
))[f.outputNames[0]];
try{
if(e.isCancelled())throw e.fail("CANCELLED","已取消生成。");
const E=We({
audio:Te.data,sampling_rate:s.sampleRate
}
,s.sampleRate);
return{
pcm:new Float32Array(E),flowMs:performance.now()-I
}

}
finally{
Te.dispose()
}

}
finally{
O?.dispose(),F?.dispose()
}

}
return{
async loadAssets(){
const[l,b,m,g,w]=await Promise.all([e.readTextAsset(s.tokenizer.vocab),e.readTextAsset(s.tokenizer.merges),s.tokenizer.config?e.readTextAsset(s.tokenizer.config):Promise.resolve(null),e.readFloat32Asset(s.models.decoder.speechEmbedding),p()]);
return d=_e.fromFiles(l,b,m),h=g,u=w,{
defaultRole:u
}

}
,async startBackend(l){
let b,m,g,w;
try{
const{
decoder:I,flow:_
}
=s.models;
b=await e.createSession(I.graph,I.externalData,l,{
gpuBufferLayers:n.layers
}
),e.postProgress("正在初始化 Flow / DiT / HiFT 声学模块"),m=await e.createSession(_.pre.graph,_.pre.externalData,l),g=await e.createSession(_.dit.graph,_.dit.externalData,l),w=await e.createSession(_.hift.graph,_.hift.externalData,l),r=b,c=m,i=g,f=w;
const T=l==="webgpu";
e.postProgress(T?"正在预热 WebGPU 着色器与试音":"正在验证 CPU 推理引擎"),await e.measureInit("warmup",l,async()=>{
const{
prefill:P
}
=await y(u.promptText,"你好。",u.promptToken),{
tokens:O
}
=await k(P,T?2:1,42);
await R(O.slice(0,T?4:10),u,1,42)
}
),e.releaseAssets([I.graph,...I.externalData,_.pre.graph,..._.pre.externalData,_.dit.graph,..._.dit.externalData,_.hift.graph,..._.hift.externalData])
}
catch(I){
throw r=null,c=null,i=null,f=null,await Promise.allSettled([b?.release(),m?.release(),g?.release(),w?.release()]),I
}

}
,async synthesize({
speed:l,role:b,seed:m,segments:g,instruct:w=""
}
){
const I=b??u,_=performance.now();
let T=0,P=0,O=0,F=0,A=0,L=0;
for(let N=0;
N<g.length;
N+=1){
if(e.isCancelled())throw e.fail("CANCELLED","已取消生成。");
const $=g[N];
e.postSynthProgress({
index:N+1,total:g.length,phase:"decode",tokens:0
}
);
const{
prefill:M,targetTokenCount:j
}
=await y(I.promptText,$,I.promptToken,w),{
tokens:v,prefillMs:B,decodeMs:Z
}
=await k(M,j,m!==void 0?m+N:void 0,z=>e.postSynthProgress({
index:N+1,total:g.length,phase:"decode",tokens:z
}
));
O+=B,F+=Z,L+=v.length,e.postSynthProgress({
index:N+1,total:g.length,phase:"flow",tokens:v.length
}
);
const ee=m!==void 0?m+N:void 0,{
pcm:H,flowMs:D
}
=await R(v,I,l,ee);
if(e.isCancelled())throw e.fail("CANCELLED","已取消生成。");
A+=D,P+=1,T+=H.length,e.postAudio(H,P,g.length)
}
if(!P)throw e.fail("EMPTY_AUDIO","这段文字没有可读音节。");
const S=performance.now()-_;
return{
elapsedMs:S,samples:T,count:P,tokens:L,prefillMs:O,decodeMs:F,flowMs:A,rtf:S/1e3/(T/s.sampleRate)
}

}
,async dispose(){
await Promise.allSettled([r?.release(),c?.release(),i?.release(),f?.release()]),r=null,c=null,i=null,f=null,h=null,d=null,u=null
}

}

}
function rt(e,t){
return t!=null&&e===t
}
let U=null,Ce=Promise.resolve(),x=null,Le=null,G=null,Q=null,we=!1,ce=!1,V=null;
const Be=self.fetch.bind(self);
function X(e,t){
return Object.assign(new Error(t),{
code:e
}
)
}
function it(e,t,s){
const n=new URL(`./__teyvat-gramophone-model__/${
t
}
/`,e);
return self.fetch=async(o,a)=>{
const r=typeof o=="string"?o:o?.url??o?.href,c=new URL(r,e);
if(!c.href.startsWith(n.href))return Be(o,a);
const i=c.href.slice(n.href.length);
try{
const f=await s.getBlob(i);
return new Response(f,{
headers:{
"Content-Length":String(f.size),"Content-Type":"application/octet-stream"
}

}
)
}
catch{
return new Response(null,{
status:404
}
)
}

}
,n
}
function ct(e){
let t=(e??(Date.now()^Math.floor(Math.random()*4294967295))>>>0)||42;
return()=>(t=Math.imul(1664525,t)+1013904223>>>0,t/4294967296)
}
function ft(e){
let t=null;
return()=>{
if(t!==null){
const a=t;
return t=null,a
}
const s=Math.max(1e-12,e()),n=e(),o=Math.sqrt(-2*Math.log(s));
return t=o*Math.sin(2*Math.PI*n),o*Math.cos(2*Math.PI*n)
}

}
async function Ie(e,t,s,n){
if(!e)return n();
const o=performance.now();
try{
return await n()
}
finally{
const a=performance.now();
e.push({
name:t,backend:s,startEpochMs:performance.timeOrigin+o,endEpochMs:performance.timeOrigin+a,durationMs:a-o
}
)
}

}
function lt(e){
return{
measureInit:(t,s,n)=>Ie(e,t,s,n),get ort(){
return U
}
,fail:X,isCancelled:()=>ce,makeRandom:ct,makeGaussian:ft,postProgress:(t,s)=>postMessage({
type:"progress",stage:t,...s!==void 0?{
ratio:s
}
:{

}

}
),postSynthProgress:t=>postMessage({
type:"synthProgress",...t,jobId:V
}
),postRoleProgress:t=>postMessage({
type:"roleProgress",stage:t
}
),postAudio:(t,s,n)=>postMessage({
type:"audio",pcm:t,count:s,segmentTotal:n,jobId:V
}
,[t.buffer]),readBlob:t=>x.getBlob(t),readFloat32Asset:async t=>new Float32Array(await(await x.getBlob(t)).arrayBuffer()),readInt32Asset:async t=>new Int32Array(await(await x.getBlob(t)).arrayBuffer()),readTextAsset:async t=>(await x.getBlob(t)).text(),releaseAssets:t=>x?.release(t),async lookupFp16Rows(t,s,n,o,a){
if(!a.length)return new Float32Array(0);
const r=o*2,c=new Float32Array(a.length*o),i=new Map;
for(let f=0;
f<a.length;
f+=1){
const d=a[f];
if(d<0||d>=n)throw X("INFERENCE_ERROR",`文本 token 超出词表范围：${
d
}
`);
const h=Math.floor(d/s);
let u=i.get(h);
u||(u=[],i.set(h,u)),u.push({
idx:f,row:d%s
}
)
}
return await Promise.all(Array.from(i.entries(),async([f,d])=>{
const h=await x.getBlob(t[f]);
for(const{
idx:u,row:p
}
of d){
const y=await h.slice(p*r,(p+1)*r).arrayBuffer(),k=new Uint16Array(y),R=u*o;
for(let l=0;
l<o;
l+=1)c[R+l]=Ve(k[l])
}

}
)),c
}
,async createSession(t,s,n,{
gpuBufferLayers:o=0
}
={

}
){
const a={
executionProviders:[n],enableMemPattern:!1
}
;
if(o>0&&n==="webgpu"){
const i={

}
;
for(let f=0;
f<o;
f+=1)i[`present_key_${
f
}
`]="gpu-buffer",i[`present_value_${
f
}
`]="gpu-buffer";
a.preferredOutputLocation=i
}
const r=()=>Ie(e,t,n,async()=>{
const i=[];
try{
if(s?.length){
const f=t.slice(0,t.lastIndexOf("/")+1);
for(const d of s)i.push({
path:d.startsWith(f)?d.slice(f.length):d,data:new Uint8Array(await x.getBuffer(d))
}
);
a.externalData=i
}
return await U.InferenceSession.create(new URL(t,Le).href,a)
}
finally{
for(const{
data:f
}
of i)f.buffer.transfer?.(0)
}

}
),c=Ce.then(r,r);
return Ce=c.catch(()=>{

}
),c
}

}

}
async function dt(){
Q&&(await Q.dispose().catch(()=>{

}
),Q=null),x=null,G=null
}
async function bt(e){
const t=performance.now();
await dt();
const s=new URL("./runtime/",e.pageUrl).href;
U||(U=await import("./ort.webgpu.bundle.min-BNePdEm9.js"),U.env.wasm.numThreads=1,U.env.wasm.proxy=!1,U.env.wasm.wasmPaths={
mjs:new URL("ort-wasm-simd-threaded.asyncify.js",s).href,wasm:new URL("ort-wasm-simd-threaded.asyncify.wasm",s).href
}
);
let n;
!e.restoreOnly&&e.modelBaseUrl?n=await He(e.modelBaseUrl,e.pageUrl,p=>postMessage({
type:"progress",stage:"下载并校验模型分片",ratio:p
}
),e.expectedModelId||null,Be):n={
...await Ke(e.pageUrl,e.modelId,y=>postMessage({
type:"progress",stage:"检查本地模型缓存",ratio:y
}
),{
verifyWeightsOnRead:!0
}
),cached:!0
}
;
const o=performance.now()-t,a=ye(n.modelId);
x=n.store,Le=it(e.pageUrl,a.id,x),postMessage({
type:"progress",stage:`加载 ${
a.label
}
 词表与默认角色特征`
}
);
const r=e.measureInit?[]:null,c=lt(r),i=at(c,a);
Q=i;
const{
defaultRole:f
}
=await i.loadAssets();
postMessage({
type:"progress",stage:`启动 ${
a.label
}
 推理引擎并试音`
}
);
let d=null,h=null;
if(!e.forceWasm)try{
h=await navigator.gpu?.requestAdapter()
}
catch(p){
d=p.message
}
if(h)try{
U.env.webgpu&&(U.env.webgpu.adapter=h),await i.startBackend("webgpu"),G="webgpu"
}
catch(p){
if(p?.code==="SHA_MISMATCH"||p?.code==="PACK_NOT_FOUND")throw p;
d=p?.message??String(p)
}
G||(!h&&!e.forceWasm&&(d??="浏览器未提供 WebGPU 适配器"),await i.startBackend("wasm"),G="wasm");
const u=performance.now()-t;
postMessage({
type:"ready",modelId:a.id,engine:a.manifest.engine,label:a.label,backend:G,fallback:d,cached:n.cached,initMs:u,verifiedMs:o,...r&&{
initPhases:r
}
,defaultRole:f,adapter:h?{
vendor:h.info?.vendor??"",architecture:h.info?.architecture??""
}
:null
}
)
}
async function ht({
text:e,speed:t,role:s,seed:n,instruct:o="",jobId:a
}
){
ce=!1;
const r=Je(e);
if(!be(r))throw X("EMPTY_AUDIO","这段文字没有可读内容，请换一句台词。");
const c=G==="webgpu"?Se(r,30,24):Se(r,200);
if(!c.length)throw X("EMPTY_AUDIO","这段文字没有可读内容。");
const i=await Q.synthesize({
text:e,speed:t,role:s,seed:n,segments:c,instruct:o
}
);
if(ce)throw X("CANCELLED","已取消生成。");
postMessage({
type:"done",...i,jobId:a
}
)
}
self.onmessage=async({
data:e
}
)=>{
if(e.type==="cancel"){
rt(e.jobId,V)&&(ce=!0);
return
}
if(we){
postMessage({
type:"error",code:"WORKER_BUSY",detail:"上一个任务尚未结束，请稍后重试。",...e.jobId!==void 0?{
jobId:e.jobId
}
:{

}

}
);
return
}
we=!0,V=e.jobId??null,ce=!1;
try{
if(e.type==="init")await bt(e);
else if(e.type==="synthesize"){
if(!Q||!G)throw X("INFERENCE_ERROR","模型尚未就绪，请重新加载后再试。");
await ht(e)
}

}
catch(t){
const s=V!==null?{
jobId:V
}
:{

}
;
if(t?.code==="CANCELLED")postMessage({
type:"cancelled",...s
}
);
else{
const n=String(t?.message??t),o=t?.code??(/out of memory|allocation failed|oom/i.test(n)?"OUT_OF_MEMORY":"INFERENCE_ERROR");
postMessage({
type:"error",code:o,detail:n,...s
}
)
}

}
finally{
we=!1,V=null
}

}
;


