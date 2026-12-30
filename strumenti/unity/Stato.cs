var s = Sumi.Rete.AvvioSessione.Attuale;
if (s == null) return "fermo";
var i = Sumi.Rete.IncontroInRete.Attuale;
string t = s.Stato + " [" + s.Avviso + "] " + s.Codice + " ";
if (i != null) t += i.Fase + " motivo " + i.Motivo + " vince " + i.Stato.vincitore;
foreach (var p in Sumi.Rete.PersonaggioInRete.Tutti)
    t += "\n  " + (p == Sumi.Rete.PersonaggioInRete.Locale ? "IO " : "   ") + p.Nome + " n" + p.Numero + " prop" + p.Proprietario + " inc" + p.Incontro + " " + p.Sottoclasse + " vita " + p.Combattente.vita + (p.Assente != 0 ? " ASSENTE" : "") + " " + p.transform.position;
return t;
