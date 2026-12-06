@echo off
rem MU Classic Evolution - abre o visualizador 3D de Lorencia no navegador (three.js, decisao #166).
rem Nao e o jogo: e uma pagina para girar a cidade, ver a grade bloqueada e apontar o que mudar.
rem Na primeira vez (ou com "VER_LORENCIA_3D.bat montar") o Godot exporta a cidade; leva cerca de um minuto.
setlocal
cd /d "%~dp0"
if /i "%~1"=="montar" goto montar
if exist "Tools\Visualizador\saida\lorencia.glb" goto abrir
:montar
echo Montando a cidade para o visualizador...
python "Tools\Visualizador\montar.py"
if errorlevel 1 (
    echo.
    echo Nao consegui montar o visualizador. Veja a mensagem acima.
    pause
    exit /b 1
)
:abrir
start "" "http://127.0.0.1:8765/"
echo Visualizador aberto em http://127.0.0.1:8765/  -  feche esta janela para desligar.
python -m http.server 8765 --bind 127.0.0.1 --directory "Tools\Visualizador\saida"
