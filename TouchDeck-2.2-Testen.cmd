@echo off
cd /d "%~dp0"
if not exist "%~dp0QA" mkdir "%~dp0QA"
start "" /wait "%~dp0TouchDeck-Tester-2.2.exe" --self-test "%~dp0QA"
type "%~dp0QA\tests-21.txt"
type "%~dp0QA\test-results.txt"
pause
