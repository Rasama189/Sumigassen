using System;
using System.Collections;
using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Avviato con "-misura percorso.txt" il gioco apre un duello contro il computer, riempie l'arena di colate e scrive quanto durano i fotogrammi.
    /// Serve a controllare che con tante rocce si resti sopra i 60 al secondo. Senza quel comando non esiste.
    /// </summary>
    public sealed class Misura : MonoBehaviour
    {
        const int Pezzi = 40;
        const float Durata = 18f;
        string dove;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Avvia()
        {
            string[] righe = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(righe, "-misura");
            if (i < 0 || i + 1 >= righe.Length) return;
            var m = new GameObject("Misura").AddComponent<Misura>();
            m.dove = righe[i + 1];
            DontDestroyOnLoad(m.gameObject);
        }

        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(2f);
            AvvioSessione.Attuale.Ospita(Modo.Duello);
            while (PersonaggioInRete.Locale == null || IncontroInRete.Attuale == null) yield return null;
            AvvioSessione.Attuale.Ordina(Ordine.Computer);
            while (IncontroInRete.Attuale.Fase != Fase.Scelta) yield return null;
            PersonaggioInRete.Locale.ProntoPer = IncontroInRete.Attuale.Stato.scelta;
            while (IncontroInRete.Attuale.Fase != Fase.InCorso) yield return null;

            var tempi = new List<float>();
            Combattimento arena = IncontroInRete.Attuale.Giudice;
            Combattente chi = IncontroInRete.Attuale.Di(PersonaggioInRete.Locale);
            var forme = new[] { FormaMateria.Pozza, FormaMateria.Muro, FormaMateria.Blocco, FormaMateria.Pozza, FormaMateria.Passerella };
            int fatti = 0;
            for (float inizio = Time.unscaledTime, prossimo = 0f; Time.unscaledTime - inizio < Durata;)
            {
                float da = Time.unscaledTime - inizio;
                if (fatti < Pezzi && da >= prossimo)
                {
                    FormaMateria f = forme[fatti % forme.Length];
                    Vector3 p = IncontroInRete.Attuale.Centro + new Vector3(-11f + fatti % 8 * 3.1f, 3f, -10f + fatti / 8 * 4.5f);
                    arena.Cola(chi, 103, 7, f, p, Vector3.right, chi.Petto, f == FormaMateria.Blocco ? 1.3f : 2.6f, f == FormaMateria.Passerella ? 2.4f : 5f, 8f, f == FormaMateria.Pozza ? 0.4f : f == FormaMateria.Passerella ? 0.6f : 2f, f == FormaMateria.Passerella ? 14f : 0f, 0f, 0f);
                    fatti++;
                    prossimo = da + 0.3f;
                }
                tempi.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }
            tempi.Sort();
            float media = Durata * 1000f / tempi.Count;
            System.IO.File.WriteAllText(dove, FormattableString.Invariant($"{fatti} colate, {1000f / media:0} fotogrammi al secondo, mediana {tempi[tempi.Count / 2]:0.0} ms, peggiore 1% {tempi[(int)(tempi.Count * 0.99f)]:0.0} ms, schermo {Screen.width}x{Screen.height}, scheda {SystemInfo.graphicsDeviceName}"));
            Application.Quit();
        }
    }
}
