// Copia in Schede.cs le tarature stampate dal comando "tara" del simulatore: node applica-taratura.js uscita.txt
const fs = require('fs'), path = require('path');
const file = path.join(__dirname, '../gioco/Assets/Sumigassen/Regole/Spell/Schede.cs');
let schede = fs.readFileSync(file, 'utf8'), n = 0;
for (const riga of fs.readFileSync(process.argv[2], 'utf8').split('\n')) {
  const m = riga.trim().match(/^([A-Za-z]+) (\d\.\d\d)$/);
  if (m) schede = schede.replace(new RegExp(`(Metti\\(Sottoclasse\\.${m[1]},[^\\n]*?(?:true|false), )[\\d.]+f`), (_, a) => { n++; return a + m[2] + 'f'; });
}
fs.writeFileSync(file, schede);
console.log(n + ' tarature applicate');
