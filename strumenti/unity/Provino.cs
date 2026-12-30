using System.Collections;
using System.IO;
using System.Reflection;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Durante un duello ospitato dall'editor: lancia una spell e fotografa chi la lancia, di fronte, in più momenti.
// unity command script run --file ../strumenti/unity/Provino.cs --entry Provino.Fila --args '["percorso.png","Lava","7","0.4 0.9 1.4 1.9","0"]'
public static class Provino
{
    public static string Fila(string dove, string chi, string posto, string istanti, string fermaA)
    {
        PersonaggioInRete io = PersonaggioInRete.Locale;
        var s = (Sottoclasse)System.Enum.Parse(typeof(Sottoclasse), chi);
        if (io.Sottoclasse != s) io.Configura(new Scelta(s, Schede.SetIniziale(s)));
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        float[] t = System.Array.ConvertAll(istanti.Split(' '), x => float.Parse(x, inv));
        IncontroInRete.Attuale.StartCoroutine(Giro(io, dove, int.Parse(posto), t, float.Parse(fermaA, inv)));
        return Schede.Trova(io.Set[int.Parse(posto)])?.nome;
    }

    static readonly Key[] Tasti = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.R };

    static IEnumerator Giro(PersonaggioInRete io, string dove, int posto, float[] istanti, float fermaA)
    {
        // Ognuno al suo posto: chi lancia al centro, l'altro lontano e fuori dalla foto.
        Vector3 mezzo = IncontroInRete.Attuale.Centro;
        foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
        {
            p.transform.position = mezzo + (p == io ? new Vector3(0f, 0.1f, -4f) : new Vector3(0f, 0.1f, 4.5f));
            Physics.SyncTransforms();
        }
        yield return new WaitForSeconds(0.6f);
        Cambia(io, "azione", (ref StatoAzione a) => { a.risorsa = 100f; a.azione = 0; for (int i = 1; i <= 7; i++) a.ImpostaPronta(i, 0); });
        Cambia(io, "combattente", (ref StatoCombattente c) => { c.vita = Numeri.Vita; });
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Tasti[posto - 1]));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());

        const int L = 640, A = 480;
        int colonne = Mathf.Min(3, istanti.Length), righe = Mathf.CeilToInt(istanti.Length / (float)colonne);
        var c = new GameObject("Provino").AddComponent<Camera>();
        c.CopyFrom(Camera.main);
        c.fieldOfView = 42f;
        var r = new RenderTexture(L, A, 24) { antiAliasing = 4 };
        c.targetTexture = r;
        c.enabled = false;
        var foto = new Texture2D(L * colonne, A * righe, TextureFormat.RGB24, false);
        float inizio = Time.time;
        bool fermato = fermaA <= 0f;
        for (int i = 0; i < istanti.Length; i++)
        {
            while (Time.time - inizio < istanti[i])
            {
                if (!fermato && Time.time - inizio >= fermaA) { fermato = true; Cambia(io, "combattente", (ref StatoCombattente x) => { x.stati[Stato.Silenziato] = Netcode.Tick.TickIndexForValidTick + 90; }); }
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            Transform t = io.transform;
            c.transform.position = t.position + t.forward * 4.3f + t.right * 1.9f + Vector3.up * 2.1f;
            c.transform.LookAt(t.position + Vector3.up * 1.15f);
            c.Render();
            RenderTexture.active = r;
            foto.ReadPixels(new Rect(0, 0, L, A), i % colonne * L, (righe - 1 - i / colonne) * A);
            RenderTexture.active = null;
        }
        File.WriteAllBytes(dove, foto.EncodeToPNG());
        Object.Destroy(c.gameObject);
    }

    delegate void Mano<T>(ref T v);

    static void Cambia<T>(PersonaggioInRete p, string campo, Mano<T> come) where T : unmanaged
    {
        FieldInfo f = typeof(PersonaggioInRete).GetField(campo, BindingFlags.NonPublic | BindingFlags.Instance);
        var g = (GhostField<T>)f.GetValue(p);
        T v = g.Value;
        come(ref v);
        g.Value = v;
        f.SetValue(p, g);
    }
}
