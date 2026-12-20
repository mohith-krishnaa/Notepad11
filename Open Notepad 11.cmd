@echo off
rem Opens the native Notepad 11 app (Notepad11.exe) if present, otherwise the web version.
if exist "%~dp0Notepad11.exe" (
    start "" "%~dp0Notepad11.exe" %*
) else (
    start "" "%~dp0index.html"
)
