using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    public class CodiceStanzaTest
    {
        [Test] public void IlCodiceRiportaLIndirizzo()
        {
            var caso = new System.Random(3);
            for (int i = 0; i < 2000; i++)
            {
                byte B() => (byte)caso.Next(256);
                (byte a, byte b, byte c, byte d) = (B(), B(), B(), B());
                var porta = (ushort)(7979 + caso.Next(16));
                string codice = CodiceStanza.DaIndirizzo(a, b, c, d, porta);
                Assert.That(codice.Length, Is.EqualTo(8));
                Assert.That(CodiceStanza.Leggi(CodiceStanza.Mostra(codice).ToLowerInvariant(), out string ip, out ushort p));
                Assert.That((ip, p), Is.EqualTo(($"{a}.{b}.{c}.{d}", porta)));
            }
        }

        [Test] public void QuasiTuttiGliErroriDiBattituraSiNotano()
        {
            string giusto = CodiceStanza.DaIndirizzo(192, 168, 1, 23, 7979);
            int passati = 0, provati = 0;
            foreach (char lettera in "ABCDEFGHJKLMNPQRSTUVWXYZ23456789")
                for (int i = 0; i < giusto.Length; i++)
                {
                    if (giusto[i] == lettera) continue;
                    provati++;
                    if (CodiceStanza.Leggi(giusto[..i] + lettera + giusto[(i + 1)..], out _, out _)) passati++;
                }
            Assert.That(passati / (float)provati, Is.LessThan(0.12f));
            Assert.That(CodiceStanza.Leggi("CIAO", out _, out _), Is.False);
            Assert.That(CodiceStanza.Leggi(null, out _, out _), Is.False);
        }

        [Test] public void IlCodiceCortoNonHaLettereCheSiConfondono()
        {
            var caso = new System.Random(1);
            for (int i = 0; i < 200; i++)
            {
                string c = CodiceStanza.ACaso(caso.Next);
                Assert.That(CodiceStanza.Pulisci(c), Is.EqualTo(c));
                Assert.That(c.Length, Is.EqualTo(5));
                Assert.That(c.Any(x => "IO01".Contains(x)), Is.False);
            }
        }
    }

    public class ArenaTest
    {
        static IEnumerable<Arena> Tutte => Arene.Tutte;

        [Test] public void CEUnArenaPerOgniElemento() =>
            Assert.That(Arene.Tutte.Select(a => a.elemento).Distinct().Count(), Is.EqualTo(6));

        [Test] public void NessunLatoEAvvantaggiato([ValueSource(nameof(Tutte))] Arena a)
        {
            // Girando il foglio di mezzo giro deve tornare identico, partenze comprese.
            for (int x = -14; x <= 14; x++)
                for (int z = -14; z <= 14; z++)
                {
                    var p = new Vector3(x, 0, z);
                    Assert.That(a.pezzi.Min(q => q.Distanza(p)), Is.EqualTo(a.pezzi.Min(q => q.Distanza(-p))).Within(0.01), $"{a.nome} in {p}");
                }
            Assert.That(a.partenze[0].x, Is.EqualTo(-a.partenze[1].x));
            Assert.That(a.partenze[0].z, Is.EqualTo(-a.partenze[1].z));
        }

        [Test] public void LePartenzeSonoLibereEGliOstacoliStannoSulFoglio([ValueSource(nameof(Tutte))] Arena a)
        {
            foreach (PezzoArena p in a.pezzi)
            {
                foreach (Vector3 v in a.partenze) Assert.That(p.Distanza(v), Is.GreaterThan(1.8f), $"{a.nome}: {p.centro}");
                Assert.That(Mathf.Max(Mathf.Abs(p.centro.x) + p.misura.x / 2f, Mathf.Abs(p.centro.z)), Is.LessThan(Arena.MezzoLato), a.nome);
                Assert.That(p.Distanza(Vector3.zero), Is.GreaterThan(2.5f), "il centro resta aperto");
            }
        }

        [Test] public void GliIncontriNonSiSovrappongono()
        {
            for (int i = 1; i <= 8; i++)
                for (int j = i + 1; j <= 8; j++) Assert.That(Vector3.Distance(Arena.Centro(i), Arena.Centro(j)), Is.GreaterThan(100f));
        }
    }

    public class FineMatchTest
    {
        static FineMatch.Posizione P(int id, float vita, float danni = 0, bool caduto = false, bool assente = false) => new() { id = id, vita = vita, danni = danni, caduto = caduto, assente = assente };

        static FineMatch.Esito Fine(FineMatch.Posizione a, FineMatch.Posizione b, bool tempo = false)
        {
            Assert.That(FineMatch.Decidi(new[] { a, b }, tempo, out var e), "il match doveva finire");
            return e;
        }

        [Test] public void FinchéSonoInPiediSiContinua() =>
            Assert.That(FineMatch.Decidi(new[] { P(1, 0.2f), P(2, 0.9f) }, false, out _), Is.False);

        [Test] public void VitaAZero()
        {
            var e = Fine(P(1, 0f, 900), P(2, 0.01f));
            Assert.That((e.vincitore, e.motivo), Is.EqualTo((2, Motivo.Vita)));
        }

        [Test] public void ChiCadePerdeQualunqueSiaLaSuaVita()
        {
            var e = Fine(P(1, 1f, 900, caduto: true), P(2, 0.01f));
            Assert.That((e.vincitore, e.motivo), Is.EqualTo((2, Motivo.Caduta)));
        }

        [Test] public void ATempoScadutoVinceLaPercentualePiuAlta()
        {
            var e = Fine(P(1, 0.6f), P(2, 0.5f, 900), tempo: true);
            Assert.That((e.vincitore, e.motivo), Is.EqualTo((1, Motivo.Tempo)));
        }

        [Test] public void AParitaVinceChiHaFattoPiuDanni()
        {
            Assert.That(Fine(P(1, 0.5f, 300), P(2, 0.5f, 310), tempo: true).vincitore, Is.EqualTo(2));
            Assert.That(Fine(P(1, 0f, 800), P(2, 0f, 750)).vincitore, Is.EqualTo(1), "eliminati insieme");
            Assert.That(Fine(P(1, 0.5f, 300), P(2, 0.5f, 300), tempo: true).vincitore, Is.EqualTo(0), "pari davvero");
        }

        [Test] public void ChiAbbandonaPerde()
        {
            var e = Fine(P(1, 1f, 900, assente: true), P(2, 0.1f));
            Assert.That((e.vincitore, e.motivo), Is.EqualTo((2, Motivo.Abbandono)));
        }
    }
}
