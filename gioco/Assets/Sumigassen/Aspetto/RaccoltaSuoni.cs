using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>L'elenco dei suoni del gioco, ognuno con il nome dell'evento a cui serve. Lo riempie strumenti/unity/MescolaSuoni.cs.</summary>
    public sealed class RaccoltaSuoni : ScriptableObject
    {
        public AudioClip[] suoni;
    }
}
