# 月影缘结 Ver 4.3.1 网页版 —— 本地静态服务器（无需联网、无需安装）
# 用法：双击同目录的「启动网页版.bat」
param([switch]$NoBrowser)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$mime = @{
  '.html' = 'text/html; charset=utf-8'
  '.htm'  = 'text/html; charset=utf-8'
  '.js'   = 'application/javascript; charset=utf-8'
  '.wasm' = 'application/wasm'
  '.data' = 'application/octet-stream'
  '.css'  = 'text/css; charset=utf-8'
  '.json' = 'application/json; charset=utf-8'
  '.png'  = 'image/png'
  '.jpg'  = 'image/jpeg'
  '.jpeg' = 'image/jpeg'
  '.gif'  = 'image/gif'
  '.ico'  = 'image/x-icon'
  '.svg'  = 'image/svg+xml'
  '.txt'  = 'text/plain; charset=utf-8'
  '.bin'  = 'application/octet-stream'
  '.mjs'  = 'application/javascript; charset=utf-8'
  '.unityweb' = 'application/octet-stream'
}

$listener = $null
$port = 0
foreach ($p in 8080, 8081, 8082, 8090, 8123) {
  try {
    $l = New-Object System.Net.HttpListener
    $l.Prefixes.Add("http://localhost:$p/")
    $l.Start()
    $listener = $l
    $port = $p
    break
  } catch { }
}
if (-not $listener) {
  Write-Host '端口 8080-8123 都被占用，无法启动本地服务器。请关闭占用端口的程序后重试。'
  Read-Host '按回车键退出'
  exit 1
}

Write-Host '=============================================================='
Write-Host " 月影缘结 Ver 4.3.1 网页版 · 本地服务器已启动"
Write-Host " 地址：http://localhost:$port/index.html"
Write-Host ' 浏览器会自动打开游戏；若未自动打开，请手动复制上面的地址。'
Write-Host ' 请保持本窗口开启；关闭本窗口即停止服务。'
Write-Host '=============================================================='
if (-not $NoBrowser) { try { Start-Process "http://localhost:$port/index.html" } catch { } }

$rootFull = [System.IO.Path]::GetFullPath($root).TrimEnd('\') + '\'
try {
  while ($listener.IsListening) {
    $ctx = $listener.GetContext()
    $req = $ctx.Request
    $res = $ctx.Response
    $fs = $null
    try {
      $rel = [System.Uri]::UnescapeDataString($req.Url.AbsolutePath).TrimStart('/')
      if ([string]::IsNullOrEmpty($rel)) { $rel = 'index.html' }
      $path = [System.IO.Path]::GetFullPath((Join-Path $root ($rel -replace '/', '\')))
      if (-not $path.StartsWith($rootFull, [System.StringComparison]::OrdinalIgnoreCase)) {
        $res.StatusCode = 403
        $res.Close()
        continue
      }
      if (Test-Path -LiteralPath $path -PathType Leaf) {
        $ext = [System.IO.Path]::GetExtension($path).ToLowerInvariant()
        $ct = $mime[$ext]
        if (-not $ct) { $ct = 'application/octet-stream' }
        $res.ContentType = $ct
        $res.AddHeader('Accept-Ranges', 'bytes')
        $res.AddHeader('Cache-Control', 'no-cache')
        $fs = [System.IO.File]::OpenRead($path)
        $len = $fs.Length
        $start = [long]0
        $end = $len - 1
        $range = $req.Headers['Range']
        if ($range -and ($range -match 'bytes=(\d*)-(\d*)')) {
          $a = $Matches[1]
          $b = $Matches[2]
          if ($a -ne '') { $start = [long]$a }
          if ($b -ne '') { $end = [long]$b }
          if ($b -eq '' -and $a -eq '') { $start = 0; $end = $len - 1 }
          if ($end -ge $len) { $end = $len - 1 }
          if ($start -gt $end -or $start -ge $len) {
            $res.StatusCode = 416
            $res.Close()
            continue
          }
          $res.StatusCode = 206
          $res.AddHeader('Content-Range', "bytes $start-$end/$len")
        }
        $count = $end - $start + 1
        $res.ContentLength64 = $count
        if ($req.HttpMethod -ne 'HEAD') {
          $fs.Seek($start, 'Begin') | Out-Null
          $buf = New-Object byte[] 131072
          $left = $count
          while ($left -gt 0) {
            $want = [int][Math]::Min($buf.Length, $left)
            $n = $fs.Read($buf, 0, $want)
            if ($n -le 0) { break }
            $res.OutputStream.Write($buf, 0, $n)
            $left -= $n
          }
        }
      } else {
        $res.StatusCode = 404
        $msg = [System.Text.Encoding]::UTF8.GetBytes('404 Not Found')
        $res.ContentLength64 = $msg.Length
        $res.OutputStream.Write($msg, 0, $msg.Length)
      }
      $res.OutputStream.Close()
    } catch {
      try { $res.Abort() } catch { }
    } finally {
      if ($fs) { try { $fs.Close() } catch { } }
    }
  }
} finally {
  try { $listener.Stop(); $listener.Close() } catch { }
}