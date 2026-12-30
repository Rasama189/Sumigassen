// Prove del servizio degli account. Lo accende su una porta a parte, con una cartella nuova, e una portineria finta.
// Uso: node strumenti/prova-anagrafe.js      Prima: dotnet build -c Release server/anagrafe
const { spawn } = require('child_process'), net = require('net'), fs = require('fs'), os = require('os'), path = require('path');
const PORTA = 7991, PORTINERIA = 7990, base = `http://127.0.0.1:${PORTA}`;
const dati = fs.mkdtempSync(path.join(os.tmpdir(), 'anagrafe-'));
const exe = path.join(__dirname, '../server/anagrafe/bin/Release/net10.0/Anagrafe.exe');
let bene = 0, male = 0, servizio;
const domande = [];

function vero(cosa, si, extra) { if (si) bene++; else { male++; console.log('NO  ' + cosa, extra === undefined ? '' : JSON.stringify(extra)); } }
const attendi = ms => new Promise(r => setTimeout(r, ms));
async function chiama(metodo, dove, corpo, chi, chiave) {
  const h = { 'Content-Type': 'application/json' };
  if (chi) h.Authorization = 'Bearer ' + chi;
  if (chiave) h['X-Sumi-Chiave'] = chiave;
  const r = await fetch(base + dove, { method: metodo, headers: h, body: corpo === undefined ? undefined : JSON.stringify(corpo) });
  const t = await r.text();
  let j = null; try { j = JSON.parse(t); } catch { }
  return { c: r.status, j };
}
async function accendi() {
  servizio = spawn(exe, ['--dati', dati, '--porta', PORTA, '--portineria', `127.0.0.1:${PORTINERIA}`, '--attesa', '3'], { stdio: ['ignore', 'pipe', 'inherit'] });
  servizio.stdout.on('data', d => { if (/errore/.test(d)) console.log(String(d)); });
  for (let i = 0; i < 50; i++) { try { await fetch(base); return; } catch { await attendi(100); } }
  throw new Error('il servizio non si accende');
}
const spegni = () => new Promise(r => { servizio.once('exit', r); servizio.kill(); });
const numero = () => 'partita-' + Math.random().toString(36).slice(2, 12);

(async () => {
  const finta = net.createServer(s => s.on('data', d => { domande.push(String(d).trim()); s.end('OK KUMA42 7980 ' + String(d).trim().split(' ')[1] + '\n'); s.on('error', () => { }); })).listen(PORTINERIA, '127.0.0.1');
  await accendi();
  try {
    // ---------- conti ----------
    const leo = await chiama('POST', '/conti', { nome: 'Leo', parola: 'pennello-blu' });
    vero('si crea un conto', leo.c === 200 && leo.j.gettone.length === 64 && leo.j.profilo.nome === 'Leo', leo);
    vero('nasce con le cose di base e senza lega', leo.j.profilo.crediti === 0 && leo.j.profilo.indossa.length === 9 && !leo.j.profilo.singolo.piazzato);
    vero('il nome è già preso, anche in minuscolo', (await chiama('POST', '/conti', { nome: 'leo', parola: 'pennello-blu' })).c === 409);
    for (const [n, p] of [['Al', 'pennello-blu'], ['Bot 3', 'pennello-blu'], ['<b>ciao</b>', 'pennello-blu'], [' Mario', 'pennello-blu'], ['Mario', 'corta'], ['MarioRossi', 'mariorossi'], [null, 'pennello-blu'], ['Mario', null]])
      vero(`rifiuta ${n} / ${p}`, (await chiama('POST', '/conti', { nome: n, parola: p })).c === 400);
    const mia = await chiama('POST', '/conti', { nome: 'Mia', parola: 'matita-rossa' });
    const L = leo.j.gettone, M = mia.j.gettone, idL = leo.j.profilo.id, idM = mia.j.profilo.id;
    const suDisco = fs.readdirSync(path.join(dati, 'conti')).map(f => fs.readFileSync(path.join(dati, 'conti', f), 'utf8')).join();
    vero('su disco non ci sono né la parola né il gettone', !suDisco.includes('pennello-blu') && !suDisco.includes(L));
    vero('si entra da un altro PC', (await chiama('POST', '/accessi', { nome: 'LEO', parola: 'pennello-blu' })).c === 200);
    vero('non si entra con la parola sbagliata', (await chiama('POST', '/accessi', { nome: 'Leo', parola: 'pennello-blV' })).c === 401);
    vero('chi non esiste riceve la stessa risposta', (await chiama('POST', '/accessi', { nome: 'Nessuno', parola: 'x' })).j.motivo === 'Nome o parola d\'ordine sbagliati.');
    vero('senza gettone non si passa', (await chiama('GET', '/io')).c === 401 && (await chiama('GET', '/io', undefined, 'A'.repeat(64))).c === 401);
    for (let i = 0; i < 8; i++) await chiama('POST', '/accessi', { nome: 'Mia', parola: 'sbagliata' + i });
    vero('dopo otto tentativi si aspetta', (await chiama('POST', '/accessi', { nome: 'Mia', parola: 'matita-rossa' })).c === 429);

    // ---------- amici ----------
    vero('si chiede l\'amicizia', (await chiama('POST', '/amici', { nome: 'mia' }, L)).j.amici === false);
    vero('non a sé stessi, non a chi non c\'è', (await chiama('POST', '/amici', { nome: 'Leo' }, L)).c === 400 && (await chiama('POST', '/amici', { nome: 'Boh boh' }, L)).c === 404);
    vero('non si invita chi non è amico', (await chiama('POST', '/inviti', { id: idM, codice: 'KUMA42' }, L)).c === 403);
    let nM = (await chiama('POST', '/novita', { dove: 'nello studio' }, M)).j;
    vero('la richiesta arriva', nM.richieste.length === 1 && nM.richieste[0].nome === 'Leo', nM);
    vero('si accetta', (await chiama('POST', `/amici/${idL}/accetta`, undefined, M)).c === 200);
    let nL = (await chiama('POST', '/novita', { dove: 'nello studio' }, L)).j;
    vero('si vedono in linea', nL.amici.length === 1 && nL.amici[0].inLinea && nL.amici[0].dove === 'nello studio', nL);
    await chiama('POST', '/inviti', { id: idM, codice: 'KUMA42' }, L);
    nM = (await chiama('POST', '/novita', {}, M)).j;
    vero('l\'invito arriva col codice', nM.inviti.length === 1 && nM.inviti[0].codice === 'KUMA42' && nM.inviti[0].nome === 'Leo');

    // ---------- biglietti e partite ----------
    const chiave = fs.readFileSync(path.join(dati, 'chiave.txt'), 'utf8').trim();
    const b = (await chiama('POST', '/biglietto', undefined, L)).j.biglietto;
    vero('senza chiave il biglietto non si legge', (await chiama('POST', '/partite/verifica', { biglietto: b })).c === 401);
    const v = await chiama('POST', '/partite/verifica', { biglietto: b }, null, chiave);
    vero('il biglietto dice chi è', v.j.nome === 'Leo' && v.j.id === idL && v.j.aspetto === 100, v);
    vero('vale una volta sola', (await chiama('POST', '/partite/verifica', { biglietto: b }, null, chiave)).c === 404);
    const partita = (x, g) => ({ numero: numero(), modo: 'duello', umani: 2, classificata: true, giocatori: g, ...x });
    vero('un giocatore non racconta la partita di altri', (await chiama('POST', '/partite', partita({}, [{ id: idM, vinto: true }]), L)).c === 401);
    vero('con la chiave sbagliata nemmeno', (await chiama('POST', '/partite', partita({}, [{ id: idM, vinto: true }]), null, chiave.replace(/./, 'z'))).c === 401);
    const p1 = partita({}, [{ id: idL, vinto: true, medaglie: [1, 3, 11] }, { id: idM, vinto: false, medaglie: [48] }]);
    const e1 = await chiama('POST', '/partite', p1, null, chiave);
    vero('un duello dà crediti e medaglie', e1.j[0].crediti === 15 + 5 + 5 + 10 && e1.j[1].crediti === 5 + 5, e1);
    vero('la stessa partita non conta due volte', (await chiama('POST', '/partite', p1, null, chiave)).c === 409);
    vero('una medaglia che non si può ancora prendere fa rifiutare tutto', (await chiama('POST', '/partite', partita({}, [{ id: idL, medaglie: [56] }]), null, chiave)).c === 400);
    vero('i premi arrivano al giocatore una volta', (await chiama('POST', '/novita', {}, L)).j.premi.length === 1 && (await chiama('POST', '/novita', {}, L)).j.premi.length === 0);
    const am = await chiama('POST', '/partite', partita({}, [{ id: idL, vinto: true, medaglie: [2] }, { id: idM }]), L);
    vero('un\'amichevole ospitata vale la metà', am.c === 200 && am.j[0].crediti === 25 && am.j[0].punti === 0, am);
    for (let i = 0; i < 12; i++) await chiama('POST', '/partite', partita({}, [{ id: idL, vinto: true, medaglie: [2, 4] }]), L);
    vero('con un tetto al giorno', (await chiama('GET', '/io', undefined, L)).j.crediti === 35 + 200);

    // ---------- leghe ----------
    for (let i = 0; i < 5; i++) await chiama('POST', '/partite', partita({ modo: 'torneo', umani: 16 }, [{ id: idL, turno: 4, campione: true, medaglie: [36, 37] }, { id: idM, turno: 1, eliminatoDa: idL }]), null, chiave);
    let io = (await chiama('GET', '/io', undefined, L)).j, ioM = (await chiama('GET', '/io', undefined, M)).j;
    vero('cinque tornei danno la lega', io.singolo.nome === 'Carboncino III' && ioM.singolo.nome === 'Scarabocchio III', [io.singolo, ioM.singolo]);
    vero('le squadre sono una classifica a parte', !io.squadre.piazzato);
    vero('prima pagina una volta, di nuovo in piedi quattro', ioM.medaglie.find(m => m.id === 50).quante === 1 && ioM.medaglie.find(m => m.id === 51).quante === 4, ioM.medaglie);
    await chiama('POST', '/partite', partita({ modo: 'torneo', umani: 4 }, [{ id: idM, turno: 2, battuti: [idL] }]), null, chiave);
    vero('la rivincita', (await chiama('GET', '/io', undefined, M)).j.medaglie.some(m => m.id === 52));

    // ---------- negozio ----------
    vero('si compra e si indossa subito', (await chiama('POST', '/negozio/compra', { articolo: 103 }, L)).j.indossa[0] === 103);
    vero('non due volte', (await chiama('POST', '/negozio/compra', { articolo: 103 }, L)).c === 409);
    vero('non senza crediti', (await chiama('POST', '/negozio/compra', { articolo: 109 }, M)).c === 402);
    vero('non ciò che non esiste', (await chiama('POST', '/negozio/compra', { articolo: 9999 }, L)).c === 404);
    vero('non si usa ciò che non è suo', (await chiama('POST', '/negozio/usa', { articolo: 109 }, L)).c === 403);
    vero('si torna a quello di prima', (await chiama('POST', '/negozio/usa', { articolo: 100 }, L)).j.indossa[0] === 100);
    const prima = (await chiama('GET', '/io', undefined, L)).j.crediti;
    const insieme = await Promise.all([...Array(10)].map(() => chiama('POST', '/negozio/compra', { articolo: 301 }, L)));
    vero('dieci acquisti insieme si pagano una volta', insieme.filter(x => x.c === 200).length === 1 && (await chiama('GET', '/io', undefined, L)).j.crediti === prima - 60);

    // ---------- livello artista ----------
    // Lava 0, Ghiaccio 1, Fulmine 6, Ombra 14 sono semplici; Plasma 2 si compra dal livello 6, Warlock 12 dal 25.
    const ada = (await chiama('POST', '/conti', { nome: 'Ada', parola: 'gomma-pane' })).j, A = ada.gettone, idA = ada.profilo.id;
    vero('si nasce al livello 1 senza sottoclassi', ada.profilo.livello === 1 && ada.profilo.esperienza === 0 && ada.profilo.possedute === 0, ada.profilo);
    vero('senza le prime due non si entra in coda', (await chiama('POST', '/coda', { modo: 'duello' }, A)).c === 403);
    vero('non si compra prima di aver scelto', (await chiama('POST', '/artista/compra', { articolo: 1 }, A)).c === 403);
    for (const [x, y] of [[0, 0], [0, 12], [-1, 1], [0, 99]]) vero(`le prime due non possono essere ${x} e ${y}`, (await chiama('POST', '/artista/inizia', { prima: x, seconda: y }, A)).c === 400);
    vero('si scelgono le prime due', (await chiama('POST', '/artista/inizia', { prima: 0, seconda: 14 }, A)).j.possedute === (1 | 1 << 14));
    vero('una volta sola', (await chiama('POST', '/artista/inizia', { prima: 1, seconda: 6 }, A)).c === 409);
    vero('il livello 1 non basta per un\'altra', (await chiama('POST', '/artista/compra', { articolo: 1 }, A)).c === 403);
    const bA = (await chiama('POST', '/biglietto', undefined, A)).j.biglietto;
    vero('il biglietto dice cosa possiede', (await chiama('POST', '/partite/verifica', { biglietto: bA }, null, chiave)).j.possedute === (1 | 1 << 14));
    const d1 = await chiama('POST', '/partite', partita({}, [{ id: idA, vinto: true }]), null, chiave);
    vero('un duello vinto dà 60 di esperienza', d1.j[0].esperienza === 60 && d1.j[0].livello === 1 && d1.j[0].livelloPrima === 1, d1.j);
    const d2 = await chiama('POST', '/partite', partita({}, [{ id: idA, vinto: false }]), null, chiave);
    vero('al centesimo punto si sale', d2.j[0].livello === 2 && d2.j[0].livelloPrima === 1, d2.j);
    vero('chi abbandona non ne prende', (await chiama('POST', '/partite', partita({}, [{ id: idA, abbandono: true }]), null, chiave)).j[0].esperienza === 0);
    vero('da soli col computer vale metà', (await chiama('POST', '/partite', partita({ umani: 1 }, [{ id: idA, vinto: true }]), A)).j[0].esperienza === 30);
    vero('con un\'altra persona tutta', (await chiama('POST', '/partite', partita({}, [{ id: idA, vinto: true }]), A)).j[0].esperienza === 60);
    // 190 punti. Con un torneo vinto si arriva a 540: livello 3, che chiede 285.
    await chiama('POST', '/partite', partita({ modo: 'torneo', umani: 16 }, [{ id: idA, turno: 4, campione: true, medaglie: [36, 37] }]), null, chiave);
    let ioA = (await chiama('GET', '/io', undefined, A)).j;
    vero('un torneo vinto porta al livello 3', ioA.livello === 3 && ioA.esperienza === 540, ioA);
    vero('Plasma chiede il livello 6', (await chiama('POST', '/artista/compra', { articolo: 2 }, A)).c === 403);
    vero('ciò che non esiste non si compra', (await chiama('POST', '/artista/compra', { articolo: 40 }, A)).c === 404 && (await chiama('POST', '/artista/compra', { articolo: -3 }, A)).c === 404);
    const compere = await Promise.all([...Array(6)].map(() => chiama('POST', '/artista/compra', { articolo: 1 }, A)));
    const dopoA = (await chiama('GET', '/io', undefined, A)).j;
    vero('sei acquisti insieme si pagano una volta', compere.filter(x => x.c === 200).length === 1 && dopoA.crediti === ioA.crediti - 150 && dopoA.possedute === (1 | 2 | 1 << 14), [ioA.crediti, dopoA.crediti, dopoA.possedute]);
    if (dopoA.crediti < 150) vero('senza gocce non si compra', (await chiama('POST', '/artista/compra', { articolo: 6 }, A)).c === 402);

    // ---------- codice di recupero ----------
    vero('alla nascita si riceve il codice', /^[0-9A-Z]{5}(-[0-9A-Z]{5}){3}$/.test(ada.recupero), ada.recupero);
    const disco = () => fs.readdirSync(path.join(dati, 'conti')).map(f => fs.readFileSync(path.join(dati, 'conti', f), 'utf8')).join();
    vero('su disco il codice non c\'è', !disco().includes(ada.recupero) && !disco().includes(ada.recupero.replaceAll('-', '')));
    vero('un codice sbagliato non entra', (await chiama('POST', '/recupero', { nome: 'Ada', codice: 'AAAAA-AAAAA-AAAAA-AAAAA', parola: 'nuova-parola' })).c === 401);
    vero('la parola nuova deve essere buona', (await chiama('POST', '/recupero', { nome: 'Ada', codice: ada.recupero, parola: 'corta' })).c === 400);
    const scritto = ada.recupero.toLowerCase().replaceAll('-', ' ').replaceAll('0', 'o').replaceAll('1', 'l');
    const rec = await chiama('POST', '/recupero', { nome: 'ada', codice: scritto, parola: 'nuova-parola' });
    vero('il codice funziona anche scritto alla buona', rec.c === 200 && rec.j.profilo.id === idA && rec.j.recupero !== ada.recupero, rec);
    vero('le sessioni di prima sono chiuse', (await chiama('GET', '/io', undefined, A)).c === 401 && (await chiama('GET', '/io', undefined, rec.j.gettone)).c === 200);
    vero('vale la parola nuova, non la vecchia', (await chiama('POST', '/accessi', { nome: 'Ada', parola: 'gomma-pane' })).c === 401 && (await chiama('POST', '/accessi', { nome: 'Ada', parola: 'nuova-parola' })).c === 200);
    vero('il codice usato non vale più', (await chiama('POST', '/recupero', { nome: 'Ada', codice: ada.recupero, parola: 'altra-parola' })).c === 401);
    vero('per un codice nuovo serve la parola d\'ordine', (await chiama('POST', '/io/recupero', { parola: 'boh' }, rec.j.gettone)).c === 403);
    const altro = (await chiama('POST', '/io/recupero', { parola: 'nuova-parola' }, rec.j.gettone)).j.recupero;
    vero('se ne può chiedere un altro', altro && altro !== rec.j.recupero);
    for (let i = 0; i < 8; i++) await chiama('POST', '/recupero', { nome: 'Ada', codice: 'BBBBB' + i, parola: 'nuova-parola' });
    vero('dopo otto codici sbagliati si aspetta', (await chiama('POST', '/recupero', { nome: 'Ada', codice: altro, parola: 'nuova-parola' })).c === 429);

    // ---------- conti nati prima del livello artista ----------
    await spegni();
    for (const f of fs.readdirSync(path.join(dati, 'conti'))) { const p = path.join(dati, 'conti', f), j = JSON.parse(fs.readFileSync(p, 'utf8')); if (j.Nome === 'Mia') { for (const k of ['Esperienza', 'Personaggi', 'Recupero', 'EsperienzaAmichevoli']) delete j[k]; fs.writeFileSync(p, JSON.stringify(j)); } }
    await accendi();
    const vecchia = (await chiama('GET', '/io', undefined, M)).j;
    vero('un conto vecchio si apre al livello 1 con le sue gocce', vecchia.livello === 1 && vecchia.possedute === 0 && vecchia.crediti > 0 && !vecchia.haRecupero, vecchia);
    vero('e si può entrare con un codice solo se ce l\'ha', (await chiama('POST', '/recupero', { nome: 'Mia', codice: '', parola: 'nuova-parola' })).c === 401);
    await chiama('POST', '/artista/inizia', { prima: 0, seconda: 1 }, L); await chiama('POST', '/artista/inizia', { prima: 0, seconda: 1 }, M);

    // ---------- coda ----------
    vero('modalità sconosciuta', (await chiama('POST', '/coda', { modo: 'boh' }, L)).c === 400);
    await chiama('POST', '/coda', { modo: 'squadre2' }, L); await chiama('POST', '/coda', { modo: 'squadre2' }, M);
    await attendi(800);
    vero('in due su quattro si aspetta', (await chiama('POST', '/novita', {}, L)).j.coda.stanza === null && domande.length === 0);
    await attendi(3500);
    nL = (await chiama('POST', '/novita', {}, L)).j; nM = (await chiama('POST', '/novita', {}, M)).j;
    vero('poi si parte lo stesso, insieme', nL.coda?.stanza === 'KUMA42 7980 squadre2' && nM.coda?.stanza === nL.coda.stanza && domande.join() === 'CREA squadre2 2', [nL.coda, nM.coda, domande]);
    await chiama('DELETE', '/coda', undefined, L); await chiama('DELETE', '/coda', undefined, M);
    // Leghe lontane non si incontrano: Leo è Carboncino, Mia è Scarabocchio.
    await chiama('POST', '/coda', { modo: 'duello' }, L); await chiama('POST', '/coda', { modo: 'duello' }, M);
    await attendi(1200);
    vero('leghe lontane non si incontrano', (await chiama('POST', '/novita', {}, L)).j.coda.stanza === null);
    await chiama('DELETE', '/coda', undefined, L); await chiama('DELETE', '/coda', undefined, M);
    vero('si esce dalla coda', (await chiama('POST', '/novita', {}, L)).j.coda === null);

    // ---------- penalità ----------
    await chiama('POST', '/partite', partita({ modo: 'torneo', umani: 8 }, [{ id: idM, abbandono: true, turno: 1 }]), null, chiave);
    ioM = (await chiama('GET', '/io', undefined, M)).j;
    vero('chi abbandona aspetta dieci minuti', ioM.bloccatoPer > 580 && ioM.bloccatoPer <= 600 && (await chiama('POST', '/coda', { modo: 'duello' }, M)).c === 403, ioM.bloccatoPer);

    // ---------- riavvio ----------
    io = (await chiama('GET', '/io', undefined, L)).j;
    await spegni(); await accendi();
    const dopo = await chiama('GET', '/io', undefined, L);
    vero('dopo un riavvio c\'è tutto e si è ancora dentro', JSON.stringify(dopo.j) === JSON.stringify(io));

    // ---------- andarsene ----------
    vero('si esce', (await chiama('DELETE', '/accessi', undefined, M)).c === 200 && (await chiama('GET', '/io', undefined, M)).c === 401);
    vero('per cancellare serve la parola d\'ordine', (await chiama('POST', '/io/cancella', { parola: 'boh' }, L)).c === 403);
    vero('il conto si cancella', (await chiama('POST', '/io/cancella', { parola: 'pennello-blu' }, L)).c === 200 && (await chiama('GET', '/io', undefined, L)).c === 401);
    const resta = fs.readdirSync(path.join(dati, 'conti')).map(f => fs.readFileSync(path.join(dati, 'conti', f), 'utf8')).join();
    vero('e non ne resta traccia', !resta.includes(idL) && !resta.includes('Leo'), resta.includes(idL));
    vero('un corpo enorme viene rifiutato', [400, 413].includes((await chiama('POST', '/conti', { nome: 'x'.repeat(50000), parola: 'y' })).c));
  } finally {
    await spegni(); finta.close(); fs.rmSync(dati, { recursive: true, force: true });
    console.log(`${bene} riuscite, ${male} fallite`);
    process.exit(male ? 1 : 0);
  }
})();
