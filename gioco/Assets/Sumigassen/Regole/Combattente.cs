using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Un partecipante al duello, visto dal server.</summary>
    public sealed class Combattente
    {
        public int id;
        public Sottoclasse sottoclasse;
        public SetSpell set;
        public StatoCombattente s;
        public StatoAzione a;
        public Doti doti;

        public Vector3 posizione;
        public Vector3 fronte = Vector3.forward;
        /// <summary>L'avversario agganciato, zero se non c'è.</summary>
        public int bersaglio;
        /// <summary>Istanti di ritardo di rete da compensare quando si difende.</summary>
        public int ritardo;
        /// <summary>Il centro dell'arena: i bordi si misurano da qui.</summary>
        public Vector3 centro;
        public Riepilogo r;
        /// <summary>Dove una spell vuole spostarlo di colpo. Lo esegue chi muove il personaggio.</summary>
        public Vector3? teletrasporto;

        // Memoria che serve solo al server.
        internal Combattimento arena;
        internal uint azioneRisolta;
        internal uint ultimaSpellASegno;
        internal uint staggerImmuneFino;
        internal int controlliDiFila;
        internal uint ultimoControllo;
        internal float scudoAssorbito, scudoQuotaRestituita, scudoRallentaInMischia;
        internal Action<Combattente> scudoRotto;
        internal int colpiGelidi;
        internal readonly Dictionary<int, uint> toccataDa = new();
        internal readonly List<Malanno> malanni = new();
        /// <summary>Quanto danno ha fatto con l'ultimo colpo, per l'Eco della colpa.</summary>
        internal float ultimoDannoInflitto;
        internal uint ultimoColpoSubito;
        internal int filoPerfetto;
        internal float voltaico;
        internal Combattente legatoA, burattinaio;
        internal uint ultimoFalco;
        internal Vector3 precedente, passo;
        internal uint colpoDaMovimento;
        /// <summary>Da quando è nella lava senza uscirne, l'ultimo istante in cui ci era, e fino a quando non può essere saldato di nuovo.</summary>
        internal uint nellaLavaDa, nellaLavaUltimo, saldabileDa;
        /// <summary>Costellazioni completate mentre vale lo Zodiaco.</summary>
        internal int segni;

        public Combattente(int id, Sottoclasse sottoclasse, SetSpell set)
        {
            this.id = id;
            this.sottoclasse = sottoclasse;
            this.set = set;
            Ricomincia();
        }

        public Elemento Elemento => Schede.ElementoDi(sottoclasse);
        public Risorsa Risorsa => Schede.RisorsaDi(sottoclasse);
        public float VitaMassima => Numeri.Vita * (1f + doti.vita);
        public bool Vivo => s.vita > 0f;
        public Vector3 Petto => posizione + Vector3.up;

        public void Ricomincia()
        {
            s = new StatoCombattente { vita = VitaMassima };
            a = Azioni.Iniziale(sottoclasse);
            r = default;
            azioneRisolta = ultimaSpellASegno = staggerImmuneFino = ultimoControllo = ultimoColpoSubito = colpoDaMovimento = 0;
            nellaLavaDa = nellaLavaUltimo = saldabileDa = 0;
            controlliDiFila = colpiGelidi = filoPerfetto = segni = 0;
            scudoAssorbito = scudoQuotaRestituita = scudoRallentaInMischia = ultimoDannoInflitto = voltaico = 0f;
            scudoRotto = null;
            legatoA = burattinaio = null;
            teletrasporto = null;
            toccataDa.Clear();
            malanni.Clear();
        }
    }
}
