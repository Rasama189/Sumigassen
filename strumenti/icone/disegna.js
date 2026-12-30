// Compone le icone delle spell da un piccolo repertorio di segni e le scrive in IconeAltre.cs. Uso: node strumenti/icone/disegna.js
// Ogni voce è [segno, x, y, grandezza, giro in gradi, 's' se a tratto, larghezza relativa]. La griglia è 24 per 24.
const fs = require('fs'), path = require('path');
const giro = (n, r, da = -90) => Array.from({ length: n }, (_, i) => { const a = (da + i * 360 / n) * Math.PI / 180; return [r * Math.cos(a), r * Math.sin(a)]; });
const linea = (p, chiudi = true) => p.map((q, i) => (i ? 'L' : 'M') + q[0] + ' ' + q[1]).join('') + (chiudi ? 'Z' : '');
const stella = (n, dentro) => linea(Array.from({ length: n * 2 }, (_, i) => { const a = (-90 + i * 180 / n) * Math.PI / 180, r = i % 2 ? dentro : 1; return [r * Math.cos(a), r * Math.sin(a)]; }));
const cerchio = (x = 0, y = 0, r = 1) => { const k = r * 0.5523; return `M${x} ${y - r}C${x + k} ${y - r} ${x + r} ${y - k} ${x + r} ${y}C${x + r} ${y + k} ${x + k} ${y + r} ${x} ${y + r}C${x - k} ${y + r} ${x - r} ${y + k} ${x - r} ${y}C${x - r} ${y - k} ${x - k} ${y - r} ${x} ${y - r}Z`; };
const spira = (giri, senso = 1) => linea(Array.from({ length: Math.round(giri * 14) + 1 }, (_, i) => { const k = i / Math.round(giri * 14), a = senso * k * giri * 2 * Math.PI; return [k * Math.cos(a), k * Math.sin(a)]; }), false);
const raggi = (n, da, a) => giro(n, 1).map(([x, y]) => `M${x * da} ${y * da}L${x * a} ${y * a}`).join('');
const S = {
  cer: cerchio(), goc: 'M0 -1C0.5 -0.3 0.8 0.1 0.8 0.4C0.8 0.8 0.4 1 0 1C-0.4 1 -0.8 0.8 -0.8 0.4C-0.8 0.1 -0.5 -0.3 0 -1Z',
  fia: 'M0.05 -1C0.15 -0.5 0.75 -0.3 0.75 0.3C0.75 0.75 0.4 1 0 1C-0.4 1 -0.75 0.75 -0.75 0.3C-0.75 0 -0.5 -0.15 -0.45 -0.5C-0.25 -0.4 -0.15 -0.25 -0.12 0C0.05 -0.25 0.15 -0.55 0.05 -1Z',
  ful: 'M0.2 -1L-0.7 0.15L-0.05 0.15L-0.3 1L0.7 -0.2L0.05 -0.2Z', uom: cerchio(0, -0.72, 0.27) + 'M-0.45 -0.36L0.45 -0.36L0.45 0.3L0.25 0.3L0.25 1L-0.25 1L-0.25 0.3L-0.45 0.3Z',
  tes: 'M-0.8 -0.2C-0.8 -1.2 0.8 -1.2 0.8 -0.2L0.8 0.2L0.5 0.45L0.5 0.9L-0.5 0.9L-0.5 0.45L-0.8 0.2Z' + cerchio(-0.35, -0.12, 0.2) + cerchio(0.35, -0.12, 0.2) + 'M0 0.12L0.13 0.4L-0.13 0.4Z',
  occ: 'M-1 0C-0.5 -0.75 0.5 -0.75 1 0C0.5 0.75 -0.5 0.75 -1 0Z' + cerchio(0, 0, 0.32), pal: 'M-1 0C-0.5 -0.75 0.5 -0.75 1 0',
  man: 'M-0.6 1L-0.6 0.1L-0.95 -0.4L-0.68 -0.55L-0.36 -0.15L-0.36 -0.9L-0.12 -0.9L-0.08 -0.2L0.02 -1L0.24 -1L0.2 -0.2L0.45 -0.85L0.68 -0.75L0.46 0L0.8 -0.25L0.95 -0.02L0.52 0.5L0.52 1Z',
  scu: 'M0 -1L0.8 -0.7L0.8 0Q0.8 0.7 0 1Q-0.8 0.7 -0.8 0L-0.8 -0.7Z', st4: stella(4, 0.3), st5: stella(5, 0.42), st6: stella(6, 0.5), st8: stella(8, 0.6),
  spa: 'M0 -1L0.16 -0.7L0.16 0.45L0.45 0.45L0.45 0.62L0.12 0.62L0.12 1L-0.12 1L-0.12 0.62L-0.45 0.62L-0.45 0.45L-0.16 0.45L-0.16 -0.7Z',
  pug: 'M0 -1L0.28 -0.4L0.2 0.3L0.5 0.3L0.5 0.48L0.14 0.48L0.14 1L-0.14 1L-0.14 0.48L-0.5 0.48L-0.5 0.3L-0.2 0.3L-0.28 -0.4Z',
  cuo: 'M0 1C-0.8 0.35 -1 0 -1 -0.4C-1 -0.95 -0.3 -1.1 0 -0.5C0.3 -1.1 1 -0.95 1 -0.4C1 0 0.8 0.35 0 1Z', spi: spira(2.2), spj: spira(1.6, -1),
  ond: 'M-1 0Q-0.5 -0.7 0 0Q0.5 0.7 1 0', on2: 'M-1 0Q-0.66 -0.5 -0.33 0Q0 0.5 0.33 0Q0.66 -0.5 1 0', fre: 'M-1 0L1 0M0.35 -0.6L1 0L0.35 0.6', pnt: 'M-0.6 -1L0.6 0L-0.6 1',
  pun: 'M0 -1L0.6 1L-0.6 1Z', cri: 'M0 -1L0.5 0L0 1L-0.5 0Z', roc: 'M-0.9 0.4L-0.6 -0.5L0 -0.9L0.7 -0.6L0.95 0.2L0.4 0.85L-0.5 0.85Z',
  oss: 'M-0.95 -0.3C-0.95 -0.6 -0.55 -0.6 -0.55 -0.18L0.55 -0.18C0.55 -0.6 0.95 -0.6 0.95 -0.3C1.05 -0.1 1.05 0.1 0.95 0.3C0.95 0.6 0.55 0.6 0.55 0.18L-0.55 0.18C-0.55 0.6 -0.95 0.6 -0.95 0.3C-1.05 0.1 -1.05 -0.1 -0.95 -0.3Z',
  ane: 'M-0.6 -0.42L0.6 -0.42C1.05 -0.42 1.05 0.42 0.6 0.42L-0.6 0.42C-1.05 0.42 -1.05 -0.42 -0.6 -0.42Z', lun: 'M0.3 -1C-0.5 -0.8 -0.9 -0.4 -0.9 0.1C-0.9 0.7 -0.4 1 0.1 1C0.5 1 0.8 0.8 0.95 0.5C0.1 0.7 -0.4 -0.2 0.3 -1Z',
  sol: cerchio(0, 0, 0.52), rag: raggi(8, 0.72, 1), ra6: raggi(6, 0.5, 1), ra5: raggi(5, 0.55, 1),
  pes: 'M-1 0C-0.4 -0.6 0.3 -0.5 0.55 -0.08L1 -0.5L0.88 0L1 0.5L0.55 0.08C0.3 0.5 -0.4 0.6 -1 0Z' + cerchio(-0.55, -0.08, 0.1), pin: 'M-1 0.6Q-0.2 0.5 0.15 -1Q0.45 0 1 0.6Z',
  ten: 'M-0.3 1C-0.9 0.3 0.7 0.2 0.2 -0.4C-0.1 -0.8 -0.7 -0.4 -0.4 -0.05', nuv: 'M-0.95 0.5C-1.1 0 -0.7 -0.25 -0.45 -0.2C-0.4 -0.8 0.4 -0.8 0.5 -0.25C0.95 -0.3 1.1 0.3 0.85 0.5Z',
  cro: 'M-0.25 -1L0.25 -1L0.25 -0.25L1 -0.25L1 0.25L0.25 0.25L0.25 1L-0.25 1L-0.25 0.25L-1 0.25L-1 -0.25L-0.25 -0.25Z', arc: 'M-0.8 1L-0.8 -0.2C-0.8 -1.2 0.8 -1.2 0.8 -0.2L0.8 1', por: 'M-0.8 1L-0.8 -0.2C-0.8 -1.2 0.8 -1.2 0.8 -0.2L0.8 1Z',
  mar: 'M-0.8 -0.95L0.8 -0.95L0.8 -0.2L0.18 -0.2L0.18 1L-0.18 1L-0.18 -0.2L-0.8 -0.2Z', lam: 'M-1 0.7Q-0.4 -0.9 1 -0.9Q0.1 -0.3 -1 0.7Z', fru: 'M-1 0.8C-0.9 -0.2 -0.3 -0.6 0 -0.1C0.3 0.4 0.7 0.3 0.6 -0.2C0.5 -0.6 0.8 -0.9 1 -0.7',
  tri: 'M0 -0.9L1 0.85L-1 0.85Z', qua: 'M-1 -1L1 -1L1 1L-1 1Z', ret: 'M-1 -0.33L1 -0.33M-1 0.33L1 0.33M-0.33 -1L-0.33 1M0.33 -1L0.33 1', lin: 'M0 -1L0 1', ics: 'M-1 -1L1 1M1 -1L-1 1',
  med: 'M-0.9 0C-0.9 -1.2 0.9 -1.2 0.9 0Z', fil: 'M-0.6 0Q-0.9 0.5 -0.6 1M0 0Q0.3 0.5 0 1M0.6 0Q0.3 0.5 0.6 1', ali: 'M0 0.6C-0.5 0.2 -1 0.2 -1 -0.8C-0.6 -0.5 -0.3 -0.5 0 0C0.3 -0.5 0.6 -0.5 1 -0.8C1 0.2 0.5 0.2 0 0.6Z',
  mon: 'M-1 0.9L-0.2 -0.9L0.2 -0.3L0.45 -0.6L1 0.9Z', nev: 'M-0.46 -0.3L-0.2 -0.9L0.06 -0.5L-0.08 -0.2L-0.25 -0.4Z', col: 'M-0.5 -1L0.5 -1L0.35 -0.7L0.35 0.7L0.5 1L-0.5 1L-0.35 0.7L-0.35 -0.7Z', cor: 'M-0.9 0.7L-0.9 -0.6L-0.4 0L0 -0.9L0.4 0L0.9 -0.6L0.9 0.7Z',
  pol: 'M-0.1 -0.9L0.1 -0.9L0.1 -0.2C0.4 -0.9 1 -0.2 0.95 0.9C0.5 0.95 0.2 0.8 0.15 0.2L-0.15 0.2C-0.2 0.8 -0.5 0.95 -0.95 0.9C-1 -0.2 -0.4 -0.9 -0.1 -0.2Z', boc: 'M-1 -0.2C-0.5 -0.7 0.5 -0.7 1 -0.2C0.5 0.8 -0.5 0.8 -1 -0.2ZM-0.6 -0.15L-0.4 0.15L-0.2 -0.2L0 0.15L0.2 -0.2L0.4 0.15L0.6 -0.15C0.2 -0.35 -0.2 -0.35 -0.6 -0.15Z',
  tar: 'M-0.95 0.3C-0.9 -0.9 0.9 -0.9 0.95 0.3ZM-0.3 0.3L-0.15 -0.25L0.15 -0.25L0.3 0.3Z', mas: 'M-0.85 -0.8Q0 -0.5 0.85 -0.8Q0.9 0.6 0 1Q-0.9 0.6 -0.85 -0.8ZM-0.55 -0.25Q-0.35 -0.45 -0.1 -0.2Q-0.35 -0.05 -0.55 -0.25ZM0.55 -0.25Q0.35 -0.45 0.1 -0.2Q0.35 -0.05 0.55 -0.25Z',
  art: 'M-0.8 -0.9Q-0.2 0 -0.75 0.95Q-0.4 0 -0.8 -0.9ZM-0.1 -1Q0.5 0 -0.05 1Q0.25 0 -0.1 -1ZM0.6 -0.9Q1.2 0 0.65 0.95Q0.95 0 0.6 -0.9Z', cap: 'M0 -1Q0.9 -0.5 0.7 1L0.3 0.4L0 1L-0.3 0.4L-0.7 1Q-0.9 -0.5 0 -1Z', can: 'M-1 0.6L-0.7 -0.2L-0.95 -0.75L-0.4 -0.45L0.3 -0.45L0.95 -0.1L0.6 0.25L0 0.3L-0.2 0.8Z',
  num: 'M-0.6 -0.9L0.6 -0.9L0.1 0L0.6 0.9L-0.6 0.9L-0.1 0Z', ing: 'M-1 1L0 -1L1 1M-0.5 0L0.5 0', spr: 'M-0.9 -0.5L0 -1L0.9 -0.5L0.9 0.5L0 1L-0.9 0.5ZM-0.9 -0.5L0 0L0.9 -0.5M0 0L0 1', dop: 'M-1 -0.4L-0.2 -0.4L-0.2 0.4L-1 0.4ZM0.2 -0.4L1 -0.4L1 0.4L0.2 0.4Z'
};
const n = x => String(Math.round(x * 100) / 100);
function segno(nome, x, y, g, gradi = 0, largo = 1) {
  if (!S[nome]) throw 'segno ignoto ' + nome;
  const c = Math.cos(gradi * Math.PI / 180), s = Math.sin(gradi * Math.PI / 180);
  return S[nome].replace(/([MLCQZ])([^MLCQZ]*)/g, (_, k, resto) => {
    const v = resto.trim().split(/[\s,]+/).filter(Boolean).map(Number), f = [];
    for (let i = 0; i < v.length; i += 2) { const px = v[i] * g * largo, py = v[i + 1] * g; f.push(n(x + px * c - py * s), n(y + px * s + py * c)); }
    return k + f.join(' ');
  });
}
const elenco = require('./elenco.js');
const righe = [], viste = new Map();
for (const [base, nome, voci] of elenco) {
  righe.push(`            // ---------- ${nome} ----------`);
  voci.forEach(([titolo, ...segni], i) => {
    const pieni = segni.filter(q => q[5] !== 's').map(q => segno(q[0], q[1], q[2], q[3], q[4], q[6])).join(''), tratti = segni.filter(q => q[5] === 's').map(q => segno(q[0], q[1], q[2], q[3], q[4], q[6])).join('');
    const icona = pieni + (tratti ? '|' + tratti : '');
    if (viste.has(icona)) throw `${titolo} è uguale a ${viste.get(icona)}`;
    viste.set(icona, titolo);
    righe.push(`            // ${titolo}`, `            [${base + i + 1}] = "${icona}",`);
  });
  if (voci.length !== 12) throw nome + ' ne ha ' + voci.length;
}
const cs = `using System.Collections.Generic;

namespace Sumi.Interfaccia
{
    // Scritto da strumenti/icone/disegna.js: per cambiare un'icona si cambia strumenti/icone/elenco.js e si rilancia.
    public static partial class IconeSpell
    {
        static readonly Dictionary<int, string> altre = new()
        {
${righe.join('\n')}
        };
    }
}
`;
fs.writeFileSync(path.join(__dirname, '../../gioco/Assets/Sumigassen/Interfaccia/Pezzi/IconeAltre.cs'), cs.replace(/\n/g, '\r\n'));
// Le icone delle sottoclassi, nell'ordine dell'enum: stanno accanto alle barre e dicono chi si ha davanti.
const classi = require('./sottoclassi.js').map(([nome, ...segni]) => {
  const parte = tratto => segni.filter(q => (q[5] === 's') === tratto).map(q => segno(q[0], q[1], q[2], q[3], q[4], q[6])).join('');
  return [nome, parte(false) + (parte(true) ? '|' + parte(true) : '')];
});
fs.writeFileSync(path.join(__dirname, '../../gioco/Assets/Sumigassen/Interfaccia/Pezzi/IconeSottoclassi.cs'), `using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Interfaccia
{
    /// <summary>Un'icona per sottoclasse. Scritto da strumenti/icone/disegna.js: per cambiarne una si cambia strumenti/icone/sottoclassi.js e si rilancia.</summary>
    [NoAutoStaticsCleanup]
    public static class IconeSottoclassi
    {
        static readonly string[] tutte =
        {
${classi.map(([nome, i]) => `            // ${nome}\n            "${i}"`).join(',\n')}
        };

        public static string Di(Sottoclasse s) => (int)s >= 0 && (int)s < tutte.Length ? tutte[(int)s] : Icone.Vuoto;
    }
}
`.replace(/\n/g, '\r\n'));
if (process.argv[2]) {
  const svg = i => { const [p, t] = i.split('|'); return `<svg viewBox="0 0 24 24" width="66" height="66"><path d="${p}" fill="#15161c" fill-rule="evenodd"/>${t ? `<path d="${t}" fill="none" stroke="#15161c" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>` : ''}</svg>`; };
  let k = [...viste];
  fs.writeFileSync(process.argv[2].replace('.html', '-sottoclassi.html'), '<body style="background:#fbfaf5;font:14px sans-serif;display:flex;flex-wrap:wrap;width:760px">' + classi.map(([t, i]) => `<div style="width:120px;text-align:center;margin:6px 0">${svg(i)}<br>${t}</div>`).join('') + '</body>');
  fs.writeFileSync(process.argv[2], `<body style="margin:8px;background:#fbfaf5;font:9px sans-serif">` + elenco.map(([, nome], r) => `<div style="display:flex"><b style="width:70px">${nome}</b>${k.slice(r * 12, r * 12 + 12).map(([i, t]) => `<div style="width:88px;text-align:center">${svg(i)}<br>${t}</div>`).join('')}</div>`).join('') + '</body>');
}
console.log(viste.size + ' icone');
