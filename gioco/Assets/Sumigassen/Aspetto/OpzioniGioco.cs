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
        public static bool RiduciLampi { get => Leggi("lampi", false); set => Scrivi("lampi", value); }
        public static float Grandezza { get => PlayerPrefs.GetFloat("sumi.grandezza", 1f); set => PlayerPrefs.SetFloat("sumi.grandezza", Mathf.Clamp(value, 0.8f, 1.2f)); }

        static bool Leggi(string nome, bool base_) => PlayerPrefs.GetInt("sumi." + nome, base_ ? 1 : 0) == 1;
        static void Scrivi(string nome, bool valore) => PlayerPrefs.SetInt("sumi." + nome, valore ? 1 : 0);
    }
}
