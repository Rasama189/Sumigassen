# Rete: scelte e regole

Versioni: Unity 6000.7.1f1, `com.unity.netcode` 7.2.0, `com.unity.multiplayer.playmode` 3.0.0.

## Cosa abbiamo scelto

- **Unity Netcode con GhostObject.** È un gioco d'azione competitivo: servono la previsione dei movimenti sul client e la correzione dal server.
- **Il server ha l'ultima parola.** Il client manda solo i comandi (`ComandoGiocatore`), mai la propria posizione o i danni.
- **Si può ospitare o usare un server.** Tra amici basta che uno ospiti. Per le partite classificate serve il server, perché chi ospita potrebbe barare: vedi `docs/server.md`.
- **Più incontri nello stesso mondo.** Ogni incontro ha un numero e il suo foglio, a 140 metri dagli altri. Ogni PC disegna solo quello che guarda.
- **60 istanti al secondo**, il valore predefinito. La finestra di difesa da 0,4 secondi vale quindi 24 istanti, la parata perfetta 6.

## Dove sta ogni dato

| Dato | Dove | Chi lo scrive |
| --- | --- | --- |
| Posizione e rotazione | trasformazione del GhostObject | server, previsto dal proprietario |
| Azione in corso, risorsa, ricariche, difesa | `GhostField<StatoAzione>` | server, previsto dal proprietario |
| Vita, scudi, controlli, stagger, minaccia in arrivo | `GhostField<StatoCombattente>` | solo server |
| Proiettili, pozze, muri, scoppi | oggetti `EntitaInRete` | solo server |
| Fase, tempo e vincitore | `IncontroInRete` | solo server |
| Stato del movimento (velocità, a terra, ricariche, arrampicata), punto di partenza | `GhostField` in `PersonaggioInRete` | server, previsto dal proprietario |
| Tasti, direzione della telecamera, bersaglio scelto | `GhostInput<ComandoGiocatore>` | client proprietario |
| Bersaglio confermato | `GhostField` in `PersonaggioInRete` | server, previsto dal proprietario |
| Colore, telecamera, segnale a terra | solo in locale | ogni PC per sé |

## Regole da non dimenticare

- Ciò che serve a ricalcolare un istante sta in un `GhostField`. Una variabile normale non torna indietro e crea scatti.
- In `PredictionUpdate` il codice è lo stesso su server e client. Suoni ed effetti vanno protetti con `Netcode.Time.IsFirstTimeFullyPredictingTick`.
- Ogni `GhostBehaviour` sta in un file con il suo stesso nome.
- Soluzione di riserva, se questa non regge: FishNet, da decidere prima di costruire le spell.
- Chi estende `GhostBehaviour` deve scrivere `public override void OnDestroy()` e chiamare `base.OnDestroy()`. Un `void OnDestroy()` normale nasconde quello della base e dopo la prima distruzione si fermano tutti i movimenti. `strumenti/compila.sh` lo segnala.
- Un nuovo giocatore si presenta con un messaggio (`Presentazione`): nome, versione e un numero segreto che serve a ritrovare il suo personaggio se cade la connessione.
- Gli oggetti di rete si creano dentro `PredictionUpdate`, mai a fine fotogramma: altrimenti possono comparire nell'origine con scala zero.
