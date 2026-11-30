@echo off
REM Guideline checks: links, anchors and @ references are valid, references only point downward.
REM   GuidelineCheck.bat                         .github, .claude\skills, CLAUDE.md, Tools\*\README.md
REM   GuidelineCheck.bat -Issue Doc\AUTO-xxxxx   ... and the links of an issue folder
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0GuidelineCheck.ps1" %*
exit /b %ERRORLEVEL%
