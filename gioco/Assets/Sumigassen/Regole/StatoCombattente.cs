using System;
using UnityEngine;

namespace Sumi.Regole
{
    public enum Elemento { Fuoco, Acqua, Aria, Terra, Oscurita, Luce }
    public enum Sottoclasse
    {
        Lava, Ghiaccio, Plasma, Cenere, ProfonditaMarine, BestieMarine, Fulmine, LamaDelVento, Vuoto,
        Fango, Modellatore, Ossidiana, Warlock, Maledizioni, Ombra, Sacerdote, Prisma, PaladinoDelSole
    }
    /// <summary>Potere oscuro e di luce sono la stessa barra: si riempie in un modo diverso per ogni sottoclasse e sblocca l'ultimate.</summary>
    public enum Risorsa { Mana, Energia, Potere }
    public enum Controllo
    {
        Nessuno, Radica, Congela, Stordisce, LanciaInAria,
        /// <summary>Tenuto a mezz'aria, senza poter agire.</summary>
        Sospende,
        Silenzia, Acceca, Terrorizza, Inverte, Distorce, Appesantisce, Incatena, Burattino
    }
    public enum Reazione { Nessuna, Testa, Pancia, Pesante, Parata, Schivata }

    /// <summary>Ciò che gli altri fanno a un combattente. Lo scrive solo il server.</summary>
    [Serializable]
    public struct StatoCombattente
    {
        public float vita;

        public float scudo;
        public uint scudoFino;

        // Controlli: valgono finché l'istante indicato non è passato.
        public uint radicatoFino;
        /// <summary>I piedi presi nella lava: non ci si sposta, ma si casta, si para e si attacca.</summary>
        public uint saldatoFino;
        public uint congelatoFino;
        public uint storditoFino;
        public uint inAriaFino;
        public uint scopertoFino;

        public float rallentamento;
        public uint rallentatoFino;
        public uint scivolaFino;
        public uint veloceFino;

        public float bruciaAlSecondo;
        public uint bruciaFino;

        // Stati delle spell su di sé.
        public uint cuoreDiMagmaFino;
        public uint basaltoFino;
        public uint cuoreGelidoFino;
        public uint bozzoloFino;

        /// <summary>Tutto il resto: silenzio, fumo, invisibilità, contromosse.</summary>
        public Stati stati;
        /// <summary>Fango addosso, da 0 a 3: ogni strato rallenta.</summary>
        public int fango;
        public uint fangoFino;
        /// <summary>Schegge di ossidiana conficcate.</summary>
        public int schegge;
        /// <summary>Colpi che mancano perché la carica statica scoppi.</summary>
        public int cariche;
        /// <summary>Quanto è piena la barra dei colpi del Fulmine: quando è piena si resta fulminati.</summary>
        public int caricaFulmine;
        public uint caricaFulmineFino;
        /// <summary>Stelle accese sul campo dal Paladino del sole.</summary>
        public int stelle;
        /// <summary>Verso dove si è costretti a muoversi, da terrorizzati o da burattini.</summary>
        public Vector3 trascinato;
        /// <summary>Una corrente che porta via piano: vortici, risucchi.</summary>
        public Vector3 corrente;
        public uint correnteFino;
        /// <summary>Il punto da cui non ci si può allontanare quando si è incatenati.</summary>
        public Vector3 catena;
        public float catenaLunga;

        // Quante spell di fila l'avversario ha messo a segno su questo combattente.
        public int stagger;
        public uint staggerProntoFino;

        public Vector3 spinta;
        public uint spintaFino;

        // Il colpo in arrivo, a cui si può reagire tra apertura e impatto.
        public uint minacciaIstanza;
        public uint minacciaApertura;
        public uint minacciaImpatto;
        public int minacciaSpell;
        public Vector3 minacciaDa;

        // Il cast avversario che si può fermare con una parata: chi non si vede non compare.
        public uint castIstanza;
        public uint castImpatto;
        public int castSpell;
        /// <summary>L'istante in cui l'ultimo proprio cast è stato fermato da altri.</summary>
        public uint interrottoIstante;

        // Il segnale oro: quale tasto premere per fare una combo con un compagno, su chi, e fino a quando.
        public int comboTipo;
        public int comboPosto;
        public uint comboFino;
        /// <summary>L'avversario da colpire, o il compagno a cui passare la propria energia.</summary>
        public int comboBersaglio;
        public int comboQuale;
        /// <summary>L'ultima combo riuscita a cui ha partecipato.</summary>
        public int comboFatta;
        public uint comboFattaIstante;

        // L'ultimo colpo ricevuto, per reazioni, numeri e suoni.
        public uint colpitoIstante;
        public float colpitoDanno;
        public int colpitoReazione;
        /// <summary>Uno se il colpo è stato critico, altrimenti zero.</summary>
        public int colpitoCritico;
        /// <summary>Il numero della spell che ha colpito, zero per gli effetti che durano, -1 per l'attacco base.</summary>
        public int colpitoSpell;
        public Vector3 colpitoDa;

        public readonly bool Ha(Stato s, uint ora) => ora < stati[s];
        /// <summary>Non può spostarsi in nessun modo, nemmeno se spinto.</summary>
        public readonly bool Inchiodato(uint ora) => ora < radicatoFino || ora < saldatoFino;
        public readonly bool Bloccato(uint ora) => ora < congelatoFino || ora < storditoFino || ora < inAriaFino || ora < bozzoloFino || Ha(Stato.Sospeso, ora);
        public readonly bool PuoAgire(uint ora) => !Bloccato(ora) && ora >= scopertoFino && vita > 0f && !Ha(Stato.Terrorizzato, ora) && !Ha(Stato.Burattino, ora);
        /// <summary>Non può lanciare spell. Con le forze esaurite non può nemmeno attaccare.</summary>
        public readonly bool SenzaSpell(uint ora) => Ha(Stato.Silenziato, ora) || Ha(Stato.Esausto, ora);
        /// <summary>I colpi non lo interrompono e i controlli non lo prendono.</summary>
        public readonly bool Inarrestabile(uint ora) => ora < basaltoFino || Ha(Stato.Inarrestabile, ora);
        public readonly bool Rallentato(uint ora) => ora < rallentatoFino || ora < congelatoFino;
    }

    /// <summary>Come si completa una combo: colpendo chi ha addosso l'ingrediente, o passando energia a un compagno che casta.</summary>
    public enum ComboTipo { Nessuna, Reazione, Infusione }

    public enum Difesa
    {
        Nessuna, Persa, Schivata, Parata, Perfetta,
        /// <summary>Una parata contro un cast: lo ferma invece di attutirlo.</summary>
        Interrompe
    }

    /// <summary>Ciò che un combattente sta facendo. Il suo client lo prevede, il server lo conferma.</summary>
    [Serializable]
    public struct StatoAzione
    {
        public float risorsa;

        /// <summary>Zero se non fa nulla, -1 per l'attacco base, altrimenti il numero della spell.</summary>
        public int azione;
        /// <summary>Quando è cominciata. Serve anche a riconoscere il colpo che ne nasce.</summary>
        public uint inizio;
        /// <summary>Quando colpisce.</summary>
        public uint impatto;
        public uint fine;
        /// <summary>Quanta risorsa è costata: annullando torna indietro.</summary>
        public float pagato;
        /// <summary>È partita con un sovraccarico, che annullando torna indietro.</summary>
        public bool conSovraccarico;
        public Vector3 mira;
        public float angolo;
        public int posto;
        /// <summary>Non lancia la spell: la passa al compagno che sta castando.</summary>
        public bool infonde;
        /// <summary>Di solito istantanea, stavolta si carica: aspetta l'energia di un compagno.</summary>
        public bool carica;
        /// <summary>Fino a quando i compagni vedono che sta chiamando una combo.</summary>
        public uint chiamaFino;
        /// <summary>Fino a quando sta facendo l'inchino.</summary>
        public uint inchinoFino;

        /// <summary>La spell lanciata è uscita nella sua seconda forma (1) o in entrambe (2).</summary>
        public int forma;
        /// <summary>La prossima spell cambia forma.</summary>
        public bool mutata;
        /// <summary>Quante delle prossime spell partono senza carica.</summary>
        public int sovraccarichi;

        public int passo;
        public uint catenaFino;
        public bool prenotato;

        public uint pronta1, pronta2, pronta3, pronta4, pronta5, pronta6, pronta7;

        public int difesa;
        public uint difesaIstanza;
        public uint schivataPronta;
        public uint schivataFino;
        public Vector3 schivataVerso;
        public uint parataPronta;

        /// <summary>Vero mentre la barra di lancio si riempie.</summary>
        public readonly bool StaCastando(uint ora) => azione > 0 && ora < impatto && ConBarra;
        /// <summary>L'azione in corso ha una barra di lancio, che si può fermare.</summary>
        public readonly bool ConBarra => infonde || carica || Schede.Trova(azione)?.Castata == true;

        public uint Pronta(int posto) => posto switch
        {
            1 => pronta1, 2 => pronta2, 3 => pronta3, 4 => pronta4, 5 => pronta5, 6 => pronta6, 7 => pronta7, _ => uint.MaxValue
        };

        public void ImpostaPronta(int posto, uint istante)
        {
            switch (posto)
            {
                case 1: pronta1 = istante; break;
                case 2: pronta2 = istante; break;
                case 3: pronta3 = istante; break;
                case 4: pronta4 = istante; break;
                case 5: pronta5 = istante; break;
                case 6: pronta6 = istante; break;
                case 7: pronta7 = istante; break;
            }
        }
    }

    /// <summary>Le sette spell in uso: sei normali e l'ultimate al posto 7.</summary>
    [Serializable]
    public struct SetSpell
    {
        public const int Posti = 7;
        public int s1, s2, s3, s4, s5, s6, s7;

        public int this[int posto] => posto switch { 1 => s1, 2 => s2, 3 => s3, 4 => s4, 5 => s5, 6 => s6, 7 => s7, _ => 0 };

        /// <summary>Una copia con un solo posto cambiato.</summary>
        public SetSpell Con(int posto, int id)
        {
            SetSpell n = this;
            switch (posto)
            {
                case 1: n.s1 = id; break;
                case 2: n.s2 = id; break;
                case 3: n.s3 = id; break;
                case 4: n.s4 = id; break;
                case 5: n.s5 = id; break;
                case 6: n.s6 = id; break;
                case 7: n.s7 = id; break;
            }
            return n;
        }

        public static SetSpell Da(params int[] id) => new SetSpell { s1 = id[0], s2 = id[1], s3 = id[2], s4 = id[3], s5 = id[4], s6 = id[5], s7 = id[6] };
    }

    /// <summary>Cosa chiede il giocatore in un istante, per il combattimento.</summary>
    public struct ComandoCombattimento
    {
        public bool attacca, para, schiva;
        /// <summary>Rinuncia alla spell che sta castando.</summary>
        public bool annulla;
        /// <summary>Chiama una combo ai compagni.</summary>
        public bool chiama;
        /// <summary>Saluta l'avversario con un inchino.</summary>
        public bool inchina;
        /// <summary>Posto della spell premuta, da 1 a 7. Zero se nessuna.</summary>
        public int spell;
        public Vector3 mira;
        public float angolo;
        public Vector3 direzione;
    }
}
