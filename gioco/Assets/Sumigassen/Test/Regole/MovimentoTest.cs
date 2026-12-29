using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    public class MovimentoTest
    {
        const float Tick = 1f / 60f;
        static readonly ParametriMovimento P = ParametriMovimento.Base;

        static void Uguali(Vector3 atteso, Vector3 ottenuto) =>
            Assert.That(Vector3.Distance(atteso, ottenuto), Is.LessThan(0.001f), $"atteso {atteso}, ottenuto {ottenuto}");

        static Vector3 Corri(Vector3 velocita, Vector3 direzione, bool aTerra, int tick)
        {
            for (int i = 0; i < tick; i++) velocita = Movimento.Passo(velocita, direzione, aTerra, P, Tick);
            return velocita;
        }

        [Test] public void AvantiSegueLaTelecamera()
        {
            Uguali(Vector3.forward, Movimento.Direzione(Vector2.up, 0f));
            Uguali(Vector3.right, Movimento.Direzione(Vector2.up, 90f));
        }

        [Test] public void InDiagonaleNonSiCorreDiPiu() =>
            Assert.That(Movimento.Direzione(new Vector2(1f, 1f), 30f).magnitude, Is.EqualTo(1f).Within(0.001f));

        [Test] public void LaDirezioneRestaOrizzontale() =>
            Assert.That(Movimento.Direzione(new Vector2(0.3f, 0.7f), 200f).y, Is.EqualTo(0f));

        [Test] public void RaggiungeLaVelocitaMassimaSenzaSuperarla()
        {
            var v = Corri(Vector3.zero, Vector3.forward, true, 60);
            Assert.That(v.z, Is.EqualTo(P.velocita).Within(0.001f));
        }

        [Test] public void SiFermaQuandoSiLasciaIlTasto()
        {
            var v = Corri(Vector3.forward * P.velocita, Vector3.zero, true, 30);
            Assert.That(new Vector2(v.x, v.z).magnitude, Is.EqualTo(0f).Within(0.001f));
        }

        [Test] public void InAriaCade()
        {
            var v = Corri(Vector3.zero, Vector3.zero, false, 60);
            Assert.That(v.y, Is.EqualTo(-P.gravita).Within(0.01f));
        }

        [Test] public void ATerraNonAccumulaCaduta()
        {
            var v = Corri(new Vector3(0f, -30f, 0f), Vector3.zero, true, 60);
            Assert.That(v.y, Is.LessThan(0f).And.GreaterThan(-5f));
        }
    }
}
