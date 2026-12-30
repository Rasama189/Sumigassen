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

        MeshCollider roccia;
        Mesh forma;
        bool spenta;

        public DatiEntita Dati => dati.Value;
        public bool Colata => dati.Value.genere == (int)GenereEntita.Colata;
        public Sagoma Sagoma => new(dati.Value, transform.position, transform.forward);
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
            if (forma != null) Destroy(forma);
            base.OnDestroy();
        }

        // ---------- la roccia ----------

        bool Solida(uint ora) => !spenta && dati.Value.calore.Roccia is var da && ora >= da && ora < dati.Value.fine;

        /// <summary>Solo sul server: il pezzo è crollato, e da questo istante non regge più nessuno.</summary>
        public void Spegni()
        {
            spenta = true;
            if (roccia != null) roccia.enabled = false;
        }

        /// <summary>
        /// Accende e spegne le rocce come devono essere in un certo istante. Chi prevede i propri passi ricalcola istanti già passati:
        /// anche lì la roccia deve esserci, o non esserci, come sul server.
        /// </summary>
        public static void Assesta(int incontro, uint ora)
        {
            foreach (EntitaInRete e in tutte)
            {
                if (!e.Colata || e.Incontro != incontro) continue;
                bool solida = e.Solida(ora);
                if (e.roccia == null)
                {
                    // La si prepara mentre è ancora crosta, così il momento in cui si indurisce non costa nulla.
                    if (!solida && ora + 60 < e.dati.Value.calore.Roccia) continue;
                    var g = new GameObject("Roccia") { layer = MondoUnity.StratoRoccia };
                    g.transform.SetPositionAndRotation(e.transform.position, Quaternion.identity);
                    g.transform.SetParent(e.transform, true);
                    e.roccia = g.AddComponent<MeshCollider>();
                    e.roccia.sharedMesh = e.forma = FormeColata.Solido(e.Sagoma);
                    e.roccia.enabled = solida;
                }
                else if (e.roccia.enabled != solida) e.roccia.enabled = solida;
            }
        }

        /// <summary>Porta in cima chi si trova dentro la roccia. Vero se lo ha spostato.</summary>
        public static bool Rialza(int incontro, uint ora, ref Vector3 p)
        {
            bool mosso = false;
            foreach (EntitaInRete e in tutte)
                if (e.Colata && e.Incontro == incontro && e.Solida(ora)) mosso |= e.Sagoma.Rialza(ref p);
            return mosso;
        }
    }
}
