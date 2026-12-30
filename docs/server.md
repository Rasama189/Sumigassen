# Giocare con gli amici

## Dalla stessa rete, senza server

Chi apre la stanza ospita la partita sul proprio PC. Il codice di otto lettere contiene il suo indirizzo, quindi:

- nella stessa rete di casa funziona subito, se il firewall lascia passare il gioco;
- via internet serve aprire la porta UDP da 7979 a 7994 sul router di chi ospita, oppure una rete privata virtuale tra amici;
- chi ha il codice conosce l'indirizzo di chi ospita: va dato solo ad amici.

## Con un server

Il server tiene tre cose:

1. **La portineria** (`server/portineria`): un piccolo programma .NET sulla porta TCP 7970. Dà i codici di cinque lettere e accende un server del gioco per ogni stanza.
2. **Il gioco stesso**, avviato con `-batchmode -nographics -server`. Usa una porta UDP per stanza, dalla 7980 in su, e si spegne dopo due minuti senza giocatori.

3. **L'anagrafe** (`server/anagrafe`): il servizio degli account, sulla porta TCP 7971. Tiene conti, amici, medaglie, leghe e coda, e chiede alla portineria le stanze per le partite trovate. Come funziona sta in [progressi.md](progressi.md).

Sul PC dei giocatori basta scrivere l'indirizzo del server in Opzioni.

### Provarlo sul proprio PC

1. Compilare con `strumenti/pubblica.ps1`.
2. In `pubblica`, aprire **Accendi i server**: partono anagrafe e portineria, in due finestre da lasciare aperte. Serve .NET 10.
3. Aprire il gioco e creare un account. Per account e coda non va scritto nessun indirizzo; per avere anche le stanze degli amici sul server, scrivere `127.0.0.1` nelle opzioni.

I conti restano in `pubblica/Server/dati`. Compilare di nuovo non li tocca.

### Metterlo su internet

1. Installare il modulo **Linux Dedicated Server Build Support** per Unity 6000.7.1f1.
2. Compilare il gioco per Linux Server e la portineria con `dotnet publish -c Release -r linux-x64 --self-contained`.
3. Affittare un server Linux, copiarci le due cartelle e aprire TCP 7970 e UDP 7980-7999.
4. Avviare `./Anagrafe --dati /percorso/dati`, poi `./Portineria ./Sumigassen.x86_64 8 /percorso/dati/chiave.txt`.
5. Mettere davanti all'anagrafe un server web con un certificato, che riceva HTTPS sulla porta 443 e passi le richieste a `127.0.0.1:7971`. **Senza questo passo gli account non funzionano**: il gioco non manda parole d'ordine in chiaro su internet. La porta 7971 non va aperta.
6. Dietro un server web tutte le richieste sembrano venire da `127.0.0.1`: prima di aprire al pubblico va letto l'indirizzo vero, altrimenti il limite di 240 richieste al minuto è unico per tutti.
7. Fare ogni giorno una copia della cartella dei dati.

La portineria limita le richieste per indirizzo, legge al massimo 64 caratteri per domanda e non scrive gli indirizzi nei registri. Non ci sono password: chi ha il codice entra.

## Se cade la connessione

Il gioco riprova da solo per 20 secondi. Il personaggio resta fermo e può essere colpito; se non si torna in tempo vince l'avversario. Il posto si riconosce da un numero segreto salvato sul PC.
