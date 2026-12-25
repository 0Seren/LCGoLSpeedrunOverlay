@echo off
rem Runs build.ps1 and keeps the window open. The execution policy is relaxed for this one run only,
rem because an unsigned script is otherwise refused.
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (echo. & echo BUILD FAILED, see above.) else (echo. & echo BUILD SUCCEEDED.)
pause
