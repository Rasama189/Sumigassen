using System.Linq;
using NUnit.Framework;

namespace Sumi.Regole.Test
{
    public class SceltaTest
    {
        static readonly Sottoclasse[] Tutte = (Sottoclasse[])System.Enum.GetValues(typeof(Sottoclasse));

        static Scelta Vuota(Sottoclasse s = Sottoclasse.Lava) => new(s, default);
        static Scelta Iniziale(Sottoclasse s = Sottoclasse.Lava) => new(s, Schede.SetIniziale(s));
        static int[] Normali(Sottoclasse s = Sottoclasse.Lava) => Schede.Di(s).Where(x => !x.Ultimate).Select(x => x.id).ToArray();
        static int[] Ultimate(Sottoclasse s = Sottoclasse.Lava) => Schede.Di(s).Where(x => x.Ultimate).Select(x => x.id).ToArray();

        [Test] public void OgniSpellSiPuoPrendere([ValueSource(nameof(Tutte))] Sottoclasse s)
        {
            Assert.That(Schede.Di(s).Count, Is.EqualTo(12));
            foreach (Spell x in Schede.Di(s)) Assert.That(Vuota(s).Commuta(x.id).PostoDi(x.id), Is.EqualTo(x.Ultimate ? 7 : 1), x.nome);
        }

        [Test] public void SeiNormaliEUnUltimateBastano()
        {
            Scelta s = Vuota();
            foreach (int id in Normali().Skip(4)) { Assert.That(s.Completa, Is.False); s = s.Commuta(id); }
            Assert.That(s.QuanteNormali, Is.EqualTo(6));
            Assert.That(s.Completa, Is.False, "manca l'ultimate");
            Assert.That(s.Commuta(Ultimate()[1]).Completa);
        }

        [Test] public void LaSettimaNormaleNonEntra()
        {
            Scelta s = Iniziale();
            int fuori = Normali().First(id => s.PostoDi(id) == 0);
            Assert.That(s.Commuta(fuori), Is.EqualTo(s));
        }

        [Test] public void RiprendereUnaSpellUsaIlPostoLasciatoVuoto()
        {
            Scelta s = Iniziale();
            int fuori = Normali().First(id => s.PostoDi(id) == 0);
            s = s.Commuta(s.set[3]).Commuta(fuori);
            Assert.That(s.PostoDi(fuori), Is.EqualTo(3));
            Assert.That(s.Completa);
        }

        [Test] public void UnUltimateSostituisceLAltra()
        {
            Scelta s = Vuota().Commuta(Ultimate()[0]).Commuta(Ultimate()[1]);
            Assert.That(s.set.s7, Is.EqualTo(Ultimate()[1]));
            Assert.That(s.QuanteNormali, Is.Zero);
        }

        [Test] public void SiDecideIlTasto()
        {
            Scelta s = Iniziale();
            int prima = s.set[1], quinta = s.set[5];
            Scelta t = s.Metti(quinta, 1);
            Assert.That((t.set[1], t.set[5]), Is.EqualTo((quinta, prima)), "si scambiano");
            int fuori = Normali().First(id => s.PostoDi(id) == 0);
            t = s.Metti(fuori, 2);
            Assert.That(t.set[2], Is.EqualTo(fuori));
            Assert.That(t.PostoDi(s.set[2]), Is.Zero, "quella di prima esce");
            Assert.That(t.Completa);
            Assert.That(s.Metti(Ultimate()[0], 2), Is.EqualTo(s), "l'ultimate sta solo al suo posto");
            Assert.That(s.Metti(fuori, 7), Is.EqualTo(s));
        }

        [Test] public void SiScambianoDuePosti()
        {
            Scelta s = Iniziale();
            Scelta t = s.Scambia(1, 6);
            Assert.That((t.set[1], t.set[6]), Is.EqualTo((s.set[6], s.set[1])));
            Assert.That(s.Scambia(1, 7), Is.EqualTo(s));
            Scelta conVuoto = s.Togli(s.set[2]).Scambia(1, 2);
            Assert.That((conVuoto.set[1], conVuoto.set[2]), Is.EqualTo((0, s.set[1])));
        }

        [Test] public void NonSiPrendonoLeSpellDiUnAltro()
        {
            Assert.That(Vuota().Commuta(Normali(Sottoclasse.Ghiaccio)[0]), Is.EqualTo(Vuota()));
            Assert.That(Vuota().Commuta(9999), Is.EqualTo(Vuota()));
        }

        [Test] public void IlCodiceRiportaLaStessaScelta([ValueSource(nameof(Tutte))] Sottoclasse s)
        {
            foreach (Scelta x in new[] { Vuota(s), Iniziale(s), new Scelta(s, Schede.SetAvanzato(s)), Iniziale(s).Togli(Iniziale(s).set[4]).Scambia(1, 6) })
                Assert.That(Scelta.Da((int)s, x.Codice), Is.EqualTo(x));
        }

        [Test] public void QualsiasiNumeroArriviIlServerHaUnSetValido()
        {
            var caso = new System.Random(5);
            for (int i = 0; i < 3000; i++)
            {
                Scelta s = Scelta.Da(caso.Next(-3, 25), caso.Next(int.MinValue, int.MaxValue)).Riempita();
                Assert.That(s.Completa, $"giro {i}");
            }
            Assert.That(new Scelta((Sottoclasse)77, SetSpell.Da(101, 101, 201, 106, -4, 0, 102)).Riempita().Completa);
        }

        [Test] public void ATempoScadutoRestaCioCheSiEraScelto()
        {
            int terza = Normali()[9], ultimate = Ultimate()[1];
            Scelta s = Vuota().Metti(terza, 3).Commuta(ultimate).Riempita();
            Assert.That(s.Completa);
            Assert.That((s.set[3], s.set.s7), Is.EqualTo((terza, ultimate)));
            Assert.That(Iniziale().Riempita(), Is.EqualTo(Iniziale()));
        }

        [Test] public void IlComputerSceglieSempreUnSetValidoEUsaTutteLeSpell()
        {
            var caso = new System.Random(9);
            var viste = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 300; i++)
            {
                Scelta s = Scelta.ACaso(caso);
                Assert.That(s.Completa);
                for (int posto = 1; posto <= SetSpell.Posti; posto++) viste.Add(s.set[posto]);
            }
            Assert.That(viste.Count, Is.EqualTo(Schede.TutteLeSpell.Count()));
        }
    }
}
