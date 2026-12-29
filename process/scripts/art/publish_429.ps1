# 组装《月影缘结》V4.2.9 网页版发布包（在 WebGL 构建完成后执行）
$ErrorActionPreference = 'Stop'
$build = "D:\galagame\Build_WebGL_429"
$pkg   = "D:\galagame\WebPkg_429"
$tpl   = "D:\galagame\WebTpl"
$src   = "D:\galagame\WebTTS\src"
$edge  = "D:\galagame\WebTTS\edge"
$out   = "D:\unity\月影缘结-V4.2.9"

if (-not (Test-Path "$build\Build\Build_WebGL_429.loader.js")) { throw "构建输出不完整：$build" }
if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
New-Item -ItemType Directory -Force -Path "$pkg\Build", "$pkg\TemplateData", "$pkg\tts\edge" | Out-Null

# 1) Unity 构建产物
Copy-Item "$build\Build\Build_WebGL_429.*" "$pkg\Build\" -Force
Copy-Item "$build\TemplateData\*" "$pkg\TemplateData\" -Force -Recurse
Copy-Item "D:\galagame\WebPkg_426br_pub\TemplateData\*" "$pkg\TemplateData\" -Force
Copy-Item "$tpl\style.css" "$pkg\TemplateData\style.css" -Force
# 2) 自定义 index.html（含存档桥 + 语音按钮/脚本）
Copy-Item "$tpl\index.html" "$pkg\index.html" -Force
# 3) V4.2.9 语音：页内 edge-tts 客户端 + 全部 309 条声线清单（不再需要 CosyVoice3 的 ort 运行时与 1.1GB 模型）
Copy-Item "$src\tts-main.js" "$pkg\tts\tts-main.js" -Force
Copy-Item "$src\tts-ui.css" "$pkg\tts\tts-ui.css" -Force
Copy-Item "$edge\edge-tts.esm.min.js" "$pkg\tts\edge\edge-tts.esm.min.js" -Force
Copy-Item "$edge\edge_voices.json" "$pkg\tts\edge_voices.json" -Force
Copy-Item "$edge\edge-tts.LICENSE" "$pkg\tts\edge\edge-tts.LICENSE" -Force
# 4) 启动脚本与说明
Copy-Item "$tpl\pkg_extra\serve.ps1", "$tpl\pkg_extra\启动网页版.bat", "$tpl\pkg_extra\使用说明.txt" "$pkg\" -Force

# 5) 清理模板可能残留的多余文件
Get-ChildItem $pkg -Recurse -Include *.br, *.gz, *.map -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue

# 6) 输出到 D:\unity
New-Item -ItemType Directory -Force -Path $out | Out-Null
$gh = Join-Path $out "GitHubPages"
if (Test-Path $gh) { Remove-Item $gh -Recurse -Force }
Copy-Item $pkg $gh -Recurse -Force

$zip = Join-Path $out "月影缘结-V4.2.9-Web.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($pkg, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
# 7) 统计
$files = Get-ChildItem $pkg -Recurse -File
"pkg files: $($files.Count), total MB: {0:N2}" -f (($files | Measure-Object Length -Sum).Sum / 1MB)
"zip MB: {0:N2}" -f ((Get-Item $zip).Length / 1MB)