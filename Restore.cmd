@echo off
setlocal
call "%~dp0Run.cmd" restore %*
set "code=%errorlevel%"
pause
exit /b %code%
