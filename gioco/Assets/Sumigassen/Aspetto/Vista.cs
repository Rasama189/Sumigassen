using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Chi si vede da questo PC. Le stesse regole valgono per la scena, la minimappa, l'aggancio e la mira.</summary>
    public static class Vista
    {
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
