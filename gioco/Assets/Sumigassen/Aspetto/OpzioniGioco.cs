using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Le scelte del giocatore su cosa vedere. Restano salvate su questo PC.</summary>
    [NoAutoStaticsCleanup]
    public static class OpzioniGioco
    {
        public static bool VitaAvversario { get => Leggi("vita", true); set => Scrivi("vita", value); }
        public static bool RisorsaAvversario { get => Leggi("risorsa", true); set => Scrivi("risorsa", value); }
        public static bool Stagger { get => Leggi("stagger", true); set => Scrivi("stagger", value); }
        public static bool EffettiAvversario { get => Leggi("effetti", true); set => Scrivi("effetti", value); }
        public static bool Minimappa { get => Leggi("mappa", true); set => Scrivi("mappa", value); }
        public static bool NumeriDanno { get => Leggi("numeri", true); set => Scrivi("numeri", value); }
        public static bool NomiSpell { get => Leggi("nomi", true); set => Scrivi("nomi", value); }
        /// <summary>Le barre grandi dell'avversario in alto, oltre a quelle sopra la sua testa. Le proprie stanno sempre in basso.</summary>
        public static bool BarreFisse { get => Leggi("fisse", false); set => Scrivi("fisse", value); }
        public static float Volume { get => PlayerPrefs.GetFloat("sumi.volume", 0.8f); set => PlayerPrefs.SetFloat("sumi.volume", Mathf.Clamp01(value)); }
        public static bool RiduciLampi { get => Leggi("lampi", false); set => Scrivi("lampi", value); }
        /// <summary>Moltiplica la velocità con cui il mouse gira la telecamera.</summary>
        public static float Mouse { get => PlayerPrefs.GetFloat("sumi.mouse", 1f); set => PlayerPrefs.SetFloat("sumi.mouse", Mathf.Clamp(value, 0.3f, 2.5f)); }
        public static float Grandezza { get => PlayerPrefs.GetFloat("sumi.grandezza", 1f); set => PlayerPrefs.SetFloat("sumi.grandezza", Mathf.Clamp(value, 0.8f, 1.2f)); }

        /// <summary>L'ultima scelta fatta con una sottoclasse, anche a metà. La prima volta è il set iniziale.</summary>
        public static Scelta SceltaDi(Sottoclasse s) => PlayerPrefs.HasKey("sumi.scelta." + s)
            ? Scelta.Da((int)s, PlayerPrefs.GetInt("sumi.scelta." + s))
            : new Scelta(s, Schede.SetIniziale(s));

        public static Scelta UltimaScelta
        {
            get
            {
                var s = (Sottoclasse)PlayerPrefs.GetInt("sumi.sottoclasse", 0);
                return SceltaDi(Schede.Esiste(s) ? s : default);
            }
            set
            {
                PlayerPrefs.SetInt("sumi.sottoclasse", (int)value.sottoclasse);
                PlayerPrefs.SetInt("sumi.scelta." + value.sottoclasse, value.Codice);
            }
        }

        static bool Leggi(string nome, bool base_) => PlayerPrefs.GetInt("sumi." + nome, base_ ? 1 : 0) == 1;
        static void Scrivi(string nome, bool valore) => PlayerPrefs.SetInt("sumi." + nome, valore ? 1 : 0);
    }
}
