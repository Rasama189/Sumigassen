# Fase 7, squadre e combo: piano

**Obiettivo:** 2 contro 2 e 3 contro 3, con cure ai compagni, stagger di squadra, combo tra due compagni e un segnale oro che dice quale tasto premere e quando.

**Fuori da questa fase:** il torneo a squadre da sedici (sarebbero fino a 48 personaggi su un server) e le combo a tre.

**Fatto il 30 dicembre 2026.** Provato nel simulatore, nell'editor premendo il tasto del segnale, e in due finestre di rete con due giocatori nella stessa squadra. Manca la prova che conta: due persone che non si parlano.

## Regole

- `Combattente.squadra`: zero vuol dire ognuno per sé. `Nemico` e `Alleato` sono gli unici due posti che lo guardano.
- Chi finisce la vita è fuori fino alla fine. Vince la squadra che resta; a tempo scaduto quella con la somma di vita più alta, in percentuale.
- Cure e protezioni vanno al compagno scelto con G. Senza scelta, a chi ne ha più bisogno tra chi lancia e i compagni vicini. Con Alt premuto, a se stessi.
- Stagger di squadra: sei punti entro venti secondi; una spell vale uno, una combo tre; dopo tre secondi senza colpi cala di uno al secondo.

## Combo

- `Regole/Combo.cs`: 135 coppie tra elementi diversi con il loro nome, 18 soft combo tra sottoclassi dello stesso elemento, dieci leggendarie. L'effetto si compone da due ingredienti, uno per sottoclasse.
- **Reazione:** la spell di controllo lascia l'ingrediente addosso per due secondi; se il compagno colpisce lo stesso avversario con una sua spell da combo, scatta.
- **Infusione:** mentre uno casta la sua spell da infondere, il compagno preme la propria e gliela passa. Più forte e più larga; se uno dei due viene fermato, salta tutto.
- **V** chiama la combo: i compagni vedono il segno, e la prossima spell da infondere si carica in un secondo anche se di solito è istantanea.
- La stessa coppia può ripetere dopo dodici secondi.
- Il segnale lo decide il server: compare solo se la spell è nel set, è pronta, basta la risorsa e il bersaglio è a portata. Se c'è, premere funziona.

## Passi

1. Prove e regole: squadre, fine match, cure ai compagni, stagger.
2. Prove e regole: combo, reazione, infusione, segnale.
3. Computer di squadra e simulatore 2v2 e 3v3.
4. Rete: stanze a squadre, posti, cambio di squadra, osservare i compagni da eliminati.
5. Interfaccia: compagni a sinistra, segnale oro, contorno, nome della combo, mappa, schermata finale.
6. Disegno delle combo e delle dieci leggendarie.
7. Verifica: simulatore, foto, due finestre di rete.
