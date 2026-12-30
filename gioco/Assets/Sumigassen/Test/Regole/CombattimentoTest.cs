using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    public class CombattimentoTest
    {
        static ComandoCombattimento Attacca(DuelloFinto d) { var c = d.Verso(d.a, d.b); c.attacca = true; return c; }

        // Porta B dentro la finestra di difesa del primo colpo base di A, a tanti secondi dall'impatto.
        static DuelloFinto InFinestra(float secondiAllImpatto, Sottoclasse sb = Sottoclasse.Lava)
        {
            var d = new DuelloFinto(sb: sb);
            d.Passo(Attacca(d));
            while (d.b.s.minacciaIstanza == 0 || d.b.s.minacciaImpatto - d.ora > Tempo.Istanti(secondiAllImpatto)) d.Passo();
            return d;
        }

        [Test] public void LaCatenaDiCinqueColpiFaIDanniDelDocumento()
        {
            var d = new DuelloFinto();
            var visti = new System.Collections.Generic.List<float>();
            d.arena.Danneggiato += (_, v, danno, _) => { if (v == d.b) visti.Add(danno); };
            for (int i = 0; i < 160; i++) { d.b.posizione = Vector3.forward * 1.6f; d.Passo(Attacca(d)); }
            Assert.That(visti.Take(5), Is.EqualTo(new[] { 10f, 10f, 10f, 15f, 25f }));
        }

        [Test] public void IColpiBaseCaricanoLEnergia()
        {
            var d = new DuelloFinto();
            d.Passo(Attacca(d));
            d.Aspetta(0.6f);
            Assert.That(d.a.a.risorsa, Is.EqualTo(50f).Within(0.01f));
            Assert.That(d.b.a.risorsa, Is.EqualTo(44f).Within(0.01f));
        }

        [Test] public void AspettandoTroppoLaCatenaRiparte()
        {
            var d = new DuelloFinto();
            d.Passo(Attacca(d));
            d.Aspetta(1.2f);
            d.Passo(Attacca(d));
            Assert.That(d.a.a.passo, Is.EqualTo(0));
        }

        [Test] public void DaLontanoIlColpoBaseManca()
        {
            var d = new DuelloFinto(distanza: 6f);
            d.Passo(Attacca(d));
            d.Aspetta(1f);
            Assert.That(d.dannoAB, Is.EqualTo(0f));
        }

        [Test] public void IlManaSiRicaricaDiCinqueAlSecondo()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio);
            d.a.a.risorsa = 10f;
            d.Aspetta(4f);
            Assert.That(d.a.a.risorsa, Is.EqualTo(30f).Within(0.2f));
        }

        [Test] public void UnaSpellCostaESiRicarica()
        {
            var d = new DuelloFinto();
            d.Lancia(101);
            Assert.That(d.a.a.risorsa, Is.EqualTo(85f).Within(0.01f));
            Assert.That(Tempo.Mancano(d.a.a.pronta1, d.ora), Is.EqualTo(6f).Within(0.02f));
            d.Aspetta(1f);
            Assert.That(Azioni.Impedimento(d.a.a, d.a.set, 1, d.ora), Is.EqualTo("In ricarica"));
        }

        [Test] public void LaParataLasciaPassareIlTrentaPerCento()
        {
            var d = InFinestra(0.25f);
            var c = d.Verso(d.b, d.a); c.para = true;
            d.Passo(cb: c);
            d.Aspetta(0.5f);
            Assert.That(d.dannoAB, Is.EqualTo(3f).Within(0.01f));
            Assert.That(d.b.a.risorsa, Is.EqualTo(40f - 5f + 4f).Within(0.01f));
        }

        [Test] public void LaParataPerfettaNonCostaEScopreLAvversario()
        {
            var d = InFinestra(0.06f);
            var c = d.Verso(d.b, d.a); c.para = true;
            d.Passo(cb: c);
            while (d.dannoAB == 0f) d.Passo();
            Assert.That(d.b.a.risorsa, Is.EqualTo(44f).Within(0.01f));
            Assert.That(Tempo.Mancano(d.a.s.scopertoFino, d.ora), Is.GreaterThan(0.4f));
            d.Passo(Attacca(d));
            Assert.That(d.a.a.azione, Is.EqualTo(0), "chi è scoperto non può agire");
        }

        [Test] public void LaSchivataEvitaTuttoESiRicaricaInDueSecondi()
        {
            var d = InFinestra(0.3f);
            var c = d.Verso(d.b, d.a); c.schiva = true;
            d.Passo(cb: c);
            d.Aspetta(0.6f);
            Assert.That(d.dannoAB, Is.EqualTo(0f));
            Assert.That(Tempo.Mancano(d.b.a.schivataPronta, d.ora), Is.InRange(1.2f, 1.5f));
        }

        [Test] public void PremerePrimaDellaFinestraLaFaPerdere()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio, distanza: 5f);
            d.a.set.s7 = 206;
            var lancio = d.Verso(d.a, d.b); lancio.spell = 7;
            d.Passo(lancio);
            var c = d.Verso(d.b, d.a); c.para = true;
            d.Passo(cb: c);
            Assert.That(d.b.a.difesa, Is.EqualTo((int)Difesa.Persa));
            d.Aspetta(0.6f);
            d.Passo(cb: c);
            d.Aspetta(0.3f);
            Assert.That(d.dannoAB, Is.GreaterThan(60f), "la parata ripetuta non deve valere");
        }

        [Test] public void SenzaRisorsaLaParataSiPagaConLaVita()
        {
            var d = InFinestra(0.25f);
            d.b.a.risorsa = 2f;
            var c = d.Verso(d.b, d.a); c.para = true;
            d.Passo(cb: c);
            Assert.That(d.b.s.vita, Is.EqualTo(Numeri.Vita - 3f).Within(0.01f));
        }

        [Test] public void IlRitardoDiReteSpostaLaFinestraSenzaAccorciarla()
        {
            foreach (int ritardo in new[] { 0, 6, 9 })
            {
                var d = new DuelloFinto();
                d.b.ritardo = ritardo;
                d.Passo(Attacca(d));
                uint lancio = d.ora;
                Assert.That(d.b.s.minacciaImpatto - d.b.s.minacciaApertura, Is.EqualTo(24u));
                Assert.That(d.b.s.minacciaImpatto, Is.EqualTo(lancio + 24 + (uint)ritardo));
                while (d.ora < d.b.s.minacciaImpatto - 8) d.Passo();
                var c = d.Verso(d.b, d.a); c.para = true;
                d.Passo(cb: c);
                d.Aspetta(0.5f);
                Assert.That(d.dannoAB, Is.EqualTo(3f).Within(0.01f), $"con {ritardo} istanti di ritardo");
            }
        }

        [Test] public void IlNumeroMostratoEIlDannoVero()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Lava);
            d.Passo(Attacca(d));
            d.Aspetta(0.6f);
            Assert.That(d.dannoAB, Is.EqualTo(11.5f).Within(0.01f), "dieci più il vantaggio dell'acqua sul fuoco");
            Assert.That(d.b.s.colpitoDanno, Is.EqualTo(d.dannoAB).Within(0.01f));
            Assert.That(d.b.s.vita, Is.EqualTo(Numeri.Vita - d.dannoAB).Within(0.01f));
        }

        [Test] public void LAcquaFaIlQuindiciPerCentoInPiuAlFuoco()
        {
            var acqua = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Lava);
            var pari = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio);
            foreach (var d in new[] { acqua, pari }) { d.Lancia(202); d.Aspetta(1f); }
            Assert.That(acqua.dannoAB, Is.EqualTo(pari.dannoAB * 1.15f).Within(0.01f));
        }

        [Test] public void IlSecondoControlloDuraLaMetaEIlTerzoNiente()
        {
            var d = new DuelloFinto();
            d.arena.Controlla(d.a, d.b, Controllo.Congela, 1.5f);
            Assert.That(Tempo.Mancano(d.b.s.congelatoFino, d.arena.Ora), Is.EqualTo(1.5f).Within(0.02f));
            d.Aspetta(2f);
            d.arena.Controlla(d.a, d.b, Controllo.Congela, 1.5f);
            Assert.That(Tempo.Mancano(d.b.s.congelatoFino, d.arena.Ora), Is.EqualTo(0.75f).Within(0.02f));
            d.Aspetta(2f);
            d.arena.Controlla(d.a, d.b, Controllo.Congela, 1.5f);
            Assert.That(d.b.s.Bloccato(d.arena.Ora), Is.False);
        }

        [Test] public void NessunBloccoSuperaIDueSecondi()
        {
            var d = new DuelloFinto();
            d.arena.Controlla(d.a, d.b, Controllo.Stordisce, 9f);
            Assert.That(Tempo.Mancano(d.b.s.storditoFino, d.arena.Ora), Is.LessThanOrEqualTo(2f));
        }

        [Test] public void DopoQuattroSpellDiFilaLaSuccessivaStordisce()
        {
            var d = new DuelloFinto();
            for (int i = 0; i < 4; i++) { d.Lancia(101); d.Aspetta(0.9f); }
            Assert.That(d.b.s.stagger, Is.EqualTo(4));
            d.Lancia(101);
            d.Aspetta(0.5f);
            Assert.That(d.arena.Ora, Is.LessThan(d.b.s.storditoFino));
            Assert.That(d.b.s.stagger, Is.EqualTo(0));
        }

        [Test] public void SubireUnColpoAzzeraLaSerie()
        {
            var d = new DuelloFinto();
            for (int i = 0; i < 2; i++) { d.Lancia(101); d.Aspetta(0.9f); }
            Assert.That(d.b.s.stagger, Is.EqualTo(2));
            var c = d.Verso(d.b, d.a); c.attacca = true;
            d.Passo(cb: c);
            d.Aspetta(0.6f);
            Assert.That(d.b.s.stagger, Is.EqualTo(0));
        }

        [Test] public void ChiHaMoltaVitaVieneSpintoMeno()
        {
            float Spinta(float vita)
            {
                var d = new DuelloFinto();
                d.b.s.vita = vita;
                d.Lancia(107, tieni: true);
                while (d.dannoAB == 0f) d.Passo();
                return d.b.s.spinta.magnitude * Numeri.DurataSpinta;
            }
            Assert.That(Spinta(Numeri.Vita), Is.InRange(2.4f, 3.1f));
            Assert.That(Spinta(150f), Is.GreaterThan(4f));
        }

        [Test] public void ChiEBloccatoNonVieneSpinto()
        {
            var d = new DuelloFinto();
            d.arena.Controlla(d.a, d.b, Controllo.Radica, 2f);
            d.Lancia(107);
            while (d.dannoAB == 0f) d.Passo();
            Assert.That(d.b.s.spintaFino, Is.EqualTo(0u));
        }
    }

    public class SpellTest
    {
        [Test] public void OgniSottoclasseHaDodiciSpellComeNelDocumento()
        {
            foreach (Sottoclasse s in new[] { Sottoclasse.Lava, Sottoclasse.Ghiaccio })
            {
                var spell = Schede.Di(s);
                Assert.That(spell.Count, Is.EqualTo(12));
                Assert.That(spell.Count(x => x.turno == 1), Is.EqualTo(6));
                Assert.That(spell.Count(x => x.turno == 2), Is.EqualTo(2));
                Assert.That(spell.Count(x => x.turno == 3), Is.EqualTo(2));
                Assert.That(spell.Count(x => x.Ultimate), Is.EqualTo(2));
                Assert.That(Schede.Valido(Schede.SetIniziale(s), s) && Schede.Valido(Schede.SetAvanzato(s), s));
                Assert.That(Enumerable.Range(1, 7).SelectMany(p => new[] { Schede.SetIniziale(s)[p], Schede.SetAvanzato(s)[p] }).Distinct().Count(), Is.EqualTo(12), "con i due set si provano tutte");
            }
        }

        [Test] public void OgniColpoSiAnnunciaInTempo()
        {
            foreach (Spell s in Schede.TutteLeSpell.Where(s => s.raggioMinaccia > 0f))
                Assert.That(s.preparazione, Is.GreaterThanOrEqualTo(0.4f), s.nome);
            Assert.That(Numeri.PreparazioneBase[0], Is.GreaterThanOrEqualTo(0.4f));
            Assert.That(Numeri.PreparazioneBase[4], Is.GreaterThanOrEqualTo(0.4f));
        }

        // Numero, distanza, danno atteso con chi sta fermo a subire tutto (minimo e massimo).
        [TestCase(101, 1.6f, 49f, 51f)]
        [TestCase(102, 5f, 29f, 31f)]
        [TestCase(103, 6f, 92f, 100f)]
        [TestCase(107, 1.6f, 89f, 91f)]
        [TestCase(108, 8f, 44f, 46f)]
        [TestCase(109, 8f, 95f, 112f)]
        [TestCase(106, 8f, 199f, 262f)]
        [TestCase(112, 5f, 270f, 290f)]
        [TestCase(201, 8f, 49f, 51f)]
        [TestCase(202, 8f, 29f, 31f)]
        [TestCase(203, 10f, 79f, 81f)]
        [TestCase(207, 8f, 70f, 91f)]
        [TestCase(208, 8f, 44f, 46f)]
        [TestCase(206, 5f, 199f, 201f)]
        [TestCase(212, 9f, 155f, 165f)]
        public void DannoDiOgniSpell(int id, float distanza, float minimo, float massimo)
        {
            // Stesso elemento per tutti e due, così il vantaggio elementale non entra nel conto.
            Sottoclasse s = Schede.Trova(id).sottoclasse;
            var d = new DuelloFinto(s, s, distanza);
            d.Lancia(id, tieni: Schede.Trova(id).conCarica);
            d.Aspetta(9.5f);
            Assert.That(d.dannoAB, Is.InRange(minimo, massimo), Schede.Trova(id).nome);
        }

        [Test] public void IlMuroDiLavaFermaIProiettiliEBruciaChiPassa()
        {
            var d = new DuelloFinto(Sottoclasse.Lava, Sottoclasse.Ghiaccio, 10f);
            d.Lancia(104);
            d.Aspetta(0.5f);
            Entita muro = d.arena.Entita.Single(e => e.dati.genere == (int)GenereEntita.Muro);
            muro.posizione = Vector3.forward * 5f;
            var c = d.Verso(d.b, d.a); c.spell = 1;
            d.b.set.s1 = 201;
            d.Passo(cb: c);
            d.Aspetta(1.5f);
            Assert.That(d.dannoBA, Is.EqualTo(0f), "i proiettili non devono passare");
            d.b.posizione = muro.posizione;
            d.Aspetta(0.3f);
            Assert.That(d.dannoAB, Is.GreaterThan(0f));
        }

        [Test] public void LaCorazzaAssorbeERestituisceVita()
        {
            var d = new DuelloFinto();
            d.a.s.vita = 400f;
            d.Lancia(105);
            d.Aspetta(0.5f);
            Assert.That(d.a.s.scudo, Is.EqualTo(150f));
            d.arena.Infliggi(d.b, d.a, 160f, true, 101);
            Assert.That(d.a.s.vita, Is.EqualTo(400f + 75f - 10f).Within(0.01f));
        }

        [Test] public void IlCuoreDiMagmaCuraSullaPropriaLava()
        {
            var d = new DuelloFinto(distanza: 12f);
            d.a.s.vita = 300f;
            d.Lancia(110);
            d.Aspetta(6.5f);
            Assert.That(d.a.s.vita, Is.InRange(415f, 422f));
        }

        [Test] public void LaFormaDiBasaltoNonSiFaBloccareNeSpingere()
        {
            var d = new DuelloFinto();
            d.Lancia(111);
            d.Aspetta(0.5f);
            d.arena.Controlla(d.b, d.a, Controllo.Congela, 1.5f);
            Assert.That(d.a.s.Bloccato(d.arena.Ora), Is.False);
            d.arena.Infliggi(d.b, d.a, 100f, true, 101);
            Assert.That(d.a.s.vita, Is.EqualTo(Numeri.Vita - 65f).Within(0.01f));
        }

        [Test] public void LaCatenaTrascinaVersoChiLaLancia()
        {
            var d = new DuelloFinto(distanza: 8f);
            d.Lancia(108);
            while (d.dannoAB == 0f) d.Passo();
            Assert.That(d.b.s.spinta.z, Is.LessThan(-10f));
        }

        [Test] public void LaLastraVelocizzaChiLaCreaEFaScivolareLAltro()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio, distanza: 5f);
            d.Lancia(204);
            d.Aspetta(1f);
            Assert.That(d.a.s.veloceFino, Is.GreaterThan(d.arena.Ora));
            Assert.That(d.b.s.scivolaFino, Is.GreaterThan(d.arena.Ora));
            Assert.That(d.b.s.rallentamento, Is.EqualTo(0.25f).Within(0.01f));
        }

        [Test] public void NelBozzoloNonSiSubisceESiGuarisce()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio);
            d.a.s.vita = 300f;
            d.Lancia(205);
            d.Aspetta(0.3f);
            d.arena.Infliggi(d.b, d.a, 200f, true, 101);
            Assert.That(d.a.s.vita, Is.EqualTo(300f));
            d.Aspetta(2.2f);
            Assert.That(d.a.s.vita, Is.EqualTo(370f).Within(0.1f));
        }

        [Test] public void IlCuoreGelidoBloccaAlQuartoColpo()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio);
            d.Lancia(209);
            d.Aspetta(0.5f);
            for (int i = 0; i < 4; i++) d.arena.ApplicaEffetti(d.a, d.b, new Effetti { danno = 1 }, Azioni.AttaccoBase, 1, Vector3.forward, true);
            Assert.That(d.b.s.congelatoFino, Is.GreaterThan(d.arena.Ora));
        }

        [Test] public void LArmaturaDiBrinaRallentaChiColpisceInMischia()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio);
            d.Lancia(210);
            d.Aspetta(0.5f);
            var c = d.Verso(d.b, d.a); c.attacca = true;
            d.Passo(cb: c);
            d.Aspetta(0.5f);
            Assert.That(d.b.s.rallentamento, Is.EqualTo(0.3f).Within(0.01f));
        }

        [Test] public void LaFrammentazioneColpisceSoloVicinoAlGhiaccio()
        {
            var senza = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio, 6f);
            senza.Lancia(211);
            senza.Aspetta(1f);
            Assert.That(senza.dannoAB, Is.EqualTo(0f));

            var con = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio, 6f);
            con.Lancia(204);
            con.Aspetta(1f);
            con.Lancia(211);
            con.Aspetta(1f);
            Assert.That(con.dannoAB, Is.EqualTo(90f).Within(0.01f));
            Assert.That(con.arena.Entita.Any(e => e.Ghiaccio), Is.False);
        }

        [Test] public void LaLanciaFaPiuMaleAChiERallentato()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Ghiaccio, 8f);
            d.b.s.rallentamento = 0.2f;
            d.b.s.rallentatoFino = d.ora + 600;
            d.Lancia(203, tieni: true);
            d.Aspetta(1.5f);
            Assert.That(d.dannoAB, Is.EqualTo(100f).Within(0.1f));
        }
    }
}
