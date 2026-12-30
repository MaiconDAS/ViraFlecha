@echo off
setlocal
cd /d "%~dp0"
if /i "%~1"=="test" (
  cargo test --release --locked || exit /b 1
)
cargo build --release --locked --bin ViraFlecha || exit /b 1
if not defined CARGO_TARGET_DIR set "CARGO_TARGET_DIR=target"
if not exist dist mkdir dist
copy /y "%CARGO_TARGET_DIR%\release\ViraFlecha.exe" "dist\ViraFlecha.exe" >nul || exit /b 1
echo dist\ViraFlecha.exe
