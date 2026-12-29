using Unity.Netcode;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Dà un colore diverso a ogni giocatore, uguale su tutti gli schermi.</summary>
    public class ColoreGiocatore : MonoBehaviour
    {
        [SerializeField] Renderer superficie;
        [SerializeField] Material[] colori;

        void Start()
        {
            int numero = GetComponentInParent<GhostObject>().OwnerNetworkId.Value;
            superficie.sharedMaterial = colori[Mathf.Max(0, numero - 1) % colori.Length];
        }
    }
}
