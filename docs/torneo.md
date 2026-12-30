# Il torneo: come funziona e dove si cambia

Sedici partecipanti, eliminazione diretta, quattro turni. I posti vuoti vanno a computer dichiarati (il nome comincia con Bot).

## Andamento

1. **Iscrizione.** Chi apre il torneo dà il codice agli amici e preme Comincia. Chi entra per primo finisce lontano dagli altri nel tabellone: in due ci si incontra solo in finale, in quattro non prima della semifinale.
2. **Scelta, 60 secondi.** Sottoclasse, tre spell di base e l'ultimate di base. L'arena si scopre solo dopo.
3. **Turno.** Tutti gli incontri partono insieme, ognuno sul suo foglio, sullo stesso server.
4. **Pausa di un minuto esatto**, da quando finisce l'ultimo incontro. Chi finisce prima comincia a scegliere subito, o guarda gli altri.
5. Dopo la finale chi comanda può riaprire le iscrizioni.

## Cosa cresce

| Prima di | Spell normali | Altro |
| --- | --- | --- |
| Ottavi | 3 | ultimate di base |
| Quarti | 4 | un talento tra tre strade; si può anticipare l'ultimate superiore |
| Semifinale | 5 (4 se si è anticipato) | il secondo talento, sulla stessa strada |
| Finale | 6 | un potenziamento: ultimate superiore, niente debolezza, danno o vita. Chi ha anticipato non lo riceve |

Le spell avanzate si sbloccano due per turno. Chi **vince bene** (un'impresa d'oro o due d'argento) può scegliere anche tra quelle del turno dopo.

Se il tempo scade, i punti rimasti si spendono secondo il modo di giocare della sottoclasse.

## Dove si cambia cosa

| Cosa | File |
| --- | --- |
| Tabellone, chi passa, chi incontra chi | `Regole/Tabellone.cs` |
| Talenti, spell concesse, sblocchi, imprese, durata delle pause | `Regole/Cammino.cs` |
| Fasi del torneo, avvio degli incontri, controllo delle scelte | `Rete/TorneoInRete.cs` |
| Iscrizioni, computer, rientri | `Rete/Stanza.cs` |
| Schermata con tabellone e talenti | `Interfaccia/FoglioTorneo.cs`, `Interfaccia/Menu.uss` |

## Regole scelte dove il documento non diceva nulla

- I talenti dei primi due turni: il documento dice solo che ogni punto apre una strada e ne chiude un'altra. Nomi e numeri sono proposte.
- A pari vita e pari danni passa chi sta sopra nel tabellone: a eliminazione diretta qualcuno deve passare.
- Tra un incontro e l'altro chi è caduto può rientrare con calma. I 20 secondi contano quando tocca a lui giocare.
- Le imprese contano già per vincere bene, ma non danno ancora medaglie né crediti: arrivano nella fase 8.
