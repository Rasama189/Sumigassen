// Solo per le prove: chi gioca nella seconda finestra ("Mia") viene eliminato, e i suoi compagni computer abbandonano. Serve quando in finale restano due persone.
var tutto = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
int n = 0;
foreach (var p in Sumi.Rete.PersonaggioInRete.Tutti)
{
    var i = Sumi.Rete.IncontroInRete.Trova(p.Incontro);
    if (p.Bot != null && p.Squadra == 2 && i != null && i.Fase == Sumi.Rete.Fase.InCorso) p.ImpostaAssenza(1);
    if (p.Nome != "Mia" || i == null || i.Fase != Sumi.Rete.Fase.InCorso) continue;
    var lei = i.Di(p);
    var infliggi = System.Array.Find(typeof(Sumi.Regole.Combattimento).GetMethods(tutto), x => x.Name == "Infliggi");
    foreach (var altro in i.Giudice.Combattenti)
    {
        if (altro == lei) continue;
        var valori = System.Array.ConvertAll(infliggi.GetParameters(), x => x.HasDefaultValue ? x.DefaultValue : null);
        valori[0] = altro; valori[1] = lei; valori[2] = 5000f; valori[3] = true; valori[4] = 101;
        infliggi.Invoke(i.Giudice, valori);
        // Lo stato vero sta nel personaggio: senza riscriverlo il colpo andrebbe perso.
        p.Scrivi(lei);
        n++;
    }
}
return n;
