using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Istantanee, castate, parata, silenzio e finte.</summary>
    public class CastTest
    {
        const int Pugno = 101, Presa = 102, Eruzione = 106, Schegge = 201;

        static ComandoCombattimento Para(DuelloFinto d) { var c = d.Verso(d.b, d.a); c.para = true; return c; }
        static ComandoCombattimento Annulla(DuelloFinto d) { var c = d.Verso(d.a, d.b); c.annulla = true; return c; }

        [Test] public void OgniSpellEIstantaneaOCastata()
        {
            foreach (Spell s in Schede.TutteLeSpell)
            {
                if (s.Castata) Assert.That(s.cast, Is.InRange(1f, 2.5f), s.nome);
                else Assert.That(s.Preparazione, Is.LessThanOrEqualTo(Numeri.PreparazioneIstantanea), s.nome);
                if (s.Ultimate && s.Offensiva) Assert.That(s.Castata, $"{s.nome}: un'ultimate si vede arrivare");
            }
            foreach (Sottoclasse s in System.Enum.GetValues(typeof(Sottoclasse)))
            {
                int castate = Schede.Di(s).Count(x => x.Castata);
                Assert.That(castate, Is.InRange(4, 9), $"{s}: servono sia istantanee sia castate");
            }
        }

        [Test] public void LaCastataParteQuandoLaBarraEPiena()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Lancia(Presa);
            Assert.That(d.a.a.StaCastando(d.ora));
            d.Aspetta(1.1f);
            Assert.That(d.dannoAB, Is.EqualTo(0f));
            d.Aspetta(0.2f);
            Assert.That(d.dannoAB, Is.EqualTo(40f).Within(0.01f));
        }

        [Test] public void LIstantaneaParteSubito()
        {
            var d = new DuelloFinto();
            d.Lancia(Pugno);
            Assert.That(d.a.a.StaCastando(d.ora), Is.False);
            d.Aspetta(0.2f);
            Assert.That(d.dannoAB, Is.GreaterThanOrEqualTo(35f));
        }

        [Test] public void LaParataFermaIlCastInQualsiasiMomento()
        {
            foreach (float quando in new[] { 0.05f, 0.6f, 1.15f })
            {
                var d = new DuelloFinto(distanza: 5f);
                d.Lancia(Presa);
                d.Aspetta(quando);
                d.Passo(cb: Para(d));
                Assert.That(d.a.a.azione, Is.EqualTo(0), $"dopo {quando} s");
                Assert.That(d.a.s.Ha(Stato.Silenziato, d.ora), "chi viene fermato resta silenziato");
                Assert.That(Tempo.Mancano(d.a.s.stati[Stato.Silenziato], d.ora), Is.EqualTo(Numeri.SilenzioParata).Within(0.05f));
                d.Aspetta(2f);
                Assert.That(d.dannoAB, Is.EqualTo(0f));
                Assert.That(d.b.r.interruzioni, Is.EqualTo(1));
            }
        }

        [Test] public void LaParataSiRicaricaAncheSeSprecata()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Passo(cb: Para(d));
            Assert.That(Tempo.Mancano(d.b.a.parataPronta, d.ora), Is.EqualTo(Numeri.RicaricaParata).Within(0.05f));
            d.Lancia(Presa);
            d.Passo(cb: Para(d));
            d.Aspetta(1.3f);
            Assert.That(d.dannoAB, Is.GreaterThan(0f), "la parata era già stata usata");
        }

        [Test] public void SpellInterrottaPerdeLaRisorsaEMezzaRicarica()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Lancia(Presa);
            d.Passo(cb: Para(d));
            Assert.That(d.a.a.risorsa, Is.EqualTo(75f).Within(0.01f));
            Assert.That(Tempo.Mancano(d.a.a.pronta1, d.ora), Is.EqualTo(Schede.Trova(Presa).ricarica / 2f).Within(0.05f));
        }

        [Test] public void UltimateInterrottaRestituisceMetaRisorsa()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Lancia(Eruzione);
            d.Aspetta(1f);
            d.Passo(cb: Para(d));
            Assert.That(d.a.a.risorsa, Is.EqualTo(80f).Within(0.01f));
            Assert.That(Tempo.Mancano(d.a.a.pronta7, d.ora), Is.EqualTo(Numeri.RicaricaUltimateInterrotta).Within(0.05f));
        }

        [Test] public void AnnullareRestituisceTuttoEFaSprecareLaParata()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Lancia(Presa);
            d.Aspetta(0.5f);
            d.Passo(Annulla(d));
            Assert.That(d.a.a.azione, Is.EqualTo(0));
            Assert.That(d.a.a.risorsa, Is.EqualTo(100f).Within(0.01f));
            Assert.That(Tempo.Mancano(d.a.a.pronta1, d.ora), Is.EqualTo(Numeri.RitornoAnnullata).Within(0.05f));
            d.Passo(cb: Para(d));
            Assert.That(d.a.s.Ha(Stato.Silenziato, d.ora), Is.False);
            Assert.That(d.b.a.parataPronta, Is.GreaterThan(d.ora));
        }

        [Test] public void LoStessoTastoAnnullaMaNonNelloStessoMomento()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Lancia(Presa);
            var c = d.Verso(d.a, d.b); c.spell = 1;
            d.Passo(c);
            Assert.That(d.a.a.StaCastando(d.ora), "un doppio clic non deve annullare");
            d.Aspetta(0.3f);
            d.Passo(c);
            Assert.That(d.a.a.azione, Is.EqualTo(0));
        }

        [Test] public void AnnullareTardiNonServe()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.b.ritardo = 9;
            d.Lancia(Presa);
            while (d.ora < d.a.a.impatto) d.Passo();
            d.Passo(Annulla(d));
            d.Aspetta(0.4f);
            Assert.That(d.dannoAB, Is.GreaterThan(0f));
        }

        [Test] public void ConIlRitardoDiReteLaParataAllUltimoVale()
        {
            foreach (int ritardo in new[] { 0, 6, 9 })
            {
                var d = new DuelloFinto(distanza: 5f);
                d.b.ritardo = ritardo;
                d.Lancia(Presa);
                while (d.b.s.castIstanza == 0) d.Passo();
                Assert.That(d.b.s.castImpatto, Is.EqualTo(d.a.a.impatto + (uint)ritardo));
                while (d.ora + 1 < d.b.s.castImpatto) d.Passo();
                d.Passo(cb: Para(d));
                d.Aspetta(0.5f);
                Assert.That(d.dannoAB, Is.EqualTo(0f), $"con {ritardo} istanti di ritardo");
            }
        }

        [Test] public void ControLeIstantaneeSoloAllUltimoMomento()
        {
            var tardi = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio, 14f);
            tardi.Lancia(Schegge);
            while (tardi.b.s.minacciaIstanza == 0 || tardi.b.s.minacciaImpatto - tardi.ora > Tempo.Istanti(0.12f)) tardi.Passo();
            tardi.Passo(cb: Para(tardi));
            Assert.That(tardi.b.a.difesa, Is.EqualTo((int)Difesa.Parata));

            var presto = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio, 14f);
            presto.Lancia(Schegge);
            while (presto.b.s.minacciaIstanza == 0 || presto.b.s.minacciaImpatto - presto.ora > Tempo.Istanti(0.3f)) presto.Passo();
            presto.Passo(cb: Para(presto));
            presto.Aspetta(1f);
            var senza = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio, 14f);
            senza.Lancia(Schegge);
            senza.Aspetta(2f);
            Assert.That(presto.dannoAB, Is.EqualTo(senza.dannoAB).Within(0.01f), "premuta troppo presto non ferma niente");
        }

        [Test] public void OgniSilenzioInterrompeUnCast()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Lancia(Presa);
            d.arena.Controlla(d.b, d.a, Controllo.Silenzia, 1f);
            Assert.That(d.a.a.azione, Is.EqualTo(0));

            // Anche le zone di silenzio, che non passano da un colpo.
            var z = new DuelloFinto(Sottoclasse.Lava, Sottoclasse.Vuoto, 5f);
            z.Lancia(Presa);
            z.a.s.stati[Stato.Silenziato] = z.ora + 30;
            z.Passo();
            Assert.That(z.a.a.azione, Is.EqualTo(0));
            z.Aspetta(2f);
            Assert.That(z.dannoAB, Is.EqualTo(0f));
        }

        [Test] public void ChiVieneStorditoPerdeIlCast()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.Lancia(Presa);
            d.arena.Controlla(d.b, d.a, Controllo.Stordisce, 1f);
            d.Aspetta(2f);
            Assert.That(d.dannoAB, Is.EqualTo(0f));
            Assert.That(d.a.a.risorsa, Is.LessThan(80f));
        }

        [Test] public void NonSiFermaChiNonSiVede()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.a.s.stati[Stato.NelFumo] = d.ora + 600;
            d.Lancia(Presa);
            d.Aspetta(0.3f);
            Assert.That(d.b.s.castIstanza, Is.EqualTo(0u));
            d.Passo(cb: Para(d));
            Assert.That(d.a.a.StaCastando(d.ora));
        }

        [Test] public void DueCastInsiemeSiPossonoFermareTuttiEDue()
        {
            var d = new DuelloFinto(distanza: 5f);
            d.b.set.s1 = Presa;
            d.b.a.risorsa = 100f;
            var cb = d.Verso(d.b, d.a); cb.spell = 1;
            d.a.set.s1 = Presa;
            d.a.a.risorsa = 100f;
            var ca = d.Verso(d.a, d.b); ca.spell = 1;
            d.Passo(ca, cb);
            d.Aspetta(0.3f);
            var pa = d.Verso(d.a, d.b); pa.para = true;
            d.Passo(pa, Para(d));
            Assert.That(d.a.a.azione == 0 && d.b.a.azione == 0);
        }

        // Il progetto chiede che convenga usare entrambe, e che la parata conti senza fermare tutto.
        [Test] public void NeiDuelliSiCastaELaParataConta()
        {
            var tutti = Enumerable.Range(0, 80).Select(i => EquilibrioTest.Gioca(Sottoclasse.Lava, i % 2 == 0 ? Schede.SetIniziale(Sottoclasse.Lava) : Schede.SetAvanzato(Sottoclasse.Lava),
                Sottoclasse.Ghiaccio, i % 2 == 0 ? Schede.SetIniziale(Sottoclasse.Ghiaccio) : Schede.SetAvanzato(Sottoclasse.Ghiaccio), 40 + i * 13)).ToList();
            float castate = tutti.Sum(e => e.castate), istantanee = tutti.Sum(e => e.istantanee), fermate = tutti.Sum(e => e.fermate);
            string testo = $"castate {castate}, istantanee {istantanee}, fermate {fermate}";
            Assert.That(castate / (castate + istantanee), Is.GreaterThan(0.33f), testo);
            Assert.That(fermate / castate, Is.InRange(0.2f, 0.5f), testo);
        }

        [Test] public void LaMiraSiCorreggeFinoAlRilascio()
        {
            var d = new DuelloFinto(distanza: 8f);
            d.Lancia(Eruzione);
            d.b.posizione = new Vector3(6f, 0f, 6f);
            d.Aspetta(2.2f);
            Assert.That(d.dannoAB, Is.GreaterThan(150f), "si punta mentre si casta");
        }
    }
}
