@echo off
chcp 65001 >nul
start "" /min python -X utf8 "%~dp0내부\도감서버.py"
timeout /t 2 >nul
start "" http://localhost:7788/
