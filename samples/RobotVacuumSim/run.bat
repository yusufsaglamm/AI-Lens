@echo off
setlocal
set SCRIPT_DIR=%~dp0
set OUT_DIR=%SCRIPT_DIR%out

if not exist "%OUT_DIR%\com\ailens\robotvac\Main.class" (
    call "%SCRIPT_DIR%build.bat"
    if errorlevel 1 exit /b 1
)

java -Dfile.encoding=UTF-8 -cp "%OUT_DIR%" com.ailens.robotvac.Main
