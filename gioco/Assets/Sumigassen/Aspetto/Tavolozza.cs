using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>I colori del gioco, gli stessi dell'anteprima della GUI.</summary>
    public static class Tavolozza
    {
        public static readonly Color Carta = Da(0xFBFAF5), China = Da(0x15161C), Sigillo = Da(0xD3222F), Difesa = Da(0xFF2B8A), Oro = Da(0xFFB700), Saetta = Da(0xF5C400);
        public static readonly Color Fuoco = Da(0xEF4A23), Acqua = Da(0x1F78D1), Gelo = Da(0xBFEBFF), Brace = Da(0xFFC23D), Basalto = Da(0x4A3A3C), Grigio = Da(0xD9D7CE), Energia = Da(0xE07A12), Cura = Da(0x3FBF5F);
        public static readonly Color Aria = Da(0x2FA58C), Terra = Da(0x94692F), Oscurita = Da(0x6B3FA0), Luce = Da(0xD99A0B);

        static Color Da(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

        public static Color Di(Elemento e) => e switch
        {
            Elemento.Fuoco => Fuoco, Elemento.Acqua => Acqua, Elemento.Aria => Aria, Elemento.Terra => Terra, Elemento.Oscurita => Oscurita, _ => Luce
        };

        // Un colore per sottoclasse, nell'ordine dell'enum: parenti di quello dell'elemento, ma diversi tra loro. Sopra ci va scritto in bianco.
        static readonly Color[] sottoclassi =
        {
            Da(0xD93A17), Da(0x2E8FC9), Da(0xE8730C), Da(0x77686A), Da(0x173F86), Da(0x0E8577),
            Da(0xB08A00), Da(0x2F9A6B), Da(0x55667A), Da(0x74491F), Da(0xA0701C), Da(0x33283F),
            Da(0x6A27B8), Da(0x5F7A16), Da(0x23213B), Da(0xC08A2B), Da(0xB04FC0), Da(0xD97E00)
        };

        public static Color Di(Sottoclasse s) => (int)s >= 0 && (int)s < sottoclassi.Length ? sottoclassi[(int)s] : China;

        /// <summary>Il colore della barra: mana, energia, potere oscuro o di luce.</summary>
        public static Color RisorsaDi(Sottoclasse s) => Schede.RisorsaDi(s) switch
        {
            Risorsa.Mana => Acqua, Risorsa.Energia => Energia, _ => Di(Schede.ElementoDi(s))
        };

        public static Color ConAlfa(this Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
