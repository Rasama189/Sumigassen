using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sumi.Regole.Test
{
    /// <summary>Il livello artista: esperienza, sottoclassi da sbloccare e prezzi.</summary>
    public class ArtistaTest
    {
        static readonly int[] Tutte = Enum.GetValues(typeof(Sottoclasse)).Cast<int>().ToArray();

        [Test] public void SiParteDalPrimoLivelloESiArrivaAlTrentesimo()
        {
            Assert.That(Artista.Livello(0), Is.EqualTo(1));
            Assert.That(Artista.Livello(99), Is.EqualTo(1));
            Assert.That(Artista.Livello(100), Is.EqualTo(2));
            Assert.That(Artista.Livello(284), Is.EqualTo(2));
            Assert.That(Artista.Livello(285), Is.EqualTo(3));
            Assert.That(Artista.Livello(37409), Is.EqualTo(29));
            Assert.That(Artista.Livello(37410), Is.EqualTo(30));
            Assert.That(Artista.Livello(int.MaxValue), Is.EqualTo(30));
            Assert.That(Artista.Livello(-5), Is.EqualTo(1));
        }

        [Test] public void LaBarraDelLivelloVaDaVuotaAPiena()
        {
            Assert.That(Artista.NelLivello(0), Is.EqualTo((0, 100)));
            Assert.That(Artista.NelLivello(100), Is.EqualTo((0, 185)));
            Assert.That(Artista.NelLivello(150), Is.EqualTo((50, 185)));
            Assert.That(Artista.NelLivello(37410), Is.EqualTo((0, 0)), "al massimo non c'è altro da riempire");
        }

        [Test] public void LeSempliciSonoUnaPerElemento()
        {
            Assert.That(Artista.Semplici.Select(s => Schede.ElementoDi((Sottoclasse)s)).Distinct().Count(), Is.EqualTo(6));
            Assert.That(Artista.Semplici.Length, Is.EqualTo(6));
        }

        [Test] public void OgniSottoclasseHaUnLivelloEUnPrezzo()
        {
            Assert.That(Artista.Quante, Is.EqualTo(Tutte.Length));
            foreach (int s in Tutte)
            {
                Assert.That(Artista.LivelloDi(s), Is.InRange(3, 25), ((Sottoclasse)s).ToString());
                Assert.That(Artista.PrezzoDi(s), Is.InRange(150, 450), ((Sottoclasse)s).ToString());
            }
            // Chi ne ha già due semplici spende 4500 gocce per tutte le altre.
            Assert.That(Tutte.Sum(Artista.PrezzoDi) - 2 * 150, Is.EqualTo(4500));
            Assert.That(Artista.LivelloDi((int)Sottoclasse.Warlock), Is.EqualTo(25));
            Assert.That(Artista.LivelloDi((int)Sottoclasse.Modellatore), Is.EqualTo(17));
        }

        [Test] public void PiuAvantiSiVaPiuCosta()
        {
            foreach (int a in Tutte) foreach (int b in Tutte)
                if (Artista.LivelloDi(a) < Artista.LivelloDi(b)) Assert.That(Artista.PrezzoDi(a), Is.LessThan(Artista.PrezzoDi(b)));
        }

        [Test] public void SiCominciaConDueSempliciDiverse()
        {
            int lava = (int)Sottoclasse.Lava, ombra = (int)Sottoclasse.Ombra, vuoto = (int)Sottoclasse.Vuoto;
            Assert.That(Artista.PrimeBuone(lava, ombra), Is.True);
            Assert.That(Artista.PrimeBuone(lava, lava), Is.False);
            Assert.That(Artista.PrimeBuone(lava, vuoto), Is.False);
            Assert.That(Artista.PrimeBuone(-1, 99), Is.False);
        }

        [Test] public void LInsiemeDiCioCheSiPossiede()
        {
            int mie = Artista.Insieme(new[] { (int)Sottoclasse.Lava, (int)Sottoclasse.PaladinoDelSole });
            Assert.That(Artista.Ha(mie, (int)Sottoclasse.Lava) && Artista.Ha(mie, (int)Sottoclasse.PaladinoDelSole), Is.True);
            Assert.That(Artista.Ha(mie, (int)Sottoclasse.Ghiaccio), Is.False);
            Assert.That(Artista.Ha(mie, -1) || Artista.Ha(mie, 40), Is.False);
            foreach (int s in Tutte) Assert.That(Artista.Ha(Artista.TutteQuante, s), Is.True);
            Assert.That(Artista.Insieme(null), Is.Zero);
            Assert.That(Artista.Ha(Artista.SenzaConto, (int)Sottoclasse.Lava) && Artista.Ha(Artista.SenzaConto, (int)Sottoclasse.Ghiaccio), Is.True);
            Assert.That(Tutte.Count(s => Artista.Ha(Artista.SenzaConto, s)), Is.EqualTo(2));
        }

        [Test] public void AlPostoDiUnaNonPropriaSiUsaLaPrimaPropria()
        {
            int mie = Artista.Insieme(new[] { (int)Sottoclasse.Ombra, (int)Sottoclasse.Fulmine });
            Assert.That(Artista.Concessa(mie, (int)Sottoclasse.Ombra), Is.EqualTo((int)Sottoclasse.Ombra));
            Assert.That(Artista.Concessa(mie, (int)Sottoclasse.Warlock), Is.EqualTo((int)Sottoclasse.Fulmine));
            Assert.That(Artista.Concessa(0, (int)Sottoclasse.Warlock), Is.EqualTo((int)Sottoclasse.Lava));
        }

        [Test] public void LEsperienzaPremiaChiGiocaEUnPoDiPiuChiVince()
        {
            Assert.That(Artista.Esperienza("duello", false, 0, false), Is.EqualTo(40));
            Assert.That(Artista.Esperienza("duello", true, 0, false), Is.EqualTo(60));
            Assert.That(Artista.Esperienza("squadre2", false, 0, false), Is.EqualTo(50));
            Assert.That(Artista.Esperienza("squadre3", true, 0, false), Is.EqualTo(75));
            Assert.That(Artista.Esperienza("torneo", false, 1, false), Is.EqualTo(120));
            Assert.That(Artista.Esperienza("torneo", false, 4, true), Is.EqualTo(350));
            Assert.That(Artista.Esperienza("primati", true, 4, true), Is.Zero);
            for (int t = 1; t < 4; t++) Assert.That(Artista.Esperienza("torneo", false, t, false), Is.LessThan(Artista.Esperienza("torneo", false, t + 1, false)));
        }

        [Test] public void DaSoliColComputerValeMetaEConGliAmiciTutta()
        {
            Assert.That(Artista.Amichevole(60, 1, 0), Is.EqualTo(30));
            Assert.That(Artista.Amichevole(60, 2, 0), Is.EqualTo(60));
            Assert.That(Artista.Amichevole(60, 2, Artista.TettoAmichevoli - 10), Is.EqualTo(10));
            Assert.That(Artista.Amichevole(60, 2, Artista.TettoAmichevoli + 10), Is.Zero);
        }

        [Test] public void CosaSiSbloccaSalendo()
        {
            Assert.That(Artista.SbloccateTra(1, 2), Is.Empty);
            Assert.That(Artista.SbloccateTra(5, 6), Is.EqualTo(new[] { (int)Sottoclasse.Plasma, (int)Sottoclasse.Fango }));
            Assert.That(Artista.SbloccateTra(1, 30).Count(), Is.EqualTo(18));
            Assert.That(Artista.SbloccateTra(30, 30), Is.Empty);
        }
    }
}
