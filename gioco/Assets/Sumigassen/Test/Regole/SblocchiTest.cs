using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sumi.Regole.Test
{
    /// <summary>Come si prendono i pezzi del guardaroba, e cosa si può mostrare agli altri.</summary>
    public class SblocchiTest
    {
        static readonly Capo[] Voci = (Capo[])Enum.GetValues(typeof(Capo));

        static IEnumerable<(Capo capo, int quale, int sottoclasse)> Tutti()
        {
            foreach (Capo c in Voci)
            {
                // Le tinte dei vestiti sono una cosa sola per tutti i posti.
                if (!Sblocchi.SiSblocca(c) || Guardaroba.ETinta(c) && c != Capo.TintaArmatura) continue;
                for (int s = 0; s < (c == Capo.Arma ? Artista.Quante : 1); s++) for (int i = 1; i < Guardaroba.Quanti(c); i++) yield return (c, i, s);
            }
        }

        [Test] public void IlPrimoGiornoCENeSonoGiaTantiPerOgniPosto()
        {
            foreach (Capo c in Guardaroba.Vestiti)
                Assert.That(Enumerable.Range(1, Guardaroba.Quanti(c) - 1).Count(i => Sblocchi.Di(c, i).come == Origine.Libero), Is.InRange(5, 8), c.ToString());
            foreach (Capo c in new[] { Capo.Corporatura, Capo.Pelle, Capo.Espressione, Capo.Iride, Capo.Capelli, Capo.TintaCapelli })
                for (int i = 0; i < Guardaroba.Quanti(c); i++) Assert.That(Sblocchi.Di(c, i).come, Is.EqualTo(Origine.Libero), "chi si è non si compra");
        }

        [Test] public void OgniLivelloRegalaUnPezzo()
        {
            for (int l = 2; l <= Artista.LivelloMassimo; l++) Assert.That(Sblocchi.RegalatiTra(l - 1, l).Count(), Is.EqualTo(1), $"livello {l}");
            Assert.That(Sblocchi.RegalatiTra(0, 99).Count(), Is.EqualTo(Artista.LivelloMassimo - 1));
            (Capo capo, int quale) = Sblocchi.RegalatiTra(29, 30).Single();
            Assert.That(Guardaroba.Nome(capo, quale), Is.EqualTo("Alloro d'oro"));
        }

        [Test] public void LeMedaglieDeiTrofeiSiPossonoPrendere()
        {
            foreach (var (c, i, s) in Tutti())
                if (Sblocchi.Di(c, i, s) is { come: Origine.Medaglia } m) Assert.That(Medaglie.Trova(m.quanto) is { piuAvanti: false }, $"{Guardaroba.Nome(c, i)} chiede la medaglia {m.quanto}");
        }

        [Test] public void ICodiciNonSiRipetono()
        {
            var visti = new HashSet<int>();
            foreach (var (c, i, s) in Tutti()) Assert.That(visti.Add(Sblocchi.Codice(c, i, s)), $"{c} {i} {s}");
        }

        [Test] public void InTrentaOreNonSiCompraTuttoMaMoltoSi()
        {
            int totale = Tutti().Select(x => Sblocchi.Di(x.capo, x.quale, x.sottoclasse)).Where(x => x.come == Origine.Gocce).Sum(x => x.quanto);
            // In 30 ore di classificate si guadagnano circa 26.000 gocce, 4.500 vanno alle sottoclassi.
            Assert.That(totale, Is.InRange(20000, 34000), totale.ToString());
        }

        [Test] public void ConGliAltriSiVedeSoloCioCheSiPossiede()
        {
            int corona = Guardaroba.Trova(Capo.Cappello, "Corona"), ninja = Guardaroba.Trova(Capo.Cappello, "Fascia da ninja");
            Abito a = Guardaroba.DiPartenza(0).Con(Capo.Cappello, corona).Con(Capo.Corporatura, 3).Con(Capo.TintaGambali, 20).Con(Capo.Arma, 2);
            Abito b = Sblocchi.Lecito(a, 0, Possesso.SenzaConto);
            Assert.That(b[Capo.Cappello], Is.EqualTo(0), "torna quello con cui nasce Lava: niente");
            Assert.That(b[Capo.Corporatura], Is.EqualTo(3), "il corpo è libero");
            Assert.That(b[Capo.TintaGambali], Is.EqualTo(0));
            Assert.That(b[Capo.Arma], Is.EqualTo(0));
            Assert.That(Sblocchi.Lecito(a, 0, Possesso.Tutto), Is.EqualTo(a), "da soli si prova tutto");
            Assert.That(Sblocchi.Lecito(a.Con(Capo.Cappello, ninja), 0, Possesso.SenzaConto)[Capo.Cappello], Is.EqualTo(ninja));

            var campione = new Possesso { livello = 1, possedute = 1, medaglie = new[] { 36 }, pezzi = new[] { Sblocchi.Codice(Capo.TintaArmatura, 20), Sblocchi.Codice(Capo.Arma, 2, 0) } };
            Assert.That(Sblocchi.Lecito(a, 0, campione), Is.EqualTo(a), "la medaglia dà la corona, la tinta comprata vale in ogni posto");
            Assert.That(campione.Ha(Capo.Arma, 2, 1), Is.False, "l'arma di Lava non è quella di Ghiaccio");
        }

        [Test] public void ChiPossiedeUnaSottoclasseHaISuoiVestiti()
        {
            int lana = Guardaroba.DiPartenza(1)[Capo.Mantello];
            var soloLava = new Possesso { possedute = 1 };
            var conGhiaccio = new Possesso { possedute = 0b11 };
            Assert.That(soloLava.Ha(Capo.Mantello, lana, 0), Is.False);
            Assert.That(conGhiaccio.Ha(Capo.Mantello, lana, 0), "il mantello di Ghiaccio addosso a Lava");
            for (int s = 0; s < Artista.Quante; s++) Assert.That(Sblocchi.Lecito(Guardaroba.DiPartenza(s), s, new Possesso()), Is.EqualTo(Guardaroba.DiPartenza(s)), $"la sottoclasse {s} tiene sempre i suoi");
        }

        [Test] public void OgniSottoclasseHaDueArmiInPiu()
        {
            var nomi = new HashSet<string>();
            for (int s = 0; s < Artista.Quante; s++) for (int i = 1; i < Guardaroba.AspettiArma; i++) Assert.That(nomi.Add(Guardaroba.NomeArma(s, i)), $"{s} {i}");
            Assert.That(nomi.Contains("Quella di sempre"), Is.False);
        }
    }
}
