using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    public class AggancioTest
    {
        static Candidato C(int id, float x, float z, bool visibile = true) =>
            new Candidato { id = id, posizione = new Vector3(x, 0f, z), visibile = visibile };

        static int Premi(int attuale, params Candidato[] candidati) =>
            Aggancio.Premi(candidati, Vector3.zero, Vector3.forward, attuale);

        [Test] public void AgganciaChiSiStaGuardando() =>
            Assert.That(Premi(Aggancio.Nessuno, C(1, 8f, 1f), C(2, 1f, 15f)), Is.EqualTo(2));

        [Test] public void TraDueNellaStessaDirezioneVinceIlPiuVicino() =>
            Assert.That(Premi(Aggancio.Nessuno, C(1, 0f, 20f), C(2, 0f, 6f)), Is.EqualTo(2));

        [Test] public void AgganciaAncheAlleSpalleSeNonCeAltro() =>
            Assert.That(Premi(Aggancio.Nessuno, C(7, 0f, -5f)), Is.EqualTo(7));

        [Test] public void ChiENascostoNonSiAggancia() =>
            Assert.That(Premi(Aggancio.Nessuno, C(1, 0f, 5f, visibile: false), C(2, 9f, 2f)), Is.EqualTo(2));

        [Test] public void OltreLaPortataNonSiAggancia() =>
            Assert.That(Premi(Aggancio.Nessuno, C(1, 0f, Aggancio.Portata + 1f)), Is.EqualTo(Aggancio.Nessuno));

        [Test] public void PremendoAncoraSiPassanoTuttiInOrdine()
        {
            var tre = new[] { C(3, 2f, 9f), C(5, 0f, 9f), C(9, -2f, 9f) };
            Assert.That(Premi(3, tre), Is.EqualTo(5));
            Assert.That(Premi(5, tre), Is.EqualTo(9));
            Assert.That(Premi(9, tre), Is.EqualTo(3));
        }

        [Test] public void ConUnSoloAvversarioIlSecondoColpoLoLascia() =>
            Assert.That(Premi(4, C(4, 0f, 5f)), Is.EqualTo(Aggancio.Nessuno));

        [Test] public void NelCambioSiSaltaChiENascosto() =>
            Assert.That(Premi(3, C(3, 0f, 5f), C(5, 1f, 5f, visibile: false), C(9, 2f, 5f)), Is.EqualTo(9));

        [Test] public void LAggancioRestaEntroLaPortata()
        {
            Assert.That(Aggancio.Resta(Vector3.zero, new Vector3(0f, 0f, Aggancio.Portata - 1f)), Is.True);
            Assert.That(Aggancio.Resta(Vector3.zero, new Vector3(0f, 0f, Aggancio.Portata + 1f)), Is.False);
        }
    }
}
