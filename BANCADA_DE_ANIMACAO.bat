@echo off
rem MU Classic Evolution - abre a Bancada de Animacao no navegador (three.js como ferramenta, decisao #166).
rem Nao e o jogo: e uma pagina para ver, medir e aprovar as animacoes do heroi, quadro a quadro.
rem Le o heroi direto de Client\Assets\Models (nada e copiado). Os vereditos vao para Tools\Bancada\aprovacoes.json.
setlocal
cd /d "%~dp0"
echo Bancada de Animacao em http://127.0.0.1:8766/  -  feche esta janela para desligar.
python "Tools\Bancada\servir.py" --porta 8766 --abrir
if errorlevel 1 (
    echo.
    echo Nao consegui ligar a bancada. Veja a mensagem acima ^(a porta 8766 pode estar em uso^).
    pause
)
