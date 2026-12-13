@echo off
setlocal enabledelayedexpansion

:: ============================================================================
:: Collate all Unity C# (.cs) scripts into a single document
:: Place this .bat file in your Unity project root (the folder containing Assets)
:: ============================================================================

set "TARGET_DIR=Assets"
set "OUTPUT_FILE=All_Unity_Scripts.txt"

if not exist "%TARGET_DIR%" (
    echo [ERROR] Could not find "%TARGET_DIR%" in "%CD%".
    echo Place this batch file in your Unity project root folder and try again.
    pause
    exit /b 1
)

:: Start fresh by clearing any previous output file
if exist "%OUTPUT_FILE%" del /f /q "%OUTPUT_FILE%"

set /a COUNT=0

echo Scanning "%TARGET_DIR%" for .cs files...

for /r "%TARGET_DIR%" %%F in (*.cs) do (
    set "FULL_PATH=%%F"
    set "REL_PATH=!FULL_PATH:%CD%\=!"

    set /a COUNT+=1
    echo Adding [!COUNT!]: !REL_PATH!

    >> "%OUTPUT_FILE%" echo ================================================================================
    >> "%OUTPUT_FILE%" echo FILE: !REL_PATH!
    >> "%OUTPUT_FILE%" echo ================================================================================
    >> "%OUTPUT_FILE%" echo.
    >> "%OUTPUT_FILE%" type "%%F"
    >> "%OUTPUT_FILE%" echo.
    >> "%OUTPUT_FILE%" echo.
)

echo.
echo Done! Collated %COUNT% script(s) into "%OUTPUT_FILE%".
pause