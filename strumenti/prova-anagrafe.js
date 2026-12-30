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
