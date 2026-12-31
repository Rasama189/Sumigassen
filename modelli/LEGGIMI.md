# Modelli

Tutto nasce dagli script in `strumenti/modelli`: non si disegna a mano. Il risultato va in tre posti.

| Dove | Cosa |
| --- | --- |
| `modelli/pezzi` | Un file di Blender per ogni gruppo di pezzi, da aprire per guardarli. Non sta su git: si rifà |
| `gioco/Assets/Sumigassen/Modelli/Resources/Guardaroba` | Gli stessi pezzi compatti per il gioco, più le figurine del menu |
| `modelli/sumigassen.blend` | Il primo manichino e il completo di prova, solo da guardare |

## Rifare tutto

| Comando | Cosa fa |
| --- | --- |
| `strumenti/modelli/tutto.sh` | Corpo, sei corporature, manichino, 36 armi e circa 220 pezzi da zero, poi li porta nel gioco. Circa un minuto e mezzo |
| `strumenti/modelli/blender.sh fai.py cappello 3 foto CARTELLA` | Fa e fotografa solo quel cappello. Con `1-8` un gruppo, con `corpi` le corporature |
| `strumenti/unity/ControllaGuardaroba.cs` | Cuce ogni pezzo su ogni corporatura e cerca errori |
| `strumenti/unity/Figurine.cs` | Rifà le figurine del menu: serve quando cambia un pezzo |
| `strumenti/unity/Vetrina.cs` | `Foto` mette in fila le 18 sottoclassi, `ACaso` diciotto abiti a caso in pose difficili |
| `strumenti/modelli/blender.sh costruisci.py` ed `esporta.py` | Rifanno `sumigassen.blend` e il manichino per Unity |

## Aggiungere un pezzo

Si scrive una funzione in `p_TIPO.py` (cappello, armatura, spalle, guanti, gambali, stivali, mantello, capelli, armi) o una riga in `viso.py` (espressioni, segni), e la si mette **in fondo** all'elenco `PEZZI`: gli abiti salvati ricordano il numero del pezzo, quindi l'ordine non si cambia. Ogni tipo arriva a 63 pezzi. Le armi sono due per sottoclasse, in ordine. Poi va deciso come si ottiene, in `Regole/Progressi/Sblocchi.cs`: senza una riga costa 140 gocce.

I colori non si scelgono qui: ogni parte ha un ruolo (`primo`, `secondo`, `accento`, `metallo`...) e il gioco lo tinge.

## Come sta addosso a tutti

I pezzi sono misurati sull'uomo normale. `corpi.py` descrive le altre corporature come uno spostamento dello spazio intorno al corpo, e il gioco (`Aspetto/Sarto.cs`) lo applica anche ai vestiti. La pelle coperta da un vestito non si disegna.

## Difetti conosciuti

- Pantaloni molto larghi possono bucare stivali stretti, e un mantello può entrare in uno spallaccio grande.
- Un personaggio vestito ha in media 35.000 triangoli: va bene fino al 3 contro 3, per l'8 contro 8 servirà una versione leggera.
