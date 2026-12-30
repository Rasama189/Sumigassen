using System.Collections.Generic;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    public enum Arma { Guanti, Lancia, LameFluide, Palmi, Sfere, Artigli, Bracciali, Spada, PugniGrandi, Pietre, DueSpade, ArtigliDOsso, Nastri, Pugnali, Bastone, LameDiLuce, MartelloEScudo }

    /// <summary>Come si muove quando attacca: a mani nude, con un'asta o con una lama.</summary>
    public enum Mosse { Pugni, Asta, Lama }

    /// <summary>Di cosa sono fatti gli effetti di una sottoclasse.</summary>
    public enum Materia { Roccia, Cristallo, Fumo, Acqua, Lampo, Vento, Fango, Osso, Ombra, Luce, Fuoco }

    /// <summary>I colori e le forme di una sottoclasse: tutto ciò che la fa riconoscere a colpo d'occhio.</summary>
    public sealed class Stile
    {
        public Color abito, abitoOmbra, capelli, vivo, materiale;
        /// <summary>I due colori degli effetti: il corpo e le venature.</summary>
        public Color effetto, chiaro;
        public Arma arma;
        public Mosse mosse;
        public Materia materia;
        public bool cappuccio;
        /// <summary>Quanto il materiale dell'arma brilla da solo.</summary>
        public float luce;
        /// <summary>Capelli: 0 a punte, 1 raccolti, 2 lisci e lunghi.</summary>
        public int capigliatura;

        public Stile Copia() => (Stile)MemberwiseClone();
    }

    [NoAutoStaticsCleanup]
    public static class Stili
    {
        static Color C(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

        static Stile S(int abito, int ombra, int capelli, int vivo, int materiale, int effetto, int chiaro, Arma arma, Mosse mosse, Materia materia, float luce = 0f, int capigliatura = 0, bool cappuccio = false) => new()
        {
            abito = C(abito), abitoOmbra = C(ombra), capelli = C(capelli), vivo = C(vivo), materiale = C(materiale), effetto = C(effetto), chiaro = C(chiaro),
            arma = arma, mosse = mosse, materia = materia, luce = luce, capigliatura = capigliatura, cappuccio = cappuccio
        };

        static readonly Dictionary<Sottoclasse, Stile> tutti = new()
        {
            [Sottoclasse.Lava] = S(0xC4332A, 0x8C596B, 0x7D1F1F, 0xEF4A23, 0x4A3A3C, 0xEF4A23, 0xFFC23D, Arma.Guanti, Mosse.Pugni, Materia.Roccia),
            [Sottoclasse.Ghiaccio] = S(0xE8F2FA, 0x9EB8E0, 0xA8DBF5, 0x1F78D1, 0xBFEBFF, 0x8CD1FA, 0xFFFFFF, Arma.Lancia, Mosse.Asta, Materia.Cristallo, 0.35f),
            [Sottoclasse.Plasma] = S(0x2B2438, 0x6A5A80, 0xFF5FA8, 0xFF3D8F, 0xFFA3D1, 0xFF3D8F, 0xFFE9A8, Arma.LameFluide, Mosse.Lama, Materia.Fuoco, 1f, 2),
            [Sottoclasse.Cenere] = S(0x6C6468, 0x7D7390, 0x3B3639, 0xF08A3C, 0x4B4548, 0x7A7276, 0xF5A35C, Arma.Palmi, Mosse.Pugni, Materia.Fumo, 0f, 1),
            [Sottoclasse.ProfonditaMarine] = S(0x123A6B, 0x5A6FA8, 0x0C2340, 0x35B8D9, 0x2F8FC4, 0x1C62B5, 0x7FE3F2, Arma.Sfere, Mosse.Pugni, Materia.Acqua, 0.5f, 2),
            [Sottoclasse.BestieMarine] = S(0x1E7F86, 0x5E93A6, 0xF2F5F0, 0xFF7B5C, 0xDDEFEA, 0x25909B, 0xD9FFF4, Arma.Artigli, Mosse.Pugni, Materia.Acqua, 0f, 0),
            [Sottoclasse.Fulmine] = S(0x2D3E8C, 0x6872B5, 0xF7E04B, 0xFFE23D, 0xFFF6B0, 0xF5D21F, 0xFFFFFF, Arma.Bracciali, Mosse.Pugni, Materia.Lampo, 1f, 0),
            [Sottoclasse.LamaDelVento] = S(0xE4F0EA, 0x93B8B0, 0x2F5D50, 0x3FBF9B, 0xDCE6E8, 0x6CCFB4, 0xF2FFFA, Arma.Spada, Mosse.Lama, Materia.Vento, 0.1f, 1),
            [Sottoclasse.Vuoto] = S(0x3A3F52, 0x73789A, 0xDDE3EE, 0x8E7BFF, 0xB9B2FF, 0x5B5E86, 0xD5CFFF, Arma.Palmi, Mosse.Pugni, Materia.Vento, 0.6f, 2),
            [Sottoclasse.Fango] = S(0x7A5A3A, 0x7A6680, 0x3E2C1C, 0xA8B24A, 0x6B4A2C, 0x7B5530, 0xB98E55, Arma.PugniGrandi, Mosse.Pugni, Materia.Fango, 0f, 0),
            [Sottoclasse.Modellatore] = S(0xD9B66E, 0xA68A85, 0x5A4630, 0x6FA05A, 0xA08D74, 0xA08D74, 0xD9C7A4, Arma.Pietre, Mosse.Pugni, Materia.Roccia, 0f, 1),
            [Sottoclasse.Ossidiana] = S(0x3A2A46, 0x75618C, 0x15121A, 0xC23BD9, 0x1C1822, 0x2A2233, 0xC98BE8, Arma.DueSpade, Mosse.Lama, Materia.Cristallo, 0.05f, 1),
            [Sottoclasse.Warlock] = S(0x3C1F3D, 0x745C86, 0xE6DEC8, 0x76D13C, 0xE8DFC6, 0x5FA83A, 0xD9F7A0, Arma.ArtigliDOsso, Mosse.Pugni, Materia.Osso, 0f, 0, true),
            [Sottoclasse.Maledizioni] = S(0x4A2A66, 0x7F6AA0, 0x1B1026, 0xC95BFF, 0xF0E4C8, 0x7A3BB0, 0xE7B8FF, Arma.Nastri, Mosse.Pugni, Materia.Ombra, 0.1f, 2, true),
            [Sottoclasse.Ombra] = S(0x23222B, 0x5F5C78, 0x0E0D13, 0x7C6BC9, 0x4A4760, 0x2B2838, 0x8F82D6, Arma.Pugnali, Mosse.Lama, Materia.Ombra, 0.1f, 0, true),
            [Sottoclasse.Sacerdote] = S(0xFBF6E6, 0xC9BBB8, 0xE8C872, 0xF2B632, 0xF7D774, 0xFFD75E, 0xFFFFFF, Arma.Bastone, Mosse.Asta, Materia.Luce, 0.6f, 2),
            [Sottoclasse.Prisma] = S(0xEDEBFF, 0xB1A8E0, 0xFFC1EC, 0x4FD6E8, 0xD8F7FF, 0x74D9F0, 0xFFB6EA, Arma.LameDiLuce, Mosse.Lama, Materia.Luce, 1f, 1),
            [Sottoclasse.PaladinoDelSole] = S(0xE9A92B, 0xB07F6A, 0xB5541C, 0xFFF0B0, 0xF3E3B8, 0xFFB52E, 0xFFF6CC, Arma.MartelloEScudo, Mosse.Asta, Materia.Luce, 0.15f, 0)
        };

        public static Stile Di(Sottoclasse s) => tutti[s];

        /// <summary>Lo stile con un aspetto del negozio. Cambiano solo i vestiti: capelli, arma ed effetti dicono sempre chi si ha davanti.</summary>
        public static Stile Di(Sottoclasse s, int aspetto)
        {
            if (Negozio.Trova(aspetto) is not { posto: Posto.Aspetto } a || a.colori.Length < 3) return tutti[s];
            Stile v = tutti[s].Copia();
            v.abito = C(a.colori[0]);
            v.abitoOmbra = C(a.colori[1]);
            v.vivo = C(a.colori[2]);
            return v;
        }

        /// <summary>Il colore di un articolo del negozio.</summary>
        public static Color Colore(Articolo a, int quale = 0) => C(a.colori[quale]);
        public static Stile DiSpell(int spell) => Di(Schede.Trova(spell)?.sottoclasse ?? default);
    }
}
