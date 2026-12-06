# Gera o kit de móveis de Lorencia inteiro (decisão #165): atlas, malhas e o GLB final com o JSON das medidas.
# Sem crédito pago: a pintura é recortada das peças já pagas e os móveis são modelados por Tools/Lorencia/gerar_moveis.py.
#   powershell -File Tools\Lorencia\gerar_moveis.ps1 [-Recortes] [-Pasta <pasta de trabalho>] [-Saida <kit.glb>]
#     -Recortes  refaz também os recortes das peças pagas (Tools\Lorencia\moveis_recortes\); precisa dos objetos soltos
#                em C:\tmp\lorencia_tripo\objetos\. Sem isto, usa os recortes já guardados.
# O Blender da loja do Windows só abre pelo lançador (blender-launcher.exe), que não devolve a saída: por isso o script
# grava <pasta>\malha.relatorio.txt e este arquivo espera por ele. A pasta de trabalho não pode ficar em AppData.
# Roda num Blender à parte, em segundo plano: não toca na sessão aberta do Diretor.
param(
    [switch]$Recortes,
    [string]$Pasta = "C:\tmp\lorencia_tripo\moveis\trabalho",
    [string]$Saida = (Join-Path $PSScriptRoot "..\..\Client\Assets\Environment\Lorencia\Kit\lor_kit_moveis.glb")
)
$script = Join-Path $PSScriptRoot "gerar_moveis.py"
New-Item -ItemType Directory -Force $Pasta | Out-Null
if ($Recortes -or -not (Test-Path (Join-Path $PSScriptRoot "moveis_recortes\mad_carroca_1.png"))) {
    python $script recortes
    if ($LASTEXITCODE -ne 0) { "os recortes falharam"; exit 1 }
}
python $script atlas $Pasta
if ($LASTEXITCODE -ne 0) { "o atlas falhou"; exit 1 }
$relatorio = Join-Path $Pasta "malha.relatorio.txt"
$cru = Join-Path $Pasta "kit_cru.glb"
if (Test-Path $relatorio) { Remove-Item $relatorio }
if (Test-Path $cru) { Remove-Item $cru }
$lista = @('-b', '--factory-startup', '--python', "`"$script`"", '--', 'malha', "`"$Pasta`"")
Start-Process -FilePath "blender-launcher.exe" -ArgumentList $lista -Wait -WindowStyle Hidden
$n = 0
while (-not (Test-Path $relatorio) -and $n -lt 60) { Start-Sleep -Seconds 2; $n++ }
if (-not (Test-Path $relatorio)) { "sem relatório: o Blender não terminou ou não abriu"; exit 1 }
Get-Content $relatorio -Encoding UTF8
if ((Select-String -Path $relatorio -Pattern "ERRO" -Quiet) -or -not (Test-Path $cru)) { "a modelagem falhou: o kit antigo ficou como estava"; exit 1 }
python $script fechar $Pasta $Saida
if ($LASTEXITCODE -ne 0) { "o kit foi gravado, mas a conferência apontou erro"; exit 1 }
