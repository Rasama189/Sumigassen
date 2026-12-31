using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>Tutto ciò che si può scegliere di un personaggio. Le tinte seguono sempre il pezzo a cui appartengono.</summary>
    public enum Capo
    {
        Corporatura, Pelle, Espressione, Iride, Segno, TintaSegno, Capelli, TintaCapelli, Cappello, TintaCappello, Armatura, TintaArmatura,
        Spalle, TintaSpalle, Guanti, TintaGuanti, Gambali, TintaGambali, Stivali, TintaStivali, Mantello, TintaMantello
    }

    /// <summary>
    /// Come è fatto e vestito un personaggio, stretto in due numeri: così viaggia in rete e si salva in un attimo.
    /// Il valore predefinito vuol dire "come nasce la sua sottoclasse". È solo aspetto: nel combattimento non entra.
    /// </summary>
    [Serializable]
    public struct Abito : IEquatable<Abito>
    {
        public ulong a, b;

        const ulong Scelto = 1UL << 63;
        // Dove sta ogni voce: in quale dei due numeri, da quale bit e quanti.
        static readonly (bool primo, int da, int bit)[] posti = Posti();

        static (bool, int, int)[] Posti()
        {
            var r = new (bool, int, int)[(int)Capo.TintaMantello + 1];
            int da = 0;
            bool primo = true;
            for (int i = 0; i < r.Length; i++)
            {
                if (i == (int)Capo.Spalle) { primo = false; da = 0; }
                int bit = Guardaroba.Bit((Capo)i);
                r[i] = (primo, da, bit);
                da += bit;
            }
            return r;
        }

        /// <summary>Falso se nessuno ha scelto niente: allora vale l'aspetto di partenza della sottoclasse.</summary>
        public bool Fatto => (a & Scelto) != 0;

        public int this[Capo c]
        {
            get
            {
                (bool primo, int da, int bit) = posti[(int)c];
                return (int)((primo ? a : b) >> da & (1UL << bit) - 1);
            }
        }

        /// <summary>Lo stesso abito con una voce cambiata.</summary>
        public Abito Con(Capo c, int valore)
        {
            (bool primo, int da, int bit) = posti[(int)c];
            ulong maschera = (1UL << bit) - 1, v = (ulong)valore & maschera;
            Abito r = this;
            if (primo) r.a = r.a & ~(maschera << da) | v << da; else r.b = r.b & ~(maschera << da) | v << da;
            r.a |= Scelto;
            return r;
        }

        /// <summary>Un numero impossibile, da un gioco modificato o da una versione diversa, torna alla prima scelta.</summary>
        public Abito Pulito()
        {
            if (!Fatto) return default;
            Abito r = new Abito { a = Scelto };
            for (Capo c = 0; c <= Capo.TintaMantello; c++) r = r.Con(c, this[c] < Guardaroba.Quanti(c) ? this[c] : 0);
            return r;
        }

        public bool Equals(Abito altro) => a == altro.a && b == altro.b;
        public override bool Equals(object o) => o is Abito altro && Equals(altro);
        public override int GetHashCode() => HashCode.Combine(a, b);
        public override string ToString() => $"{a:X16}{b:X16}";

        public static Abito Da(string testo) => testo is { Length: 32 } && ulong.TryParse(testo[..16], System.Globalization.NumberStyles.HexNumber, null, out ulong a) && ulong.TryParse(testo[16..], System.Globalization.NumberStyles.HexNumber, null, out ulong b)
            ? new Abito { a = a, b = b }.Pulito() : default;
    }

    /// <summary>L'elenco di ciò che si può indossare e gli aspetti di partenza delle sottoclassi.</summary>
    [NoAutoStaticsCleanup]
    public static partial class Guardaroba
    {
        public const int Tinte = 28, Pelli = 20, Iridi = 20, TinteCapelli = 24;

        /// <summary>I sette posti dei vestiti, dall'alto in basso.</summary>
        public static readonly Capo[] Vestiti = { Capo.Cappello, Capo.Armatura, Capo.Spalle, Capo.Guanti, Capo.Gambali, Capo.Stivali, Capo.Mantello };

        public static bool ETinta(Capo c) => c is Capo.TintaSegno or Capo.TintaCapelli || c > Capo.Cappello && ((int)c - (int)Capo.Cappello) % 2 == 1;
        /// <summary>La tinta di un pezzo sta subito dopo il pezzo.</summary>
        public static Capo TintaDi(Capo c) => c switch { Capo.Espressione => Capo.Iride, Capo.Corporatura => Capo.Pelle, _ => c + 1 };
        /// <summary>Si può anche non mettere niente. Una faccia e un corpo invece servono sempre.</summary>
        public static bool SiToglie(Capo c) => c is not (Capo.Corporatura or Capo.Espressione) && nomi.ContainsKey(c);

        internal static int Bit(Capo c) => c == Capo.Corporatura ? 3 : c is Capo.Pelle or Capo.Iride || ETinta(c) ? 5 : 6;

        /// <summary>Quanti valori può avere una voce, compreso "niente" dove c'è.</summary>
        public static int Quanti(Capo c) => c switch
        {
            Capo.Corporatura => corporature.Length, Capo.Pelle => Pelli, Capo.Iride => Iridi, Capo.TintaCapelli => TinteCapelli, _ when ETinta(c) => Tinte, _ => nomi[c].Length + (SiToglie(c) ? 1 : 0)
        };

        public static string Nome(Capo c, int quale)
        {
            if (quale < 0 || quale >= Quanti(c)) return "";
            if (c == Capo.Corporatura) return corporature[quale];
            if (!SiToglie(c)) return nomi[c][quale];
            return quale == 0 ? c == Capo.Capelli ? "Calvo" : "Niente" : nomi[c][quale - 1];
        }

        /// <summary>Il numero di un pezzo dal suo nome. Se i pezzi cambiano ordine, gli aspetti di partenza restano giusti.</summary>
        public static int Trova(Capo c, string nome)
        {
            if (nome.Length == 0) return 0;
            int i = Array.IndexOf(c == Capo.Corporatura ? corporature : nomi[c], nome);
            if (i < 0) throw new ArgumentException($"Nel guardaroba non c'è \"{nome}\" tra {c}.");
            return SiToglie(c) ? i + 1 : i;
        }

        static readonly Dictionary<Sottoclasse, Abito> diPartenza = new();

        static Abito Fai(string corpo, int pelle, string viso, int iride, string segno, string capelli, int tintaCapelli, string cappello, string armatura, string spalle, string guanti, string gambali, string stivali, string mantello)
        {
            Abito r = new Abito().Con(Capo.Corporatura, Trova(Capo.Corporatura, corpo)).Con(Capo.Pelle, pelle).Con(Capo.Espressione, Trova(Capo.Espressione, viso)).Con(Capo.Iride, iride).Con(Capo.Segno, Trova(Capo.Segno, segno));
            r = r.Con(Capo.Capelli, Trova(Capo.Capelli, capelli)).Con(Capo.TintaCapelli, tintaCapelli);
            string[] pezzi = { cappello, armatura, spalle, guanti, gambali, stivali, mantello };
            for (int i = 0; i < Vestiti.Length; i++) r = r.Con(Vestiti[i], Trova(Vestiti[i], pezzi[i]));
            return r;
        }

        /// <summary>L'aspetto con cui nasce una sottoclasse. Tinta zero vuol dire "i suoi colori": vale per vestiti, capelli e occhi.</summary>
        public static Abito DiPartenza(Sottoclasse s)
        {
            if (diPartenza.TryGetValue(s, out Abito a)) return a;
            return diPartenza[s] = s switch
            {
                Sottoclasse.Lava => Fai("Uomo muscoloso", 7, "Ghigno", 0, "Strisce di guerra", "Ribelli", 0, "", "Gilet aperto", "Rocce", "", "Pantaloni del ronin", "Stivali di roccia", ""),
                Sottoclasse.Ghiaccio => Fai("Donna normale", 1, "Calmo", 0, "", "Treccia lunga", 0, "", "Uniforme", "Pelliccia", "Guanti lunghi", "Calzamaglia", "Stivali di pelo", "Mezzo mantello"),
                Sottoclasse.Plasma => Fai("Donna magra", 4, "Folle", 0, "Fulmine", "Verso l'alto", 0, "", "Tuta corazzata", "", "Guanti luminosi", "Calzamaglia", "Stivali con le fibbie", "Sciarpa lunga"),
                Sottoclasse.Cenere => Fai("Uomo magro", 2, "Annoiato", 0, "Metà nell'ombra", "Coda bassa", 0, "", "Haori", "", "Mani bendate", "Hakama", "Sandali di paglia", "Mantello strappato"),
                Sottoclasse.ProfonditaMarine => Fai("Uomo normale", 5, "Concentrato", 0, "", "Lunghi lisci", 0, "", "Tunica da mago", "Conchiglie", "Bracciali d'oro", "Calzamaglia", "Scarpe eleganti", ""),
                Sottoclasse.BestieMarine => Fai("Donna muscolosa", 8, "Zanna", 0, "Baffi di gatto", "Criniera", 0, "", "Pelliccia", "Scaglie di drago", "Bracciali di cuoio", "Panni cerimoniali", "Zampe di drago", ""),
                Sottoclasse.Fulmine => Fai("Uomo normale", 2, "Sorriso gentile", 0, "Cerotto", "Ciuffo di lato", 0, "Occhialoni", "Giubbotto", "", "Mezzi guanti", "Pantaloni con le tasche", "Scarpe da ginnastica alte", ""),
                Sottoclasse.LamaDelVento => Fai("Uomo normale", 3, "Diffidente", 0, "Due pennellate", "Samurai", 0, "", "Giacca del ronin", "Spallacci del ronin", "Bracciali del ronin", "Hakama", "Geta", "Mantello di carta e sciarpa"),
                Sottoclasse.Vuoto => Fai("Donna magra", 0, "Vuoto", 0, "Terzo occhio", "Principessa", 0, "Aureola", "Veste del monaco", "", "Nastri", "Gonna lunga", "Piedi fasciati", "Velo celeste"),
                Sottoclasse.Fango => Fai("Uomo muscoloso", 9, "Risata", 0, "Barba corta", "Ricci", 0, "", "Bende", "", "Guanti da lavoro", "Strappati", "Stivali da pioggia", "Pelle d'orso"),
                Sottoclasse.Modellatore => Fai("Uomo normale", 6, "Concentrato", 0, "Barba lunga", "Chignon", 0, "", "Gi da allenamento", "Foglie", "", "Sirwal", "Sandali da gladiatore", "Corda sacra"),
                Sottoclasse.Ossidiana => Fai("Donna muscolosa", 10, "Furia", 0, "Cicatrice sull'occhio", "Coda alta", 0, "", "Corazza di cristalli", "Cristalli", "Bracciali di cristallo", "Cosciali di ferro", "Schinieri", ""),
                Sottoclasse.Warlock => Fai("Uomo magro", 0, "Demone", 0, "Crepe", "Davanti a un occhio", 0, "", "Corazza di ossa", "Teschi cornuti", "Mani d'osso", "Pantaloni del ronin", "Tabi", "Mantello strappato"),
                Sottoclasse.Maledizioni => Fai("Donna normale", 1, "Triste", 0, "Lacrime nere", "Lunghi lisci", 0, "Maschera di volpe di lato", "Kimono", "", "Nastri", "", "Geta", "Corda sacra"),
                Sottoclasse.Ombra => Fai("Uomo magro", 2, "Diffidente", 0, "", "Corti", 0, "Cappuccio", "Tenuta da ninja", "", "Artigli", "Bende alle gambe", "Tabi", "Sciarpa lunga"),
                Sottoclasse.Sacerdote => Fai("Donna normale", 3, "Occhi chiusi", 0, "Luna sulla fronte", "Lunghi mossi", 0, "", "Veste del sacerdote", "Spalline con le frange", "Bracciali d'oro", "", "Scarpe alate", ""),
                Sottoclasse.Prisma => Fai("Donna magra", 1, "Sognante", 0, "Stella", "Due chignon", 0, "", "Marsina", "Ali", "Guanti lunghi", "Gonna a pieghe", "Stivali col tacco", "Ali di farfalla"),
                _ => Fai("Uomo muscoloso", 5, "Calmo", 0, "Baffi", "Caschetto", 0, "Corona", "Corazza a piastre", "Spallacci da cavaliere", "Manopole di ferro", "Cosciali di ferro", "Schinieri", "Mantello reale")
            };
        }

        /// <summary>L'aspetto da mostrare: quello scelto, oppure quello di partenza.</summary>
        public static Abito Vero(Abito scelto, Sottoclasse s) => scelto.Fatto ? scelto : DiPartenza(s);

        /// <summary>Tutto a caso, con poche tinte diverse così i colori vanno d'accordo.</summary>
        public static Abito ACaso(Random caso)
        {
            Abito r = default;
            int[] tinte = { caso.Next(Tinte), caso.Next(Tinte) };
            for (Capo c = 0; c <= Capo.TintaMantello; c++)
                r = r.Con(c, c is Capo.TintaCapelli or Capo.Pelle or Capo.Iride || !ETinta(c) ? caso.Next(Quanti(c)) : tinte[caso.Next(4) == 0 ? 1 : 0]);
            // Metà delle volte la testa resta scoperta, e il viso pulito: altrimenti sarebbe sempre carnevale.
            if (caso.Next(2) == 0) r = r.Con(Capo.Cappello, 0);
            if (caso.Next(2) == 0) r = r.Con(Capo.Segno, 0);
            return r.Con(Capo.TintaSegno, 0);
        }

        /// <summary>Un computer tiene i vestiti della sua sottoclasse, ma ha una faccia, un corpo e dei capelli tutti suoi.</summary>
        public static Abito DiComputer(Sottoclasse s, Random caso)
        {
            Abito r = DiPartenza(s);
            foreach (Capo c in new[] { Capo.Corporatura, Capo.Pelle, Capo.Espressione, Capo.Capelli }) r = r.Con(c, caso.Next(Quanti(c)));
            return caso.Next(3) == 0 ? r.Con(Capo.TintaCapelli, caso.Next(TinteCapelli)) : r;
        }
    }
}
