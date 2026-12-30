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

        public Vector3 posizione;
        public Vector3 fronte = Vector3.forward;
        /// <summary>L'avversario agganciato, zero se non c'è.</summary>
        public int bersaglio;
        /// <summary>Istanti di ritardo di rete da compensare quando si difende.</summary>
        public int ritardo;

        /// <summary>Il centro dell'arena: i bordi si misurano da qui.</summary>
        public Vector3 centro;
        public Riepilogo r;

        // Memoria che serve solo al server.
        internal uint azioneRisolta;
        internal uint ultimaSpellASegno;
        internal uint staggerImmuneFino;
        internal int controlliDiFila;
        internal uint ultimoControllo;
        internal float scudoAssorbito, scudoQuotaRestituita, scudoRallentaInMischia;
        internal int colpiGelidi;
        internal readonly Dictionary<int, uint> toccataDa = new();

        public Combattente(int id, Sottoclasse sottoclasse, SetSpell set)
        {
            this.id = id;
            this.sottoclasse = sottoclasse;
            this.set = set;
            Ricomincia();
        }

        public Elemento Elemento => Schede.ElementoDi(sottoclasse);
        public float VitaMassima => Numeri.Vita;
        public bool Vivo => s.vita > 0f;
        public Vector3 Petto => posizione + Vector3.up;

        public void Ricomincia()
        {
            s = new StatoCombattente { vita = Numeri.Vita };
            a = Azioni.Iniziale(sottoclasse);
            r = default;
            azioneRisolta = ultimaSpellASegno = staggerImmuneFino = ultimoControllo = 0;
            controlliDiFila = colpiGelidi = 0;
            scudoAssorbito = scudoQuotaRestituita = scudoRallentaInMischia = 0f;
            toccataDa.Clear();
        }
    }
}
