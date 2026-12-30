using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    public class GettoTest
    {
        static readonly Getto Medio = new Getto(new Vector3(0f, 1.2f, 0f), new Vector3(0f, 0f, 10f));

        [Test]
        public void TestaECodaPartonoInsiemeDallaMano()
        {
            Assert.That(Medio.Testa(0f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(Medio.Coda(0f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(Vector3.Distance(Medio.da, Medio.Punto(0f)), Is.LessThan(1e-3f));
            Assert.That(Vector3.Distance(Medio.a, Medio.Punto(1f)), Is.LessThan(1e-3f));
        }

        [Test]
        public void LaCodaNonSuperaMaiLaTestaENessunaTornaIndietro()
        {
            float testa = 0f, coda = 0f;
            for (float t = 0f; t < Medio.Arrivo + 0.5f; t += 1f / 60f)
            {
                Assert.That(Medio.Coda(t), Is.LessThanOrEqualTo(Medio.Testa(t) + 1e-4f), $"a {t:0.00} s");
                Assert.That(Medio.Testa(t), Is.GreaterThanOrEqualTo(testa - 1e-4f));
                Assert.That(Medio.Coda(t), Is.GreaterThanOrEqualTo(coda - 1e-4f));
                testa = Medio.Testa(t);
                coda = Medio.Coda(t);
            }
        }

        [Test]
        public void IlCorpoSiAllungaPoiLaCodaVieneRisucchiata()
        {
            float massimo = 0f;
            for (float t = 0f; t < Medio.Arrivo; t += 1f / 60f) massimo = Mathf.Max(massimo, Medio.Allungamento(t));
            Assert.That(massimo, Is.GreaterThan(0.4f), "deve stirarsi per almeno il 40% della distanza");
            Assert.That(Medio.Testa(Medio.Volo), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(Medio.Coda(Medio.Volo), Is.LessThan(0.8f), "quando la testa tocca terra la coda è ancora in viaggio");
            Assert.That(Medio.Coda(Medio.Arrivo), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(Medio.Allungamento(Medio.Arrivo), Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void PiuLontanoCiMetteDiPiu()
        {
            var vicino = new Getto(Vector3.up, new Vector3(0f, 0f, 4f));
            var lontano = new Getto(Vector3.up, new Vector3(0f, 0f, 16f));
            Assert.That(vicino.Volo, Is.LessThan(lontano.Volo));
        }

        [Test]
        public void OgniBersaglioDaValoriPossibili()
        {
            foreach (Vector3 bersaglio in new[] { new Vector3(0f, 1.2f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 3f, 0f), new Vector3(5f, -3f, 5f) })
            {
                var g = new Getto(new Vector3(0f, 1.2f, 0f), bersaglio);
                for (float t = 0f; t < 2f; t += 0.05f)
                {
                    Vector3 p = g.Punto(g.Testa(t));
                    float somma = p.x + p.y + p.z;
                    Assert.That(!float.IsNaN(somma) && !float.IsInfinity(somma), $"verso {bersaglio} a {t:0.00} s");
                }
                Assert.That(Vector3.Distance(g.a, g.Punto(g.Testa(g.Arrivo))), Is.LessThan(1e-3f));
            }
        }

        [Test]
        public void SiRaffreddaInTreStati()
        {
            Assert.That(Raffredda.Freddo(-1f), Is.EqualTo(0f));
            Assert.That(Raffredda.FaseDi(Raffredda.Freddo(2.9f)) == FaseMateria.Liquida);
            Assert.That(Raffredda.FaseDi(Raffredda.Freddo(3.1f)) == FaseMateria.Crosta);
            Assert.That(Raffredda.FaseDi(Raffredda.Freddo(4.9f)) == FaseMateria.Crosta);
            Assert.That(Raffredda.FaseDi(Raffredda.Freddo(5.01f)) == FaseMateria.Roccia);
        }

        [Test]
        public void LAcquaSolidificaSubitoMaSoloATerra()
        {
            Calore c = Calore.Nuovo(1000);
            Assert.That(c.Affretta(1060, Calore.RitmoAcqua));
            Assert.That(c.Fase(1062) != FaseMateria.Roccia, "un attimo ci vuole");
            Assert.That(c.Fase(1060 + Tempo.Istanti(Raffredda.ConAcqua)) == FaseMateria.Roccia);
            Calore inVolo = Calore.Nuovo(1000);
            inVolo.Affretta(980, Calore.RitmoAcqua);
            Assert.That(inVolo.Freddo(999), Is.EqualTo(0f), "in volo resta liquida");
            Assert.That(inVolo.Fase(1000 + Tempo.Istanti(Raffredda.ConAcqua)) == FaseMateria.Roccia);
        }

        [Test]
        public void IlCaloreSaInAnticipoQuandoSaraRoccia()
        {
            foreach (float ritmo in new[] { 1f, Calore.RitmoAria, Calore.RitmoAcqua })
                for (uint quando = 1001; quando < 1290; quando += 37)
                {
                    Calore c = Calore.Nuovo(1000);
                    if (ritmo > 1f) c.Affretta(quando, ritmo);
                    Assert.That(c.Fase(c.Roccia - 1) == FaseMateria.Crosta, $"ritmo {ritmo} da {quando}");
                    Assert.That(c.Fase(c.Roccia) == FaseMateria.Roccia);
                }
        }
    }
}
