# 依次用调试参数启动 V4.3.1 Windows 版，截取「云端 API 语音 · 多服务商」面板（各服务商预设）后关闭
$exe = "D:\galagame\Build_Win_431\月影缘结.exe"
$art = "D:\galagame\_art"
$runs = @(
  @{ name = "openai"; args = @("-uipanel=cloud") },
  @{ name = "azure"; args = @("-uipanel=cloud", "-cloudprovider=azure") },
  @{ name = "qwentts"; args = @("-uipanel=cloud", "-cloudprovider=qwen-tts") },
  @{ name = "volcengine"; args = @("-uipanel=cloud", "-cloudprovider=volcengine", "-cloudappid=1234567890") },
  @{ name = "qwenrealtime"; args = @("-uipanel=cloud", "-cloudprovider=qwen-realtime") }
)
foreach ($r in $runs) {
  $png = Join-Path $art ("v431_win_panel_" + $r.name + ".png")
  $log = Join-Path $art ("win431_shot_" + $r.name + ".log")
  if (Test-Path $png) { Remove-Item $png -Force }
  if (Test-Path $log) { Remove-Item $log -Force }
  $argList = @("-windowed", "-shot=$png", "-shotdelay=5", "-logFile", $log) + $r.args
  $p = Start-Process -FilePath $exe -ArgumentList $argList -PassThru
  $t0 = Get-Date
  while (-not (Test-Path $png) -and ((Get-Date) - $t0).TotalSeconds -lt 180) { Start-Sleep -Milliseconds 500 }
  Start-Sleep -Seconds 2
  if (Test-Path $png) {
    "OK " + $r.name + " png=" + (Get-Item $png).Length + " wait=" + [int]((Get-Date) - $t0).TotalSeconds + "s"
  } else {
    "TIMEOUT " + $r.name
    if (Test-Path $log) { Get-Content $log -Tail 15 | Out-String -Width 220 }
  }
  try { & taskkill /PID $p.Id /T /F 2>$null | Out-Null } catch { }
  Start-Sleep -Seconds 2
}
"DONE"