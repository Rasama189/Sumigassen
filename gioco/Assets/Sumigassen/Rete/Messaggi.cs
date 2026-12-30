using Unity.Collections;
using Unity.Netcode;

namespace Sumi.Rete
{
    /// <summary>La prima cosa che un giocatore dice al server: chi è e con quale versione gioca.</summary>
    public struct Presentazione : ICustomMessage
    {
        public FixedString32Bytes nome;
        /// <summary>Un numero segreto di questo PC. Serve a ritrovare il proprio personaggio dopo una disconnessione.</summary>
        public ulong identita;
        public int versione;
        /// <summary>Il biglietto del servizio account, vuoto se si gioca senza. Dice al server a quale conto vanno i premi.</summary>
        public FixedString32Bytes biglietto;
    }

    public enum Rifiuto { Nessuno, StanzaPiena, VersioneDiversa, TorneoCominciato, GiaDentro }

    /// <summary>Il server spiega perché non fa entrare qualcuno.</summary>
    public struct Diniego : ICustomMessage
    {
        public int motivo;
    }

    public enum Ordine
    {
        Nessuno, Computer, CominciaTorneo,
        /// <summary>Fa partire una partita a squadre: i posti vuoti vanno al computer.</summary>
        CominciaSquadre,
        /// <summary>Passa all'altra squadra. Questo può chiederlo chiunque, per sé.</summary>
        CambiaSquadra
    }

    /// <summary>Un comando per la stanza. Quasi tutti valgono solo se arrivano da chi è entrato per primo.</summary>
    public struct OrdineStanza : ICustomMessage
    {
        public int cosa;
    }
}
