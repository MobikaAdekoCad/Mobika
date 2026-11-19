@echo off
setlocal

set "SOURCE=C:\MATS"
set "DEST=C:\MATS_COANTE"
set "TAG=COANTE"

if not exist "%DEST%" mkdir "%DEST%"

echo Searching materials with searchTags = "%TAG%"
echo.

for /d %%D in ("%SOURCE%\*.mat") do (
    powershell -NoProfile -Command ^
    "$folder='%%~fD';" ^
    "$name=[System.IO.Path]::GetFileNameWithoutExtension($folder);" ^
    "$json=Join-Path $folder ($name + '_info.json');" ^
    "if(Test-Path $json) {" ^
    "  try {" ^
    "    $data=Get-Content $json -Raw | ConvertFrom-Json;" ^
    "    $tags=@($data.searchTags);" ^
    "    if($tags -contains '%TAG%') { exit 10 }" ^
    "  } catch {}" ^
    "}" ^
    "exit 0"

    if errorlevel 10 (
        echo Moving: %%~nxD

        if exist "%DEST%\%%~nxD" (
            echo WARNING: Destination already exists. Skipped.
        ) else (
            move "%%~fD" "%DEST%\" >nul
        )
    )
)

echo.
echo Finished.
pause