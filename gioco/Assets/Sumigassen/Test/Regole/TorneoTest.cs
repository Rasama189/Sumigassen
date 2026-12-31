using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sumi.Regole.Test
{
    public class TabelloneTest
    {
        [Test] public void DaSediciNeRestaUno()
        {
            var caso = new Random(2);
            for (int giro = 0; giro < 200; giro++)
            {
                var t = new Tabellone();
                var fuori = new HashSet<int>();
                for (int turno = 1; turno <= Tabellone.Turni; turno++)
                {
                    Assert.That(t.TurnoFinito(turno), Is.False);
                    for (int k = 0; k < Tabellone.QuantiIncontri(turno); k++)
                    {
                        int i = Tabellone.PrimoIncontro(turno) + k;
                        (int a, int b) = t.Sfidanti(i);
                        Assert.That(a >= 0 && b >= 0 && a != b && !fuori.Contains(a) && !fuori.Contains(b), $"incontro {i}");
                        Assert.That(Tabellone.IncontroDi(a, turno) == i && Tabellone.IncontroDi(b, turno) == i);
                        int vince = caso.Next(2) == 0 ? a : b;
                        t.Segna(i, vince);
                        fuori.Add(vince == a ? b : a);
                        Assert.That(t.UscitoAl(vince == a ? b : a), Is.EqualTo(turno));
                        Assert.That(t.UscitoAl(vince), Is.EqualTo(0));
                    }
                    Assert.That(t.TurnoFinito(turno));
                }
                Assert.That(fuori.Count, Is.EqualTo(15));
                Assert.That(fuori.Contains(t.Campione), Is.False);
            }
        }

        [Test] public void NonSiSegnaDueVolteNeChiNonGioca()
        {
            var t = new Tabellone();
            t.Segna(0, 1);
            bool rifiuta(Action a) { try { a(); return false; } catch (Exception) { return true; } }
            Assert.That(rifiuta(() => t.Segna(0, 0)));
            Assert.That(rifiuta(() => t.Segna(1, 7)));
            Assert.That(rifiuta(() => t.Segna(8, 1)), "i quarti non sono ancora decisi: manca un avversario");
        }

        [Test] public void SiVedonoIPossibiliAvversari()
        {
            var t = new Tabellone();
            Assert.That(t.ProssimiAvversari(0, 1), Is.EqualTo(new[] { 1 }));
            Assert.That(t.ProssimiAvversari(0, 2), Is.EqualTo(new[] { 2, 3 }));
            t.Segna(1, 3);
            Assert.That(t.ProssimiAvversari(0, 2), Is.EqualTo(new[] { 3 }));
        }

        [Test] public void GliAmiciSiIncontranoTardi()
        {
            Assert.That(Tabellone.OrdineDeiPosti.OrderBy(x => x), Is.EqualTo(Enumerable.Range(0, 16)));
            int TurnoDIncontro(int a, int b) { for (int t = 1; ; t++) if (Tabellone.IncontroDi(a, t) == Tabellone.IncontroDi(b, t)) return t; }
            int[] p = Tabellone.OrdineDeiPosti;
            Assert.That(TurnoDIncontro(p[0], p[1]), Is.EqualTo(4), "in due ci si trova solo in finale");
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) Assert.That(TurnoDIncontro(p[i], p[j]), Is.GreaterThanOrEqualTo(3), "in quattro non prima della semifinale");
            for (int i = 0; i < 8; i++) for (int j = i + 1; j < 8; j++) Assert.That(TurnoDIncontro(p[i], p[j]), Is.GreaterThanOrEqualTo(2), "in otto mai agli ottavi");
        }
    }

    public class CamminoTest
    {
        static readonly Sottoclasse[] Tutte = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));
        static Spell Superiore(Sottoclasse s) => Schede.Di(s).First(x => x.superiore);

        [Test] public void LeSpellCresconoComeNelDocumento()
        {
            var normale = new Cammino();
            var anticipato = new Cammino { anticipo = true };
            Assert.That(new[] { 1, 2, 3, 4 }.Select(t => RegoleTorneo.NormaliConcesse(t, normale)), Is.EqualTo(new[] { 3, 4, 5, 6 }));
            Assert.That(new[] { 1, 2, 3, 4 }.Select(t => RegoleTorneo.NormaliConcesse(t, anticipato)), Is.EqualTo(new[] { 3, 4, 4, 6 }));
        }

        [Test] public void LUltimateSuperioreSiAnticipaOSiPrendeInFinale()
        {
            Spell u = Superiore(Sottoclasse.Lava);
            for (int t = 1; t <= 4; t++)
            {
                Assert.That(RegoleTorneo.Disponibile(u, t, default, true), Is.False, "nemmeno vincendo bene");
                Assert.That(RegoleTorneo.Disponibile(u, t, new Cammino { anticipo = true }, false), Is.EqualTo(t >= 2));
                Assert.That(RegoleTorneo.Disponibile(u, t, new Cammino { finale = (int)Potenziamento.UltimateSuperiore }, false), Is.EqualTo(t == 4));
            }
        }

        [Test] public void ChiAnticipaRinunciaAlPotenziamentoFinale()
        {
            var prima = new Cammino { strada = 1, passo = 1, anticipo = true };
            Cammino c = RegoleTorneo.Ripulisci(new Cammino { strada = 1, passo = 1, anticipo = false, finale = (int)Potenziamento.Danno }, prima, 4);
            Assert.That(c.anticipo, "non si torna indietro");
            Assert.That(c.finale, Is.EqualTo(0));
            Assert.That(RegoleTorneo.Completa(c, Sottoclasse.Lava, 4).finale, Is.EqualTo(0));
        }

        [Test] public void NonSiAnticipaDopoIQuartiESiRestaSullaPropriaStrada()
        {
            var prima = new Cammino { strada = 2 };
            Cammino c = RegoleTorneo.Ripulisci(new Cammino { strada = 3, passo = 2, anticipo = true }, prima, 3);
            Assert.That((c.strada, c.passo, c.anticipo), Is.EqualTo((2, 2, false)));
            Assert.That(RegoleTorneo.Ripulisci(new Cammino { strada = 3, passo = 2, finale = 3, anticipo = true }, default, 1), Is.EqualTo(default(Cammino)));
        }

        [Test] public void LeSpellAvanzateSiSbloccanoAUnTurnoAllaVolta([ValueSource(nameof(Tutte))] Sottoclasse s)
        {
            int Libere(int t, bool bene) => Schede.Di(s).Count(x => !x.Ultimate && RegoleTorneo.Disponibile(x, t, default, bene));
            Assert.That(new[] { 1, 2, 3, 4 }.Select(t => Libere(t, false)), Is.EqualTo(new[] { 5, 7, 9, 10 }));
            Assert.That(new[] { 1, 2, 3, 4 }.Select(t => Libere(t, true)), Is.EqualTo(new[] { 7, 9, 10, 10 }));
        }

        [Test] public void QualsiasiCosaArriviIlServerHaUnaSceltaValida()
        {
            var caso = new Random(11);
            for (int i = 0; i < 4000; i++)
            {
                int turno = caso.Next(1, 5);
                Sottoclasse chi = Tutte[caso.Next(Tutte.Length)];
                Cammino prima = RegoleTorneo.Ripulisci(Cammino.Da(caso.Next()), default, Math.Max(1, turno - 1));
                Cammino c = RegoleTorneo.Completa(RegoleTorneo.Ripulisci(Cammino.Da(caso.Next(int.MinValue, int.MaxValue)), prima, turno), chi, turno);
                bool bene = caso.Next(2) == 0;
                Scelta s = RegoleTorneo.Riempi(Scelta.Da(caso.Next(-2, 20), caso.Next(int.MinValue, int.MaxValue)), chi, turno, c, bene);
                Verifica(s, chi, turno, c, bene);
            }
        }

        static void Verifica(Scelta s, Sottoclasse chi, int turno, Cammino c, bool bene)
        {
            Assert.That(s.sottoclasse, Is.EqualTo(chi));
            Assert.That(s.QuanteNormali, Is.EqualTo(RegoleTorneo.NormaliConcesse(turno, c)), $"{chi} turno {turno}");
            var id = Enumerable.Range(1, 7).Select(p => s.set[p]).Where(x => x != 0).ToList();
            Assert.That(id.Distinct().Count(), Is.EqualTo(id.Count));
            foreach (int x in id) Assert.That(RegoleTorneo.Disponibile(Schede.Trova(x), turno, c, bene), $"{Schede.Trova(x).nome} al turno {turno}");
            Assert.That(Schede.Trova(s.set.s7)?.Ultimate == true);
        }

        [Test] public void IlComputerCresceSecondoLeRegole()
        {
            var caso = new Random(4);
            for (int i = 0; i < 500; i++)
            {
                Sottoclasse chi = Tutte[caso.Next(Tutte.Length)];
                Cammino prima = default;
                for (int t = 1; t <= 4; t++)
                {
                    (Scelta s, Cammino c) = RegoleTorneo.ACaso(caso, chi, t, prima, false);
                    Verifica(s, chi, t, c, false);
                    Assert.That(RegoleTorneo.Ripulisci(c, prima, t), Is.EqualTo(c));
                    if (t >= 2) Assert.That(c.strada, Is.Not.EqualTo(0));
                    if (t >= 3) Assert.That(c.passo, Is.Not.EqualTo(0));
                    if (t == 4) Assert.That(c.anticipo != (c.finale != 0), "o l'uno o l'altro");
                    prima = c;
                }
            }
        }

        [Test] public void IlCodiceDelCamminoSiRilegge()
        {
            for (int i = 0; i < 256; i++) { Cammino c = Cammino.Da(i); Assert.That(Cammino.Da(c.Codice), Is.EqualTo(c)); }
        }

        [Test] public void ITalentiSiSentono()
        {
            var d = new DuelloFinto();
            d.a.doti = RegoleTorneo.DotiDi(new Cammino { strada = 1, passo = 1 });
            var c = d.Verso(d.a, d.b);
            c.attacca = true;
            d.Passo(c);
            d.Aspetta(0.6f);
            Assert.That(d.dannoAB, Is.EqualTo(10f * 1.3f * 1.06f).Within(0.01f));

            var v = new Combattente(1, Sottoclasse.Lava, default) { doti = RegoleTorneo.DotiDi(new Cammino { strada = 2, finale = (int)Potenziamento.Vita }) };
            v.Ricomincia();
            Assert.That(v.s.vita, Is.EqualTo(Numeri.Vita * 1.17f).Within(0.1f));
        }

        [Test] public void IlTalentoAnnullaLaDebolezza()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Lava);
            d.b.doti.senzaDebolezza = true;
            var c = d.Verso(d.a, d.b);
            c.attacca = true;
            d.Passo(c);
            d.Aspetta(0.6f);
            Assert.That(d.dannoAB, Is.EqualTo(10f).Within(0.01f));
        }

        [Test] public void VincereBeneVuolDireUnOroODueArgenti()
        {
            List<int> I(float durata, float subiti = 100, int ultimate = 1, float vita = 0.5f) => Medaglie.DelMatch(new Fatti { vinto = true, subiti = subiti, ultimate = ultimate, vita = vita, durata = durata });
            Assert.That(Medaglie.VintoBene(I(90)), Is.False);
            Assert.That(Medaglie.VintoBene(I(55)), Is.False, "un solo argento");
            Assert.That(Medaglie.VintoBene(I(55, ultimate: 0)));
            Assert.That(Medaglie.VintoBene(I(25)));
            Assert.That(Medaglie.VintoBene(I(90, subiti: 0)));
        }
    }
}

namespace Sumi.Regole.Test
{
    /// <summary>Il torneo a otto squadre: tre turni sullo stesso tabellone, e una crescita più rapida.</summary>
    public class TorneoASquadreTest
    {
        static readonly int[] Taglie = { 1, 2, 3 };
        static readonly Sottoclasse[] Tutte = (Sottoclasse[])Enum.GetValues(typeof(Sottoclasse));

        [Test] public void DaOttoSquadreNeRestaUnaInTreTurni()
        {
            var caso = new Random(4);
            for (int giro = 0; giro < 200; giro++)
            {
                Tabellone t = Tabellone.PerSquadre;
                Assert.That(t.TurnoFinito(1), "gli ottavi non si giocano");
                for (int q = 0; q < Tabellone.Squadre; q++) Assert.That(t.UscitoAl(q * 2), Is.EqualTo(0));
                var dentro = new HashSet<int>(Enumerable.Range(0, 8).Select(q => q * 2));
                for (int turno = Tabellone.PrimoTurno(2); turno <= Tabellone.Turni; turno++)
                {
                    for (int k = 0; k < Tabellone.QuantiIncontri(turno); k++)
                    {
                        int i = Tabellone.PrimoIncontro(turno) + k;
                        (int a, int b) = t.Sfidanti(i);
                        Assert.That(a != b && dentro.Contains(a) && dentro.Contains(b), $"incontro {i}: {a} {b}");
                        Assert.That(t.ProssimiAvversari(a, turno), Is.EqualTo(new[] { b }));
                        int vince = caso.Next(2) == 0 ? a : b;
                        t.Segna(i, vince);
                        dentro.Remove(vince == a ? b : a);
                        Assert.That(t.UscitoAl(vince == a ? b : a), Is.EqualTo(turno));
                    }
                    Assert.That(t.TurnoFinito(turno));
                }
                Assert.That(dentro.Single(), Is.EqualTo(t.Campione));
            }
        }

        [Test] public void OgniPersonaHaUnPostoSullaSuaLinea([ValueSource(nameof(Taglie))] int taglia)
        {
            var visti = new List<int>();
            for (int linea = 0; linea < Tabellone.Partecipanti; linea += taglia > 1 ? 2 : 1)
                foreach (int posto in Tabellone.PostiDi(linea, taglia)) { visti.Add(posto); Assert.That(Tabellone.LineaDi(posto, taglia), Is.EqualTo(linea)); }
            Assert.That(visti, Is.EqualTo(Enumerable.Range(0, Tabellone.Posti(taglia))));
            Assert.That(Tabellone.Posti(taglia), Is.LessThanOrEqualTo(Tabellone.PostiMassimi));
            Assert.That(Tabellone.LineaDi(-1, taglia), Is.EqualTo(-1));
            Assert.That(Tabellone.PostiDi(-1, taglia), Is.Empty);
        }

        [Test] public void LeSquadreDiAmiciSiIncontranoTardi()
        {
            int Turno(int a, int b) { for (int t = 2; ; t++) if (Tabellone.IncontroDi(a * 2, t) == Tabellone.IncontroDi(b * 2, t)) return t; }
            int[] p = Tabellone.OrdineDelleSquadre;
            Assert.That(p.OrderBy(x => x), Is.EqualTo(Enumerable.Range(0, 8)));
            Assert.That(Turno(p[0], p[1]), Is.EqualTo(4));
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) Assert.That(Turno(p[i], p[j]), Is.GreaterThanOrEqualTo(3));
        }

        [Test] public void InFinaleSiHaTuttoAncheConUnTurnoInMeno()
        {
            Assert.That(new[] { 2, 3, 4 }.Select(t => RegoleTorneo.Crescita(t, true)), Is.EqualTo(new[] { 1, 2, 4 }));
            Assert.That(new[] { 1, 2, 3, 4 }.Select(t => RegoleTorneo.Crescita(t, false)), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            // Dal talento della semifinale alla finale: secondo passo e potenziamento si scelgono insieme.
            var prima = new Cammino { strada = 3 };
            Cammino c = RegoleTorneo.Ripulisci(new Cammino { strada = 1, passo = 2, finale = (int)Potenziamento.Vita }, prima, RegoleTorneo.Crescita(4, true));
            Assert.That((c.strada, c.passo, c.Finale), Is.EqualTo((3, 2, Potenziamento.Vita)));
            Cammino d = RegoleTorneo.Completa(prima, Sottoclasse.Lava, 4);
            Assert.That(d.passo != 0 && d.finale != 0, "chi non sceglie non resta indietro");
            Assert.That(Tabellone.DalTurno(2, true) + Tabellone.DalTurno(3, true) + Tabellone.DalTurno(4, true), Is.EqualTo("Dalla semifinaleDalla finaleDalla finale"));
        }

        [Test] public void IlComputerPortaLeComboSoloQuandoPuo([ValueSource(nameof(Tutte))] Sottoclasse s)
        {
            var caso = new Random(8);
            Cammino c = default;
            foreach (int crescita in new[] { 1, 2, 4 })
                for (int i = 0; i < 40; i++)
                {
                    (Scelta scelta, Cammino dopo) = RegoleTorneo.ACaso(caso, s, crescita, c, false);
                    Scelta con = RegoleTorneo.ConLeCombo(scelta, crescita, dopo, false);
                    Assert.That(con.QuanteNormali, Is.EqualTo(RegoleTorneo.NormaliConcesse(crescita, dopo)));
                    Assert.That(RegoleTorneo.Riempi(con, s, crescita, dopo, false), Is.EqualTo(con), "il server l'accetta com'è");
                    foreach (Spell x in new[] { TutteLeCombo.Reazione(s), TutteLeCombo.Infusione(s) })
                        Assert.That(con.PostoDi(x.id) != 0, Is.EqualTo(RegoleTorneo.Disponibile(x, crescita, dopo, false)), x.nome);
                }
        }

        [Test] public void IPuntiLegaContanoQuantiPostiErano()
        {
            Assert.That(Leghe.Punti(4, true, 24, 24), Is.EqualTo(60));
            Assert.That(Leghe.Punti(4, true, 16, 24), Is.LessThan(60));
            Assert.That(Leghe.Punti(4, true, 1, 24), Is.EqualTo(15));
        }
    }
}
