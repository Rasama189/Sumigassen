using System;
using System.Collections.Generic;
using System.Linq;
using Sumi.Regole;

namespace Sumi.Anagrafe
{
    /// <summary>Com'è andata a un giocatore, raccontato da chi ha ospitato la partita.</summary>
    public sealed class Risultato
    {
        public string Id { get; set; }
        public bool Vinto { get; set; }
        public bool Abbandono { get; set; }
        /// <summary>Le medaglie prese nei match, anche ripetute.</summary>
        public int[] Medaglie { get; set; } = Array.Empty<int>();
        // Solo nei tornei.
        public int Turno { get; set; }
        public bool Campione { get; set; }
        /// <summary>I conti che ha battuto e quello che lo ha eliminato.</summary>
        public string[] Battuti { get; set; } = Array.Empty<string>();
        public string EliminatoDa { get; set; }
    }

    public sealed class Partita
    {
        /// <summary>Un numero scelto da chi ospita: la stessa partita raccontata due volte conta una volta sola.</summary>
        public string Numero { get; set; }
        /// <summary>duello, squadre2, squadre3, torneo, torneo2, torneo3. Oppure primati: le medaglie dei migliori di un torneo, che si sanno solo alla fine.</summary>
        public string Modo { get; set; }
        public int Umani { get; set; }
        /// <summary>La stanza l'ha accesa la coda. Vale solo se lo dice il nostro server.</summary>
        public bool Classificata { get; set; }
        public Risultato[] Giocatori { get; set; } = Array.Empty<Risultato>();
    }

    /// <summary>Trasforma un risultato in crediti, medaglie, punti e penalità. Le quantità stanno nelle regole condivise.</summary>
    public static class Esiti
    {
        public const int MedaglieMassime = 80;

        public static bool Buona(Partita p) =>
            p?.Numero is { Length: > 7 and < 65 } && p.Modo is "duello" or "squadre2" or "squadre3" or "torneo" or "torneo2" or "torneo3" or "primati" && p.Umani is >= 1 and <= 24 && p.Giocatori is { Length: >= 1 and <= 24 }
            && p.Giocatori.All(g => g?.Id != null && g.Medaglie is { Length: <= MedaglieMassime } && g.Medaglie.All(m => Medaglie.Trova(m) is { piuAvanti: false }) && g.Turno is >= 0 and <= 4 && g.Battuti is { Length: <= 12 })
            && p.Giocatori.Select(g => g.Id).Distinct().Count() == p.Giocatori.Length;

        /// <summary>Applica il risultato al conto e restituisce cosa è cambiato, per mostrarlo a chi ha giocato.</summary>
        public static object Applica(Conto c, Partita p, Risultato r, bool classificata)
        {
            bool torneo = p.Modo is "torneo" or "torneo2" or "torneo3", inSquadra = p.Modo is not ("torneo" or "duello");
            var prese = new List<int>(r.Abbandono ? Array.Empty<int>() : r.Medaglie);
            if (torneo && !r.Abbandono)
                prese.AddRange(Medaglie.DelTorneo(new FattiTorneo
                {
                    // Quelle che dipendono dal torneo le ha già contate chi ospita; qui si aggiungono quelle che vivono nella storia del giocatore.
                    turno = 0, primoTorneo = c.Tornei == 0, uscitoAgliOttaviLaVoltaPrima = c.UltimoTurno == 1, rivincita = c.EliminatoDa != null && r.Battuti.Contains(c.EliminatoDa)
                }));

            // Chi abbandona non riceve crediti. I primati sono solo medaglie: la partita è già stata contata.
            bool primati = p.Modo == "primati";
            int crediti = r.Abbandono ? 0 : Premi.Medaglie(prese) + (primati ? 0 : torneo ? Premi.Torneo(Math.Max(1, r.Turno), r.Campione) : Premi.Partita(r.Vinto));
            int esperienza = r.Abbandono ? 0 : Artista.Esperienza(p.Modo, r.Vinto, Math.Max(1, r.Turno), r.Campione);
            if (!classificata)
            {
                if (c.GiornoAmichevoli != DateTime.UtcNow.Date) { c.GiornoAmichevoli = DateTime.UtcNow.Date; c.CreditiAmichevoli = c.EsperienzaAmichevoli = 0; }
                crediti = Premi.Amichevole(crediti, c.CreditiAmichevoli);
                c.CreditiAmichevoli += crediti;
                esperienza = Artista.Amichevole(esperienza, p.Umani, c.EsperienzaAmichevoli);
                c.EsperienzaAmichevoli += esperienza;
            }
            c.Crediti += crediti;
            int livelloPrima = Artista.Livello(c.Esperienza);
            c.Esperienza += esperienza;
            int livello = Artista.Livello(c.Esperienza);
            var nuove = new List<int>();
            foreach (int m in prese)
            {
                if (!c.Medaglie.TryGetValue(m, out int quante)) nuove.Add(m);
                c.Medaglie[m] = quante + 1;
            }

            if (primati) return new { id = c.Id, crediti, medaglie = prese, nuove, punti = 0, prima = "", dopo = "", esperienza, livelloPrima, livello, totale = c.Crediti };
            c.Partite++;
            if (r.Vinto || r.Campione) c.Vittorie++;
            string prima = null, dopo = null;
            int punti = 0;
            if (torneo)
            {
                c.Tornei++;
                if (r.Campione) c.TorneiVinti++;
                c.UltimoTurno = Math.Max(1, r.Turno);
                c.EliminatoDa = r.EliminatoDa;
            }
            if (classificata && p.Modo != "duello")
            {
                Classifica k = inSquadra ? c.Squadre : c.Singolo;
                prima = k.Nome;
                punti = r.Abbandono ? -20 : torneo ? Leghe.Punti(Math.Max(1, r.Turno), r.Campione, p.Umani, Coda.Posti(p.Modo)) : DiSquadra(r.Vinto, p);
                Muovi(k, punti);
                k.Bravura = torneo ? Leghe.Bravura(k.Bravura, 1000, Math.Max(1, r.Turno), r.Campione) : k.Bravura + (r.Vinto ? 16 : -16);
                dopo = k.Nome;
            }
            if (classificata) Punisci(c, r.Abbandono, torneo);
            return new { id = c.Id, crediti, medaglie = prese, nuove, punti, prima, dopo, esperienza, livelloPrima, livello, totale = c.Crediti };
        }

        // La classifica delle squadre si muove con i tornei e, meno, con ogni partita trovata in coda.
        static int DiSquadra(bool vinto, Partita p)
        {
            int posti = p.Modo == "squadre3" ? 6 : 4;
            return vinto ? Math.Max(1, 20 * Math.Clamp(p.Umani - 1, 1, posti - 1) / (posti - 1)) : -15;
        }

        static void Muovi(Classifica k, int punti)
        {
            if (k.Piazzato) { (k.Punti, k.Cuscinetto) = Leghe.Applica(k.Punti, k.Cuscinetto, punti); return; }
            k.Piazzamenti++;
            k.SommaPiazzamenti += punti;
            if (k.Piazzato) { k.Punti = Leghe.Partenza(k.SommaPiazzamenti); k.Cuscinetto = Leghe.Cuscinetto; }
        }

        static void Punisci(Conto c, bool abbandono, bool torneo)
        {
            if (abbandono)
            {
                c.LivelloPenalita++;
                c.TorneiDaPenalita = 0;
                c.BloccatoFino = DateTime.UtcNow + Penalita.Attesa(c.LivelloPenalita);
                return;
            }
            if (!torneo || c.LivelloPenalita == 0 || ++c.TorneiDaPenalita < Penalita.TorneiPerScendere) return;
            c.TorneiDaPenalita = 0;
            c.LivelloPenalita--;
        }
    }
}
