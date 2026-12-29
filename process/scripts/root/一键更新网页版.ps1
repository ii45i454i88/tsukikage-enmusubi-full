# ============================================================
#  《月影缘结》网页版 —— 一键更新到花生壳 Drop（原链接不变）
#  用法：
#    1) 重新构建 WebGL 后，把产物放到 $SourceDir（默认 D:\galagame\WebPkg_426br）
#       目录里需有：index.html、Build\、TemplateData\
#    2) 双击「一键更新网页版.bat」或运行本脚本即可
#  只更新静态文件（不改 Unity 工程）时：直接改 $SourceDir 里的 index.html / style.css 再运行
#  前提：本机已登录/认领贝锐账号（hsk-cli auth status 里 authenticated=true）
# ============================================================
param(
    [string]$SourceDir = "D:\galagame\WebPkg_426br",
    [string]$ResourceId = "1797601169186169576",
    [string]$PublicUrl = "https://gicp.fun/s/r3z8t5"
)

$ErrorActionPreference = "Stop"
$PubDir = "D:\galagame\WebPkg_426br_pub"   # 干净发布目录（不含 bat / ps1 / 说明）
$ZipPath = "D:\galagame\_art\WebPkg_426br_update.zip"

Write-Host "[1/4] 校验源目录: $SourceDir"
if (-not (Test-Path (Join-Path $SourceDir "index.html"))) { throw "找不到 index.html：$SourceDir\index.html" }
if (-not (Test-Path (Join-Path $SourceDir "Build"))) { throw "找不到 Build 目录：$SourceDir\Build" }
if (-not (Test-Path (Join-Path $SourceDir "TemplateData"))) { throw "找不到 TemplateData 目录：$SourceDir\TemplateData" }

Write-Host "[2/4] 生成干净发布目录: $PubDir"
if (Test-Path $PubDir) { Remove-Item -LiteralPath $PubDir -Recurse -Force }
New-Item -ItemType Directory -Path $PubDir -Force | Out-Null
Copy-Item (Join-Path $SourceDir "index.html") $PubDir
Copy-Item (Join-Path $SourceDir "Build") $PubDir -Recurse
Copy-Item (Join-Path $SourceDir "TemplateData") $PubDir -Recurse
$totalMB = [math]::Round(((Get-ChildItem $PubDir -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 2)
Write-Host "      发布包大小: $totalMB MB"

Write-Host "[3/4] 打包 zip（根目录含 index.html）: $ZipPath"
New-Item -ItemType Directory -Path (Split-Path $ZipPath) -Force | Out-Null
Remove-Item -LiteralPath $ZipPath -ErrorAction SilentlyContinue
$sevenZip = "C:\Users\姚刚\AppData\Local\Microsoft\WindowsApps\7z.exe"
if (Test-Path $sevenZip) {
    & $sevenZip a -tzip -mx1 $ZipPath "$PubDir\*" | Out-Null
} else {
    Compress-Archive -Path "$PubDir\*" -DestinationPath $ZipPath -CompressionLevel Fastest -Force
}
$zipMB = [math]::Round((Get-Item $ZipPath).Length / 1MB, 2)
Write-Host "      zip 大小: $zipMB MB"

Write-Host "[4/4] 上传并覆盖线上资源 (resource-id=$ResourceId) ..."
$cliJs = Join-Path $env:APPDATA "npm\node_modules\@aweray\hsk-cli\bin\hsk-cli.js"
$nodeExe = "D:\Program Files\notejs\node.exe"
if (-not (Test-Path $nodeExe)) { $nodeExe = "node" }
if (-not (Test-Path $cliJs)) { throw "找不到 hsk-cli：$cliJs（请先执行 npm install -g @aweray/hsk-cli）" }

$raw = & $nodeExe $cliJs file-hosting update $ZipPath --resource-id $ResourceId --yes --format json 2>&1 | Out-String
Write-Host $raw

if ($raw -match '"success"\s*:\s*true') {
    Write-Host ""
    Write-Host "==== 更新完成 ===="
    Write-Host "线上地址（不变）: $PublicUrl"
    Write-Host "提示: 浏览器若看到旧画面，按 Ctrl+F5 强制刷新；微信内打开可右上角「刷新」。"
} else {
    Write-Host ""
    Write-Host "==== 更新未成功 ===="
    Write-Host "常见原因：① 尚未登录/认领贝锐账号（执行 hsk-cli auth status 查看 authenticated 是否为 true）；"
    Write-Host "          ② 资源 ID 或网络异常。"
    exit 1
}