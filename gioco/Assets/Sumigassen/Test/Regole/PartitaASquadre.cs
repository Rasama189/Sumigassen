using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Partite intere tra squadre di computer, con lo stesso movimento dei duelli.</summary>
    public class PartitaASquadre
    {
        public struct Esito { public int squadra; public float durata; public int combo, infusioni, soffici, leggendarie, cadute; public float cureAiCompagni; public Motivo motivo; }

        public static Esito Gioca(Sottoclasse[] chi, SetSpell[] set, int seme, float bravura = 0.6f)
        {
            int perSquadra = chi.Length / 2;
            var arena = new Combattimento(new MondoPiatto(), seme);
            var c = new Combattente[chi.Length];
            var bot = new Bot[chi.Length];
            var corsa = new StatoMovimento[chi.Length];
            for (int i = 0; i < chi.Length; i++)
            {
                int squadra = i / perSquadra, posto = i % perSquadra;
                c[i] = new Combattente(i + 1, chi[i], set[i]) { squadra = squadra + 1, posizione = new Vector3((posto - (perSquadra - 1) / 2f) * 3f, 0f, squadra == 0 ? -8f : 8f) };
                bot[i] = new Bot(bravura, seme + i * 7919);
                arena.Aggiungi(c[i]);
            }
            var e = new Esito();
            arena.ComboFatta += (k, _, _, _, infusa) => { e.combo++; if (infusa) e.infusioni++; if (k.soffice) e.soffici++; if (k.leggendaria) e.leggendarie++; };
            var posizioni = new List<FineMatch.Posizione>();
            var caduti = new bool[chi.Length];
            for (uint ora = 1001; ; ora++)
            {
                for (int i = 0; i < c.Length; i++)
                {
                    Combattente io = c[i];
                    if (!io.Vivo) continue;
                    Combattente altro = bot[i].Scegli(io, arena.Combattenti, arena.Nemico, ora);
                    if (altro == null) continue;
                    io.bersaglio = altro.id;
                    ComandoCombattimento comando = bot[i].Decidi(io, altro, ora, out Vector3 direzione, out bool scatta);
                    Azioni.Avanza(ref io.a, io.s, comando, io.sottoclasse, io.set, ora, io.doti);
                    float distanza = Vector3.Distance(io.posizione, altro.posizione);
                    var r = new RichiestaMovimento
                    {
                        direzione = direzione, fronte = io.fronte, scatta = scatta, avvicina = distanza > 1.5f && distanza < 4f,
                        salta = bot[i].Salta, siAggrappa = bot[i].Aggrappato, pareteDavanti = CorpoFinto.Parete(arena, io.posizione, direzione)
                    };
                    Azioni.Vincola(ref r, io.a, io.s, ora, io.doti);
                    CorpoFinto.Muovi(arena, io, ref corsa[i], Movimento.Avanza(ref corsa[i], r, ParametriMovimento.Base, ora, Tempo.Istante));
                }
                for (int i = 0; i < c.Length; i++)
                    for (int j = i + 1; j < c.Length; j++)
                    {
                        Vector3 d = c[j].posizione - c[i].posizione;
                        d.y = 0f;
                        if (!c[i].Vivo || !c[j].Vivo || d.magnitude is >= 0.8f or < 0.01f) continue;
                        Vector3 fuori = d.normalized * (0.8f - d.magnitude) / 2f;
                        c[i].posizione -= fuori;
                        c[j].posizione += fuori;
                    }
                arena.Avanza(ora);
                posizioni.Clear();
                for (int i = 0; i < c.Length; i++)
                {
                    if (c[i].teletrasporto is { } dove) { c[i].posizione = dove; c[i].teletrasporto = null; }
                    if (c[i].Vivo && c[i].posizione.y < Arena.QuotaEliminazione) { caduti[i] = true; e.cadute++; c[i].s.vita = 0f; }
                    posizioni.Add(new FineMatch.Posizione { id = c[i].id, squadra = c[i].squadra, vita = c[i].s.vita / c[i].VitaMassima, danni = c[i].r.danni, caduto = caduti[i] });
                }
                float durata = Tempo.Secondi(ora - 1000);
                if (!FineMatch.DecidiSquadre(posizioni, durata >= Numeri.DurataMatch, out var fine)) continue;
                e.squadra = fine.squadra;
                e.motivo = fine.motivo;
                e.durata = durata;
                e.cureAiCompagni = c.Sum(x => x.curaCompagni);
                return e;
            }
        }

        /// <summary>Una partita con sottoclassi a caso. Restituisce anche chi c'era.</summary>
        public static (Esito, Sottoclasse[]) ACaso(int perSquadra, int seme)
        {
            var caso = new System.Random(seme);
            var tutte = (Sottoclasse[])System.Enum.GetValues(typeof(Sottoclasse));
            var chi = Enumerable.Range(0, perSquadra * 2).Select(_ => tutte[caso.Next(tutte.Length)]).ToArray();
            var set = chi.Select(s => TutteLeCombo.ConLeSue(caso.Next(2) == 0 ? Schede.SetIniziale(s) : Schede.SetAvanzato(s), s)).ToArray();
            return (Gioca(chi, set, seme * 31), chi);
        }

        [Test] public void IComputerGiocanoInSquadraEFannoCombo()
        {
            foreach (int n in new[] { 2, 3 })
            {
                var tutte = Enumerable.Range(0, 40).Select(i => ACaso(n, 100 + i).Item1).ToList();
                string testo = $"{n} contro {n}: durata {tutte.Average(e => e.durata):F0} s, combo {tutte.Average(e => e.combo):F1}, infuse {tutte.Average(e => e.infusioni):F1}, scaduti {tutte.Count(e => e.motivo == Motivo.Tempo)}";
                Assert.That(tutte.Average(e => e.durata), Is.InRange(60f, 150f), testo);
                Assert.That(tutte.Average(e => e.combo), Is.InRange(1f, 12f), testo);
                Assert.That(tutte.Count(e => e.infusioni > 0), Is.GreaterThan(3), testo);
                Assert.That(tutte.Count(e => e.squadra == 1), Is.InRange(10, 30), testo);
            }
        }
    }
}
