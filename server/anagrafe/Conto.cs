using System;
using System.Collections.Generic;
using System.Linq;
using Sumi.Regole;

namespace Sumi.Anagrafe
{
    /// <summary>La posizione in una classifica. Ce ne sono due: una per l'uno contro uno, una per le squadre.</summary>
    public sealed class Classifica
    {
        public int Punti { get; set; }
        public int Cuscinetto { get; set; }
        /// <summary>I tornei di piazzamento già giocati e la somma dei loro punti. Dopo il quinto si riceve la lega.</summary>
        public int Piazzamenti { get; set; }
        public int SommaPiazzamenti { get; set; }
        /// <summary>Il punteggio nascosto con cui la coda abbina.</summary>
        public double Bravura { get; set; } = 1000;
        public bool Piazzato => Piazzamenti >= Leghe.Piazzamenti;
        public int Lega => Piazzato ? Leghe.Lega(Punti) : 0;
        public string Nome => Piazzato ? Leghe.Nome(Punti) : $"Piazzamento {Piazzamenti} di {Leghe.Piazzamenti}";
    }

    /// <summary>Tutto ciò che si sa di un giocatore. Un file per ognuno.</summary>
    public sealed class Conto
    {
        public string Id { get; set; }
        public string Nome { get; set; }
        /// <summary>La parola d'ordine non si salva: resta solo un'impronta da cui non si può tornare indietro.</summary>
        public string Sale { get; set; }
        public string Impronta { get; set; }
        /// <summary>L'impronta del codice di recupero, null se non ne ha mai chiesto uno.</summary>
        public string Recupero { get; set; }
        public DateTime Nato { get; set; }

        public int Crediti { get; set; }
        public int Esperienza { get; set; }
        /// <summary>Le sottoclassi che possiede, con i numeri di Artista.</summary>
        public List<int> Personaggi { get; set; } = new();
        /// <summary>Quante volte si è presa ogni medaglia.</summary>
        public Dictionary<int, int> Medaglie { get; set; } = new();
        public List<int> Comprati { get; set; } = new();
        /// <summary>I pezzi del guardaroba presi con le gocce, con i codici di Sblocchi.</summary>
        public List<int> Pezzi { get; set; } = new();
        /// <summary>L'abito scelto per ogni sottoclasse. Può contenere pezzi non propri, per provarli da soli: decide il server della partita cosa mostrare.</summary>
        public Dictionary<int, string> Abiti { get; set; } = new();
        /// <summary>Cosa si usa in ogni posto.</summary>
        public Dictionary<Posto, int> Indossa { get; set; } = new();

        public Classifica Singolo { get; set; } = new();
        public Classifica Squadre { get; set; } = new();

        public int Partite { get; set; }
        public int Vittorie { get; set; }
        public int Tornei { get; set; }
        public int TorneiVinti { get; set; }
        /// <summary>L'ultimo turno raggiunto nel torneo precedente e chi lo ha eliminato: servono a due medaglie.</summary>
        public int UltimoTurno { get; set; }
        public string EliminatoDa { get; set; }

        public int LivelloPenalita { get; set; }
        public int TorneiDaPenalita { get; set; }
        public DateTime BloccatoFino { get; set; }

        public DateTime GiornoAmichevoli { get; set; }
        public int CreditiAmichevoli { get; set; }
        public int EsperienzaAmichevoli { get; set; }

        public List<string> Amici { get; set; } = new();
        /// <summary>Chi ha chiesto l'amicizia e aspetta una risposta.</summary>
        public List<string> Richieste { get; set; } = new();
        /// <summary>Le impronte delle sessioni aperte, con la scadenza.</summary>
        public Dictionary<string, DateTime> Sessioni { get; set; } = new();

        public int InUso(Posto p) => Indossa.TryGetValue(p, out int id) && Negozio.Suo(id, Comprati) && Negozio.Trova(id).posto == p ? id : Negozio.DiBase(p).id;

        /// <summary>Per sapere quali pezzi del guardaroba sono suoi.</summary>
        public Possesso Possiede() => new() { livello = Artista.Livello(Esperienza), possedute = Artista.Insieme(Personaggi), pezzi = Pezzi, medaglie = Medaglie.Keys };

        /// <summary>Ciò che il proprietario vede di sé.</summary>
        public object Profilo() => new
        {
            id = Id, nome = Nome, crediti = Crediti, comprati = Comprati.ToArray(),
            indossa = Enum.GetValues<Posto>().Select(InUso).ToArray(),
            medaglie = Medaglie.OrderBy(m => m.Key).Select(m => new { id = m.Key, quante = m.Value }).ToArray(),
            singolo = Descrivi(Singolo), squadre = Descrivi(Squadre),
            esperienza = Esperienza, livello = Artista.Livello(Esperienza), possedute = Artista.Insieme(Personaggi), pezzi = Pezzi.ToArray(), abiti = Enumerable.Range(0, Artista.Quante).Select(s => Abiti.GetValueOrDefault(s, "")).ToArray(), haRecupero = Recupero != null,
            partite = Partite, vittorie = Vittorie, tornei = Tornei, torneiVinti = TorneiVinti,
            bloccatoPer = Math.Max(0, (int)(BloccatoFino - DateTime.UtcNow).TotalSeconds)
        };

        static object Descrivi(Classifica c) => new { punti = c.Punti, lega = c.Lega, nome = c.Nome, piazzato = c.Piazzato };
    }
}
