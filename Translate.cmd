@echo off
setlocal
set "MSRU_OPEN_EDITOR=1"
call "%~dp0Run.cmd" editor %*
set "code=%errorlevel%"
pause
exit /b %code%
