using System.Collections.Generic;

namespace Sumi.Regole
{
    // Scritto da strumenti/modelli/impacca.py: non modificarlo a mano, si perderebbe alla prossima costruzione.
    public static partial class Guardaroba
    {
        static readonly string[] corporature = { "Uomo magro", "Uomo normale", "Uomo muscoloso", "Donna magra", "Donna normale", "Donna muscolosa" };
        static readonly Dictionary<Capo, string[]> nomi = new()
        {
            [Capo.Espressione] = new[] { "Calmo", "Sorriso gentile", "Concentrato", "Furia", "Ghigno", "Risata", "Occhi chiusi", "Annoiato", "Assonnato", "Triste", "Sorpreso", "Occhiolino", "Zanna", "Broncio", "Folle", "Vuoto", "Linguaccia", "Denti stretti", "Sognante", "Micio", "Diffidente", "Demone" },
            [Capo.Segno] = new[] { "Due pennellate", "Cicatrice sull'occhio", "Strisce di guerra", "Baffi di gatto", "Terzo occhio", "Lacrime nere", "Stella", "Maschera kabuki", "Fulmine", "Lentiggini", "Guance rosse", "Cerotto", "Fascia di china", "Luna sulla fronte", "Metà nell'ombra", "Baffi", "Barba corta", "Barba lunga", "Occhiali tondi", "Occhiali da maestro", "Benda sull'occhio", "Crepe" },
            [Capo.Capelli] = new[] { "Ribelli", "Corti", "Rasati", "Caschetto", "Coda alta", "Coda bassa", "Chignon", "Due code", "Due trecce", "Treccia lunga", "Lunghi lisci", "Lunghi mossi", "Cresta", "Samurai", "Ciuffo di lato", "Ricci", "Criniera", "Principessa", "Corde", "Verso l'alto", "Due chignon", "Davanti a un occhio" },
            [Capo.Cappello] = new[] { "Cappello di paglia", "Elmo da samurai", "Elmo da soldato", "Elmo con visiera", "Cappello da mago", "Cappuccio", "Fascia da ninja", "Maschera di volpe di lato", "Maschera di volpe", "Maschera da oni", "Corona", "Tricorno", "Basco", "Berretto di lana", "Orecchie di gatto", "Corna", "Aureola", "Cilindro", "Turbante", "Corona di fiori", "Occhialoni", "Cappello da cowboy", "Cuffie", "Testa di lupo" },
            [Capo.Armatura] = new[] { "Giacca del ronin", "Kimono", "Gi da allenamento", "Veste del monaco", "Corazza da samurai", "Corazza a piastre", "Cotta di maglia", "Cappotto lungo", "Giubbotto", "Felpa", "Gilet aperto", "Bende", "Tunica da mago", "Veste del sacerdote", "Uniforme", "Tenuta da ninja", "Corazza di ossa", "Corazza di cristalli", "Haori", "Corazza da gladiatore", "Marsina", "Pelliccia", "Tuta corazzata" },
            [Capo.Spalle] = new[] { "Spallacci del ronin", "Spallaccio solo", "Spallacci da cavaliere", "Spuntoni", "Pelliccia", "Sode", "Teschi cornuti", "Ali", "Cristalli", "Rocce", "Piume", "Spalline con le frange", "Spallacci di cuoio", "Scaglie di drago", "Conchiglie", "Ossa", "Fiamme", "Scudi tondi", "Bandoliera", "Corna", "Foglie" },
            [Capo.Guanti] = new[] { "Bracciali del ronin", "Mezzi guanti", "Guanti lunghi", "Mani bendate", "Guantoni", "Manopole di ferro", "Bracciali d'oro", "Polsini borchiati", "Kote", "Artigli", "Bracciale di perle", "Muffole", "Guanti da lavoro", "Bracciali di cuoio", "Catene", "Guanti luminosi", "Mani d'osso", "Bracciali di cristallo", "Scaglie", "Nastri", "Guanti di pizzo", "Scudetti" },
            [Capo.Gambali] = new[] { "Pantaloni del ronin", "Hakama", "Calzamaglia", "Jeans", "Pantaloni con le tasche", "Pantaloni corti", "Sirwal", "Gonna a pieghe", "Kilt", "Gonna lunga", "Bende alle gambe", "Cosciali di ferro", "Haidate", "A zampa", "Strappati", "Da cavallerizzo", "Da ginnastica", "Scaglie", "Pelliccia", "Panni cerimoniali", "Da alchimista" },
            [Capo.Stivali] = new[] { "Stivali del ronin", "Geta", "Sandali di paglia", "Stivali alti", "Scarponi", "Scarpe da ginnastica", "Scarpe da ginnastica alte", "Schinieri", "Stivali di pelo", "Sandali da gladiatore", "Tabi", "Babbucce a punta", "Stivali da pirata", "Scarpe alate", "Zampe di drago", "Piedi fasciati", "Stivali da pioggia", "Stivali con le fibbie", "Stivali di roccia", "Scarpe eleganti", "Stivali col tacco" },
            [Capo.Mantello] = new[] { "Mantello di carta e sciarpa", "Mantello reale", "Mantellina", "Mezzo mantello", "Mantello da viandante", "Mantello strappato", "Sciarpa lunga", "Sciarpa di lana", "Poncho", "Coda di rondine", "Ali bianche", "Ali di corvo", "Stendardo", "Corda sacra", "Rotolo", "Velo celeste", "Colletto da giullare", "Mantello di foglie", "Pelle d'orso", "Faretra", "Ali di farfalla", "Mantello con le catene" },
        };
    }
}
