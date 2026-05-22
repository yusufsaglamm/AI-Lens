@echo off
setlocal
set SCRIPT_DIR=%~dp0
set SRC_DIR=%SCRIPT_DIR%src\main\java
set OUT_DIR=%SCRIPT_DIR%out

if not exist "%OUT_DIR%" mkdir "%OUT_DIR%"

dir /S /B "%SRC_DIR%\*.java" > "%OUT_DIR%\sources.txt"
javac -encoding UTF-8 -d "%OUT_DIR%" @"%OUT_DIR%\sources.txt"
if errorlevel 1 (
    echo Derleme basarisiz.
    exit /b 1
)

echo Derleme tamamlandi. ^"out^" dizinine cikti.
echo Calistirmak icin: run.bat
