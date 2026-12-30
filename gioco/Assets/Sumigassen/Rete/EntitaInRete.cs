using System.Collections.Generic;
using Sumi.Regole;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>Un proiettile, una pozza o un'esplosione, uguale su tutti gli schermi. La crea e la toglie il server.</summary>
    [AutoStaticsCleanup]
    public partial class EntitaInRete : GhostBehaviour
    {
        GhostField<DatiEntita> dati;
        GhostField<int> incontro;

        static readonly List<EntitaInRete> tutte = new();
        public static IReadOnlyList<EntitaInRete> Tutte => tutte;

        public DatiEntita Dati => dati.Value;
        public int Incontro => incontro.Value;

        public void Imposta(DatiEntita d, int quale)
        {
            dati.Value = d;
            incontro.Value = quale;
        }

        public override void OnGhostSpawn() => tutte.Add(this);
        public override void OnGhostDespawn() => tutte.Remove(this);
        void OnDestroy() => tutte.Remove(this);
    }
}
