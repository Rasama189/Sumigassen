using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>Dove si mette una cosa comprata. L'aspetto lo indossano i combattenti, il resto sta nello studio.</summary>
    public enum Posto { Aspetto, Manica, Mano, Matita, Tela, Lampada, Finestra, Scrivania, Parete }

    public sealed class Articolo
    {
        public readonly int id, prezzo;
        public readonly string nome;
        public readonly Posto posto;
        /// <summary>Colori in esadecimale, nell'ordine che serve a chi li disegna.</summary>
        public readonly int[] colori;

        public Articolo(int id, Posto posto, string nome, int prezzo, params int[] colori)
        {
            this.id = id;
            this.posto = posto;
            this.nome = nome;
            this.prezzo = prezzo;
            this.colori = colori;
        }

        public bool Gratis => prezzo == 0;
    }

    /// <summary>
    /// Tutto ciò che si può prendere con le gocce d'inchiostro. Cambia solo l'aspetto: niente di ciò che si compra rende più forti.
    /// I prezzi si vedono sempre, e non ci sono casse a sorpresa.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Negozio
    {
        public static readonly Articolo[] Tutti =
        {
            // Aspetti: abito, abito in ombra, dettagli.
            new(100, Posto.Aspetto, "Colori di sempre", 0),
            new(101, Posto.Aspetto, "China pura", 250, 0x1D1E26, 0x5A5C6E, 0xF4F1E6),
            new(102, Posto.Aspetto, "Carta bianca", 250, 0xF7F4EA, 0xB9B4C4, 0x15161C),
            new(103, Posto.Aspetto, "Acquerello blu", 400, 0x6FA8DC, 0x7F86B8, 0xF7F4EA),
            new(104, Posto.Aspetto, "Acquerello rosa", 400, 0xE8A0BF, 0xA883A8, 0xF7F4EA),
            new(105, Posto.Aspetto, "Sanguigna", 400, 0xA8452C, 0x7D4B52, 0xF0D9B5),
            new(106, Posto.Aspetto, "Carboncino", 600, 0x3A3A3E, 0x6B6876, 0xB04A3A),
            new(107, Posto.Aspetto, "Smeraldo", 600, 0x1E7F5C, 0x4F7F7F, 0xD8F3C4),
            new(108, Posto.Aspetto, "Viola notte", 600, 0x47307A, 0x6A5A8E, 0xE7B8FF),
            new(109, Posto.Aspetto, "Foglia d'oro", 1500, 0xD9A520, 0xA67B4E, 0xFFF6CC),
            new(110, Posto.Aspetto, "Bozza non finita", 1500, 0xEDE8DA, 0xC9C2B4, 0x8A8F9C),

            new(200, Posto.Manica, "Camicia chiara", 0, 0xE9E4D6),
            new(201, Posto.Manica, "Felpa grigia", 80, 0x7E828C),
            new(202, Posto.Manica, "Maglione rosso", 120, 0xB8372E),
            new(203, Posto.Manica, "Giacca di jeans", 120, 0x3E5F8A),
            new(204, Posto.Manica, "Kimono nero", 300, 0x1B1C24),
            new(205, Posto.Manica, "Manica a righe", 200, 0x2F6B5E),

            new(250, Posto.Mano, "Mano 1", 0, 0xF2C9A5), new(251, Posto.Mano, "Mano 2", 0, 0xD9A27C), new(252, Posto.Mano, "Mano 3", 0, 0xA86F4B),
            new(253, Posto.Mano, "Mano 4", 0, 0x6E452F), new(254, Posto.Mano, "Mano d'inchiostro", 900, 0x1C1D27),

            new(300, Posto.Matita, "Matita gialla", 0, 0xF2B632, 0x2B2B30),
            new(301, Posto.Matita, "Matita rossa", 60, 0xC4332A, 0x8C1F1B),
            new(302, Posto.Matita, "Portamine", 150, 0x8D98A8, 0x3A3F4A),
            new(303, Posto.Matita, "Pennello", 250, 0x7A4B2C, 0x15161C),
            new(304, Posto.Matita, "Pennino d'oro", 700, 0xD9A520, 0x15161C),

            new(350, Posto.Tela, "Foglio bianco", 0, 0xFBFAF5),
            new(351, Posto.Tela, "Carta avorio", 80, 0xF3E7CB),
            new(352, Posto.Tela, "Carta da pacchi", 150, 0xC9A06C),
            new(353, Posto.Tela, "Carta azzurra", 150, 0xCFE3EE),

            new(400, Posto.Lampada, "Lampada verde", 0, 0x2F6B4F, 0xFFE3A8),
            new(401, Posto.Lampada, "Lampada rossa", 120, 0xB8372E, 0xFFD39A),
            new(402, Posto.Lampada, "Luce fredda", 200, 0x4A5568, 0xDDEBFF),
            new(403, Posto.Lampada, "Lanterna di carta", 450, 0xF5E6C8, 0xFFB65C),

            // Finestre: cielo in alto, cielo in basso; poi 1 se piove, 2 se ci sono le stelle, 3 se nevica.
            new(450, Posto.Finestra, "Pomeriggio", 0, 0x9CC9E8, 0xEAF4F4, 0),
            new(451, Posto.Finestra, "Tramonto", 200, 0x5B4B8A, 0xF59E6C, 0),
            new(452, Posto.Finestra, "Pioggia", 250, 0x54616E, 0x8D9AA6, 1),
            new(453, Posto.Finestra, "Notte stellata", 350, 0x0E1430, 0x2B3566, 2),
            new(454, Posto.Finestra, "Neve", 350, 0x7F8FA6, 0xDCE6EE, 3),

            new(500, Posto.Scrivania, "Legno chiaro", 0, 0xB98A5A), new(501, Posto.Scrivania, "Noce", 150, 0x6B442B),
            new(502, Posto.Scrivania, "Laccata nera", 400, 0x23232A), new(503, Posto.Scrivania, "Laccata rossa", 400, 0x8E2A26),

            new(550, Posto.Parete, "Carta da zucchero", 0, 0x8FA3B0), new(551, Posto.Parete, "Crema", 60, 0xE6D8BC),
            new(552, Posto.Parete, "Verde bosco", 120, 0x3F5B4B), new(553, Posto.Parete, "Blu notte", 120, 0x2A3350), new(554, Posto.Parete, "Mattoni", 300, 0x94523F)
        };

        static readonly Dictionary<int, Articolo> perNumero = new();
        static Negozio() { foreach (Articolo a in Tutti) perNumero.Add(a.id, a); }

        public static Articolo Trova(int id) => perNumero.TryGetValue(id, out Articolo a) ? a : null;
        /// <summary>Ciò che si ha dal primo giorno, uno per ogni posto.</summary>
        public static Articolo DiBase(Posto p)
        {
            foreach (Articolo a in Tutti) if (a.posto == p && a.Gratis) return a;
            return null;
        }

        /// <summary>Lo si può usare: è gratis, oppure lo si è comprato.</summary>
        public static bool Suo(int id, ICollection<int> comprati) => Trova(id) is { } a && (a.Gratis || comprati != null && comprati.Contains(id));
    }
}
