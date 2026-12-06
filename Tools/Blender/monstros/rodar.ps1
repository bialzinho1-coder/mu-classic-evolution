# powershell -ExecutionPolicy Bypass -File rodar.ps1 <script.py> [args...]
# Roda o script num Blender sem janela (o Blender da loja só abre pelo blender-launcher.exe) e mostra o log que ele grava.
$script = $args[0]
$tag = [guid]::NewGuid().ToString().Substring(0,8)
$log = "$script.$tag.log"
$rest = @(); if ($args.Count -gt 1) { $rest = $args[1..($args.Count-1)] }
$lista = @('-b', '--factory-startup', '--python', "`"$script`"", '--', "`"$log`"") + ($rest | ForEach-Object { "`"$_`"" })
Start-Process -FilePath "blender-launcher.exe" -ArgumentList $lista -Wait -WindowStyle Hidden
$n = 0
while (-not (Test-Path "$log.fim") -and $n -lt 280) { Start-Sleep -Seconds 2; $n++ }
if (Test-Path "$log.fim") { Remove-Item "$log.fim" }
if (Test-Path $log) { Get-Content $log -Encoding UTF8; Remove-Item $log } else { "sem log: o Blender nao terminou ou nao abriu" }
