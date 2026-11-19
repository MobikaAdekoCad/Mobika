@echo off
setlocal

set "SOURCE=C:\MATS"
set "TAG=COANTE"

echo Previewing materials with searchTags containing "%TAG%"
echo Source: %SOURCE%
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
        echo MATCH: %%~nxD
    )
)

echo.
echo Preview finished. No files were moved.
pause