# Account, leghe, medaglie e studio

## Chi fa cosa

| Parte | Dove | Compito |
| --- | --- | --- |
| Regole | `Regole/Progressi` e `Regole/Cronaca.cs` | Medaglie, leghe, crediti, penalità, prezzi. Le usano gioco, servizio e prove, quindi si cambiano in un posto solo |
| Servizio | `server/anagrafe` | Tiene i conti, un file per giocatore, e decide cosa si guadagna |
| Server del gioco | `Rete/Stanza.cs` | Racconta al servizio com'è finita |
| Gioco | `Rete/Anagrafe.cs`, `Interfaccia/FoglioStudio*.cs` | Mostra e chiede. Non può assegnarsi premi |
| Stanza 3D | `Aspetto/Studio.cs`, `Aspetto/Disegno.cs` | Lo studio dietro al menu e l'ingresso nel foglio |

Senza account si gioca lo stesso: non si ricevono premi e non si può entrare in coda.

## Classificate e amichevoli

- **Classificata**: trovata in coda, gira su un nostro server. Medaglie e crediti interi. Il torneo da sedici muove la lega uno contro uno, i tornei e le partite 2 contro 2 e 3 contro 3 muovono quella a squadre, il duello non muove leghe.
- **Amichevole**: tutto il resto. Medaglie e metà crediti, al massimo 200 al giorno. I premi arrivano a chi ospita e ai suoi amici; se la stanza sta su un nostro server, a tutti.

## Coda

Si mettono insieme giocatori della stessa lega; dopo 30 secondi anche della lega vicina, mai oltre. Dopo un minuto si parte con chi c'è: i posti vuoti vanno a computer dichiarati, e con meno persone vere si guadagnano meno punti.

## Leghe

Scarabocchio, Schizzo, Matita, Carboncino, Inchiostro e Colore hanno tre divisioni da cento punti. In cima c'è il Capolavoro. I primi cinque tornei decidono da dove si parte. Chi è appena salito non può scendere di lega per tre tornei.

Punti di un torneo: 60 a chi vince, 35 al finalista, 20 in semifinale, 5 ai quarti, meno 20 agli ottavi. A squadre: 60, 35, 5 in semifinale, meno 20 ai quarti.

## Gocce d'inchiostro

| | Gocce |
| --- | --- |
| Medaglia di bronzo, argento, oro, leggendaria | 5, 15, 40, 150 |
| Torneo, dagli ottavi alla vittoria | 20, 30, 45, 60, 90 |
| Partita persa, vinta | 5, 10 |

Si guadagnano solo giocando. Il negozio vende aspetti e pezzi dello studio: niente rende più forti, i prezzi si vedono sempre, non ci sono pagamenti veri.

## Livello artista

Da 1 a 30, separato dalle leghe. Le quantità stanno in `Regole/Progressi/Artista.cs`, che gioco e servizio condividono.

- **Esperienza:** 40 per un duello perso, 60 vinto; a squadre 50 e 75; un torneo da 120 a 350. Dal livello L al successivo servono 100 + 85 × (L − 1) punti. Nelle amichevoli vale tutta se c'è un'altra persona, metà contro soli computer, al massimo 6000 punti al giorno. Chi abbandona non ne prende.
- **Prime due:** si scelgono tra Lava, Ghiaccio, Fulmine, Ossidiana, Ombra e Paladino del sole. Senza averle scelte non si entra in coda.
- **Le altre** si comprano con le gocce, dal livello indicato:

| Livello | Sottoclassi | Gocce |
| --- | --- | --- |
| 3 | Le quattro iniziali non scelte | 150 |
| 6 | Plasma, Fango | 200 |
| 9 | Lama del vento, Bestie marine | 250 |
| 13 | Cenere, Sacerdote | 300 |
| 17 | Geomante, Maledizioni | 350 |
| 21 | Vuoto, Prisma | 400 |
| 25 | Profondità marine, Warlock | 450 |

- **Dove valgono:** da soli contro il computer si provano tutte, ma con una non propria non si guadagna niente. Appena c'è un'altra persona, o se la partita viene dalla coda, il server accetta solo le proprie (`PersonaggioInRete.Permessi`). Senza account sono Lava e Ghiaccio.
- **Misurare:** `COMANDO=guadagno sh strumenti/prova.sh` dice quante gocce e quanta esperienza si prendono in un'ora. Oggi 870 e 1260, quindi il livello 30 arriva in circa 30 ore di classificate.

## Guardaroba

Che cosa si prende e come sta in `Regole/Progressi/Sblocchi.cs`, che gioco e servizio condividono. Corpo, pelle, occhi, viso e capelli sono sempre liberi, e così sei o sette pezzi per ogni posto. Gli altri arrivano in tre modi:

- **Livello artista:** un pezzo in regalo a ogni livello dal 2 al 30. Al 30 arrivano l'Alloro d'oro e il titolo "Maestro d'inchiostro".
- **Medaglie:** 28 trofei, per esempio la Corona per chi vince un torneo.
- **Gocce:** quasi tutti tra 60 e 260, i più vistosi fino a 500. Ogni sottoclasse ha due aspetti in più per la sua arma, da 200 e 450.

I vestiti con cui nasce una sottoclasse sono di chi la possiede e si possono dare alle altre. Una tinta comprata vale per tutti i posti; l'aspetto di un'arma solo per la sua sottoclasse.

- **Prova:** ogni pezzo si può vedere sul manichino, e contro soli computer si porta tutto. Con altre persone il server toglie ciò che non si possiede e rimette quello di partenza (`Sblocchi.Lecito`).
- **Dove si salva:** nel conto, un abito per sottoclasse. Senza conto resta sul PC (`Rete/Armadio.cs`).
- **In scena:** `Aspetto/Studio.Guardaroba.cs` tiene manichino, telecamera e tempi del disegno; `Aspetto/Schizzo.cs` fotografa il personaggio e segue le sue linee, così la matita passa dove il segno compare.

## Codice di recupero

Alla creazione del conto si riceve un codice di venti segni, mostrato una volta sola. Con nome e codice si sceglie una parola d'ordine nuova: tutte le sessioni aperte si chiudono e il codice cambia. Chi ha un conto più vecchio lo chiede dalla pagina del conto. Il servizio ne salva solo l'impronta, e dopo otto errori fa aspettare dieci minuti.

## Abbandoni

Chi lascia una classificata a metà aspetta prima di tornare in coda: 10 minuti, poi 30, un giorno, due giorni. Cinque tornei finiti fanno scendere di un gradino.

## Medaglie

Sono 56. Chi vince perché l'avversario se ne va, o si butta giù quasi senza combattere, non ne riceve. Tre non si possono ancora prendere perché manca ciò che chiedono: Padrone di casa (spell dell'arena), Cacciatore di schizzi (tracce del ragazzino), Il ragazzino nel foglio (boss).

## Ingresso nel foglio

Sei secondi la prima volta, due nei turni dopo, uguali per tutti: li conta il server, che intanto tiene fermi i personaggi. La telecamera si alza, la mano traccia l'arena, il colore dell'elemento arriva per ultimo, la miniatura viene risucchiata.

## Sicurezza

- Della parola d'ordine si salva solo un'impronta (PBKDF2, 210.000 giri, sale diverso per ognuno). Anche dei gettoni di accesso resta solo l'impronta; scadono dopo 30 giorni.
- Dopo otto tentativi sbagliati si aspettano dieci minuti.
- Il gioco dà al server un biglietto che vale una volta sola e per un minuto, mai il proprio gettone.
- Il server del gioco si fa riconoscere con la chiave in `dati/chiave.txt`. Chi l'ha può assegnare premi: non va data a nessuno.
- Il gioco parla senza cifratura solo con questo PC o con la rete di casa. Con qualsiasi altro indirizzo usa HTTPS.
- Nessuna posta elettronica, nessun nome vero. Dal gioco si può cancellare il proprio conto, e non ne resta traccia.

## Prove

```powershell
dotnet build -c Release server/anagrafe
node strumenti/prova-anagrafe.js
```

`strumenti/prova-account.sh` fa il giro completo con due finestre e due account; `strumenti/ingresso.sh` fotografa l'ingresso.
