using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>La lava come materia: contatto, saldatura, roccia, strutture, crollo e reazioni.</summary>
    public class ColateTest
    {
        const int Pozza = 103, Muro = 104, Corazza = 105, Eruzione = 106, Fiume = 109, Cuore = 110, Cataclisma = 112;

        static DuelloFinto Lancia(int id, float distanza = 6f, Sottoclasse sb = Sottoclasse.Lava)
        {
            var d = new DuelloFinto(Sottoclasse.Lava, sb, distanza);
            d.Lancia(id);
            while (d.arena.Colate.Count == 0) d.Passo();
            return d;
        }

        static void FinoATerra(DuelloFinto d, Entita e) { while (d.ora <= e.dati.calore.da) d.Passo(); }
        static void FinoARoccia(DuelloFinto d, Entita e) { while (d.ora <= e.dati.calore.Roccia) d.Passo(); }

        // Una colata messa a mano, senza passare da una spell.
        static Entita Cola(DuelloFinto d, Vector3 dove, FormaMateria forma = FormaMateria.Pozza, float altezza = 0.4f, float raggio = 2.5f) =>
            d.arena.Cola(d.a, Pozza, 7, forma, dove, Vector3.forward, null, raggio, 6f, 20f, altezza, 0f, 0f, 0f);

        static void Roccia(DuelloFinto d, Entita e) { FinoARoccia(d, e); Assert.That(e.dati.calore.Fase(d.ora) == FaseMateria.Roccia); }

        // ---------- contatto e saldatura ----------

        [Test] public void LaPozzaBruciaPocoEPoiSmette()
        {
            var d = Lancia(Pozza);
            Entita e = d.arena.Colate[0];
            Roccia(d, e);
            // 25 al contatto, tre secondi a 8 e due a 4.
            Assert.That(d.dannoAB, Is.InRange(50f, 60f));
            float prima = d.dannoAB;
            d.Aspetta(3f);
            Assert.That(d.dannoAB, Is.EqualTo(prima), "la roccia non fa danno");
        }

        [Test] public void DopoUnSecondoEMezzoSiVieneSaldatiMaSiPuoCastare()
        {
            var d = Lancia(Pozza);
            FinoATerra(d, d.arena.Colate[0]);
            d.Aspetta(1.2f);
            Assert.That(d.ora < d.b.s.saldatoFino, Is.False, "prima di un secondo e mezzo si può ancora uscire");
            d.Aspetta(0.5f);
            Assert.That(Tempo.Mancano(d.b.s.saldatoFino, d.ora), Is.InRange(1.5f, 2f));
            Assert.That(d.b.s.PuoAgire(d.ora));
            var r = new RichiestaMovimento { direzione = Vector3.right, scatta = true, salta = true, siAggrappa = true };
            Azioni.Vincola(ref r, d.b.a, d.b.s, d.ora);
            Assert.That(r.direzione.magnitude, Is.EqualTo(0f));
            Assert.That(r.scatta || r.salta || r.siAggrappa, Is.False);
            var c = d.Verso(d.b, d.a); c.spell = 1;
            d.b.a.risorsa = 100f;
            d.Passo(cb: c);
            Assert.That(d.b.a.azione, Is.EqualTo(d.b.set[1]));
        }

        [Test] public void NonSiVieneSaldatiDueVolteDiFila()
        {
            var d = Lancia(Pozza);
            FinoATerra(d, d.arena.Colate[0]);
            d.Aspetta(1.6f);
            uint primo = d.b.s.saldatoFino;
            d.Aspetta(5f);
            Assert.That(d.b.s.saldatoFino, Is.EqualTo(primo), "per quattro secondi dopo la prima non può succedere di nuovo");
        }

        [Test] public void ChiEntraEdEsceNonVieneSaldato()
        {
            var d = Lancia(Pozza);
            FinoATerra(d, d.arena.Colate[0]);
            Vector3 dentro = d.b.posizione;
            for (int i = 0; i < 4; i++) { d.b.posizione = dentro; d.Aspetta(0.6f); d.b.posizione = dentro + Vector3.right * 6f; d.Aspetta(0.1f); }
            Assert.That(d.b.s.saldatoFino, Is.EqualTo(0u));
        }

        [Test] public void LaPropriaLavaNonFaNullaAChiLHaLanciata()
        {
            var d = Lancia(Pozza);
            Entita e = d.arena.Colate[0];
            FinoATerra(d, e);
            float vita = d.a.s.vita;
            d.a.posizione = e.posizione;
            d.b.posizione = Vector3.right * 12f;
            FinoARoccia(d, e);
            Assert.That(d.a.s.vita, Is.EqualTo(vita));
            Assert.That(d.a.s.saldatoFino, Is.EqualTo(0u));
            Assert.That(d.a.posizione.y, Is.GreaterThan(0.35f), "ma si ritrova in cima");
        }

        [Test] public void ChiEDentroQuandoIndurisceVieneSaldatoEPortatoInCima()
        {
            var d = Lancia(Pozza, sb: Sottoclasse.Ghiaccio);
            Entita e = d.arena.Colate[0];
            d.b.posizione = Vector3.right * 12f;
            while (d.ora < e.dati.calore.Roccia - 20) d.Passo();
            d.b.posizione = e.posizione;
            d.Aspetta(0.5f);
            Assert.That(d.b.s.saldatoFino, Is.GreaterThan(d.ora));
            Assert.That(d.b.posizione.y, Is.EqualTo(0.42f).Within(0.03f));
        }

        [Test] public void IlGettoScottaChiAttraversa()
        {
            var d = new DuelloFinto(Sottoclasse.Lava, Sottoclasse.Lava, 5f);
            var c = d.Verso(d.a, d.b);
            c.mira = Vector3.forward * 11f;
            d.a.set.s1 = Pozza;
            d.a.a.risorsa = 100f;
            c.spell = 1;
            d.Passo(c);
            while (d.arena.Colate.Count == 0) d.Passo(c);
            FinoATerra(d, d.arena.Colate[0]);
            Assert.That(d.dannoAB, Is.InRange(20f, 30f), "l'avversario è a metà strada, non nella pozza");
        }

        [Test] public void IlCuoreDiMagmaVuoleLavaCalda()
        {
            var d = Lancia(Cuore, 12f);
            Entita e = d.arena.Colate[0];
            FinoATerra(d, e);
            d.a.s.vita = 300f;
            d.Aspetta(1f);
            Assert.That(d.a.s.vita, Is.EqualTo(324f).Within(2f));
            FinoARoccia(d, e);
            d.a.s.cuoreDiMagmaFino = d.ora + 600;
            float prima = d.a.s.vita;
            d.Aspetta(1f);
            Assert.That(d.a.s.vita, Is.EqualTo(prima));
        }

        // ---------- roccia ----------

        [Test] public void LaRocciaSiCalpestaEDuraVentiSecondi()
        {
            var d = Lancia(Pozza);
            Entita e = d.arena.Colate[0];
            Assert.That(d.arena.Suolo(e.posizione + Vector3.up).y, Is.EqualTo(0f));
            Roccia(d, e);
            Assert.That(d.arena.Suolo(e.posizione + Vector3.up).y, Is.EqualTo(0.4f).Within(0.01f));
            d.Aspetta(19.5f);
            Assert.That(d.arena.Colate.Count, Is.EqualTo(1));
            d.Aspetta(0.6f);
            Assert.That(d.arena.Colate.Count, Is.EqualTo(0));
        }

        [Test] public void IlBordoDellaPozzaEUnaDiscesaCheSiSaleCamminando()
        {
            var d = Lancia(Pozza);
            Roccia(d, d.arena.Colate[0]);
            Sagoma s = d.arena.Colate[0].Sagoma;
            float prima = 0f;
            for (float x = s.raggio; x > 0f; x -= 0.1f)
            {
                s.Cima(s.centro + Vector3.right * x, out float cima, out _);
                Assert.That(cima - prima, Is.LessThan(0.1f), $"a {x:0.0} metri dal centro");
                prima = cima;
            }
        }

        [Test] public void IlMuroFermaSoloDaFreddoEAlloraFermaTutti()
        {
            var d = new DuelloFinto(Sottoclasse.Lava, Sottoclasse.Ghiaccio, 10f);
            Entita e = Cola(d, Vector3.forward * 5f, FormaMateria.Muro, 2.5f);
            FinoATerra(d, e);
            Vector3 da = d.a.Petto, a = d.b.Petto;
            Assert.That(d.arena.Libero(da, a), "da liquido non è un ostacolo");
            Assert.That(d.arena.MuroInMezzo(d.b, a, da), "ma ferma i proiettili degli altri");
            Assert.That(d.arena.MuroInMezzo(d.a, da, a), Is.False, "non quelli di chi l'ha alzato");
            Roccia(d, e);
            Assert.That(d.arena.Libero(da, a), Is.False);
            Assert.That(d.arena.Libero(da + Vector3.up * 3f, a + Vector3.up * 3f), "sopra si passa");
        }

        [Test] public void LaRocciaSiRompeConCentoventiDanniEIPesantiContanoDoppio()
        {
            foreach (var (danno, pesante, resta) in new[] { (119f, false, true), (121f, false, false), (59f, true, true), (61f, true, false) })
            {
                var d = new DuelloFinto(distanza: 10f);
                Entita e = Cola(d, Vector3.forward * 5f);
                Roccia(d, e);
                d.arena.Scheggia(e, danno, pesante);
                d.Passo();
                Assert.That(d.arena.Colate.Count == 1, Is.EqualTo(resta), $"{danno} danni, pesante {pesante}");
            }
        }

        [Test] public void IColpiFermatiDallaRocciaLaScheggiano()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Lava, 12f);
            Entita e = Cola(d, Vector3.forward * 6f, FormaMateria.Muro, 2.5f);
            Roccia(d, e);
            d.Lancia(203);
            d.Aspetta(2.5f);
            Assert.That(d.dannoAB, Is.EqualTo(0f), "la lancia si ferma sul muro");
            Assert.That(d.arena.Colate.Count, Is.EqualTo(0), "cento danni pesanti lo abbattono");
        }

        [Test] public void AncheICopliBaseScheggianoLaRoccia()
        {
            var d = new DuelloFinto(distanza: 12f);
            Entita e = Cola(d, Vector3.forward * 1.8f, FormaMateria.Muro, 2.5f);
            Roccia(d, e);
            var c = d.Verso(d.a, d.b); c.attacca = true;
            for (int i = 0; i < 40; i++) d.Passo(c);
            Assert.That(e.pezzo.vita, Is.LessThan(Numeri.VitaRoccia));
        }

        // ---------- strutture ----------

        [Test] public void IPezziSiImpilanoESeCedeQuelloSottoCadonoTutti()
        {
            var d = new DuelloFinto(distanza: 14f);
            Vector3 dove = Vector3.forward * 6f;
            Entita uno = Cola(d, dove, FormaMateria.Blocco, 1.5f);
            Roccia(d, uno);
            Entita due = Cola(d, dove + Vector3.up * 1.5f, FormaMateria.Blocco, 1.5f);
            Roccia(d, due);
            Entita tre = Cola(d, dove + Vector3.up * 3f);
            Roccia(d, tre);
            Assert.That(due.posizione.y, Is.EqualTo(1.5f).Within(0.01f));
            Assert.That(tre.posizione.y, Is.EqualTo(3f).Within(0.01f));
            Assert.That(d.arena.Suolo(dove + Vector3.up * 5f).y, Is.EqualTo(3.4f).Within(0.01f));
            d.arena.Scheggia(uno, 200f, true);
            d.Passo();
            d.Passo();
            Assert.That(d.arena.Colate.Count, Is.EqualTo(0));
        }

        [Test] public void AltraLavaSiPosaAncheSuQuellaAppenaCaduta()
        {
            var d = new DuelloFinto(distanza: 14f);
            Entita uno = Cola(d, Vector3.forward * 6f);
            FinoATerra(d, uno);
            d.Aspetta(0.1f);
            Entita due = Cola(d, Vector3.forward * 6f + Vector3.up * 0.4f);
            Assert.That(due.posizione.y, Is.EqualTo(0.4f).Within(0.01f));
            Assert.That(due.dati.raggio, Is.LessThan(uno.dati.raggio), "in alto si allarga meno");
        }

        [Test] public void NonSiCostruisceOltreSeiMetri()
        {
            var d = new DuelloFinto(distanza: 14f);
            float quota = 0f;
            for (int i = 0; i < 12; i++)
            {
                Entita e = Cola(d, new Vector3(0f, quota, 6f), FormaMateria.Blocco, 1.3f);
                if (e == null) break;
                FinoATerra(d, e);
                d.Aspetta(0.05f);
                quota = e.posizione.y + e.dati.altezza;
            }
            Assert.That(quota, Is.InRange(5.8f, 6.01f));
        }

        [Test] public void NonCETettoAlNumeroDiPezzi()
        {
            var d = new DuelloFinto(distanza: 14f);
            for (int i = 0; i < 40; i++) Assert.That(Cola(d, new Vector3(-12f + i % 10 * 2.6f, 0f, -10f + i / 10 * 3f), raggio: 1f), Is.Not.Null);
            d.Aspetta(6f);
            Assert.That(d.arena.Colate.Count(e => e.dati.calore.Fase(d.ora) == FaseMateria.Roccia), Is.EqualTo(40));
        }

        [Test] public void NessunPezzoEsceDalFoglio()
        {
            var d = new DuelloFinto(distanza: 6f);
            foreach (FormaMateria f in new[] { FormaMateria.Pozza, FormaMateria.Blocco, FormaMateria.Altopiano })
                foreach (Vector3 dove in new[] { new Vector3(14.9f, 0f, 14.9f), new Vector3(-20f, 0f, 3f), new Vector3(0f, 0f, -14f) })
                {
                    Sagoma s = Cola(d, dove, f, raggio: 4f).Sagoma;
                    for (float a = 0f; a < 360f; a += 7f)
                        for (float r = 0.2f; r < 4f; r += 0.2f)
                        {
                            Vector3 p = s.centro + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                            if (Mathf.Abs(p.x) > 15.2f || Mathf.Abs(p.z) > 15.2f) Assert.That(s.Cima(p, out _, out _), Is.False, $"{f} in {p}");
                        }
                }
        }

        [Test] public void ChiVieneChiusoDaUnaColataNeEsceDaSopra()
        {
            var d = new DuelloFinto(distanza: 6f);
            foreach (FormaMateria f in new[] { FormaMateria.Pozza, FormaMateria.Blocco, FormaMateria.Muro, FormaMateria.Altopiano })
            {
                d.arena.Sgombra();
                d.b.posizione = Vector3.forward * 6f;
                Entita e = Cola(d, d.b.posizione, f, 2f);
                Roccia(d, e);
                d.Passo();
                Assert.That(d.b.posizione.y, Is.GreaterThan(1.9f), f.ToString());
                Assert.That(d.arena.Libero(d.b.Petto, d.b.Petto + Vector3.right * 9f), $"{f}: in cima la vista è libera");
            }
        }

        [Test] public void IlFiumeDiventaUnaPasserellaESiFermaControUnaParete()
        {
            var d = Lancia(Fiume, 14f);
            Entita e = d.arena.Colate[0];
            Assert.That(e.dati.lunghezza, Is.InRange(12f, 14.5f), "arriva fino al margine del foglio");
            Roccia(d, e);
            Assert.That(d.arena.Suolo(new Vector3(0f, 1f, 8f)).y, Is.EqualTo(0.6f).Within(0.03f));

            var f = new DuelloFinto(distanza: 14f);
            Entita muro = Cola(f, Vector3.forward * 7f, FormaMateria.Muro, 2.5f);
            Roccia(f, muro);
            f.Lancia(Fiume);
            while (f.arena.Colate.Count < 2) f.Passo();
            Assert.That(f.arena.Colate[1].dati.lunghezza, Is.InRange(4f, 6.5f));
        }

        [Test] public void LEruzioneLasciaUnBloccoETreGradini()
        {
            var d = Lancia(Eruzione, 8f);
            d.b.posizione = Vector3.right * 12f;
            d.Aspetta(6f);
            float[] alte = d.arena.Colate.Select(e => e.dati.altezza).OrderByDescending(x => x).ToArray();
            Assert.That(alte, Is.EqualTo(new[] { 2f, 1.5f, 1f, 0.5f }));
            // Ogni gradino tocca il successivo: si sale un mezzo metro alla volta.
            var pezzi = d.arena.Colate.OrderBy(e => e.dati.altezza).ToArray();
            for (int i = 1; i < pezzi.Length; i++)
                Assert.That(Combattimento.Distanza(pezzi[i].posizione, pezzi[i - 1].posizione), Is.LessThan(pezzi[i].dati.raggio + pezzi[i - 1].dati.raggio - 0.2f));
        }

        [Test] public void IlCataclismaLasciaUnAltopianoSuCuiSiSale()
        {
            var d = Lancia(Cataclisma, 13f);
            Entita e = d.arena.Colate[0];
            Roccia(d, e);
            Assert.That(d.arena.Suolo(new Vector3(0f, 2f, 5f)).y, Is.EqualTo(1f).Within(0.01f));
            Assert.That(d.a.posizione.y, Is.GreaterThan(0.95f));
        }

        // ---------- reazioni ----------

        static DuelloFinto Reazione(int spell, Sottoclasse chi, out Entita e, float attesa = 0.5f)
        {
            var d = new DuelloFinto(chi, Sottoclasse.Lava, 8f);
            e = d.arena.Cola(d.b, Pozza, 7, FormaMateria.Pozza, Vector3.forward * 5f, Vector3.forward, null, 2.5f, 0f, 0f, 0.4f, 0f, 0f, 0f);
            FinoATerra(d, e);
            d.Aspetta(attesa);
            d.arena.Reagisce(e, Schede.Trova(spell));
            return d;
        }

        [Test] public void LAcquaFaRocciaSubitoEIlVaporeNasconde()
        {
            var d = Reazione(201, Sottoclasse.Ghiaccio, out Entita e);
            d.b.posizione = e.posizione;
            d.Aspetta(Raffredda.ConAcqua + 0.05f);
            Assert.That(e.dati.calore.Fase(d.ora) == FaseMateria.Roccia);
            Assert.That(d.arena.Vede(d.a, d.b), Is.False, "nel vapore non si vede");
            d.Aspetta(Numeri.DurataVapore);
            Assert.That(d.arena.Vede(d.a, d.b));
            Assert.That(Tempo.Mancano(e.dati.fine, d.ora), Is.InRange(16f, 18f), "i venti secondi partono da quando è roccia");
        }

        [Test] public void LAriaRaffreddaInUnTerzoDelTempo()
        {
            uint tocca = 0;
            Reazione(701, Sottoclasse.Fulmine, out Entita e, 0f);
            tocca = e.dati.calore.da;
            Assert.That(Tempo.Secondi(e.dati.calore.Roccia - tocca), Is.InRange(1.6f, 1.75f));
        }

        [Test] public void IlFuocoRiscioglieLaRocciaECioCheReggevaCrolla()
        {
            var d = new DuelloFinto(Sottoclasse.Plasma, Sottoclasse.Lava, 8f);
            Entita e = Cola(d, Vector3.forward * 5f, FormaMateria.Blocco, 1f);
            Roccia(d, e);
            Entita sopra = Cola(d, new Vector3(0f, 1f, 5f));
            Roccia(d, sopra);
            Assert.That(d.arena.Reagisce(e, Schede.Trova(301)));
            d.Passo();
            Assert.That(e.dati.calore.Fase(d.ora) == FaseMateria.Liquida);
            Assert.That(d.arena.Colate.Count, Is.EqualTo(1));
            Assert.That(d.arena.Suolo(e.posizione + Vector3.up).y, Is.EqualTo(0f), "non regge più nessuno");
        }

        [Test] public void LaLavaLanciataSiPosaSullaRocciaMaIlPugnoLaRiscioglie()
        {
            var d = new DuelloFinto(distanza: 14f);
            Entita e = Cola(d, Vector3.forward * 1.5f, FormaMateria.Muro, 2.5f);
            Roccia(d, e);
            Assert.That(d.arena.Reagisce(e, Schede.Trova(Pozza)), Is.False);
            d.Lancia(101);
            d.Aspetta(0.3f);
            Assert.That(e.dati.calore.Fase(d.ora) == FaseMateria.Liquida);
        }

        [Test] public void LaLavaSciogliIlGhiaccioInVapore()
        {
            var d = new DuelloFinto(Sottoclasse.Ghiaccio, Sottoclasse.Lava, 14f);
            d.Lancia(204);
            d.Aspetta(0.5f);
            Assert.That(d.arena.Entita.Any(e => e.Ghiaccio));
            Entita lava = Cola(d, Vector3.forward * 6f);
            FinoATerra(d, lava);
            d.Passo();
            Assert.That(d.arena.Entita.Any(e => e.Ghiaccio), Is.False);
            Assert.That(d.arena.Entita.Any(e => e.suolo?.fumo == true));
        }

        [Test] public void LeSpellVereReagisconoConLaLava()
        {
            // Una scheggia di gelo che passa sopra una pozza la indurisce; un turbine la raffredda.
            foreach (var (chi, spell, ritmo) in new[] { (Sottoclasse.Ghiaccio, 201, Calore.RitmoAcqua), (Sottoclasse.LamaDelVento, 801, Calore.RitmoAria) })
            {
                var d = new DuelloFinto(chi, Sottoclasse.Lava, 8f);
                Entita e = d.arena.Cola(d.b, Pozza, 7, FormaMateria.Pozza, Vector3.forward * 2.5f, Vector3.forward, null, 2.4f, 0f, 0f, 0.4f, 0f, 0f, 0f);
                FinoATerra(d, e);
                d.Lancia(spell);
                d.Aspetta(1.2f);
                Assert.That(e.dati.calore.ritmo, Is.EqualTo(ritmo).Within(0.01f), Schede.Trova(spell).nome);
            }
        }
    }
}
