@echo off
chcp 65001 >nul
title html update
python -X utf8 "%~dp0내부\html최신화.py"
pause
