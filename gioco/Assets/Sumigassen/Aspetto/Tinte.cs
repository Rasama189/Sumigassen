using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Che cosa è un pezzetto di vestito: decide con quale colore si disegna. Stesso ordine di strumenti/modelli/impacca.py.</summary>
    public enum Ruolo : byte
    {
        Pelle, Sotto, Primo, Secondo, Accento, Scuro, Chiaro, Metallo, Oro, Cuoio, Legno, Paglia, Pelo, Osso, Pietra, Luce, Capelli, Verde, Petalo,
        Bianco, Lucetta, Pupilla, Iride, Iride2, Ciglia, Ciglio, Bocca, Lingua, Segno, Segno2, Rossore, Segno3, LegnoChiaro
    }

    /// <summary>Le tinte del guardaroba. La numero zero, dove c'è, sono i colori della sottoclasse.</summary>
    [NoAutoStaticsCleanup]
    public static class Tinte
    {
        public readonly struct Tinta
        {
            public readonly string nome;
            public readonly int primo, secondo, accento;
            public Tinta(string nome, int primo, int secondo, int accento) { this.nome = nome; this.primo = primo; this.secondo = secondo; this.accento = accento; }
        }

        public static readonly Tinta[] Vestiti =
        {
            new("I suoi colori", 0, 0, 0), new("Indaco", 0x343F6B, 0x7C86A8, 0xD2452F), new("China", 0x24262F, 0x555A6B, 0xE8E3D4), new("Carta", 0xF1EADB, 0xB9B3A8, 0x24262F),
            new("Vermiglio", 0xC93A2C, 0x7E2A2A, 0xF2C14E), new("Zafferano", 0xE58A24, 0xA8512A, 0x3A2A3A), new("Foglia d'oro", 0xD9A93A, 0x8C6428, 0x7A1F2B), new("Oliva", 0x6E7440, 0x3F4730, 0xE0B25A),
            new("Bosco", 0x2F6B4A, 0x1F4537, 0xE9D8A6), new("Giada", 0x4FB08C, 0x2C6F69, 0xF6F1DE), new("Laguna", 0x2F8FA3, 0x1D5570, 0xF7C873), new("Cielo", 0x7DB7E0, 0x4775AE, 0xFFFFFF),
            new("Oltremare", 0x2A52A8, 0x1B2F66, 0xF0C24A), new("Notte", 0x1C2448, 0x46508A, 0xB9C7FF), new("Viola", 0x5B3A92, 0x33225C, 0xE7B8FF), new("Glicine", 0xA58BD0, 0x6E57A0, 0xFFF2C9),
            new("Prugna", 0x6B2A4E, 0x3E1B33, 0xE9A6B8), new("Ciliegio", 0xF0A7BC, 0xC96A8A, 0x7A2E45), new("Corallo", 0xF0785A, 0xB84A48, 0xFFE7C7), new("Terra", 0x8A5A3A, 0x5A3A2A, 0xE6B36B),
            new("Sabbia", 0xD8BF93, 0x9C7E58, 0x45708A), new("Cenere", 0x8B8890, 0x57545E, 0xF08A3C), new("Ghiaccio", 0xCBE7F5, 0x86B4D8, 0x2A5FA8), new("Menta", 0xB7E3CB, 0x6FB79B, 0xE8637A),
            new("Vinaccia", 0x5A1E28, 0x2E1218, 0xD9A93A), new("Fluo", 0x23252F, 0x3E4356, 0x7CF24A), new("Neon", 0x2B2438, 0x5A4A80, 0xFF3D8F), new("Limone", 0xF3DC4E, 0xC79A2A, 0x2D3E8C)
        };

        static readonly int[] pelli = { 0xFBEADF, 0xF9DCC0, 0xF3CBA6, 0xEBBB91, 0xE2A87A, 0xD09365, 0xBA7B50, 0x9C6240, 0x7E4B31, 0x613826, 0x47291E, 0xF6C9C0, 0xB9D3E8, 0x8FB7D9, 0x9CC9A0, 0xC9A9DD, 0xD96A5A, 0xB9B4BC, 0x5A5668, 0xF2EFE9 };
        static readonly int[] iridi = { 0, 0x3FA7C9, 0x2F62C4, 0x74B6EA, 0x3E9A5B, 0x8CC25A, 0xC9A12B, 0xE07A1F, 0x8A5A34, 0x5A3A26, 0x8C8F99, 0xC9CED8, 0x8A4FC9, 0xD85AA8, 0xD8382F, 0x8E1B22, 0x24262F, 0xF7F1DA, 0x5CE0D0, 0xF2D13C };
        static readonly int[] capelli = { 0, 0x24232B, 0x3B2A24, 0x5C3B28, 0x865432, 0xB07A44, 0xD9AE62, 0xF2D98C, 0xF6EFD6, 0xE9E6EC, 0xA9A8B4, 0x6E6C78, 0xB8452A, 0xE5702E, 0x8E1F2B, 0xE58FB0, 0xF7C6D6, 0x7A4FB8, 0xB9A0E8, 0x2E4FA8, 0x6FB3E6, 0x2C8C82, 0x57B36A, 0xC6DE5A };

        public static Color C(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        static float Chiarezza(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

        /// <summary>Il colore per cui si moltiplica dove la luce non arriva: tende al viola freddo, più caldo sui colori caldi.</summary>
        static Color Ombra(Color c)
        {
            float caldo = Mathf.Clamp01((c.r - c.b) * 1.3f);
            Color o = Color.Lerp(C(0x9A94B8), C(0xB48C8C), caldo);
            return Color.Lerp(o, C(0xC6BCC8), Mathf.Clamp01((Chiarezza(c) - 0.72f) * 2.2f));
        }

        public static Color Pelle(int i) => C(pelli[Mathf.Clamp(i, 0, pelli.Length - 1)]);
        public static Color Iride(int i, Stile s) => i > 0 && i < iridi.Length ? C(iridi[i]) : s.vivo;
        public static Color Capelli(int i, Stile s) => i > 0 && i < capelli.Length ? C(capelli[i]) : s.capelli;
        public static (Color primo, Color secondo, Color accento) Vestito(int i, Stile s)
        {
            if (i > 0 && i < Vestiti.Length) return (C(Vestiti[i].primo), C(Vestiti[i].secondo), C(Vestiti[i].accento));
            // Il secondo colore nasce dal primo: più chiaro se è scuro, più scuro se è chiaro.
            Color secondo = Chiarezza(s.abito) < 0.45f ? Color.Lerp(s.abito, C(0xD8D4E4), 0.34f) : Color.Lerp(s.abito, C(0x3A3550), 0.36f);
            return (s.abito, secondo, s.vivo);
        }

        // L'arma di una sottoclasse ha i colori della sua materia.
        static (Color, Color, Color) DellArma(Stile s) => (s.materiale, Chiarezza(s.materiale) < 0.45f ? Color.Lerp(s.materiale, C(0xD8D4E4), 0.3f) : Color.Lerp(s.materiale, C(0x3A3550), 0.36f), s.vivo);

        static (Color, Color) Fisso(int c, int o) => (C(c), C(o));

        /// <summary>Colore e ombra di un ruolo, secondo il pezzo a cui appartiene e la tinta scelta.</summary>
        public static (Color colore, Color ombra) Di(Ruolo r, Capo capo, Abito abito, Stile s)
        {
            int tinta = Guardaroba.ETinta(Guardaroba.TintaDi(capo)) ? abito[Guardaroba.TintaDi(capo)] : 0;
            switch (r)
            {
                case Ruolo.Primo: case Ruolo.Secondo: case Ruolo.Accento:
                {
                    // Un laccio nei capelli o la montatura degli occhiali seguono il vestito, non i capelli.
                    if (capo is Capo.Capelli or Capo.Segno) tinta = capo == Capo.Segno && tinta > 0 ? tinta : abito[Capo.TintaArmatura];
                    (Color primo, Color secondo, Color accento) = capo == Capo.Arma && tinta == 0 ? DellArma(s) : Vestito(tinta, s);
                    Color c = r == Ruolo.Primo ? primo : r == Ruolo.Secondo ? secondo : accento;
                    return (c, r == Ruolo.Primo && tinta == 0 && capo != Capo.Arma ? s.abitoOmbra : Ombra(c));
                }
                case Ruolo.Pelle: { Color c = Pelle(abito[Capo.Pelle]); return (c, Chiarezza(c) > 0.45f && c.r > c.b ? C(0xD9A9A0) : C(0xB09AB0)); }
                case Ruolo.Capelli: { Color c = Capelli(abito[Capo.TintaCapelli], s); return (c, Chiarezza(c) > 0.7f ? C(0xA9A3CC) : Ombra(c)); }
                case Ruolo.Ciglio: { Color c = Color.Lerp(Capelli(abito[Capo.TintaCapelli], s), C(0x2A2430), 0.38f); return (c, Color.white); }
                case Ruolo.Iride: return (Iride(abito[Capo.Iride], s), Color.white);
                case Ruolo.Iride2: return (Color.Lerp(Iride(abito[Capo.Iride], s), C(0x101424), 0.52f), Color.white);
                case Ruolo.Segno: return (tinta > 0 ? C(Vestiti[tinta].primo) : C(0x1B1C24), Color.white);
                case Ruolo.Segno2: return (tinta > 0 ? C(Vestiti[tinta].primo) : C(0xC93A34), Color.white);
                case Ruolo.Rossore: return (Color.Lerp(Pelle(abito[Capo.Pelle]), C(0xE8604E), 0.42f), Color.white);
            }
            return r switch
            {
                Ruolo.Sotto => Fisso(0x3A3D4A, 0x9A94B4), Ruolo.Scuro => Fisso(0x23252F, 0x9A94B4), Ruolo.Chiaro => Fisso(0xF4EBD9, 0xC9BBC4), Ruolo.Metallo => Fisso(0xC3CAD8, 0x9AA0C4), Ruolo.Oro => Fisso(0xD6AE52, 0xB98C7C),
                Ruolo.Cuoio => Fisso(0x6B4B3A, 0xA08494), Ruolo.Legno => Fisso(0xB98A5A, 0xB08C88), Ruolo.Paglia => Fisso(0xDDC183, 0xBE9A84), Ruolo.Pelo => Fisso(0xB59A7E, 0xA48C94), Ruolo.Osso => Fisso(0xEDE3C8, 0xBCA6A8),
                Ruolo.Pietra => Fisso(0x7E7A80, 0x9C94B0), Ruolo.Luce => (Color.Lerp(s.chiaro, s.effetto, 0.25f), Color.white), Ruolo.Verde => Fisso(0x5F8F4E, 0x8C98A4), Ruolo.Petalo => Fisso(0xF2A9BE, 0xC893B0), Ruolo.LegnoChiaro => (Color.Lerp(C(0xEBD3AC), Pelle(abito[Capo.Pelle]), abito[Capo.Pelle] == 1 ? 0f : 0.6f), C(0xD3B4A2)),
                Ruolo.Pupilla => Fisso(0x14161C, 0xFFFFFF), Ruolo.Ciglia => Fisso(0x1B1C24, 0xFFFFFF), Ruolo.Bocca => Fisso(0x7A3B3B, 0xFFFFFF), Ruolo.Lingua => Fisso(0xE0707A, 0xFFFFFF), Ruolo.Segno3 => Fisso(0xFBF6EA, 0xFFFFFF),
                _ => (Color.white, Color.white)
            };
        }

        /// <summary>Occhi, bocca e segni sono disegnati piatti sulla pelle: niente ombra e niente contorno.</summary>
        public static bool Piatto(Ruolo r) => r is >= Ruolo.Bianco and <= Ruolo.Segno3;

        /// <summary>I colori da mostrare in un bottone per scegliere la tinta.</summary>
        public static Color[] Campioni(Capo tinta, int quale, Stile s)
        {
            if (tinta == Capo.Pelle) return new[] { Pelle(quale) };
            if (tinta == Capo.Iride) return new[] { Iride(quale, s) };
            if (tinta == Capo.TintaCapelli) return new[] { Capelli(quale, s) };
            if (tinta == Capo.TintaSegno && quale == 0) return new[] { C(0x1B1C24), C(0xC93A34) };
            (Color primo, Color secondo, Color accento) = tinta == Capo.TintaArma && quale == 0 ? DellArma(s) : Vestito(quale, s);
            return tinta == Capo.TintaSegno ? new[] { primo } : new[] { primo, secondo, accento };
        }
    }
}
