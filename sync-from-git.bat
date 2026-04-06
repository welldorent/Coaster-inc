@echo off
echo ========================================
echo   COASTER INC - Git to Unity Sync
echo ========================================
echo.

set UNITY_PROJECT=C:\Users\avxb4\Desktop\Programation\Projets\Unity\Coaster Inc
set GIT_REPO=C:\Users\avxb4\Desktop\Programation\Projets\Unity\Coaster Inc\Git\Coaster-inc

echo Copie des scripts Git vers Unity...
robocopy "%GIT_REPO%\scripts" "%UNITY_PROJECT%\Assets\_Project\Scripts" *.cs /S /NJH /NJS /NDL /NC /NS

echo.
echo ========================================
echo   SYNC TERMINE !
echo ========================================
pause