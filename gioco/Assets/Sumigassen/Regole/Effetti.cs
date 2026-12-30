using System;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Cosa succede a chi viene colpito.</summary>
    public sealed class Effetti
    {
        public float danno;
        /// <summary>Danno nel tempo. Di norma è una bruciatura; con <see cref="malanno"/> diventa altro, per esempio sangue.</summary>
        public float bruciaAlSecondo, bruciaPer;
        public Stato malanno;
        public Controllo controllo;
        public float controlloPer;
        /// <summary>Uno stato che non conta come controllo: per esempio più debole, o senza cure.</summary>
        public Stato stato;
        public float statoPer;
        public float rallenta, rallentaPer;
        /// <summary>I rallentamenti di più colpi si sommano, fino al 60%.</summary>
        public bool rallentaDiPiu;
        /// <summary>Metri: positivi allontanano, negativi tirano verso chi colpisce.</summary>
        public float spinta;
        public bool rompeScudi, ignoraScudi;
        /// <summary>Danno in più, in frazione, contro chi è rallentato o congelato.</summary>
        public float bonusSuRallentati;
        /// <summary>Moltiplica il danno secondo chi colpisce e chi è colpito.</summary>
        public Func<Combattente, Combattente, uint, float> bonus;
        /// <summary>Parte del danno che torna come vita a chi colpisce.</summary>
        public float rubaVita;
        public float rubaRisorsa;
        public int fango, schegge;
        /// <summary>Ferma la spell che si stava preparando.</summary>
        public bool interrompe;
        /// <summary>Chi è in aria non viene colpito.</summary>
        public bool soloATerra;
        public Reazione reazione = Reazione.Pancia;

        public Effetti Con(float moltiplicatore)
        {
            if (moltiplicatore == 1f) return this;
            var e = (Effetti)MemberwiseClone();
            e.danno *= moltiplicatore;
            return e;
        }
    }

    /// <summary>Come vola un proiettile, oltre a velocità e grandezza.</summary>
    public sealed class Volo
    {
        /// <summary>Quante volte può rimbalzare su ostacoli e margini del foglio.</summary>
        public int rimbalzi;
        /// <summary>Danno in più a ogni rimbalzo, in frazione.</summary>
        public float cresce;
        /// <summary>Gradi al secondo con cui gira verso il bersaglio.</summary>
        public float insegue;
        /// <summary>Non si ferma sul primo colpito.</summary>
        public bool perfora;
        public bool attraversaMuri;
        /// <summary>Metri al secondo di cui cresce il raggio mentre avanza.</summary>
        public float allarga;
        /// <summary>Arrivato in fondo torna indietro e può colpire di nuovo.</summary>
        public bool ritorna;
        /// <summary>Raggio dello scoppio, quando tocca qualcuno o finisce la corsa.</summary>
        public float scoppio;
        /// <summary>Un raggio di luce: il prisma sospeso lo divide in tre.</summary>
        public bool luce;
        public Vector3? da, verso;
        public float durata;
        public Action<Combattente> colpito;
        public Action<Vector3> finisce;
        /// <summary>Un colpo a parte: si para da solo, anche se la stessa spell ne lancia altri.</summary>
        public bool istanzaPropria;
        /// <summary>Quanti proiettili dello stesso lancio possono colpire la stessa persona. Zero: tutti.</summary>
        public int alMassimo;
        internal readonly System.Collections.Generic.Dictionary<int, int> presi = new();
    }

    /// <summary>Cosa fa un'area a terra a chi ci sta dentro.</summary>
    public sealed class Suolo
    {
        public bool ghiaccio, fumo;
        /// <summary>Copre tutta l'arena.</summary>
        public bool ovunque;
        public float dannoAlSecondo;
        /// <summary>Danno in più per ogni secondo passato dentro.</summary>
        public float cresce;
        public float rallenta;
        public bool scivola, veloceChiLancia;
        /// <summary>L'area si sposta con questo combattente.</summary>
        public Combattente segue;
        /// <summary>Metri al secondo verso il centro.</summary>
        public float tira;
        /// <summary>Uno stato che resta addosso finché si è dentro.</summary>
        public Stato stato;
        /// <summary>Dopo tanti secondi di fila dentro succede qualcosa, una volta ogni volta che si raggiunge il tempo.</summary>
        public float dopo;
        public Action<Combattente> dopoTanto;
        /// <summary>Per gli avversari che ci stanno dentro le cure valgono la metà.</summary>
        public bool cureDeboli;
        public float curaChiLancia;
        /// <summary>Tocca anche chi l'ha creata.</summary>
        public bool ancheChiLancia;
        /// <summary>Colpisce una volta sola e sparisce: una trappola.</summary>
        public Effetti trappola;
        /// <summary>Secondi prima di diventare attiva.</summary>
        public float ritardo;
        /// <summary>Carica la barra di potere di chi l'ha creata, per ogni punto di danno.</summary>
        public bool dannoDiCreatura;
    }

    /// <summary>Ciò che il server ricorda di una colata: chi ha già scottato, su cosa si appoggia, quanto resiste.</summary>
    public sealed class Pezzo
    {
        public float vita = Numeri.VitaRoccia;
        /// <summary>Danno a chi viene preso dalla colata che arriva, una volta sola.</summary>
        public float scotta;
        public float alSecondo = Numeri.DannoLava;
        /// <summary>Il numero della colata su cui si appoggia, zero se sta sul foglio.</summary>
        public int sotto;
        public bool toccata, solida;
        public readonly System.Collections.Generic.HashSet<int> scottati = new();
    }

    public enum AspettoCreatura
    {
        Nessuno, Serpente, Squalo, SqualoBianco, Kraken, Leviatano, Tentacolo, Meduse, NonMorti, Succube, Demone, Segugio, Angelo,
        DoppioDArgilla, SosiaDiFumo, OmbraGemella, CopiaDiLuce, Globo, Colonna, Montagna, Mura, Specchi, Cristallo, Portale, Sole, Mano, Lame, Vapore
    }

    /// <summary>Un essere evocato: si muove da solo, attacca e può essere abbattuto.</summary>
    public sealed class Bestia
    {
        public AspettoCreatura aspetto;
        public float vita = 60f;
        public float durata = 8f;
        public float velocita = 5f;
        public float portata = 1.8f;
        /// <summary>Secondi tra un attacco e l'altro.</summary>
        public float ogni = 1.5f;
        public Effetti morso;
        /// <summary>Danno continuo a chi le sta vicino, entro la portata. Non si para: bisogna allontanarsi.</summary>
        public float dannoAttorno;
        /// <summary>Resta dove è nata.</summary>
        public bool ferma;
        /// <summary>Una copia di chi l'ha evocata: finge di combattere e chi la colpisce spreca il colpo.</summary>
        public bool finta;
        public Action<Combattente> mentreMorde;
        /// <summary>Quando viene abbattuta. Chi l'ha colpita, se c'è.</summary>
        public Action<Combattente> abbattuta;
        /// <summary>Quando finisce il suo tempo o viene abbattuta.</summary>
        public Action<Vector3> sparita;
    }

    /// <summary>Un danno nel tempo che qualcuno si porta addosso. Lo conosce solo il server.</summary>
    public sealed class Malanno
    {
        public Combattente autore;
        public int spell;
        public float alSecondo;
        public uint inizio, fino;
        /// <summary>Maledizione di chi la lancia: carica la sua barra di potere finché dura.</summary>
        public bool maledizione;
        public Stato stato;
        /// <summary>Finisce prima se questa condizione non vale più.</summary>
        public Func<bool> finche;
        public Action allaFine;
    }

    /// <summary>I vantaggi permanenti presi con i talenti, in frazione. Zero vuol dire nessuno.</summary>
    [Serializable]
    public struct Doti
    {
        public float danno, vita, difesa, ricarica, passo, risorsa, controllo, cura, base_, parata;
        /// <summary>La debolezza del proprio elemento non vale più.</summary>
        public bool senzaDebolezza;
    }
}
