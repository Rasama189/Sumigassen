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

        // Difesa
        public const float FinestraNormale = 0.4f;
        public const float FinestraUltimate = 0.3f;
        public const float FinestraPerfetta = 0.1f;
        public const float DannoParato = 0.3f;
        public const float DannoParatoUltimate = 0.5f;
        public const float CostoParataBase = 5f;
        public const float CostoParataSpell = 10f;
        public const float CostoParataUltimate = 25f;
        public const float RicaricaSchivata = 2f;
        public const float ScopertoDopoPerfetta = 0.5f;
        public const float DistanzaSchivata = 2.2f;   // (p)
        public const float DurataSchivata = 0.18f;    // (p)

        // Controlli
        public const float BloccoMassimo = 2f;
        public const float MemoriaControlli = 8f;     // (p) dopo tanti secondi senza controlli si riparte da capo

        public const float CatenaLunga = 3.2f;        // (p) quanto ci si allontana da incatenati
        public const float VistaNelBuio = 5.5f;       // (p)
        public const float UltimateFallita = 3f;      // chi usa il potere resta senza forze
        public const float RicaricaPotere = 1.7f;   // (p) le spell che non costano nulla si ricaricano più piano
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

        // Spinte: contro chi ha tutta la vita arrivano a questa frazione, per non buttare fuori nessuno nei primi secondi.
        public const float SpintaControVitaPiena = 0.5f; // (p)
        public const float DurataSpinta = 0.25f;         // (p)

        /// <summary>Ritardo di rete massimo che il server compensa, in istanti: 150 millisecondi.</summary>
        public const int RitardoCompensato = 9;
    }
}
