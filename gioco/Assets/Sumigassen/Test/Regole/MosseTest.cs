using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    public class MosseTest
    {
        const float Tick = 1f / 60f;
        static readonly ParametriMovimento P = ParametriMovimento.Base;

        StatoMovimento stato;
        Vector3 posizione;
        uint istante;

        [SetUp] public void Prepara()
        {
            stato = new StatoMovimento { aTerra = true };
            posizione = Vector3.zero;
            istante = 1000;
        }

        static uint Istanti(float secondi) => (uint)Mathf.RoundToInt(secondi * Movimento.IstantiAlSecondo);

        // Pavimento a quota zero, nient'altro attorno.
        void Avanza(RichiestaMovimento r, int volte = 1)
        {
            for (int i = 0; i < volte; i++)
            {
                posizione += Movimento.Avanza(ref stato, r, P, istante++, Tick);
                stato.aTerra = posizione.y <= 0f;
                if (stato.aTerra) posizione.y = 0f;
            }
        }

        [Test] public void LoScattoPercorreLaDistanzaInUnIstante()
        {
            Avanza(new RichiestaMovimento { direzione = Vector3.right, fronte = Vector3.forward, scatta = true });
            Assert.That(posizione.x, Is.EqualTo(P.distanzaScatto).Within(0.001f));
            Assert.That(posizione.z, Is.EqualTo(0f).Within(0.001f));
        }

        [Test] public void DaFermoLoScattoVaInAvanti()
        {
            Avanza(new RichiestaMovimento { fronte = Vector3.back, scatta = true });
            Assert.That(posizione.z, Is.EqualTo(-P.distanzaScatto).Within(0.001f));
        }

        [Test] public void LoScattoAspettaLaRicarica()
        {
            var scatto = new RichiestaMovimento { fronte = Vector3.forward, scatta = true };
            Avanza(scatto);
            Avanza(scatto);
            Assert.That(posizione.z, Is.LessThan(P.distanzaScatto + 0.2f), "il secondo scatto non doveva partire");
            istante = 1000 + Istanti(P.ricaricaScatto);
            float prima = posizione.z;
            Avanza(scatto);
            Assert.That(posizione.z - prima, Is.GreaterThan(P.distanzaScatto - 0.1f), "a ricarica finita deve partire");
        }

        [Test] public void LoScattoFermaLaCaduta()
        {
            stato = new StatoMovimento { velocita = new Vector3(0f, -20f, 0f) };
            Avanza(new RichiestaMovimento { fronte = Vector3.forward, scatta = true });
            Assert.That(stato.velocita.y, Is.EqualTo(0f).Within(0.001f));
            Assert.That(posizione.y, Is.EqualTo(0f).Within(0.001f));
        }

        [Test] public void IlSaltoArrivaAllAltezzaGiusta()
        {
            Avanza(new RichiestaMovimento { salta = true });
            float massimo = 0f;
            for (int i = 0; i < 120; i++) { Avanza(default); massimo = Mathf.Max(massimo, posizione.y); }
            Assert.That(massimo, Is.EqualTo(P.altezzaSalto).Within(0.15f));
            Assert.That(stato.aTerra, Is.True);
        }

        [Test] public void InAriaNonSiSaltaDiNuovo()
        {
            stato = new StatoMovimento { aTerra = false };
            posizione.y = 5f;
            Avanza(new RichiestaMovimento { salta = true });
            Assert.That(stato.velocita.y, Is.LessThan(0f));
        }

        [Test] public void IlSaltoAspettaLaRicarica()
        {
            stato.saltoPronto = istante + 10;
            Avanza(new RichiestaMovimento { salta = true });
            Assert.That(stato.velocita.y, Is.LessThanOrEqualTo(0f));
        }

        [Test] public void SiArrampicaTenendoIlTastoControUnaParete()
        {
            stato.saltoPronto = uint.MaxValue;
            Avanza(new RichiestaMovimento { siAggrappa = true, pareteDavanti = true, fronte = Vector3.forward }, 30);
            Assert.That(posizione.y, Is.EqualTo(P.velocitaArrampicata * 0.5f).Within(0.1f));
        }

        [Test] public void SenzaPareteNonCiSiArrampica()
        {
            Avanza(new RichiestaMovimento { siAggrappa = true }, 30);
            Assert.That(posizione.y, Is.EqualTo(0f));
        }

        [Test] public void LArrampicataFinisceEAspettaLaRicarica()
        {
            stato.saltoPronto = uint.MaxValue;
            var parete = new RichiestaMovimento { siAggrappa = true, pareteDavanti = true };
            Avanza(parete, (int)Istanti(P.durataArrampicata) + 5);
            Assert.That(stato.inArrampicata, Is.False);
            Avanza(parete, 60);
            Assert.That(stato.inArrampicata, Is.False, "deve aspettare la ricarica");
            istante += Istanti(P.ricaricaArrampicata);
            Avanza(parete);
            Assert.That(stato.inArrampicata, Is.True, "a ricarica finita si può di nuovo");
        }

        [Test] public void InCimaAllaPareteSiVieneSpintiOltreIlBordo()
        {
            stato.saltoPronto = uint.MaxValue;
            Avanza(new RichiestaMovimento { siAggrappa = true, pareteDavanti = true }, 10);
            Avanza(new RichiestaMovimento { siAggrappa = true, pareteDavanti = false, direzione = Vector3.forward });
            Assert.That(stato.inArrampicata, Is.False);
            Assert.That(stato.velocita.y, Is.EqualTo(P.spintaInCima).Within(0.001f));
        }

        [Test] public void AfferrandoLaPareteInCadutaSiRisale()
        {
            stato = new StatoMovimento { velocita = new Vector3(0f, -15f, 0f) };
            posizione.y = -3f;
            stato.saltoPronto = uint.MaxValue;
            Avanza(new RichiestaMovimento { siAggrappa = true, pareteDavanti = true });
            Assert.That(stato.velocita.y, Is.EqualTo(P.velocitaArrampicata).Within(0.001f));
        }
    }
}
