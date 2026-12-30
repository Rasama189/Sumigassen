# Le altre sedici sottoclassi: piano

Resto della fase 6 bis: tempi di cast scelti a mano, icone proprie, animazione della materia lanciata. Alla fine, taratura di tutte e diciotto.

**Fatto il 30 dicembre 2026.** In 12.240 duelli tra computer ogni sottoclasse vince tra il 46% e il 55% contro tutte le altre; Lava contro Ghiaccio 49 a 51 in 1.500 duelli; durata media 90 secondi; il 41% delle spell è castato e il 29% dei cast viene fermato.

## Tempi di cast

- Ogni sottoclasse ha da quattro a sei spell normali castate; attacco di base, difese e contromosse restano istantanei.
- Il tempo segue il carattere: Fulmine, Lama del vento, Ombra e Prisma lanciano in fretta (ultimate da 1,8 s); Fango, Geomante e Warlock ci mettono di più.
- `Schede.Converti` sparisce: il tempo sta nella scheda di ogni spell.

## Icone

Una per ognuna delle 192 spell che mancano, in `Interfaccia/Pezzi/IconeSpell.cs`. Le scrive `strumenti/icone/disegna.js`, che si ferma se ne manca una o se due sono uguali.

## Materia lanciata

- `Aspetto/Peso.cs`: come vola ogni materia (velocità, molla, arco, spessore, tremolio, gocce).
- `Aspetto/Lanciata.cs`: ciò che va dalla mano al bersaglio negli ultimi istanti del cast, così arriva quando arriva il colpo. Vale per i colpi a bersaglio e per ciò che nasce in un punto.
- I proiettili delle materie molli diventano fluidi veri, con la coda.
