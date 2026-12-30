using System.IO;
using Sumi.Aspetto;
using Sumi.Regole;
using UnityEditor;
using UnityEngine;

// Una fila di fotografie della stessa colata a istanti diversi. Funziona fuori dal Play.
// unity command script run --file ../strumenti/unity/FotoLava.cs --entry FotoLava.Fila --args '["percorso.png","-0.2 0.2 0.4","99","10"]'
public static class FotoLava
{
    public static string Fila(string dove, string istanti, string acqua, string distanza)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        float[] tempi = System.Array.ConvertAll(istanti.Split(' '), s => float.Parse(s, inv));
        float d = float.Parse(distanza, inv), w = float.Parse(acqua, inv);
        var materia = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Sumigassen/Shader/Materia.shader");
        var inchiostro = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Sumigassen/Shader/Inchiostro.shader");
        var padre = new GameObject("FotoLava") { hideFlags = HideFlags.DontSave };
        Vector3 qui = new(0, 500, 0);
        var suolo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        suolo.transform.SetParent(padre.transform);
        suolo.transform.position = qui + new Vector3(0, -0.25f, d / 2f);
        suolo.transform.localScale = new Vector3(30, 0.5f, 40);
        suolo.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Sumigassen/Materiali/Carta.mat");
        var chi = new GameObject("Chi").transform;
        chi.SetParent(padre.transform);
        chi.position = qui;
        var f = new Figura(chi, inchiostro, Sottoclasse.Lava);
        f.Contorna(Tavolozza.China, 0.014f);

        var c = new GameObject("Camera") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.87f, 0.92f, 0.95f);
        c.fieldOfView = 46f;
        c.transform.position = qui + new Vector3(-d * 0.8f - 2.5f, 3.8f, d * 0.42f);
        c.transform.LookAt(qui + new Vector3(0, 0.7f, d * 0.52f));
        const int L = 800, A = 500;
        int colonne = 2, righe = Mathf.CeilToInt(tempi.Length / 2f);
        var t = new RenderTexture(L, A, 24) { antiAliasing = 4 };
        c.targetTexture = t;
        var foto = new Texture2D(L * colonne, A * righe, TextureFormat.RGB24, false);
        var orologio = new System.Diagnostics.Stopwatch();
        string detto = "";
        var colata = new Colata(materia, new Getto(qui + new Vector3(0.2f, 1.35f, 0.8f), qui + new Vector3(0, 0, d)), 0.72f, 0.37f);
        for (int i = 0; i < tempi.Length; i++)
        {
            (Posa carica, Posa colpo) = Posa.DiSpell(Posa.Gesto.Lancia);
            Posa.Tra(carica, colpo, Mathf.Clamp01(tempi[i] / 0.06f)).Applica(f);
            orologio.Restart();
            colata.Aggiorna(tempi[i], w);
            detto += $"{tempi[i]:0.00}s {orologio.Elapsed.TotalMilliseconds:0.0}ms {colata.Vertici}v; ";
            c.Render();
            RenderTexture.active = t;
            foto.ReadPixels(new Rect(0, 0, L, A), i % 2 * L, (righe - 1 - i / 2) * A);
        }
        RenderTexture.active = null;
        File.WriteAllBytes(dove, foto.EncodeToPNG());
        colata.Distruggi();
        Object.DestroyImmediate(c.gameObject);
        Object.DestroyImmediate(padre);
        return detto;
    }
}
