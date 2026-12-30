namespace Sumi.Regole
{
    /// <summary>I numeri del combattimento, dal documento di design. Quelli segnati con (p) sono proposte.</summary>
    public static class Numeri
    {
        public const float Vita = 750f;
        public const float RisorsaMassima = 100f;
        public const float ManaAlSecondo = 5f;
        public const float EnergiaIniziale = 40f;
        public const float EnergiaPerColpoBase = 10f;
        public const float EnergiaPerColpoSubito = 4f;
        public const float DurataMatch = 180f;
        public const float TempoDiScelta = 60f;       // (p) dopo, si gioca con ciò che si è scelto fin lì
        public const float VantaggioElementale = 0.15f;

        // Attacco base
        public static readonly float[] DannoBase = { 10f, 10f, 10f, 15f, 25f };
        public static readonly float[] PreparazioneBase = { 0.4f, 0.36f, 0.36f, 0.36f, 0.55f }; // (p)
        public const float RecuperoBase = 0.14f;      // (p)
        public const float RecuperoQuintoColpo = 0.7f; // (p) lo scoperto dopo il colpo più forte
        public const float AttesaCatena = 0.5f;
        public const float PortataBase = 2.4f;        // (p)
        public const float AngoloBase = 130f;         // (p)
        public const float SpintaQuintoColpo = 3f;    // (p)

        // Colpi critici, uguali per tutti: scelta di Leo. Valgono per i colpi diretti andati a segno, non per i danni nel tempo né per i colpi parati.
        public const float CriticoProbabilita = 0.3f;
        public const float CriticoDanno = 1.5f;

        // Fulminato: i colpi del Fulmine riempiono una barra; piena, per 6 secondi ogni secondo c'è il 30% di restare immobili.
        public const int CaricaFulmine = 6;           // (p) una spell vale due, un colpo base uno
        public const float CaricaFulmineDura = 4f;    // (p) senza altri colpi la barra si svuota
        public const float FulminatoDura = 6f;        // scelta di Leo
        public const float FulminatoProbabilita = 0.3f; // scelta di Leo, ogni secondo
        public const float FulminatoBlocca = 0.6f;    // (p) quanto dura ogni scossa
        public const float FulminatoImmune = 6f;      // (p) dopo, per un po' la barra non si riempie

        // Difesa
        public const float FinestraNormale = 0.4f;
        public const float FinestraUltimate = 0.3f;
        public const float FinestraPerfetta = 0.05f;  // (p)
        /// <summary>Contro istantanee, proiettili e colpi base la parata vale solo negli ultimi istanti.</summary>
        public const float FinestraParata = 0.15f;    // (p)
        public const float RicaricaParata = 10f;      // (p)
        public const float SilenzioParata = 1.5f;     // (p)
        public const float DannoParato = 0.3f;
        public const float DannoParatoUltimate = 0.5f;
        public const float RicaricaSchivata = 2f;
        public const float ScopertoDopoPerfetta = 0.5f;
        public const float DistanzaSchivata = 2.2f;   // (p)
        public const float DurataSchivata = 0.18f;    // (p)

        // Lancio
        public const float PreparazioneIstantanea = 0.15f;   // (p)
        /// <summary>Annullata di propria volontà, la spell torna pronta dopo questo tempo e la risorsa torna tutta.</summary>
        public const float RitornoAnnullata = 1f;            // (p)
        /// <summary>Per tanto, dopo l'inizio, lo stesso tasto non annulla: un doppio clic non deve buttare via la spell.</summary>
        public const float PrimaDiAnnullare = 0.2f;          // (p)
        public const float RicaricaInterrotta = 0.5f;
        public const float RicaricaUltimateInterrotta = 15f;
        public const float RisorsaUltimateInterrotta = 0.5f;
        /// <summary>Con un sovraccarico anche una castata parte quasi subito.</summary>
        public const float CastSovraccarico = 0.4f;          // (p)

        // Lava
        public const float DannoLava = 8f;            // (p) al secondo finché è liquida, la metà con la crosta
        public const float RallentaCrosta = 0.4f;     // (p)
        public const float PrimaDiSaldare = 1.5f;     // (p) secondi di fila dentro la lava
        public const float DurataSaldatura = 2f;      // (p)
        public const float TraDueSaldature = 4f;      // (p)
        public const float DurataRoccia = 20f;        // scelta di Leo
        public const float AltezzaRoccia = 6f;        // il massimo a cui si può costruire
        public const float VitaRoccia = 120f;         // (p) i colpi pesanti la rompono il doppio più in fretta
        public const float DurataVapore = 3f;         // (p)
        public const float LavaSulGhiaccio = 0.32f;   // (p) la lava scioglie: danno in più delle sue spell contro chi usa il Ghiaccio

        // Controlli
        public const float BloccoMassimo = 2f;
        public const float MemoriaControlli = 8f;     // (p) dopo tanti secondi senza controlli si riparte da capo

        public const float CatenaLunga = 3.2f;        // (p) quanto ci si allontana da incatenati
        public const float VistaNelBuio = 5.5f;       // (p)
        public const float UltimateFallita = 3f;      // chi usa il potere resta senza forze
        public const float RicaricaPotere = 1.7f;    // (p) con sei spell; con meno spell scende in proporzione
        public const float PotereDaMaledizione = 5f;  // al secondo, per ogni maledizione attiva: 20 secondi per riempirla
        public const float PotereDaCreatura = 0.32f;  // (p) per ogni punto di danno di non morti e demoni
        public const float PreparazioneMorso = 0.5f;  // (p) l'avviso prima del morso di una creatura
        public const float DurataFango = 5f;          // (p)
        public const int ScheggeMassime = 6;          // (p)
        public const float SovraccaricoCosto = 1.3f;  // (p)

        // Stagger, 1 contro 1
        public const int StaggerPieno = 4;
        public const float StaggerPronto = 5f;
        public const float StaggerStordisce = 1f;
        public const float StaggerImmune = 15f;

        public const float DurataInchino = 1.3f;      // (p)

        // Squadre
        public const int StaggerSquadra = 6;
        public const int StaggerDiCombo = 3;
        public const float StaggerSiSvuotaDopo = 3f;
        public const float PortataCompagno = 18f;     // (p) fin dove arrivano cure e protezioni

        // Combo
        public const float IngredienteDura = 2f;
        public const float RicaricaCombo = 12f;
        public const float CaricaInfusione = 1f;      // (p) la spell da infondere, dopo aver chiamato la combo con V
        public const float ChiamataDura = 4f;         // (p)
        public const float PortataInfusione = 14f;    // (p)
        public const float DannoReazione = 45f;       // (p)
        public const float DannoInfusione = 70f;      // (p)
        public const float DannoSoffice = 28f;        // (p)

        // Spinte: contro chi ha tutta la vita arrivano a questa frazione, per non buttare fuori nessuno nei primi secondi.
        public const float SpintaControVitaPiena = 0.5f; // (p)
        public const float DurataSpinta = 0.25f;         // (p)

        /// <summary>Ritardo di rete massimo che il server compensa, in istanti: 150 millisecondi.</summary>
        public const int RitardoCompensato = 9;
    }
}
