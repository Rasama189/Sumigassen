// Solo per le prove: la pausa tra i turni del torneo finisce subito.
var t = Sumi.Rete.TorneoInRete.Attuale;
if (t == null || t.Fase != Sumi.Rete.FaseTorneo.Pausa) return "non è in pausa";
typeof(Sumi.Rete.TorneoInRete).GetMethod("CambiaFase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
    .Invoke(t, new object[] { Sumi.Rete.FaseTorneo.Pausa, Unity.Netcode.Netcode.Tick.TickIndexForValidTick + 30 });
return "fatto";
