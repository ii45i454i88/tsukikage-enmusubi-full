# V4.3.1 Windows 实机：qwen-realtime（WebSocket 实时）链路验证
$art = "D:\galagame\_art"
$exe = "D:\galagame\Build_Win_431\月影缘结.exe"
$cache = Join-Path $env:USERPROFILE "AppData\LocalLow\Tsukikage Studio\月影缘结\EdgeVoiceCache"
Get-Process python -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*EdgeRuntime*" -or $_.Path -like "*EdgeVoice*" } | ForEach-Object { try { Stop-Process -Id $_.Id -Force } catch { } }
$m1 = Start-Process -FilePath "python" -ArgumentList "$art\mock_providers.py", "8792" -PassThru -WindowStyle Hidden
$m2 = Start-Process -FilePath "D:\galagame\VoiceTool\EdgeRuntime\python\python.exe" -ArgumentList "$art\mock_qwen_ws.py", "8793" -PassThru -WindowStyle Hidden
Start-Sleep -Seconds 3
$log = Join-Path $art "win431_run_qwenrt2.log"
if (Test-Path $log) { Remove-Item $log -Force }
$t0 = Get-Date
$argList = @("-autostart", "-ttsengine=cloud", "-cloudprovider=qwen-realtime", "-cloudbase=http://127.0.0.1:8793", "-cloudkey=<REDACTED> "-cloudmodel=qwen-audio-3.1-realtime-flash", "-cloudformat=wav", "-windowed", "-logFile", $log)
$p = Start-Process -FilePath $exe -ArgumentList $argList -PassThru
Start-Sleep -Seconds 130
try { & taskkill /PID $p.Id /T /F 2>$null | Out-Null } catch { }
Start-Sleep -Seconds 2
"==== qwenrt2 [Voice] lines ===="
if (Test-Path $log) { Select-String -Path $log -Pattern "\[Voice\]|\[Flow\]" | Select-Object -Last 14 | ForEach-Object { $_.Line } } else { "no log" }
"cache new c_*.wav count: " + ((Get-ChildItem $cache -Filter "c_*.wav" -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -gt $t0 } | Measure-Object).Count)
Get-ChildItem $cache -Filter "c_*.wav" -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -gt $t0 } | Select-Object -First 3 Name, Length, LastWriteTime | Format-Table -AutoSize | Out-String -Width 200
try { & taskkill /PID $m1.Id /T /F 2>$null | Out-Null } catch { }
try { & taskkill /PID $m2.Id /T /F 2>$null | Out-Null } catch { }
"---- mock_qwen_ws.log (tail) ----"
if (Test-Path "$art\mock_qwen_ws.log") { Get-Content "$art\mock_qwen_ws.log" -Tail 4 | Out-String -Width 400 }
if (Test-Path "$art\mock_providers.log") { Get-Content "$art\mock_providers.log" -Tail 4 | Out-String -Width 400 }
"DONE"