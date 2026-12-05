@echo off
rem MU Classic Evolution - abre o jogo com a LORENCIA NOVA ligada (decisao #157).
rem Fecha um servidor antigo que tenha ficado aberto, compila o jogo e abre.
rem Igual ao Jogar.bat, com a chave de cenario: Lorencia aparece com a planta nova e as pecas do piloto.
rem O Jogar.bat continua abrindo o cenario atual. O servidor e o mesmo nos dois.
rem A tela de entrada do jogo liga o servidor sozinha e desliga quando o jogo fecha.
setlocal
cd /d "%~dp0"
title MU Classic Evolution

taskkill /IM MuClassicEvolution.Server.Host.exe /F >nul 2>&1

echo Preparando o jogo...
dotnet build "Client\MUClassicEvolution.Client.csproj" -v q -nologo
if errorlevel 1 (
    echo.
    echo Nao consegui compilar o jogo. Veja as mensagens acima.
    pause
    exit /b 1
)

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

start "" "%GODOT_EXE%" --path "%~dp0Client" -- --lorencia-nova
