using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Chi si vede da questo PC. Le stesse regole valgono per la scena, la minimappa, l'aggancio e la mira.</summary>
    [NoAutoStaticsCleanup]
    public static class Vista
    {
        /// <summary>Chi guarda da spettatore segue uno dei combattenti ancora in piedi, uno alla volta.</summary>
        public static int Seguito { get; set; }

        static readonly List<PersonaggioInRete> chi = new();

        /// <summary>Il personaggio al centro dello schermo: il proprio, oppure quello che si sta guardando.</summary>
        public static PersonaggioInRete Protagonista
        {
            get
            {
                if (IncontroInRete.Osservato == 0)
                {
                    PersonaggioInRete io = PersonaggioInRete.Locale;
                    // In squadra chi è fuori segue un compagno ancora in piedi, fino alla fine.
                    if (io == null || io.Squadra == 0 || io.Combattente.vita > 0f || IncontroInRete.Attuale?.Fase != Fase.InCorso) return io;
                    foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (io.Con(p) && p.Combattente.vita > 0f) return p;
                    return io;
                }
                PersonaggioInRete primo = null;
                chi.Clear();
                foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
                {
                    if (p.Incontro != IncontroInRete.Osservato) continue;
                    primo ??= p;
                    if (p.Combattente.vita > 0f) chi.Add(p);
                }
                return chi.Count > 0 ? chi[(Seguito % chi.Count + chi.Count) % chi.Count] : primo;
            }
        }

        /// <summary>Falso se è invisibile, nel fumo, troppo lontano nel buio, o se chi gioca è accecato.</summary>
        public static bool SiVede(PersonaggioInRete chi)
        {
            PersonaggioInRete io = PersonaggioInRete.Locale;
            // Chi guarda da spettatore vede tutto, e ognuno vede sempre se stesso.
            if (io == null || io == chi || !io.Contro(chi) || io.Combattente.vita <= 0f) return true;
            uint ora = AnimaFigura.OraDi(io);
            StatoCombattente mio = io.Combattente, suo = chi.Combattente;
            if (suo.Ha(Stato.Invisibile, ora) || suo.Ha(Stato.NelFumo, ora) || mio.Ha(Stato.NelFumo, ora) || mio.Ha(Stato.Accecato, ora)) return false;
            return !mio.Ha(Stato.NelBuio, ora) || Distanza(io, chi) < Numeri.VistaNelBuio;
        }

        static float Distanza(PersonaggioInRete a, PersonaggioInRete b)
        {
            Vector3 d = a.transform.position - b.transform.position;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
