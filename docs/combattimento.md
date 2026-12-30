# Combattimento: come è fatto e dove si cambia

Il server decide tutto. Le regole stanno in `gioco/Assets/Sumigassen/Regole` e non conoscono grafica né rete: si provano in pochi secondi con i controlli automatici.

## Dove si cambia cosa

| Cosa | File |
| --- | --- |
| Vita, attacco base, difesa, stagger, spinte | `Regole/Numeri.cs`: quelli con `(p)` sono proposte, gli altri vengono dal documento di design |
| Le spell di una sottoclasse | `Regole/Spell/Schede*.cs`, un file per elemento (Lava e Ghiaccio ne hanno uno proprio) |
| Nome, risorsa, ruolo e taratura di una sottoclasse | `Regole/Spell/Schede.cs` |
| I mattoni con cui sono fatte le spell | `Regole/Lancio.cs`; cosa fa un colpo in `Regole/Effetti.cs` |
| Ciò che dura addosso: silenzio, fumo, invisibilità | `Regole/Stati.cs`, `Regole/Combattimento.Stati.cs` |
| Le arene | `Regole/Arene.cs`: metà foglio, l'altra metà si ottiene girandolo |
| Corsa, scatto, salto, arrampicata | prefab `Personaggi/Giocatore`, voce `parametri` |
| Colori, arma e forme di una sottoclasse | `Aspetto/Stili.cs`; i colori comuni in `Aspetto/Tavolozza.cs` |
| Corpi delle creature | `Aspetto/Bestiario.cs` |
| Aspetto e pose del personaggio | `Aspetto/Figura.cs`, `Aspetto/Posa.cs` |
| Effetti delle spell | `Aspetto/AspettoEntita.cs` |
| Ciò che si vede mentre si casta, si lancia o si viene interrotti | `Aspetto/Raccolta.cs`, segno a terra in `Shader/Segno.shader` |
| Icone delle spell | Lava e Ghiaccio in `Interfaccia/Pezzi/IconeSpell.cs`; le altre si compongono in `strumenti/icone/elenco.js` e si scrivono con `node strumenti/icone/disegna.js` |
| Come vola la materia lanciata | `Aspetto/Peso.cs` (carattere di ogni materia e strada di ogni spell), `Aspetto/Lanciata.cs`, `Aspetto/CorpoFluido.cs` per i proiettili |
| Suoni | cartella `Suoni`; come sono mescolati in `strumenti/unity/MescolaSuoni.cs` |
| HUD | `Interfaccia/Hud.cs` e `Interfaccia/Hud.uss`; le barre sopra la testa in `Interfaccia/Pezzi/Targa.cs` |
| Schermata di scelta | `Interfaccia/SchermataScelta.cs` e `Interfaccia/Scelta.uss`; le sue regole stanno in `Regole/Scelta.cs` |

## Provare dopo ogni modifica

Le regole compilano anche fuori da Unity, così i controlli durano due secondi:

```powershell
cd strumenti/simulatore
dotnet run -c Release -- controlli
dotnet run -c Release -- equilibrio 60
dotnet run -c Release -- coppia Lava Ghiaccio 1000
dotnet run -c Release -- tara 12 20
dotnet run -c Release -- tornei 500
```

- `equilibrio` fa giocare ogni sottoclasse contro tutte le altre: ognuna deve stare tra il 40% e il 60%.
- `coppia` mette di fronte due sole sottoclassi e racconta i dettagli: chi vince con ogni tipo di set, quanto si casta, quanto si ferma. Con `Lava=1.1` in fondo prova una taratura senza cambiarla.
- `tara` cerca da sola le tarature e le stampa; `strumenti/applica-taratura.js` le copia in `Schede.cs`.
- `tornei` gioca tornei interi e dice quanto durano e quanto rende ogni talento.

La taratura moltiplica i danni delle spell di una sottoclasse, non quelli dell'attacco base. I numeri scritti nelle schede restano quelli del documento.

## Istantanee, castate e parata

- **Istantanea** (`cast` assente nella scheda): parte entro 0,15 secondi, senza barra. **Castata** (`cast = 1.2f`): la barra si riempie, tutti la vedono, e si può correggere la mira fino al rilascio.
- **Parata:** ferma un cast avversario in qualunque momento e silenzia chi lanciava per 1,5 secondi. Si ricarica in 10 secondi, anche se premuta a vuoto. Contro istantanee, proiettili e colpi base vale solo negli ultimi 0,15 secondi e lascia passare il 30% del danno. Non costa risorsa.
- **Schivata:** come prima. Una castata si schiva solo negli ultimi 0,4 secondi.
- **Interrotta** da parata, silenzio o blocco: la risorsa è persa, la ricarica è a metà. Un'ultimate riprende metà risorsa e torna in 15 secondi.
- **Annullata** da chi lancia (X, o di nuovo lo stesso tasto dopo 0,2 secondi): la risorsa torna tutta, la spell è pronta dopo 1 secondo.
- Chi non si vede (fumo, buio, invisibile, dietro una colonna) non si può interrompere.
- I tempi stanno nella scheda di ogni spell. Ogni sottoclasse ha da quattro a sei spell normali castate, le ultimate vanno da 1,8 a 2,5 secondi.
- In rete il server fa partire una castata dopo aver aspettato il ritardo di chi si difende, fino a 150 millisecondi: una parata premuta in tempo sullo schermo vale.

## La lava come materia

- **Vita di un pezzo:** getto dalla mano, 3 secondi liquida (8 danni al secondo), 2 di crosta (la metà, e rallenta), poi roccia per 20 secondi. I numeri stanno in `Regole/Numeri.cs` e `Regole/Getto.cs`.
- **Contatto:** la colata che arriva scotta una volta, anche lungo il corpo allungato. Chi ci resta 1,5 secondi, o è dentro quando indurisce, viene saldato per 2 secondi: non si sposta ma casta, para e attacca. Poi per 4 secondi non può risuccedere.
- **Chi l'ha lanciata** non si scotta e non si salda. Nella propria lava calda non può nemmeno essere congelato.
- **Roccia:** ferma colpi e persone di chiunque, si calpesta, si scala, si impila fino a 6 metri. Ha 120 punti: i colpi pesanti ne tolgono il doppio. Se cede un pezzo cadono quelli sopra.
- **Reazioni:** le spell d'Acqua la induriscono in 0,4 secondi e alzano vapore che nasconde; quelle d'Aria la raffreddano tre volte più in fretta; Plasma, Cenere e il Pugno di magma riscaldano la roccia e la riportano liquida. La lava lanciata sulla roccia invece ci si posa sopra. La lava sul ghiaccio lo scioglie in vapore.
- **Forma:** `Regole/Sagoma.cs` dice per ogni punto a che altezza è la roccia. La usano regole, simulatore, collisioni (`Rete/FormeColata.cs`) e disegno (`Aspetto/Colata.cs`). Una forma nuova si aggiunge lì.
- **Velocità:** il gioco avviato con `-misura percorso.txt` riempie un duello di 40 colate e scrive quanti fotogrammi fa.

### Vedere gli effetti

`strumenti/duello-solo.sh` apre un duello contro un avversario fermo. Poi `strumenti/campo.sh` fotografa una spell di fianco e `strumenti/giostra.sh` ne mette molte in una foto sola.

## Come viaggia un colpo

1. Il giocatore preme. Il suo PC mostra subito la mossa e la manda al server.
2. Il server sa quando colpirà e annuncia la minaccia alla vittima, con l'istante di apertura e quello d'impatto.
3. Se la vittima è lontana, il server sposta in avanti tutta la finestra del suo ritardo, fino a 150 millisecondi. Così dura 0,4 secondi anche per lei.
4. All'impatto il server controlla chi è a portata, aspetta la risposta della vittima e applica danno ed effetti.

Misurato con 111 millisecondi di ritardo e riflessi di 200-280 millisecondi: 32 parate riuscite su 33.

## Prima del duello: la scelta

1. Si scelgono la sottoclasse, sei spell normali e un'ultimate tra tutte e dodici, e il tasto di ognuna. L'ultima scelta resta salvata su quel PC, una per sottoclasse.
2. Il PC manda la richiesta, il server la controlla: spell di un'altra sottoclasse, doppioni e numeri inventati vengono scartati.
3. Il duello comincia quando tutti hanno premuto Pronto, o dopo 60 secondi. In quel caso il server tiene le spell già scelte e completa il resto con il gruppo di base.
4. Personaggio e spell dell'avversario si scoprono solo quando parte il conto alla rovescia. Prima i dati non lasciano il server, quindi non si possono spiare. Fa eccezione chi si stava già allenando da solo: il personaggio che usava è visibile a chi entra.
5. Dopo ogni duello si torna a scegliere, con il set di prima già pronto.

Da soli si entra nell'arena ad allenarsi e con C si torna a scegliere. A duello cominciato non si cambia più.

## Regole scelte dove il documento non diceva nulla

- Solo il primo e il quinto colpo base hanno una finestra di difesa. Se il primo viene parato o schivato, la catena si spezza.
- Premere schivata quando non c'è nessun colpo in arrivo non fa nulla. Premere dopo l'avviso ma prima della finestra la fa perdere.
- Una parata negli ultimi 0,05 secondi è perfetta: chi ha colpito resta scoperto per mezzo secondo.
- Con un sovraccarico anche una castata parte in 0,4 secondi.
- Mentre casta, chi lancia da vicino rallenta del 20%, gli altri del 50%.
- I controlli ripetuti si contano finché non passano 8 secondi senza subirne.
- Le spinte arrivano a metà contro chi ha tutta la vita e per intero contro chi è quasi a zero.
- Pozze, strisce, cadute dall'alto e danno nel tempo non si parano: bisogna spostarsi.
- Gelo contagioso nell'1v1 lascia il terreno gelato attorno al bersaglio.
- Contagio nell'1v1 rinnova le maledizioni sul bersaglio. Legame di vita nell'1v1 fa pagare all'avversario legato metà del danno che ti fa.
- Le spell che non costano nulla (potere oscuro e di luce) si ricaricano in base a quante se ne portano: con sei spell il 70% più piano, con tre il 15% più in fretta.
- Silenzio, cecità, paura e comandi invertiti seguono la regola dei controlli ripetuti, ma non il limite di 2 secondi: quello vale per i blocchi totali.
- Una corsa in avanti si ferma prima del margine. Dopo una spinta resta al massimo la velocità di una corsa.
- I raggi del Prisma rimbalzano anche sui margini del foglio.
- Ridisegna cancella ciò che le spell hanno lasciato a terra, non gli ostacoli fissi dell'arena.

## Colpi critici e Fulminato

- **Critici:** ogni colpo diretto andato a segno ha il 30% di fare una volta e mezza il danno, per tutte le sottoclassi. Non valgono per i danni nel tempo, le combo e i colpi parati. Li decide il server (`Combattimento.Infliggi`).
- **Fulminato:** i colpi del Fulmine riempiono una barra gialla da sei tacche; una spell ne vale due, un colpo base o un fulmine in più una. Se passano 4 secondi senza colpi si svuota. Piena, dà lo stato Fulminato per 6 secondi: ogni secondo c'è il 30% di restare immobili per 0,6 secondi, e il lancio in corso si interrompe. Una purificazione lo toglie. Finito lo stato, per altri 6 secondi la barra non si riempie.
- **Scheletro:** un critico del Fulmine, o una scossa, mostra le ossa in bianco e nero (`Aspetto/Scheletro.cs`). Con "riduci i lampi" non si alterna.
- **Saette:** `Aspetto/Folgori.cs` le disegna tutte in una forma sola.

I numeri stanno in `Regole/Numeri.cs`. I critici alzano il danno medio del 15%, quindi le tarature in `Schede.cs` sono state rifatte per tenere i duelli a 90 secondi.
