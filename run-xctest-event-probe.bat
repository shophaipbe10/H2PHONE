@echo off
setlocal
pushd "%~dp0"
if not exist "%LOCALAPPDATA%\H2iOS\venv\Scripts\python.exe" (
  echo Missing H2iOS Python environment.
  popd
  pause
  exit /b 1
)
echo Opening XCTest Event Probe. Select one iPhone and click Connect.
echo Requires BOTH signed app and runner installed, Trust and Developer Mode.
"%LOCALAPPDATA%\H2iOS\venv\Scripts\python.exe" "%~dp0xctest-event-probe\probe_gui.py" %*
set "H2_PROBE_EXIT=%ERRORLEVEL%"
popd
if not "%H2_PROBE_EXIT%"=="0" pause
exit /b %H2_PROBE_EXIT%
