var t = Sumi.Rete.TorneoInRete.Attuale;
if (t == null) return "nessun torneo";
var s = t.Stato;
uint ora = Unity.Netcode.Netcode.Tick.TickIndexForValidTick;
string r = t.Fase + " turno " + s.turno + " mancano " + Sumi.Regole.Tempo.Mancano(s.fine, ora).ToString("0") + " s, arena " + s.arena + ", fps " + (1f / UnityEngine.Time.smoothDeltaTime).ToString("0") + "\n";
foreach (var i in Sumi.Rete.IncontroInRete.Tutti)
{
    r += "  incontro " + i.Stato.numero + " " + i.Fase + " " + i.Motivo + ": ";
    foreach (var p in Sumi.Rete.PersonaggioInRete.Tutti) if (p.Incontro == i.Stato.numero) r += p.Nome + "/" + p.Sottoclasse + " " + p.Combattente.vita.ToString("0") + "  ";
    r += "\n";
}
for (int i = t.ASquadre ? 8 : 0; i < 15; i++) if (s.tabellone.Giocato(i)) r += "  [" + i + "] vince " + string.Join("+", t.Linea(s.tabellone.Vincitore(i)).ConvertAll(p => p.Nome)) + "\n";
return r;
