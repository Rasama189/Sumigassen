# Livello artista: piano dei passi

**Progetto:** [livello artista e manichino](../specs/2026-12-30-livello-artista-e-manichino-design.md), parti A e D (solo il codice di recupero), più le barre del passo 2.

**Come è fatto:** le quantità stanno in `Regole/Progressi/Artista.cs`, che il gioco e il servizio degli account condividono. Lì le sottoclassi sono numeri, quelli dell'enum `Sottoclasse`, perché il servizio non conosce le spell. Ciò che si possiede è un insieme di bit: viaggia nel biglietto, il server della partita lo controlla e lo rimanda al giocatore in `PersonaggioInRete.Permessi`.

## Vincoli

- Livelli da 1 a 30, dal livello L al successivo 100 + 85 × (L − 1).
- Il servizio decide, il gioco mostra. Una richiesta falsa non deve cambiare niente.
- Nessuna sottoclasse si compra con soldi veri.
- I conti già creati si aprono senza errori: campi nuovi vuoti, livello 1.

## Passi

- [x] 1. `Artista`: esperienza, livelli, semplici, milestone, prezzi, `PuoComprare`. Prove in `ArtistaTest`.
- [x] 2. Servizio: `Conto.Esperienza`, `Conto.Personaggi`; `/artista/inizia`, `/artista/compra`; esperienza in `Esiti.Applica`; codice di recupero con `/recupero` e `/io/recupero`. Prove in `prova-anagrafe.js`.
- [x] 3. Server della partita: `Permessi`. Da soli col computer si usa tutto, ma senza premi per ciò che non è proprio. Con altre persone solo ciò che è proprio.
- [x] 4. Studio: livello sul biglietto da visita, pagina Personaggi, scelta dei primi due, scaffali, codice di recupero. Scelta: le sottoclassi bloccate dicono perché.
- [x] 5. Barre con icona e colore della sottoclasse; testi delle spell dentro i riquadri.
- [x] 6. Prova completa con due conti, gioco compilato.

## Cosa può andare storto

- Due acquisti insieme della stessa sottoclasse: si paga una volta.
- Un amico entra mentre si sta provando una sottoclasse non propria: la scelta non vale più e lo schermo lo dice.
- Il servizio non risponde: si gioca come senza account, con Lava e Ghiaccio.
- Chi ospita racconta mille partite finte: c'è un tetto al giorno anche per l'esperienza.
- Codice di recupero scritto in minuscolo, senza trattini o con O al posto di 0: vale lo stesso.
