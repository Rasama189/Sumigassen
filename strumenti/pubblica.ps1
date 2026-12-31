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
# I due servizi, per chi vuole account, coda e tornei su questo PC. I conti in pubblica/Server/dati non si toccano mai.
foreach ($s in 'anagrafe', 'portineria') {
    dotnet build "$radice\server\$s" -c Release -v q --nologo | Select-String 'error' | Select-Object -First 3
    if ($LASTEXITCODE -ne 0) { throw "Il servizio $s non si compila" }
    New-Item -ItemType Directory -Force "$radice\pubblica\Server\$s" | Out-Null
    Copy-Item "$radice\server\$s\bin\Release\net10.0\*" "$radice\pubblica\Server\$s" -Recurse -Force
}
Copy-Item "$radice\strumenti\Accendi i server.cmd" "$radice\pubblica\Accendi i server.cmd" -Force
"{0:N0} MB in {1}" -f ((Get-Item $zip).Length / 1MB), $zip
