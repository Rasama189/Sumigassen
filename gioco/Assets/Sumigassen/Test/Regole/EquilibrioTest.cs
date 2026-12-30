using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Duelli completi tra bot, con il movimento vero su un'arena piatta di 30 metri per 30.</summary>
    public class EquilibrioTest
    {
        public struct Esito { public int vincitore; public float durata; public bool caduta; public int castate, istantanee, fermate, saldature, rotte; public float inAlto; }

        public static Esito Gioca(Sottoclasse sa, SetSpell seta, Sottoclasse sb, SetSpell setb, int seme, float bravura = 0.6f, Doti dotiA = default, Doti dotiB = default, System.Action<Fatti, Fatti> racconta = null)
        {
            var arena = new Combattimento(new MondoPiatto(), seme);
            var c = new[] { new Combattente(1, sa, seta) { posizione = Vector3.back * 8f, bersaglio = 2 }, new Combattente(2, sb, setb) { posizione = Vector3.forward * 8f, bersaglio = 1 } };
            var bot = new[] { new Bot(bravura, seme), new Bot(bravura, seme + 7919) };
            var corsa = new StatoMovimento[2];
            (c[0].doti, c[1].doti) = (dotiA, dotiB);
            foreach (var x in c) x.Ricomincia();
            foreach (var x in c) arena.Aggiungi(x);

            uint inizio = 1000, ora = inizio;
            var visto = new uint[2];
            var fermato = new uint[2];
            int castate = 0, istantanee = 0, fermate = 0, saldature = 0, rotte = 0, inAlto = 0;
            var saldato = new uint[2];
            arena.Finita += e => { if (e.pezzo != null && e.pezzo.vita <= 0f) rotte++; };
            Cronaca cronaca = racconta != null ? new Cronaca(arena, 1, Elemento.Luce) : null;
            cronaca?.Comincia(inizio);
            Esito Fine(int vincitore, bool caduta)
            {
                if (cronaca != null)
                {
                    var f = cronaca.Chiudi(x => x.id == vincitore, vincitore == 0, caduta ? Motivo.Caduta : Motivo.Vita, _ => false);
                    racconta(f[c[0]], f[c[1]]);
                }
                return new()
                {
                vincitore = vincitore, durata = Mathf.Min(Numeri.DurataMatch, Tempo.Secondi(ora - inizio)), caduta = caduta, castate = castate, istantanee = istantanee, fermate = fermate,
                saldature = saldature, rotte = rotte, inAlto = 50f * inAlto / Mathf.Max(1, (int)(ora - inizio))
                };
            }
            while (Tempo.Secondi(ora - inizio) < Numeri.DurataMatch)
            {
                ora++;
                for (int i = 0; i < 2; i++)
                {
                    Combattente io = c[i], altro = c[1 - i];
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
                // I corpi non si attraversano.
                Vector3 d = c[1].posizione - c[0].posizione;
                d.y = 0f;
                if (Mathf.Abs(c[1].posizione.y - c[0].posizione.y) < 1.5f && d.magnitude < 0.8f && d.sqrMagnitude > 0.0001f) { Vector3 fuori = d.normalized * (0.8f - d.magnitude) / 2f; c[0].posizione -= fuori; c[1].posizione += fuori; }
                arena.Avanza(ora);
                cronaca?.Istante(ora);
                for (int i = 0; i < 2; i++)
                {
                    if (c[i].a.azione > 0 && c[i].a.inizio != visto[i]) { visto[i] = c[i].a.inizio; if (Schede.Trova(c[i].a.azione).Castata) castate++; else istantanee++; }
                    if (c[i].s.interrottoIstante != fermato[i]) { fermato[i] = c[i].s.interrottoIstante; fermate++; }
                    if (c[i].s.saldatoFino != saldato[i]) { saldato[i] = c[i].s.saldatoFino; saldature++; }
                    if (c[i].posizione.y > 0.25f) inAlto++;
                }
                foreach (Combattente x in c)
                {
                    if (x.teletrasporto is not { } dove) continue;
                    x.posizione = dove;
                    x.teletrasporto = null;
                }

                for (int i = 0; i < 2; i++)
                {
                    if (c[i].posizione.y < -4f) return Fine(2 - i, true);
                    if (!c[i].Vivo) return Fine(2 - i, false);
                }
            }
            return Fine(c[0].s.vita / c[0].VitaMassima > c[1].s.vita / c[1].VitaMassima ? 1 : 2, false);
        }

        public static string Riassumi(string nome, List<Esito> e)
        {
            var t = e.Select(x => x.durata).OrderBy(x => x).ToList();
            return $"{nome}: vince il primo {100f * e.Count(x => x.vincitore == 1) / e.Count:F0}%, durata media {t.Average():F0} s, 10%-90% {t[t.Count / 10]:F0}-{t[t.Count * 9 / 10]:F0} s, cadute {100f * e.Count(x => x.caduta) / e.Count:F0}%, tempo scaduto {100f * e.Count(x => x.durata >= Numeri.DurataMatch) / e.Count:F0}%";
        }

        static List<Esito> Molti(Sottoclasse a, Sottoclasse b, int quanti)
        {
            var esiti = new List<Esito>();
            for (int i = 0; i < quanti; i++)
            {
                // Metà con i set iniziali, metà con quelli avanzati, scambiando ogni volta il seme.
                bool avanzato = i % 2 == 1;
                esiti.Add(Gioca(a, avanzato ? Schede.SetAvanzato(a) : Schede.SetIniziale(a), b, avanzato ? Schede.SetAvanzato(b) : Schede.SetIniziale(b), 100 + i * 31));
            }
            return esiti;
        }

        [Test] public void IDuelliDuranoQuantoDevonoESonoEquilibrati()
        {
            var misti = Molti(Sottoclasse.Lava, Sottoclasse.Ghiaccio, 60);
            var lava = Molti(Sottoclasse.Lava, Sottoclasse.Lava, 24);
            var ghiaccio = Molti(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio, 24);
            string testo = string.Join("\n", Riassumi("Lava contro Ghiaccio", misti), Riassumi("Lava contro Lava", lava), Riassumi("Ghiaccio contro Ghiaccio", ghiaccio));
            float media = misti.Concat(lava).Concat(ghiaccio).Average(e => e.durata);
            Assert.That(media, Is.InRange(65f, 105f), testo);
            // Una coppia da sola può pendere: qui l'acqua batte il fuoco. Conta l'insieme, controllato in EquilibrioTuttiTest.
            Assert.That(100f * misti.Count(e => e.vincitore == 1) / misti.Count, Is.InRange(12f, 88f), testo);
        }
    }
}
