using System;
using NUnit.Framework;


namespace Sumi.Regole.Test
{
    public class GuardarobaTest
    {
        static readonly Capo[] Voci = (Capo[])Enum.GetValues(typeof(Capo));

        [Test]
        public void OgniTipoHaAlmenoVentiPezzi()
        {
            foreach (Capo c in Guardaroba.Vestiti) Assert.That(Guardaroba.Quanti(c) - 1, Is.GreaterThanOrEqualTo(20), c.ToString());
            foreach (Capo c in new[] { Capo.Espressione, Capo.Segno, Capo.Capelli }) Assert.That(Guardaroba.Quanti(c), Is.GreaterThanOrEqualTo(20), c.ToString());
            Assert.That(Guardaroba.Quanti(Capo.Corporatura), Is.EqualTo(6));
        }

        [Test]
        public void OgniVoceStaNelSuoPostoSenzaToccareLeAltre()
        {
            foreach (Capo c in Voci)
            {
                Assert.That(Guardaroba.Quanti(c), Is.LessThanOrEqualTo(1 << (c == Capo.Corporatura ? 3 : c is Capo.Pelle or Capo.Iride || Guardaroba.ETinta(c) ? 5 : 6)), $"{c} non ci sta");
                int massimo = Guardaroba.Quanti(c) - 1;
                Abito a = new Abito().Con(c, massimo);
                Assert.That(a.Fatto);
                foreach (Capo altra in Voci) Assert.That(a[altra], Is.EqualTo(altra == c ? massimo : 0), $"{c} tocca {altra}");
            }
        }

        [Test]
        public void SiSalvaESiRilegge()
        {
            var caso = new Random(3);
            for (int i = 0; i < 200; i++) { Abito a = Guardaroba.ACaso(caso); Assert.That(Abito.Da(a.ToString()), Is.EqualTo(a)); }
            Assert.That(Abito.Da("").Fatto, Is.False);
            Assert.That(Abito.Da("non è un abito, ma ha 32 lettere!").Fatto, Is.False);
        }

        [Test]
        public void INumeriImpossibiliTornanoAZero()
        {
            Abito a = new Abito { a = ulong.MaxValue, b = ulong.MaxValue }.Pulito();
            foreach (Capo c in Voci) Assert.That(a[c], Is.LessThan(Guardaroba.Quanti(c)), c.ToString());
            Assert.That(new Abito { a = 12, b = 99 }.Pulito(), Is.EqualTo(default(Abito)), "senza il segno di scelta vale quello di partenza");
        }

        [Test]
        public void OgniSottoclasseHaUnAspettoDiPartenzaDiverso()
        {
            foreach (Sottoclasse s in Enum.GetValues(typeof(Sottoclasse))) Controlla(s);
        }

        static void Controlla(Sottoclasse s)
        {
            Abito a = Guardaroba.DiPartenza(s);
            Assert.That(a.Pulito(), Is.EqualTo(a));
            Assert.That(a[Capo.Armatura], Is.Not.Zero);
            foreach (Sottoclasse altra in Enum.GetValues(typeof(Sottoclasse))) if (altra != s) Assert.That(Guardaroba.DiPartenza(altra), Is.Not.EqualTo(a), $"{s} e {altra}");
        }

        [Test]
        public void INomiNonSiRipetono()
        {
            foreach (Capo c in Voci)
            {
                if (Guardaroba.ETinta(c) || c is Capo.Pelle or Capo.Iride) continue;
                var visti = new System.Collections.Generic.HashSet<string>();
                for (int i = 0; i < Guardaroba.Quanti(c); i++) Assert.That(visti.Add(Guardaroba.Nome(c, i)), $"{c}: {Guardaroba.Nome(c, i)}");
            }
        }

        [Test]
        public void LaTintaSegueIlSuoPezzo()
        {
            foreach (Capo c in Guardaroba.Vestiti) Assert.That(Guardaroba.TintaDi(c).ToString(), Is.EqualTo("Tinta" + c));
            Assert.That(Guardaroba.TintaDi(Capo.Capelli), Is.EqualTo(Capo.TintaCapelli));
            Assert.That(Guardaroba.TintaDi(Capo.Segno), Is.EqualTo(Capo.TintaSegno));
        }
    }
}
