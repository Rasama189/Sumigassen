using System;

namespace Sumi.Regole
{
    public enum Genere { Danno, Controllo, Terreno, Difesa, Potenziamento, Ultimate }

    /// <summary>Come si sceglie dove va la spell.</summary>
    public enum ModoMira { Bersaglio, Punto, Direzione, SuDiSe }

    /// <summary>
    /// La scheda di una spell: numeri e un effetto fatto con i mattoni di <see cref="Lancio"/>.
    /// Per cambiare una spell si cambia la sua scheda, non il motore.
    /// </summary>
    public sealed class Spell
    {
        /// <summary>Secondi per cui si può trattenere una spell con carica.</summary>
        public const float CaricaMassima = 1f;
        /// <summary>Danno di una spell con carica lanciata subito, rispetto al massimo.</summary>
        public const float DannoSenzaCarica = 0.6f;

        public int id;
        public string nome;
        public string descrizione;
        public Sottoclasse sottoclasse;
        public int turno = 1;
        public Genere genere;
        public bool superiore;
        public ModoMira mira;
        /// <summary>Metri entro cui si può mirare o colpire.</summary>
        public float portata;
        public float costo;
        public float ricarica;
        /// <summary>Dall'avviso al colpo. Mai sotto 0,4 secondi per ciò che si può parare.</summary>
        public float preparazione = 0.45f;
        public float recupero = 0.2f;
        public bool conCarica;
        /// <summary>Raggio entro cui il colpo minaccia qualcuno. Zero se non c'è un colpo diretto da cui difendersi.</summary>
        public float raggioMinaccia;
        /// <summary>Il colpo cade nel punto mirato e non attorno a chi lancia.</summary>
        public bool minacciaNelPunto;
        /// <summary>Colpisce solo chi sta vicino al ghiaccio.</summary>
        public bool minacciaSulGhiaccio;
        public Action<Lancio> effetto;

        /// <summary>Lanciata per colpire: conta nella precisione.</summary>
        public bool Offensiva => genere is Genere.Danno or Genere.Controllo or Genere.Ultimate;
        public bool Ultimate => genere == Genere.Ultimate;
        public float Finestra => Ultimate ? Numeri.FinestraUltimate : Numeri.FinestraNormale;
    }

    /// <summary>Cosa succede a chi viene colpito.</summary>
    public sealed class Effetti
    {
        public float danno;
        public float bruciaAlSecondo, bruciaPer;
        public Controllo controllo;
        public float controlloPer;
        public float rallenta, rallentaPer;
        /// <summary>I rallentamenti di più colpi si sommano, fino al 60%.</summary>
        public bool rallentaDiPiu;
        /// <summary>Metri: positivi allontanano, negativi tirano verso chi colpisce.</summary>
        public float spinta;
        public bool rompeScudi;
        /// <summary>Danno in più, in frazione, contro chi è rallentato o congelato.</summary>
        public float bonusSuRallentati;
        public Reazione reazione = Reazione.Pancia;

        public Effetti Con(float moltiplicatore)
        {
            var e = (Effetti)MemberwiseClone();
            e.danno *= moltiplicatore;
            return e;
        }
    }
}
