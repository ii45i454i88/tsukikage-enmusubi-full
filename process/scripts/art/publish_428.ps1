# 组装《月影缘结》V4.2.8 网页版发布包（在 WebGL 构建完成后执行）
$ErrorActionPreference = 'Stop'
$build = "D:\galagame\Build_WebGL_428"
$pkg   = "D:\galagame\WebPkg_428"
$tpl   = "D:\galagame\WebTpl"
$tts   = "D:\galagame\WebTTS\dist"
$out   = "D:\unity\月影缘结-V4.2.8"

if (-not (Test-Path "$build\Build\Build_WebGL_428.loader.js")) { throw "构建输出不完整：$build" }
if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
New-Item -ItemType Directory -Force -Path "$pkg\Build", "$pkg\TemplateData", "$pkg\tts" | Out-Null

# 0) 语音脚本以 src 为最新源同步进 dist
Copy-Item "D:\galagame\WebTTS\src\tts-main.js" "$tts\tts-main.js" -Force
Copy-Item "D:\galagame\WebTTS\src\tts-ui.css" "$tts\tts-ui.css" -Force
Copy-Item "D:\galagame\WebTTS\src\cosyvoice3.worker.js" "$tts\cosyvoice3.worker.js" -Force

# 1) Unity 构建产物
Copy-Item "$build\Build\Build_WebGL_428.*" "$pkg\Build\" -Force
Copy-Item "$build\TemplateData\*" "$pkg\TemplateData\" -Force -Recurse
Copy-Item "D:\galagame\WebPkg_426br_pub\TemplateData\*" "$pkg\TemplateData\" -Force
Copy-Item "$tpl\style.css" "$pkg\TemplateData\style.css" -Force
# 2) 自定义 index.html（含存档桥 + 语音按钮/脚本）
Copy-Item "$tpl\index.html" "$pkg\index.html" -Force
# 3) 语音引擎（tts-main.js / cosyvoice3.worker.js / ort 运行时 / 声线特征）
Copy-Item "$tts\*" "$pkg\tts\" -Recurse -Force
# 4) 启动脚本与说明
Copy-Item "$tpl\pkg_extra\serve.ps1", "$tpl\pkg_extra\启动网页版.bat", "$tpl\pkg_extra\使用说明.txt" "$pkg\" -Force

# 5) 清理模板可能残留的多余文件
Get-ChildItem $pkg -Recurse -Include *.br, *.gz, *.map -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue

# 6) 输出到 D:\unity
New-Item -ItemType Directory -Force -Path $out | Out-Null
$gh = Join-Path $out "GitHubPages"
if (Test-Path $gh) { Remove-Item $gh -Recurse -Force }
Copy-Item $pkg $gh -Recurse -Force

$zip = Join-Path $out "月影缘结-V4.2.8-Web.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($pkg, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
# 7) 统计
$files = Get-ChildItem $pkg -Recurse -File
"pkg files: $($files.Count), total MB: {0:N2}" -f (($files | Measure-Object Length -Sum).Sum / 1MB)
"zip MB: {0:N2}" -f ((Get-Item $zip).Length / 1MB)