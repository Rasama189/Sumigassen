# Compila il gioco e lo chiude in pubblica/Sumigassen.zip, pronto da mandare a un amico.
$ErrorActionPreference = 'Stop'
$radice = Split-Path $PSScriptRoot
Set-Location "$radice\gioco"
unity command script run --file ../strumenti/unity/Compila.cs --entry Compila.Windows --timeout 900 --result-only
if (-not (Test-Path "$radice\pubblica\Sumigassen\Sumigassen.exe")) { throw 'Compilazione non riuscita' }
Copy-Item "$radice\docs\leggimi-amici.txt" "$radice\pubblica\Sumigassen\LEGGIMI.txt"
$zip = "$radice\pubblica\Sumigassen.zip"
if (Test-Path $zip) { Remove-Item $zip }
Get-ChildItem "$radice\pubblica\Sumigassen" | Where-Object Name -NotLike '*DoNotShip*' | Compress-Archive -DestinationPath $zip
"{0:N0} MB in {1}" -f ((Get-Item $zip).Length / 1MB), $zip
