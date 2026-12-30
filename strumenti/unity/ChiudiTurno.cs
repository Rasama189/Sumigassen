// Solo per le prove: in ogni incontro in corso fa abbandonare un computer, così si passa subito al turno dopo.
int n = 0;
foreach (var i in Sumi.Rete.IncontroInRete.Tutti)
{
    if (i.Fase != Sumi.Rete.Fase.InCorso) continue;
    foreach (var p in Sumi.Rete.PersonaggioInRete.Tutti)
        if (p.Incontro == i.Stato.numero && p.Bot != null) { p.ImpostaAssenza(1); n++; break; }
}
return n;
