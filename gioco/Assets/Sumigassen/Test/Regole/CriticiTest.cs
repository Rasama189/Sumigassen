using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Colpi critici, uguali per tutti, e lo stato Fulminato del Fulmine.</summary>
    public class CriticiTest
    {
        static readonly int Scarica = Schede.Di(Sottoclasse.Fulmine)[0].id;

        static (int critici, float normale, float critico) Colpisci(Sottoclasse chi, int quanti)
        {
            var d = new DuelloFinto(chi, Sottoclasse.Vuoto);
            d.arena.critici = true;
            int n = 0;
            float normale = 0f, critico = 0f;
            for (int i = 0; i < quanti; i++)
            {
                d.b.s.vita = 750f;
                float prima = d.dannoAB;
                d.arena.ApplicaEffetti(d.a, d.b, new Effetti { danno = 40f }, Azioni.AttaccoBase, 1, Vector3.forward, false);
                float fatto = d.dannoAB - prima;
                if (d.b.s.colpitoCritico == 1) { n++; critico = fatto; } else normale = fatto;
            }
            return (n, normale, critico);
        }

        [Test] public void IlTrentaPerCentoDeiColpiFaUnaVoltaEMezza()
        {
            foreach (Sottoclasse s in new[] { Sottoclasse.Fulmine, Sottoclasse.Lava, Sottoclasse.Sacerdote })
            {
                (int n, float normale, float critico) = Colpisci(s, 4000);
                Assert.That(n / 4000f, Is.InRange(0.27f, 0.33f), s.ToString());
                Assert.That(critico / normale, Is.InRange(1.49f, 1.51f), s.ToString());
            }
        }

        [Test] public void IDanniNelTempoEIColpiParatiNonSonoCritici()
        {
            var d = new DuelloFinto(Sottoclasse.Lava, Sottoclasse.Vuoto);
            d.arena.critici = true;
            for (int i = 0; i < 300; i++)
            {
                float prima = d.dannoAB;
                d.b.s.vita = 750f;
                d.arena.Infliggi(d.a, d.b, 10f, false, 0);
                Assert.That(d.dannoAB - prima, Is.InRange(9.9f, 10.1f));
            }
        }

        [Test] public void ConLoStessoSemeLaSorteSiRipete() => Assert.That(Colpisci(Sottoclasse.Ombra, 200), Is.EqualTo(Colpisci(Sottoclasse.Ombra, 200)));

        // ---------- fulminato ----------

        static DuelloFinto Fulmine(Sottoclasse chi = Sottoclasse.Vuoto) => new(Sottoclasse.Fulmine, chi, 6f);
        static void Tocca(DuelloFinto d, int azione) { d.b.s.vita = 750f; d.arena.ApplicaEffetti(d.a, d.b, new Effetti { danno = 5f }, azione, 1, Vector3.forward, false); }

        [Test] public void TreSpellVicineFulminano()
        {
            DuelloFinto d = Fulmine();
            Tocca(d, Scarica); Tocca(d, Scarica);
            Assert.That(d.b.s.caricaFulmine, Is.EqualTo(4));
            Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.False);
            Tocca(d, Scarica);
            Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.True);
            Assert.That(d.b.s.stati[Stato.Fulminato] - d.ora, Is.EqualTo(Tempo.Istanti(6f)));
            Assert.That(d.b.s.caricaFulmine, Is.Zero);
        }

        [Test] public void ColpiLontaniNonSiSommano()
        {
            DuelloFinto d = Fulmine();
            Tocca(d, Scarica); Tocca(d, Scarica);
            d.Aspetta(Numeri.CaricaFulmineDura + 0.1f);
            Assert.That(d.b.s.caricaFulmine, Is.Zero);
            Tocca(d, Scarica);
            Assert.That(d.b.s.caricaFulmine, Is.EqualTo(2));
        }

        [Test] public void IColpiBaseCaricanoLaMeta()
        {
            DuelloFinto d = Fulmine();
            for (int i = 0; i < 5; i++) Tocca(d, Azioni.AttaccoBase);
            Assert.That(d.b.s.caricaFulmine, Is.EqualTo(5));
            Tocca(d, Azioni.AttaccoBase);
            Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.True);
        }

        [Test] public void SoloIlFulmineCaricaLaBarra()
        {
            var d = new DuelloFinto(Sottoclasse.Lava, Sottoclasse.Vuoto);
            for (int i = 0; i < 9; i++) Tocca(d, Schede.Di(Sottoclasse.Lava)[0].id);
            Assert.That(d.b.s.caricaFulmine, Is.Zero);
            Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.False);
        }

        static void Fulmina(DuelloFinto d) { for (int i = 0; i < 3; i++) Tocca(d, Scarica); }

        // Quante scosse prende in tutto lo stato, e quanto dura la più lunga.
        static int Scosse(DuelloFinto d)
        {
            int n = 0;
            uint prima = d.b.s.storditoFino;
            for (int i = 0; i < Tempo.Istanti(7f); i++)
            {
                d.Passo(new ComandoCombattimento(), new ComandoCombattimento());
                if (d.b.s.storditoFino == prima) continue;
                n++;
                Assert.That(d.b.s.storditoFino - d.ora, Is.LessThanOrEqualTo(Tempo.Istanti(Numeri.FulminatoBlocca)));
                prima = d.b.s.storditoFino;
            }
            return n;
        }

        [Test] public void OgniSecondoIlTrentaPerCentoPerSeiVolte()
        {
            // Trecento volte sei tiri: in media 1,8 scosse.
            DuelloFinto d = Fulmine();
            int totale = 0;
            for (int i = 0; i < 300; i++)
            {
                Fulmina(d);
                Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.True, $"giro {i}");
                int n = Scosse(d);
                Assert.That(n, Is.InRange(0, 6));
                totale += n;
                d.Aspetta(Numeri.FulminatoImmune);
            }
            Assert.That(totale / 300f, Is.InRange(1.6f, 2f));
        }

        [Test] public void PurificatoNonPrendePiuScosse()
        {
            for (int i = 0; i < 40; i++)
            {
                DuelloFinto d = Fulmine();
                for (int k = 0; k < i; k++) d.arena.ApplicaEffetti(d.a, d.b, new Effetti { danno = 1f }, 0, 1, Vector3.forward, false);
                d.Aspetta(Numeri.FulminatoDura + Numeri.FulminatoImmune + 7f);
                Fulmina(d);
                Assert.That(d.arena.Purifica(d.b), Is.True);
                Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.False);
                Assert.That(Scosse(d), Is.Zero);
            }
        }

        [Test] public void DopoSiRespiraPrimaDiEssereFulminatiDiNuovo()
        {
            DuelloFinto d = Fulmine();
            Fulmina(d);
            d.Aspetta(Numeri.FulminatoDura + 1f);
            Fulmina(d);
            Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.False);
            d.Aspetta(Numeri.FulminatoImmune);
            Fulmina(d);
            Assert.That(d.b.s.Ha(Stato.Fulminato, d.ora), Is.True);
        }

        [Test] public void ChiEInarrestabileNonSiFerma()
        {
            DuelloFinto d = Fulmine();
            Fulmina(d);
            d.b.s.stati[Stato.Inarrestabile] = d.ora + Tempo.Istanti(20f);
            Assert.That(Scosse(d), Is.Zero);
        }
    }
}
