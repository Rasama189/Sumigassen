using System.IO;
using Sumi.Aspetto;
using Sumi.Regole;
using UnityEditor;
using UnityEngine;

// Mette in fila le 18 sottoclassi e ne scatta una foto. Funziona fuori dal Play.
// unity command script run --file ../strumenti/unity/Vetrina.cs --entry Vetrina.Foto --args '["percorso.png"]'
public static class Vetrina
{
    public static string Foto(string dove)
    {
        var inchiostro = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Sumigassen/Shader/Inchiostro.shader");
        var padre = new GameObject("Vetrina") { hideFlags = HideFlags.DontSave };
        padre.transform.position = new Vector3(0, 500, 0);
        var tutte = (Sottoclasse[])System.Enum.GetValues(typeof(Sottoclasse));
        for (int i = 0; i < tutte.Length; i++)
        {
            var g = new GameObject(tutte[i].ToString()).transform;
            g.SetParent(padre.transform, false);
            g.localPosition = new Vector3((i % 6 - 2.5f) * 1.7f, (2 - i / 6) * 2.5f, 0);
            g.localRotation = Quaternion.Euler(0, 180, 0);
            var f = new Figura(g, inchiostro, tutte[i]);
            f.Contorna(Tavolozza.China, 0.014f);
            Mosse m = Stili.Di(tutte[i]).mosse;
            Posa p = i % 2 == 0 ? Posa.Guardia(0.3f, m != Mosse.Pugni) : Posa.AttaccoBase(i % 3, m).colpo;
            p.Applica(f);
        }
        var c = new GameObject("Camera") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>();
        c.transform.position = new Vector3(0, 503.4f, -13f);
        c.orthographic = true;
        c.orthographicSize = 3.9f;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Tavolozza.Carta;
        var t = new RenderTexture(1800, 1300, 24) { antiAliasing = 4 };
        c.targetTexture = t;
        c.Render();
        RenderTexture.active = t;
        var foto = new Texture2D(t.width, t.height, TextureFormat.RGB24, false);
        foto.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
        File.WriteAllBytes(dove, foto.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(c.gameObject);
        Object.DestroyImmediate(padre);
        return dove;
    }
}
