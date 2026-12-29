@echo off
chcp 65001 >nul
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0一键更新网页版.ps1" %*
if errorlevel 1 pause