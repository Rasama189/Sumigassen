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
    // Con "lato" si vede tutto il campo di fianco, con "alto" dall'alto, con "volto" chi lancia da vicino.
    static string vista = "volto";

    // Lancia una spell qualunque della sottoclasse, per numero da 1 a 12, vista di fianco.
    public static string Campo(string dove, string chi, string numero, string istanti, string come)
    {
        var s = (Sottoclasse)System.Enum.Parse(typeof(Sottoclasse), chi);
        Spell x = Schede.Di(s)[int.Parse(numero) - 1];
        int posto = x.Ultimate ? 7 : 1;
        SetSpell set = Schede.SetIniziale(s);
        // Il doppione va tolto: un set con due spell uguali verrebbe rifiutato.
        for (int i = 1; i <= 7; i++) if (set[i] == x.id && i != posto) set = set.Con(i, set[posto]);
        PersonaggioInRete.Locale.Configura(new Scelta(s, set.Con(posto, x.id)));
        vista = come;
        string r = Fila(dove, chi, posto.ToString(), istanti, "0");
        return r;
    }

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

    // Tante spell in una foto sola: per ognuna un attimo prima del colpo, il colpo e un attimo dopo. Elenco: "Fango:4 Fango:8 Vuoto:1"
    public static string Giostra(string dove, string elenco)
    {
        IncontroInRete.Attuale.StartCoroutine(GiroDiGiostra(dove, elenco.Split(' ')));
        return elenco;
    }

    static IEnumerator GiroDiGiostra(string dove, string[] voci)
    {
        const int L = 400, A = 240, Per = 3;
        PersonaggioInRete io = PersonaggioInRete.Locale;
        Vector3 mezzo = IncontroInRete.Attuale.Centro;
        var c = new GameObject("Provino").AddComponent<Camera>();
        c.CopyFrom(Camera.main);
        c.fieldOfView = 44f;
        var r = new RenderTexture(L, A, 24) { antiAliasing = 4 };
        c.targetTexture = r;
        c.enabled = false;
        c.transform.position = mezzo + new Vector3(8.5f, 3.4f, 0f);
        c.transform.LookAt(mezzo + Vector3.up * 0.8f);
        int colonne = 2, righe = Mathf.CeilToInt(voci.Length / (float)colonne);
        var foto = new Texture2D(L * Per * colonne, A * righe, TextureFormat.RGB24, false);
        for (int v = 0; v < voci.Length; v++)
        {
            var s = (Sottoclasse)System.Enum.Parse(typeof(Sottoclasse), voci[v].Split(':')[0]);
            Spell x = Schede.Di(s)[int.Parse(voci[v].Split(':')[1]) - 1];
            int posto = x.Ultimate ? 7 : 1;
            SetSpell set = Schede.SetIniziale(s);
            for (int i = 1; i <= 7; i++) if (set[i] == x.id && i != posto) set = set.Con(i, set[posto]);
            io.Configura(new Scelta(s, set.Con(posto, x.id)));
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                // Lo sposta l'arbitro: una posizione scritta da qui verrebbe corretta dalla rete.
                IncontroInRete.Attuale.Di(p).teletrasporto = mezzo + new Vector3(0f, 0.1f, p == io ? -3.6f : x.portata is > 0f and < 4f ? -1.6f : 3.4f);
                p.transform.rotation = Quaternion.Euler(0f, p == io ? 0f : 180f, 0f);
                Cambia(p, "combattente", (ref StatoCombattente w) => { w = new StatoCombattente { vita = Numeri.Vita }; });
            }
            Physics.SyncTransforms();
            IncontroInRete.Attuale.Giudice.Sgombra();
            Cambia(io, "azione", (ref StatoAzione a) => { a = default; a.risorsa = 100f; });
            io.AngoloVista = io.AngoloAttacco = 0f;
            yield return new WaitForSeconds(0.35f);
            uint prima = io.Azione.inizio;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Tasti[posto - 1]));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            float scade = Time.time + 1f;
            while (io.Azione.inizio == prima && Time.time < scade) yield return null;
            foreach (int d in new[] { -5, 1, 12 })
            {
                while (Netcode.Tick.TickIndexForValidTick < io.Azione.impatto + d && Time.time < scade + 4f) yield return null;
                yield return new WaitForEndOfFrame();
                c.Render();
                RenderTexture.active = r;
                foto.ReadPixels(new Rect(0, 0, L, A), v % colonne * L * Per + (d < 0 ? 0 : d < 5 ? 1 : 2) * L, (righe - 1 - v / colonne) * A);
                RenderTexture.active = null;
            }
            yield return new WaitForSeconds(0.25f);
        }
        File.WriteAllBytes(dove, foto.EncodeToPNG());
        Object.Destroy(c.gameObject);
    }

    // Tante combo in una foto, tre attimi ciascuna, in una partita a squadre con tutti fermi. Elenco: "Lava+Ghiaccio Warlock+ProfonditaMarine"
    public static string Combo(string dove, string elenco)
    {
        IncontroInRete.Attuale.StartCoroutine(GiroDiCombo(dove, elenco.Split(' ')));
        return elenco;
    }

    static IEnumerator GiroDiCombo(string dove, string[] voci)
    {
        const int L = 400, A = 260, Per = 3;
        IncontroInRete incontro = IncontroInRete.Attuale;
        Vector3 mezzo = incontro.Centro;
        PersonaggioInRete io = PersonaggioInRete.Locale, amico = null, altro = null;
        foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (io.Con(p)) amico ??= p; else if (io.Contro(p)) altro ??= p;
        var c = new GameObject("Provino").AddComponent<Camera>();
        c.CopyFrom(Camera.main);
        c.fieldOfView = 50f;
        var r = new RenderTexture(L, A, 24) { antiAliasing = 4 };
        c.targetTexture = r;
        c.enabled = false;
        c.transform.position = mezzo + new Vector3(8.5f, 4.2f, -3f);
        c.transform.LookAt(mezzo + Vector3.up * 1.5f);
        int colonne = 2, righe = Mathf.CeilToInt(voci.Length / (float)colonne);
        var foto = new Texture2D(L * Per * colonne, A * righe, TextureFormat.RGB24, false);
        MethodInfo scatta = typeof(Combattimento).GetMethod("Scatta", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int v = 0; v < voci.Length; v++)
        {
            string[] due = voci[v].Split('+');
            int k = 0;
            foreach (PersonaggioInRete p in new[] { io, amico })
            {
                var s = (Sottoclasse)System.Enum.Parse(typeof(Sottoclasse), due[k++]);
                p.Configura(new Scelta(s, Schede.SetIniziale(s)));
                incontro.Di(p).sottoclasse = s;
            }
            incontro.Giudice.Sgombra();
            incontro.Di(io).teletrasporto = mezzo + new Vector3(-1.4f, 0.1f, -5f);
            incontro.Di(amico).teletrasporto = mezzo + new Vector3(1.4f, 0.1f, -5f);
            incontro.Di(altro).teletrasporto = mezzo;
            foreach (PersonaggioInRete p in new[] { io, amico, altro }) Cambia(p, "combattente", (ref StatoCombattente w) => { w = new StatoCombattente { vita = Numeri.Vita }; });
            yield return new WaitForSeconds(0.4f);
            float inizio = Time.time;
            scatta.Invoke(incontro.Giudice, new object[] { incontro.Di(io), incontro.Di(amico), incontro.Di(altro), true });
            float[] attimi = { 0.2f, 0.5f, 0.9f };
            for (int i = 0; i < Per; i++)
            {
                while (Time.time - inizio < attimi[i]) yield return null;
                yield return new WaitForEndOfFrame();
                c.Render();
                RenderTexture.active = r;
                foto.ReadPixels(new Rect(0, 0, L, A), v % colonne * L * Per + i * L, (righe - 1 - v / colonne) * A);
                RenderTexture.active = null;
            }
            yield return new WaitForSeconds(0.6f);
        }
        File.WriteAllBytes(dove, foto.EncodeToPNG());
        Object.Destroy(c.gameObject);
    }

    static readonly Key[] Tasti = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.R };

    static IEnumerator Giro(PersonaggioInRete io, string dove, int posto, float[] istanti, float fermaA)
    {
        // Ognuno al suo posto: chi lancia al centro, l'altro lontano e fuori dalla foto.
        Vector3 mezzo = IncontroInRete.Attuale.Centro;
        foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
        {
            IncontroInRete.Attuale.Di(p).teletrasporto = mezzo + (p == io ? new Vector3(0f, 0.1f, -4f) : new Vector3(0f, 0.1f, 4.5f));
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
        c.fieldOfView = vista == "volto" ? 42f : 56f;
        var r = new RenderTexture(L, A, 24) { antiAliasing = 4 };
        c.targetTexture = r;
        c.enabled = false;
        var foto = new Texture2D(L * colonne, A * righe, TextureFormat.RGB24, false);
        float inizio = Time.time;
        bool fermato = fermaA <= 0f;
        string come = vista;
        vista = "volto";
        for (int i = 0; i < istanti.Length; i++)
        {
            while (Time.time - inizio < istanti[i])
            {
                if (!fermato && Time.time - inizio >= fermaA) { fermato = true; Cambia(io, "combattente", (ref StatoCombattente x) => { x.stati[Stato.Silenziato] = Netcode.Tick.TickIndexForValidTick + 90; }); }
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            Transform t = io.transform;
            if (come == "volto")
            {
                c.transform.position = t.position + t.forward * 4.3f + t.right * 1.9f + Vector3.up * 2.1f;
                c.transform.LookAt(t.position + Vector3.up * 1.15f);
            }
            else
            {
                c.transform.position = mezzo + (come == "alto" ? new Vector3(5f, 13f, -5f) : new Vector3(12.5f, 5.2f, -0.5f));
                c.transform.LookAt(mezzo + Vector3.up * (come == "alto" ? 0f : 0.9f));
            }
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
