# Fase 8, studio, account e progressi: piano

**Obiettivo:** si entra con un account, si vede il proprio studio, si gioca in coda con altri, si guadagnano medaglie, crediti e punti lega; chiudendo e riaprendo da un altro PC i progressi ci sono tutti.

## Chi decide cosa

- **Il servizio** (`server/anagrafe`, .NET, porta 7971) tiene account, amici, code, crediti, leghe, medaglie, acquisti e penalità, in file sul disco. Nessun servizio esterno, nessun pacchetto da scaricare.
- **Il server del gioco** racconta com'è andata la partita. Si fa riconoscere con una chiave che i giocatori non hanno.
- **Il gioco** mostra e chiede. Non può dire al servizio "ho vinto".
- Le regole di medaglie, leghe, crediti e penalità stanno in `Regole/Progressi` e sono le stesse per gioco, servizio e prove.

## Classificate e amichevoli

Una partita trovata in coda gira su un nostro server ed è classificata. Una ospitata dal PC di qualcuno è un'amichevole: medaglie nell'album e metà dei crediti, con un tetto al giorno, niente punti lega.

## Passi

1. Prove e regole: 56 medaglie, cronaca del match, sette leghe, crediti, penalità, negozio.
2. Servizio: account, sessioni, amici, negozio, code, esiti; prove automatiche del servizio.
3. Gioco e server collegati: biglietto d'ingresso, esito, coda che accende una stanza.
4. Interfaccia: accesso, studio, amici, medaglie, negozio, leghe, premi a fine partita.
5. Studio in 3D e animazione d'ingresso.
6. Verifica: due giocatori con due account su questo PC, dal primo accesso ai premi, e riapertura da un'altra finestra.

## Fuori da questa fase

Pagamenti veri, recupero della parola d'ordine per posta (serve un servizio di posta), tre medaglie legate a contenuti che ancora non ci sono (spell ambientale, tracce del ragazzino, boss) e quella delle combo in torneo.
