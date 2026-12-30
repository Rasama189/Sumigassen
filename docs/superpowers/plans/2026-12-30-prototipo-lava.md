# Prototipo della lava: piano di lavoro

> Superato il 30 dicembre 2026: la lava è nel duello vero (vedi [lava nel duello](2026-12-30-lava-nel-duello.md)). Il codice del prototipo è stato tolto dal progetto e resta nella storia di Git, fino al commit dec817e. Il programma già compilato è ancora in `pubblica/ProvaLava`.

> Primo dei cinque passaggi della fase 6 bis. Esecuzione diretta, in questa sessione. Gli altri quattro (cast e parata, icone ed effetti, lava vera, computer ed equilibrio) avranno ognuno il suo piano dopo il giudizio di Leo.

**Obiettivo:** una scena separata in cui si lancia la lava, la si vede allungarsi, ricomporsi, schiacciarsi e solidificarsi, e Leo può dire se il movimento è giusto.

**Come:** le leggi del movimento e del raffreddamento stanno in `Regole/`, funzioni pure del tempo, così il server potrà usarle per i colpi e ogni PC disegnerà la stessa cosa. Il fluido è un insieme di gocce fuse in un'unica superficie, ricalcolata a ogni fotogramma, con uno shader a inchiostro che passa da lava a roccia.

**Progetto:** `docs/superpowers/specs/2026-12-30-cast-e-materia-design.md`, sezione 6.

## Vincoli

- Unity 6000.7.1f1, nessun pacchetto nuovo, codice e testi in italiano.
- `Regole/` compila anche in `strumenti/simulatore`.
- Liquida 3 s, crosta 2 s, poi roccia. L'acqua solidifica subito.
- Il duello non cambia: niente di questo passaggio tocca la scena di gioco.

## Da non dimenticare

- Lancio vicinissimo ai piedi: nessuna divisione per zero, la massa cade e basta.
- Bersaglio più in alto o più in basso di chi lancia: l'arco arriva comunque.
- Acqua mentre la lava è ancora in volo: si solidifica solo quando tocca terra.
- Fotogrammi lenti: la forma dipende dal tempo, non da quanti fotogrammi passano.
- Più colate insieme: ognuna ha la sua superficie e la scena resta fluida.

## Compiti

### 1. `Regole/Getto.cs`: testa, coda e raffreddamento

- `struct Getto { Vector3 da, a; }` con `float Volo`, `float Distacco`, `float Arrivo`, `Vector3 Punto(float s)`, `float Testa(float t)`, `float Coda(float t)`, `float Allungamento(float t)`.
- `static class Raffredda`: `const Liquida = 3f, Crosta = 2f`; `float Freddo(float secondiATerra, float acquaDa)` da 0 (liquida) a 1 (roccia), con 0,6 al passaggio in crosta.
- Prove in `Test/Regole/GettoTest.cs`: partono insieme; la coda non supera mai la testa; la testa arriva prima; a metà volo il corpo è lungo almeno il 40% della distanza; alla fine coincidono; distanza zero non dà valori impossibili; liquida, crosta e roccia ai tempi giusti; l'acqua solidifica in meno di mezzo secondo.

### 2. `Aspetto/Fluido.cs` e `Shader/Materia.shader`

- `Fluido.Aggiorna(IReadOnlyList<Goccia> gocce)` costruisce la superficie; `struct Goccia { Vector3 centro; float raggio, schiaccia; }`.
- Lo shader usa due gradini di luce e il contorno come `Sumi/Inchiostro`; con `_Freddo` passa da lava con vene chiare a crosta spaccata a basalto sfaccettato, dai bordi verso il centro.

### 3. `Aspetto/Colata.cs`

- Da un `Getto` e un tempo calcola le gocce: volo allungato, risucchio, schiacciamento con rimbalzo, pozza irregolare, bolle, schizzi.

### 4. `Prototipo/ProvaLava.cs` e scena `Scene/ProvaLava.unity`

- Personaggio Lava che fa il gesto, foglio di carta, clic per lanciare dove si punta, tasto per l'acqua, cursori per allungamento, densità e velocità, rallentatore.
- Verifica: catture a istanti fissi (corpo allungato, risucchio, impatto, crosta, roccia, acqua) guardate una per una; almeno 60 fotogrammi al secondo con sei colate.
- Consegna: `pubblica/ProvaLava/ProvaLava.exe`, da aprire con un doppio clic.

## Giudizio di Leo e secondo giro, 30 dicembre 2026

- Movimento approvato. Più lava e chiazza più larga: massa di base da 0,72 a 0,95, larghezza 1,25.
- Chiesta la roccia impilabile già nel prototipo. La lava misura il terreno quando tocca, segue i dislivelli piccoli, si ferma e cola dai bordi alti.
- Tre forme per costruire: pozza (0,6 m), colonna (2,8 m), muro (2,5 m). Nel gioco vero corrispondono a Pozza ardente, Eruzione e Muro di lava.
- Limiti scelti da Leo: 20 secondi e 6 metri, senza tetto al numero di pezzi. Se cede il pezzo sotto, crolla anche quello che regge.
- Per ora l'impilamento vive nella scena di prova. Nel passaggio 4 passa in `Regole/`, deciso dal server.
