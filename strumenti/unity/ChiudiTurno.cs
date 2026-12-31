// Solo per le prove: in ogni incontro in corso fa abbandonare un computer, o tutta una squadra di soli computer, così si passa subito al turno dopo.
int n = 0;
foreach (var i in Sumi.Rete.IncontroInRete.Tutti)
{
    if (i.Fase != Sumi.Rete.Fase.InCorso) continue;
    var dentro = new System.Collections.Generic.List<Sumi.Rete.PersonaggioInRete>();
    foreach (var p in Sumi.Rete.PersonaggioInRete.Tutti) if (p.Incontro == i.Stato.numero) dentro.Add(p);
    if (!i.ASquadre) { var solo = dentro.Find(p => p.Bot != null); if (solo != null) { solo.ImpostaAssenza(1); n++; } continue; }
    for (int q = 1; q <= 2; q++)
    {
        var loro = dentro.FindAll(p => p.Squadra == q);
        if (loro.Exists(p => p.Bot == null)) continue;
        foreach (var p in loro) p.ImpostaAssenza(1);
        n++;
        break;
    }
}
return n;
