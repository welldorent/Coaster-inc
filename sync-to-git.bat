@echo off
REM =============================================
REM Script de Synchronisation Unity → Git
REM =============================================

echo.
echo ========================================
echo   COASTER INC - Git Sync Tool
echo ========================================
echo.

REM Chemins (MODIFIE CES CHEMINS SELON TON SETUP)
set UNITY_PROJECT=C:\Users\avxb4\Desktop\Programation\Projets\Unity\Coaster Inc
set GIT_REPO=C:\Users\avxb4\Desktop\Programation\Projets\Unity\Coaster Inc\Git\Coaster-inc

echo [1/4] Copie des scripts Unity vers Git...
echo.

REM Copie les scripts C#
robocopy "%UNITY_PROJECT%\Assets\_Project\Scripts" "%GIT_REPO%\scripts" *.cs *.meta /S /PURGE /NJH /NJS /NDL /NC /NS

REM Copie la config Unity
robocopy "%UNITY_PROJECT%\ProjectSettings" "%GIT_REPO%\config\ProjectSettings" *.* /S /PURGE /NJH /NJS /NDL /NC /NS
robocopy "%UNITY_PROJECT%\Packages" "%GIT_REPO%\config\Packages" manifest.json /NJH /NJS /NDL /NC /NS

echo.
echo [2/4] Navigation vers le repo Git...
cd /d "%GIT_REPO%"

echo.
echo [3/4] Verification des changements...
git status

echo.
echo ========================================
set /p COMMIT_MSG="Message de commit (ou ENTER pour annuler): "

if "%COMMIT_MSG%"=="" (
    echo.
    echo [!] Sync annule.
    pause
    exit /b
)

echo.
echo [4/4] Commit et Push...

git add .
git commit -m "%COMMIT_MSG%"
git push origin main

echo.
echo ========================================
echo   SYNC TERMINE !
echo ========================================
echo.

pause
