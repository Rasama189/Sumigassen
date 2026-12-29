using Sumi.Regole;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>Un proiettile, una pozza o un'esplosione, uguale su tutti gli schermi. La crea e la toglie il server.</summary>
    public partial class EntitaInRete : GhostBehaviour
    {
        GhostField<DatiEntita> dati;

        public DatiEntita Dati => dati.Value;
        public void Imposta(DatiEntita d) => dati.Value = d;
    }
}
