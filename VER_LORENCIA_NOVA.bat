@echo off
rem MU Classic Evolution - abre o passeio de teste da Lorencia nova (decisoes #144 e #145).
rem Nao e o jogo: e uma janela para andar pela cena de teste e ver as pecas novas pela camera do jogo.
rem Nao compila nada, nao liga o servidor e pode ficar aberto junto com o jogo.
setlocal
cd /d "%~dp0"

set "GODOT_EXE="
for /f "delims=" %%G in ('where godot 2^>nul') do if not defined GODOT_EXE (
    for %%E in ("%%~dpGGodot_v*_win64.exe") do set "GODOT_EXE=%%~fE"
    if not defined GODOT_EXE set "GODOT_EXE=%%G"
)
if not defined GODOT_EXE (
    echo.
    echo Nao achei o Godot. Instale o Godot 4.7 ^(versao Mono/.NET^) e deixe o comando "godot" disponivel.
    pause
    exit /b 1
)

start "" "%GODOT_EXE%" --path "%~dp0Client" --script res://Tools/passeio_lorencia.gd
