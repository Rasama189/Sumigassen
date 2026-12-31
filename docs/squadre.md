# Squadre e combo: come funzionano e dove si cambiano

Due contro due e tre contro tre, dal menu iniziale. I tornei a squadre sono descritti in `torneo.md`. **Da solo, con il computer:** un tasto e si gioca subito, con computer come compagni e come avversari (`AvvioSessione.OspitaConComputer`). **Con gli amici:** chi apre la stanza dà il codice agli amici; ognuno può passare all'altra squadra; quando chi ha aperto preme Comincia, i posti vuoti vanno a computer dichiarati.

## In partita

- Tra compagni non ci si fa male, nemmeno con la lava, e la roccia di uno la usano tutti.
- Chi arriva a zero, o cade dal foglio, è fuori fino alla fine: guarda un compagno. Vince la squadra che resta; allo scadere, quella con più vita in totale.
- **Cure e protezioni** possono andare a un compagno: G ne sceglie uno, Alt le tiene per sé, senza scelta vanno a chi sta peggio entro 18 metri.
- **Stagger:** sei punti messi insieme. Una spell vale uno, una combo tre. Dopo tre secondi senza colpi cala di uno al secondo.

## Combo

Ogni sottoclasse ha due spell da combo (`Regole/Combo.cs`):

| | Come si fa | Quanto |
| --- | --- | --- |
| **Reazione** | La spell di controllo lascia l'ingrediente sull'avversario per 2 secondi. Un compagno lo colpisce con una sua spell da combo | 45 danni più i due effetti |
| **Infusione** | Mentre un compagno casta la sua spell da infondere, premi la tua: gli passi energia. Se uno dei due viene fermato, salta | 70 danni, effetti più forti, 4,5 metri attorno |

- **Segnale oro:** nome della combo, tasto da premere e tempo che resta. Lo decide il server e compare solo se si può davvero fare. Una prova automatica controlla tutte le 324 coppie ordinate, da vicino e da lontano: se c'è il segnale, premere fa partire la combo.
- **V** chiama la combo: i compagni vedono il segno sopra la testa, e per 4 secondi la spell da infondere si carica in un secondo anche se di solito è istantanea.
- La stessa coppia aspetta 12 secondi. Nel 3 contro 3 le combo restano a due a due.
- Sono 135 tra elementi diversi, più 18 soft combo tra sottoclassi dello stesso elemento e gli "Eco" tra due compagni uguali. Dieci sono leggendarie e hanno una scena propria.

## Dove si cambia cosa

| Cosa | File |
| --- | --- |
| Nomi, spell da combo, leggendarie | `Regole/Combo.cs` |
| Danni, tempi, portate | `Regole/Numeri.cs`, voci Squadre e Combo |
| L'effetto di ogni ingrediente, il segnale | `Regole/Combattimento.Combo.cs` |
| Come si vedono | `Aspetto/AspettoCombo.cs` |
| Compagni a sinistra, striscia oro | `Interfaccia/Pezzi/Compagni.cs`, `SegnaleCombo.cs` |
| Posti e squadre della stanza | `Rete/Stanza.cs` |

## Provare

```powershell
cd strumenti/simulatore
dotnet run -c Release -- squadre 2 1500
```

`strumenti/squadra-sola.sh 2` apre una partita nell'editor con gli altri posti al computer; `strumenti/duello-rete.sh DueControDue` ne apre una vera tra due finestre. Tra computer una partita dura in media 88 secondi con 2 combo nel 2 contro 2, 83 secondi con 4 combo nel 3 contro 3.
