# V4.3.1 Windows 实机：用本地 mock 验证游戏 → 本地运行时 → 云端 API（qwen-realtime / qwen-tts）
$art = "D:\galagame\_art"
$exe = "D:\galagame\Build_Win_431\月影缘结.exe"
$cache = Join-Path $env:USERPROFILE "AppData\LocalLow\Tsukikage Studio\月影缘结\EdgeVoiceCache"
# 清理上一轮可能残留的 EdgeVoice 运行时 python 进程
Get-Process python -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*EdgeRuntime*" -or $_.Path -like "*EdgeVoice*" } | ForEach-Object { try { Stop-Process -Id $_.Id -Force } catch { } }
$m1 = Start-Process -FilePath "python" -ArgumentList "$art\mock_providers.py", "8792" -PassThru -WindowStyle Hidden
$m2 = Start-Process -FilePath "D:\galagame\VoiceTool\EdgeRuntime\python\python.exe" -ArgumentList "$art\mock_qwen_ws.py", "8793" -PassThru -WindowStyle Hidden
Start-Sleep -Seconds 3
"mocks started pid=" + $m1.Id + "/" + $m2.Id + " listening8792=" + (-not $m1.HasExited) + " listening8793=" + (-not $m2.HasExited)
$runs = @(
  @{ name = "qwenrt"; wait = 150; args = @("-autostart", "-ttsengine=cloud", "-cloudprovider=qwen-realtime", "-cloudbase=http://127.0.0.1:8793", "-cloudkey=<REDACTED> "-cloudmodel=qwen-audio-3.1-realtime-flash", "-cloudformat=wav", "-windowed") },
  @{ name = "qwentts"; wait = 150; args = @("-autostart", "-ttsengine=cloud", "-cloudprovider=qwen-tts", "-cloudbase=http://127.0.0.1:8792/qwen", "-cloudkey=<REDACTED> "-cloudmodel=qwen3-tts-flash", "-windowed") }
)
foreach ($r in $runs) {
  $log = Join-Path $art ("win431_run_" + $r.name + ".log")
  if (Test-Path $log) { Remove-Item $log -Force }
  $t0 = Get-Date
  $argList = $r.args + @("-logFile", $log)
  $p = Start-Process -FilePath $exe -ArgumentList $argList -PassThru
  Start-Sleep -Seconds $r.wait
  try { & taskkill /PID $p.Id /T /F 2>$null | Out-Null } catch { }
  Start-Sleep -Seconds 2
  "==== " + $r.name + " ===="
  if (Test-Path $log) {
    Select-String -Path $log -Pattern "\[Voice\]" | Select-Object -Last 14 | ForEach-Object { $_.Line }
  } else { "no log" }
  "cache new files:"
  Get-ChildItem $cache -Filter "c_*.wav" -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -gt $t0 } | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize | Out-String -Width 200
}
try { & taskkill /PID $m1.Id /T /F 2>$null | Out-Null } catch { }
try { & taskkill /PID $m2.Id /T /F 2>$null | Out-Null } catch { }
"---- mock_providers.log ----"
if (Test-Path "$art\mock_providers.log") { Get-Content "$art\mock_providers.log" -Tail 4 | Out-String -Width 400 }
"---- mock_qwen_ws.log ----"
if (Test-Path "$art\mock_qwen_ws.log") { Get-Content "$art\mock_qwen_ws.log" -Tail 4 | Out-String -Width 400 }
"DONE"