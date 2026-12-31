# Scelte per Leo

> **Risposte di Leo, 30 dicembre 2026.** 1: rami caricati su GitHub. 2: modulo Linux e server dopo manichino e modelli. 12: tornei a squadre sì, 2 contro 2 e 3 contro 3, provati prima con i computer. 27: codice di recupero alla creazione del conto. Tutte le altre sono confermate come sono. La 25 e la 29 cambiano con il guardaroba: vedi il [progetto](superpowers/specs/2026-12-30-livello-artista-e-manichino-design.md). Resta da scrivere solo il regolamento dei dati (28), prima di aprire al pubblico.

Raccolte mentre lavoravo da solo, dal 30 dicembre 2026. Dove c'era da decidere ho messo un valore ragionevole e sono andato avanti: se una riga ti va bene così, non devi fare niente.

## Serve un tuo sì

| | Cosa | Perché mi sono fermato | Cosa consiglio |
| --- | --- | --- | --- |
| 1 | Caricare su GitHub i rami `fase-6-bis` e quello delle fasi 7 e 8 | Il repository è pubblico | Sì, dopo che hai giocato un paio di duelli |
| 2 | Scaricare il modulo Linux Dedicated Server di Unity e affittare un server | Download e spesa | Quando vuoi giocare con amici da case diverse |

## Lava

| | Cosa ho messo | Alternativa | Consiglio |
| --- | --- | --- | --- |
| 3 | La colata che arriva **scotta una volta**: 25 danni la pozza, 30 il muro, 55 il fiume. Poi brucia poco, 8 al secondo come avevi chiesto | Solo gli 8 al secondo: la Lava però perderebbe quasi sempre | Tenerla |
| 4 | **Il Pugno di magma riscioglie la roccia** che tocca. Il resto della lava ci si posa sopra | Solo Plasma e Cenere la risciolgono | Tenerlo: è una trappola divertente per chi ci sta sopra |
| 5 | Con i piedi nella propria lava calda **non si può essere congelati** | Togliere la regola | Provarla |
| 6 | Le spell di Lava fanno il **32% in più a chi usa il Ghiaccio**. L'acqua batte il fuoco del 15% e i proiettili di ghiaccio trasformano subito la lava in roccia: senza, la Lava vinceva 36 duelli su 100. Ora 49 | Togliere il vantaggio dell'acqua solo per questa coppia | Tenerlo finché non ci giocate voi |
| 7 | Il muro di lava davanti alla telecamera **si apre a puntini**, come un retino da manga | Telecamera che si avvicina | Tenerlo |
| 8 | Ho tolto dal progetto la stanza di prova della lava, perché ora c'è quella vera. Il programma è ancora in `pubblica/ProvaLava` | Recuperarla da Git | Niente da fare |

## Le altre sedici sottoclassi

| | Cosa ho messo | Alternativa | Consiglio |
| --- | --- | --- | --- |
| 9 | **Tempi di cast scelti a mano**, da 4 a 6 spell castate per sottoclasse. Fulmine, Ombra, Prisma e Lama del vento sono i più svelti, Fango e Geomante i più lenti | Dimmi quali ti sembrano sbagliati | Provarne due o tre |
| 10 | **192 icone nuove**, fatte con un repertorio di segni. Per cambiarne una basta una riga in `strumenti/icone/elenco.js` | Disegnarle a mano | Tenerle, e segnare quelle che non si capiscono |
| 11 | **Ogni materia vola a modo suo:** fango lento con la gobba, acqua rapida a trecce, plasma a filamenti, fumo a sbuffi, vetro e sassi in fila, spuntoni e ombre che corrono a terra, furti che tornano indietro | I numeri stanno in `Aspetto/Peso.cs` | Dimmi quali ti convincono meno |

## Squadre e combo

| | Cosa ho messo | Alternativa | Consiglio |
| --- | --- | --- | --- |
| 12 | **Tornei a squadre fatti**, 2 contro 2 e 3 contro 3, otto squadre e tre turni. In finale si scelgono insieme secondo talento e potenziamento, perché c'è un turno in meno | Sedici squadre: 48 personaggi su un server, da misurare prima | Provarne uno da solo con i computer |
| 13 | **Le cure senza scelta** vanno a chi sta peggio, te compreso. Il documento diceva: al compagno più vicino | Come nel documento | Così: nell'emergenza basta un tasto e non si cura chi sta bene |
| 14 | **Alt** fa due cose: spiega le spell e tiene le cure per sé | Un tasto a parte | Provarlo, si può cambiare nelle opzioni |
| 15 | **V** chiama la combo e per 4 secondi rallenta la tua spell da infondere, così il compagno ha il tempo di rispondere | Le istantanee non si possono infondere | Tenerlo |
| 16 | **I nomi delle 153 combo** li ho scritti io, partendo dai tuoi esempi (elettro-ghiaccio, scheletri di ghiaccio, gli annegati) | Cambiarli in `Regole/Combo.cs` | Leggerli e segnare quelli che non ti piacciono |
| 17 | **Le dieci leggendarie:** Shock termico, Tempesta vulcanica, Supernova, Elettro-ghiaccio, Zero assoluto, Gli annegati, Cuore della montagna, Angelo caduto, Eclissi totale, Voragine | Sceglierne altre | Tenerle |
| 18 | **Due compagni con la stessa sottoclasse** fanno un "Eco", debole come una soft combo | Vietare i doppioni in squadra | Tenerlo |

## Studio, account e progressi

| | Cosa ho messo | Alternativa | Consiglio |
| --- | --- | --- | --- |
| 19 | La moneta si chiama **gocce d'inchiostro**, come proponeva il documento | Un altro nome: si cambia in `Regole/Progressi/Premi.cs` | Tenerlo |
| 20 | **Prezzi:** da 60 a 450 gocce per lo studio, da 250 a 1500 per i vestiti dei combattenti. Un torneo ne dà circa 50-150 | Prezzi più alti o più bassi in `Regole/Progressi/Negozio.cs` | Provarli: un pezzo di studio ogni uno o due tornei |
| 21 | **Partite tra amici:** danno medaglie ma metà gocce, al massimo 200 al giorno, e nessun punto lega. Chi ospita dal suo PC potrebbe barare, quindi valgono meno | Nessun premio fuori dalla coda | Tenerlo |
| 22 | **La lega uno contro uno si muove solo con i tornei** trovati in coda, come nel documento. Il duello singolo in coda dà premi ma non punti | Far contare anche i duelli | Tenerlo |
| 23 | **La lega a squadre** si muove con i tornei a squadre e, meno, con le partite in coda: 20 punti a chi vince, meno 15 a chi perde | Farla muovere solo con i tornei | Tenerla finché i giocatori sono pochi |
| 24 | **Dopo un minuto in coda** si parte con i computer nei posti vuoti, dichiarati nel nome | Aspettare di essere in sedici | Tenerlo finché i giocatori sono pochi |
| 25 | **Aspetti:** undici combinazioni di colori per l'abito, che valgono per tutte le sottoclassi. Capelli, armi ed effetti non cambiano, così si capisce sempre chi si ha davanti | Aspetti disegnati per ogni sottoclasse | Aspettare i modelli anime, poi farli su quelli |
| 26 | **Tre medaglie non si possono ancora prendere:** spell dell'arena, tracce del ragazzino, boss. L'album lo dice | Nasconderle | Tenerle in vista |
| 27 | **La parola d'ordine dimenticata non si recupera:** servirebbe mandare posta, cioè un servizio esterno | Chiedere un indirizzo e iscriversi a un servizio di posta | Deciderlo prima di aprire al pubblico |
| 28 | **Regolamento per i dati** (informativa, età minima) non scritto. Teniamo solo nome di gioco e impronta della parola d'ordine | Farlo scrivere a chi se ne intende | Serve prima di aprire al pubblico |
| 29 | **Il disegnatore** ha un solo aspetto, con vestito, mano e matita che si cambiano. Niente capelli o corporatura | Più scelte per il corpo | Dopo i modelli anime |
| 30 | **N** fa l'inchino. Serve anche a una medaglia segreta | Un altro tasto, si cambia nelle opzioni | Tenerlo |
| 31 | **Una vittoria regalata** (l'altro si butta giù da solo e quasi non si è combattuto) dà le gocce della partita ma nessuna medaglia. Senza, due amici d'accordo prendevano 130 gocce in tre secondi | Lasciarla libera | Tenerla |

## Guardaroba

| | Cosa ho messo | Alternativa | Consiglio |
| --- | --- | --- | --- |
| 31 | **Prezzi dei pezzi:** quasi tutti tra 60 e 260 gocce, i più vistosi fino a 500, le armi 200 e 450. Sono 120 pezzi per 25.000 gocce in tutto: circa 30 ore di classificate | Si cambiano in `Regole/Progressi/Sblocchi.cs` | Provarli |
| 32 | **Ciò che non possiedi si prova lo stesso** sul manichino e contro i soli computer. Con altre persone si vedono i pezzi di partenza | Bloccarlo del tutto | Tenerlo: fa venire voglia di conquistarlo |
| 33 | **Corpo, viso e capelli sempre liberi** | Farne pagare qualcuno | Tenerli liberi: ognuno deve poter essere chi vuole |
| 34 | **Il disegno dura sei secondi** a ogni conferma, e si può saltare | Più corto dopo la prima volta | Provarlo |
