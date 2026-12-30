using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Un'icona per ogni spell: dice cosa succede, non di che tipo è. Stessa griglia di 24 per 24 di <see cref="Icone"/>,
    /// con la parte piena prima della barra verticale e quella a tratto dopo. Quelle di Lava e Ghiaccio sono qui, le altre in IconeAltre.cs.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static partial class IconeSpell
    {
        static readonly Dictionary<int, string> perNumero = new()
        {
            // ---------- Lava ----------
            // Pugno di magma: un pugno che cola
            [101] = "M3 9C3 6 7.4 6 7.4 8.6C7.4 5 11.9 5 11.9 8.4C11.9 5 16.4 5 16.4 8.6C16.4 6 21 6 21 9V14C21 17 18.5 18.5 16 18.5H8.5C5 18.5 3 16.5 3 13.5ZM6.8 10H8V14H6.8ZM11.3 10H12.5V14H11.3ZM15.8 10H17V14H15.8Z|M8 21.5V22.5M13 21V23M17 21.5V22",
            // Presa fusa: due piedi stretti nella pietra
            [102] = "M2 21L4 15L8 13L12 15L16 13L20 15L22 21Z|M9 3V11H6M15 3V11H18",
            // Pozza ardente: una pozza con le fiamme
            [103] = "M2 18C2 15.5 7 14.5 12 14.5C17 14.5 22 15.5 22 18C22 20.5 17 21.5 12 21.5C7 21.5 2 20.5 2 18Z|M7 11C5.5 9 8.5 7.5 7 5M12 10C10 7.5 14 5.5 12 2.5M17 11C15.5 9 18.5 7.5 17 5",
            // Muro di lava: blocchi con il bordo che brucia
            [104] = "M2 10H8V15H2ZM9 10H15V15H9ZM16 10H22V15H16ZM2 16H5V21H2ZM6 16H12V21H6ZM13 16H19V21H13ZM20 16H22V21H20Z|M3 7L5 3L7 7M10 7L12 2.5L14 7M17 7L19 3L21 7",
            // Corazza di basalto: uno scudo spaccato
            [105] = "M12 2L20 5V12Q20 19 12 22L10.5 16L13.5 12L10 8.5Z|M8.5 3.5L4 5V12Q4 18 9 21",
            // Eruzione: un vulcano che esplode
            [106] = "M2 22L8.5 11H15.5L22 22Z|M12 8V1.5M8.5 8L5 3.5M15.5 8L19 3.5",
            // Martello di magma
            [107] = "M5 3H18L20 6V11H5L3 9V5Z|M12 11V22",
            // Catena fusa: anelli e gancio
            [108] = "|M3 5C3 3 8 3 8 5V8C8 10 3 10 3 8ZM8 9L10.5 11.5M10 12C10 10 15 10 15 12V14C15 16 10 16 10 14ZM15 15.5L17 17.5C19 19.5 22 18 21 15M17 17.5V21",
            // Fiume di lava: una colata che serpeggia
            [109] = "M9 2H14C12 6 19 8 17 13C16 16 19 19 21 22H7C9 18 5 16 7 12C9 8 7 6 9 2Z|M20 6L22 4M3 12L1.5 10M3 19H4.5",
            // Cuore di magma
            [110] = "M12 21C5 15 2 12 2 8C2 3.5 9 2 12 7C15 2 22 3.5 22 8C22 12 19 15 12 21ZM12 10L9.5 13.5H11.5L10.5 17L15 12.5H12.5L13.5 10Z",
            // Forma di basalto: una figura di pietra
            [111] = "M9.5 2H14.5V7H9.5ZM5 8H19V14H16.5V22H13V16H11V22H7.5V14H5Z",
            // Cataclisma: il suolo che si apre
            [112] = "M1 12L8 11L6.5 15L10 17L8.5 22H1ZM23 12L15 11L17 15L13.5 17L15.5 22H23Z|M12 9V1.5M7.5 8L4 2.5M16.5 8L20 2.5M11.5 13L12.5 15L11.5 20",

            // ---------- Ghiaccio ----------
            // Schegge di gelo: tre schegge
            [201] = "M2 9L13 3L6 10ZM5 16L18 8L9 17ZM10 22L22 14L14 22Z",
            // Prigione di ghiaccio: una figura dentro il blocco
            [202] = "M10.2 7H13.8V10.5H10.2ZM9 11.5H15V15.5H13.8V19H10.2V15.5H9Z|M7 2.5H17L21.5 8V17L17 21.5H7L2.5 17V8Z",
            // Lancia di brina
            [203] = "M22 2L19 11L16.5 9.5L13 11L14.5 7.5L13 5Z|M14 10L3 21M6 14.5V18H9.5",
            // Lastra ghiacciata: una lastra con chi scivola
            [204] = "M1 19L6 14.5H23L18 19ZM1 20.5H18L23 16V17.5L18.5 22H1Z|M9 11L13 9L16 11M13 9L15 5M4 6H9M6 9H9",
            // Bozzolo di ghiaccio: un guscio chiuso
            [205] = "M12 1.5C18 5 20 10 20 14C20 19 16 22.5 12 22.5C8 22.5 4 19 4 14C4 10 6 5 12 1.5ZM12 5C8 8 6.5 11 6.5 14C6.5 17.5 9 20 12 20C15 20 17.5 17.5 17.5 14C17.5 11 16 8 12 5ZM10.3 9.5H13.7V12.5H10.3ZM9 13.5H15V18H9Z",
            // Era glaciale: il fiocco che si allarga
            [206] = "|M12 2V22M3.3 7L20.7 17M20.7 7L3.3 17M9 3.5L12 6.5L15 3.5M9 20.5L12 17.5L15 20.5M3.2 11L7.4 10L6.2 5.8M20.8 13L16.6 14L17.8 18.2M20.8 11L16.6 10L17.8 5.8M3.2 13L7.4 14L6.2 18.2",
            // Stalattiti
            [207] = "M2 2H22V5H19.5L17.5 14L15.5 5H14.5L12 21L9.5 5H8.5L6.5 13L4.5 5H2Z",
            // Gelo contagioso: passa da uno all'altro
            [208] = "M3 6L6.5 2.5L10 6L6.5 9.5ZM14 18L17.5 14.5L21 18L17.5 21.5Z|M10 9L14 14M14 9.5V14H9.5M15 5H20V10M9 19H4V14",
            // Cuore gelido
            [209] = "M12 21C5 15 2 12 2 8C2 3.5 9 2 12 7C15 2 22 3.5 22 8C22 12 19 15 12 21ZM11.3 9V12L8.7 10.5L8 11.7L10.6 13.2L8 14.7L8.7 15.9L11.3 14.4V17.4H12.7V14.4L15.3 15.9L16 14.7L13.4 13.2L16 11.7L15.3 10.5L12.7 12V9Z",
            // Armatura di brina: uno scudo con le punte
            [210] = "M12 5L18 7V12Q18 17 12 20Q6 17 6 12V7Z|M12 4V1M18.5 6L21 3.5M5.5 6L3 3.5M19.5 12H22.5M4.5 12H1.5M17 18L19.5 20.5M7 18L4.5 20.5",
            // Frammentazione: il ghiaccio che scoppia
            [211] = "M12 8.5L15 12L12 15.5L9 12ZM12 1L13.5 6H10.5ZM12 23L10.5 18H13.5ZM1 12L6 10.5V13.5ZM23 12L18 13.5V10.5ZM4 4L8.5 6.5L6.5 8.5ZM20 4L17.5 8.5L15.5 6.5ZM4 20L6.5 15.5L8.5 17.5ZM20 20L15.5 17.5L17.5 15.5Z",
            // Inverno eterno: monti e neve che cade
            [212] = "M1 22L8 11L12 16L15.5 12L23 22Z|M5 3V7M3 5H7M12 5V9M10 7H14M19 3V7M17 5H21"
        };

        /// <summary>L'icona della spell, o null se non è ancora stata disegnata.</summary>
        public static string Di(int id) => perNumero.TryGetValue(id, out string icona) || altre.TryGetValue(id, out icona) ? icona : null;
    }
}
