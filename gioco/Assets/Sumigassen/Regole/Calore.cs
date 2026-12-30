using System;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// Il calore di una colata: quanti secondi di raffreddamento ha già vissuto e a che ritmo li vive.
    /// Le reazioni cambiano solo il ritmo, quindi l'istante in cui diventa roccia si conosce sempre in anticipo:
    /// il server e ogni PC accendono la forma solida insieme.
    /// </summary>
    [Serializable]
    public struct Calore
    {
        public const float Intero = Raffredda.Liquida + Raffredda.Crosta;
        public const float RitmoAcqua = Intero / Raffredda.ConAcqua, RitmoAria = 3f;

        /// <summary>L'istante da cui conta il ritmo di adesso. All'inizio è quello in cui la colata tocca terra.</summary>
        public uint da;
        /// <summary>I secondi già vissuti in quell'istante.</summary>
        public float eta;
        public float ritmo;

        public static Calore Nuovo(uint tocca) => new() { da = tocca, ritmo = 1f };

        public readonly float Eta(uint ora) => ora <= da ? eta : eta + Tempo.Secondi(ora - da) * ritmo;

        /// <summary>L'istante in cui è tutta roccia.</summary>
        public readonly uint Roccia => da + (uint)Mathf.CeilToInt(Mathf.Max(0f, Intero - eta) / Mathf.Max(0.01f, ritmo) * Tempo.IstantiAlSecondo - 0.001f);

        /// <summary>Da zero, liquida, a uno, roccia.</summary>
        public readonly float Freddo(uint ora) => ora >= Roccia ? 1f : Mathf.Min(0.999f, Raffredda.Freddo(Eta(ora)));

        public readonly FaseMateria Fase(uint ora) => Raffredda.FaseDi(Freddo(ora));

        /// <summary>Da adesso si raffredda più in fretta. Restituisce falso se lo faceva già.</summary>
        public bool Affretta(uint ora, float nuovo)
        {
            if (nuovo <= ritmo + 0.001f || ora >= Roccia) return false;
            eta = Eta(ora);
            da = Math.Max(da, ora);
            ritmo = nuovo;
            return true;
        }

        /// <summary>Torna liquida.</summary>
        public void Riscalda(uint ora) => this = Nuovo(ora);
    }
}
