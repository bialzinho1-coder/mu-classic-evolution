# Gera a alvenaria de um lugar de Lorencia (decisão #165) e mostra as medidas.
# O trabalho todo está em gerar_alvenaria.py, que abre sozinho um Blender em segundo plano pelo lançador da loja
# (blender-launcher.exe -b) e espera o relatório; este arquivo só existe para rodar com dois cliques ou pelo PowerShell.
#   powershell -File Tools\Lorencia\gerar_alvenaria.ps1 <Client\Assets\Environment\Lorencia\lugares\lugar.json> [pasta de trabalho]
python (Join-Path $PSScriptRoot "gerar_alvenaria.py") @args
exit $LASTEXITCODE
