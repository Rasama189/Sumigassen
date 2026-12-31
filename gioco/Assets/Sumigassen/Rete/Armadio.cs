using System.Collections.Generic;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>Gli abiti scelti su questo PC, uno per ogni sottoclasse. Finché nessuno sceglie vale l'aspetto di partenza.</summary>
    [NoAutoStaticsCleanup]
    public static class Armadio
    {
        static readonly Dictionary<Sottoclasse, Abito> letti = new();

        static string Chiave(Sottoclasse s) => "sumi.abito." + s;

        public static Abito Di(Sottoclasse s)
        {
            if (!letti.TryGetValue(s, out Abito a)) letti[s] = a = Abito.Da(PlayerPrefs.GetString(Chiave(s), ""));
            return a;
        }

        public static void Metti(Sottoclasse s, Abito a)
        {
            letti[s] = a = a.Pulito();
            if (a.Fatto) PlayerPrefs.SetString(Chiave(s), a.ToString());
            else PlayerPrefs.DeleteKey(Chiave(s));
            PlayerPrefs.Save();
        }
    }
}
