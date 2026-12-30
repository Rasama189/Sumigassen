using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Fa sentire gli eventi del duello nel punto in cui accadono. Chi chiede un suono che non c'è non ottiene nulla, senza errori.</summary>
    [AutoStaticsCleanup]
    public partial class Suoni : MonoBehaviour
    {
        const int Voci = 24;
        /// <summary>Lo stesso suono ripetuto in meno di tanto diventerebbe solo più forte.</summary>
        const float Distanza = 0.045f;

        [SerializeField] RaccoltaSuoni raccolta;

        static Suoni attuale;
        readonly Dictionary<string, AudioClip> perNome = new();
        readonly Dictionary<string, float> ultimo = new();
        readonly List<AudioSource> voci = new();
        int prossima;

        void Awake()
        {
            attuale = this;
            if (raccolta != null) foreach (AudioClip c in raccolta.suoni) if (c != null) perNome[c.name] = c;
            for (int i = 0; i < Voci; i++) voci.Add(Nuova(transform, "Voce"));
        }

        static AudioSource Nuova(Transform padre, string nome)
        {
            var g = new GameObject(nome);
            g.transform.SetParent(padre, false);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            // Quasi tutto dal punto giusto, ma mai del tutto muto da un lato.
            s.spatialBlend = 0.8f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 5f;
            s.maxDistance = 48f;
            s.dopplerLevel = 0f;
            return s;
        }

        /// <summary>Quanti suoni sono partiti finora: serve alle prove.</summary>
        public static int Partiti { get; private set; }

        public static void Fai(string nome, Vector3 dove, float volume = 1f, float tono = 1f)
        {
            if (attuale == null || OpzioniGioco.Volume <= 0f || !attuale.perNome.TryGetValue(nome, out AudioClip clip)) return;
            if (attuale.ultimo.TryGetValue(nome, out float quando) && Time.unscaledTime - quando < Distanza) return;
            attuale.ultimo[nome] = Time.unscaledTime;
            AudioSource s = attuale.voci[attuale.prossima = (attuale.prossima + 1) % Voci];
            s.Stop();
            s.transform.position = dove;
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * OpzioniGioco.Volume;
            s.pitch = tono;
            s.Play();
            Partiti++;
        }

        /// <summary>Un suono che dura finché serve, attaccato a qualcuno. Nasce muto: lo comanda <see cref="Regola"/>.</summary>
        public static AudioSource Continuo(Transform padre, string nome)
        {
            if (attuale == null || !attuale.perNome.TryGetValue(nome, out AudioClip clip)) return null;
            AudioSource s = Nuova(padre, "Carica");
            s.transform.localPosition = Vector3.up * 1.2f;
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            return s;
        }

        public static void Regola(AudioSource s, float volume, float tono)
        {
            if (s == null) return;
            // Entra di colpo ma esce in un attimo, altrimenti si sente uno schiocco.
            s.volume = Mathf.MoveTowards(s.volume, volume * OpzioniGioco.Volume, Time.unscaledDeltaTime * 7f);
            s.pitch = tono;
            if (s.volume > 0.001f && !s.isPlaying) { s.time = Random.value * s.clip.length * 0.9f; s.Play(); }
            else if (s.volume <= 0.001f && s.isPlaying) s.Stop();
        }
    }
}
