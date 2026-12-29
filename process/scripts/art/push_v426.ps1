$ErrorActionPreference = 'Continue'
$stg   = "D:\galagame\_stage_v426"
$hold  = "D:\galagame\_stage_v426_hold"
$token = (Get-Content -LiteralPath "D:\galagame\_art\.gh_token" -Raw).Trim()
$b64   = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes("x-access-token:$token"))
$remote = "https://github.com/ii45i454i88/tsukikage-enmusubi-v4.2.6.git"

function Log($m) { $ts = (Get-Date).ToString('HH:mm:ss'); "[$ts] $m" | Tee-Object -FilePath "D:\galagame\_art\push_v426_progress.log" -Append }

function Push-Retry([string]$stage) {
    for ($try = 1; $try -le 4; $try++) {
        Log "== $stage 第 $try 次推送 =="
        & git -C $stg -c "http.extraHeader=Authorization: Basic $b64" -c "http.postBuffer=209715200" -c "http.version=HTTP/1.1" push -u origin main 2>&1 |
            ForEach-Object { Log "  $_" }
        if ($LASTEXITCODE -eq 0) { Log "== $stage 推送成功 ==" ; return $true }
        Log "== $stage 失败（exit=$LASTEXITCODE），10 秒后重试 =="
        Start-Sleep -Seconds 10
    }
    return $false
}

# 清空重建仓库，分批提交
if (Test-Path $hold) { Remove-Item -LiteralPath $hold -Recurse -Force }
New-Item -ItemType Directory -Path $hold -Force | Out-Null
foreach ($f in @("月影缘结-V4.2.6-arm64.apk","月影缘结-V4.2.6-armv7.apk","月影缘结-V4.2.6-Web.zip","月影缘结-V4.2.6-Windows.7z")) {
    Move-Item -LiteralPath (Join-Path $stg $f) -Destination (Join-Path $hold $f) -Force
}
Remove-Item -LiteralPath (Join-Path $stg ".git") -Recurse -Force
& git -C $stg init -b main | Out-Null
& git -C $stg config core.autocrlf false
& git -C $stg config user.name "ii45i454i88"
& git -C $stg config user.email "ii45i454i88@users.noreply.github.com"
& git -C $stg config core.quotepath false
& git -C $stg remote add origin $remote

# 批次 1：文档 + 网页版目录（约 96MB）
& git -C $stg add -A
& git -C $stg commit -m "发布说明、校验值与网页版部署目录" | Out-Null
if (-not (Push-Retry "批次1 文档+网页版")) { Log "批次1 最终失败，终止"; exit 1 }

# 后续批次：逐个上传安装包
$batches = @(
    @{ file = "月影缘结-V4.2.6-arm64.apk";   msg = "Android arm64 安装包" },
    @{ file = "月影缘结-V4.2.6-armv7.apk";   msg = "Android armv7 安装包" },
    @{ file = "月影缘结-V4.2.6-Web.zip";     msg = "WebGL 网页版整包" },
    @{ file = "月影缘结-V4.2.6-Windows.7z";  msg = "Windows 版压缩包" }
)
$i = 1
foreach ($b in $batches) {
    $i++
    Copy-Item -LiteralPath (Join-Path $hold $b.file) -Destination (Join-Path $stg $b.file) -Force
    & git -C $stg add -A
    & git -C $stg commit -m $b.msg | Out-Null
    if (-not (Push-Retry ("批次$i " + $b.file))) { Log "批次$i 最终失败，终止"; exit 1 }
}
Log "全部推送完成"