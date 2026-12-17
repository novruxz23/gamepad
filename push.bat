@echo off
cd /d "%~dp0"
where git >nul 2>nul || (echo Git kurulu degil: https://git-scm.com/download/win & pause & exit /b 1)
if not exist .git git init
git remote remove origin >nul 2>nul
git remote add origin https://github.com/novruxz23/gamepad.git
git fetch origin || (echo Repoya erisilemedi & pause & exit /b 1)
git symbolic-ref HEAD refs/heads/main
rem repoda dosya varsa uzerine commit atar, gecmisi silmez
git rev-parse --verify -q origin/main >nul && git reset -q origin/main
git config user.name >nul || git config user.name novruxz23
git config user.email >nul || git config user.email novruxz23@users.noreply.github.com
git add .gitignore .github pc android push.bat
git commit -m "gamepad guncelleme"
git push -u origin main || (echo PUSH BASARISIZ & pause & exit /b 1)
echo Tamam: https://github.com/novruxz23/gamepad/actions
pause
