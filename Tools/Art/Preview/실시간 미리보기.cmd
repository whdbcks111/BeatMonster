@echo off
setlocal
pushd "%~dp0"
where py.exe >nul 2>nul
if errorlevel 1 goto local
py -3 -B -u -X utf8 serve.py --open
if not errorlevel 1 goto end
:local
start "" "index.html"
:end
popd
endlocal
