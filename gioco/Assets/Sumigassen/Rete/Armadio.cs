using System.Collections.Generic;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>
    /// Gli abiti scelti, uno per ogni sottoclasse. Con un account stanno nel conto e si ritrovano su ogni PC, altrimenti restano qui.
    /// Finché nessuno sceglie vale l'aspetto di partenza.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Armadio
    {
        static readonly Dictionary<string, Abito> letti = new();

        static string Chiave(Sottoclasse s) => "sumi.abito." + s;

        public static Abito Di(Sottoclasse s)
        {
            Anagrafe.Profilo io = Anagrafe.Attuale != null ? Anagrafe.Attuale.Io : null;
            return Leggi(io == null ? PlayerPrefs.GetString(Chiave(s), "") : (int)s < io.abiti.Length ? io.abiti[(int)s] : "");
        }

        // La stessa scritta dà sempre lo stesso abito: si legge una volta sola, perché qui si passa a ogni fotogramma.
        static Abito Leggi(string testo)
        {
            if (string.IsNullOrEmpty(testo)) return default;
            if (letti.Count > 200) letti.Clear();
            if (!letti.TryGetValue(testo, out Abito a)) letti[testo] = a = Abito.Da(testo);
            return a;
        }

        public static void Metti(Sottoclasse s, Abito a)
        {
            a = a.Pulito();
            if (Anagrafe.Attuale != null && Anagrafe.Attuale.Io != null) { Anagrafe.Attuale.SalvaAbito(s, a); return; }
            if (a.Fatto) PlayerPrefs.SetString(Chiave(s), a.ToString());
            else PlayerPrefs.DeleteKey(Chiave(s));
            PlayerPrefs.Save();
        }

        /// <summary>I pezzi che si possono portare anche con altre persone.</summary>
        public static Possesso Mio => Anagrafe.Attuale != null && Anagrafe.Attuale.Io != null ? Anagrafe.Attuale.Io.Possiede() : Possesso.SenzaConto;
    }
}
