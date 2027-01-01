@echo off
title TrapShack Tools
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Scripts\tools.ps1" %*
