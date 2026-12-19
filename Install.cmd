@echo off
setlocal
call "%~dp0Run.cmd" install %*
set "code=%errorlevel%"
pause
exit /b %code%
