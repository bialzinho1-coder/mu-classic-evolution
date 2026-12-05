# Roda Tools/Lorencia/reduzir_prop.py num Blender em segundo plano e mostra o relatório (mesmo esquema do ajustar_prop.ps1).
# Os arquivos de trabalho não podem ficar em AppData: o Blender da loja grava ali numa pasta própria, invisível de fora.
#   powershell -File Tools\Lorencia\reduzir_prop.ps1 <entrada.glb> <saida.glb> --triangulos N
$entrada = $args[0]
$relatorio = "$entrada.relatorio.txt"
if (Test-Path $relatorio) { Remove-Item $relatorio }
$script = Join-Path $PSScriptRoot "reduzir_prop.py"
$lista = @('-b', '--factory-startup', '--python', "`"$script`"", '--') + ($args | ForEach-Object { "`"$_`"" })
Start-Process -FilePath "blender-launcher.exe" -ArgumentList $lista -Wait -WindowStyle Hidden
$n = 0
while (-not (Test-Path $relatorio) -and $n -lt 40) { Start-Sleep -Seconds 3; $n++ }
if (Test-Path $relatorio) { Get-Content $relatorio -Encoding UTF8 } else { "sem relatório: o Blender não terminou ou não abriu" }
# O JPEG que o Blender grava não abre no Godot 4.7: as texturas do arquivo de saída são regravadas.
if (Test-Path $args[1]) { python (Join-Path $PSScriptRoot "regravar_texturas_glb.py") $args[1] }
