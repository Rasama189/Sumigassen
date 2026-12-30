using System;
using UnityEngine;

namespace Sumi.Regole
{
    public enum Elemento { Fuoco, Acqua, Aria, Terra, Oscurita, Luce }
    public enum Sottoclasse { Lava, Ghiaccio }
    public enum Risorsa { Mana, Energia }
    public enum Controllo { Nessuno, Radica, Congela, Stordisce, LanciaInAria }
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

        // L'ultimo colpo ricevuto, per reazioni, numeri e suoni.
        public uint colpitoIstante;
        public float colpitoDanno;
        public int colpitoReazione;
        public Vector3 colpitoDa;

        public bool Bloccato(uint ora) => ora < congelatoFino || ora < storditoFino || ora < inAriaFino || ora < bozzoloFino;
        public bool PuoAgire(uint ora) => !Bloccato(ora) && ora >= scopertoFino && vita > 0f;
        public bool Rallentato(uint ora) => ora < rallentatoFino || ora < congelatoFino;
    }

    public enum Difesa { Nessuna, Persa, Schivata, Parata, Perfetta }

    /// <summary>Ciò che un combattente sta facendo. Il suo client lo prevede, il server lo conferma.</summary>
    [Serializable]
    public struct StatoAzione
    {
        public float risorsa;

        /// <summary>Zero se non fa nulla, -1 per l'attacco base, altrimenti il numero della spell.</summary>
        public int azione;
        /// <summary>Quando è cominciata. Serve anche a riconoscere il colpo che ne nasce.</summary>
        public uint inizio;
        /// <summary>Quando colpisce. Zero finché una spell con carica è trattenuta.</summary>
        public uint impatto;
        public uint fine;
        public float carica;
        public Vector3 mira;
        public float angolo;
        public int posto;

        public int passo;
        public uint catenaFino;
        public bool prenotato;

        public uint pronta1, pronta2, pronta3, pronta4, pronta5, pronta6, pronta7;

        public int difesa;
        public uint difesaIstanza;
        public uint schivataPronta;
        public uint schivataFino;
        public Vector3 schivataVerso;
        /// <summary>Vita da pagare per una parata fatta senza risorsa. La toglie il server.</summary>
        public float debito;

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
        /// <summary>Posto della spell premuta, da 1 a 7. Zero se nessuna.</summary>
        public int spell;
        /// <summary>Posto della spell tenuta premuta, per quelle con carica.</summary>
        public int tenuta;
        public Vector3 mira;
        public float angolo;
        public Vector3 direzione;
    }
}
