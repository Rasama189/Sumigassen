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

        // Un muro solido deve fermare le persone sul server e su ogni PC, altrimenti la previsione dei movimenti sbaglierebbe.
        void Start()
        {
            DatiEntita d = dati.Value;
            if (!d.solido) return;
            var b = gameObject.AddComponent<BoxCollider>();
            b.size = new Vector3(d.larghezza, d.altezza, 0.9f);
            b.center = Vector3.up * d.altezza / 2f;
        }
        public override void OnGhostDespawn() => tutte.Remove(this);
        public override void OnDestroy()
        {
            tutte.Remove(this);
            base.OnDestroy();
        }
    }
}
