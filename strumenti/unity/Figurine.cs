using System;
using System.IO;
using Sumi.Aspetto;
using Sumi.Regole;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Fotografa ogni pezzo del guardaroba e ne fa le figurine per il menu: una tavola per tipo, sei per riga.
// Va rifatto quando cambiano i pezzi. unity command script run --file ../strumenti/unity/Figurine.cs --entry Figurine.Tutte
public static class Figurine
{
    const int Lato = 176, PerRiga = 6;
    const string Dove = "Assets/Sumigassen/Modelli/Resources/Guardaroba/";

    static readonly (Capo capo, float quota, float mezza, float gira, float alto)[] Tipi =
    {
        (Capo.Corporatura, 0.9f, 1.02f, 200f, 0f), (Capo.Espressione, 1.645f, 0.135f, 190f, 0f), (Capo.Capelli, 1.60f, 0.33f, 205f, 0f), (Capo.Segno, 1.64f, 0.135f, 165f, 0f), (Capo.Cappello, 1.72f, 0.28f, 205f, 0f), (Capo.Armatura, 1.06f, 0.52f, 200f, 0f),
        (Capo.Spalle, 1.38f, 0.32f, 200f, 0f), (Capo.Guanti, 0.95f, 0.21f, 235f, 0.24f), (Capo.Gambali, 0.58f, 0.52f, 200f, 0f), (Capo.Stivali, 0.20f, 0.29f, 215f, 0f), (Capo.Mantello, 1.12f, 0.75f, 25f, 0f), (Capo.Arma, 0f, 0f, 0f, 0f)
    };

    // Un'arma lunga si vede tutta di traverso; ciò che si porta sulle mani si guarda da vicino.
    static void Armi(Camera c, Transform g, Figura f, Sottoclasse chi, Transform padre)
    {
        bool lunga = Stili.Di(chi).mosse != Mosse.Pugni;
        new Posa { punta = new Vector2(-48, -62), spallaS = new Vector3(-50, 20, 0), gomitoS = new Vector3(-75, 0, 0), spallaD = new Vector3(-38, 0, 14), gomitoD = new Vector3(-70, 0, 0) }.Applica(f);
        g.localRotation = Quaternion.Euler(0, 205, 0);
        Vector3 dove = lunga ? new Vector3(0.12f, 1.36f, 0) : new Vector3(0, 1.18f, 0);
        c.orthographicSize = lunga ? 0.86f : 0.44f;
        c.transform.position = padre.position + dove + new Vector3(0, 0.15f, -5);
        c.transform.LookAt(padre.position + dove);
    }

    public static string Tutte()
    {
        AssetDatabase.Refresh();
        Sarto.Dimentica();
        var inchiostro = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Sumigassen/Shader/Inchiostro.shader");
        var padre = new GameObject("Figurine") { hideFlags = HideFlags.DontSave }.transform;
        padre.position = new Vector3(0, 700, 0);
        var c = new GameObject("Camera") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>();
        c.orthographic = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.clear; c.allowHDR = false; c.nearClipPlane = 0.1f; c.farClipPlane = 12f;
        var t = new RenderTexture(Lato, Lato, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        c.targetTexture = t;
        string fatte = "";
        try
        {
            foreach (var (capo, quota, mezza, gira, alto) in Tipi)
            {
                // Le armi: tre per sottoclasse, una dopo l'altra.
                bool armi = capo == Capo.Arma;
                int quanti = armi ? Guardaroba.AspettiArma * Artista.Quante : Guardaroba.Quanti(capo), righe = Mathf.CeilToInt(quanti / (float)PerRiga);
                var tavola = new Texture2D(PerRiga * Lato, righe * Lato, TextureFormat.RGBA32, false);
                tavola.SetPixels32(new Color32[tavola.width * tavola.height]);
                for (int i = 0; i < quanti; i++)
                {
                    Abito a = new Abito().Con(Capo.Corporatura, 1).Con(Capo.Pelle, 1).Con(Capo.Capelli, capo is Capo.Cappello or Capo.Segno or Capo.Espressione ? 2 : 0).Con(Capo.TintaCapelli, 9).Con(Capo.Iride, 1).Con(capo, armi ? i % Guardaroba.AspettiArma : i);
                    var chi = armi ? (Sottoclasse)(i / Guardaroba.AspettiArma) : Sottoclasse.Lava;
                    foreach (Capo v in Guardaroba.Vestiti) a = a.Con(Guardaroba.TintaDi(v), 1);
                    var g = new GameObject("Uno").transform;
                    g.SetParent(padre, false);
                    var f = new Figura(g, inchiostro, chi, 0, a, new[] { capo, Capo.Capelli });
                    f.Contorna(Tavolozza.China, armi ? 0.013f : mezza * 0.018f);
                    new Posa { spallaS = new Vector3(0, 0, -9), spallaD = new Vector3(0, 0, 9), gomitoS = new Vector3(-10, 0, 0), gomitoD = new Vector3(-10, 0, 0) }.Applica(f);
                    if (armi) { Armi(c, g, f, chi, padre); goto scatta; }
                    g.localRotation = Quaternion.Euler(0, gira, 0);
                    c.orthographicSize = mezza;
                    Vector3 lato = alto > 0 ? g.localRotation * new Vector3(alto, 0, 0) : Vector3.zero;
                    c.transform.position = padre.position + new Vector3(lato.x, quota + mezza * 0.25f, -5);
                    c.transform.LookAt(padre.position + new Vector3(lato.x, quota, 0));
                    scatta:
                    c.Render();
                    RenderTexture.active = t;
                    tavola.ReadPixels(new Rect(0, 0, Lato, Lato), i % PerRiga * Lato, (righe - 1 - i / PerRiga) * Lato);
                    RenderTexture.active = null;
                    Object.DestroyImmediate(g.gameObject);
                }
                tavola.Apply();
                string file = Dove + "figurine_" + capo + ".png";
                File.WriteAllBytes(file, tavola.EncodeToPNG());
                Object.DestroyImmediate(tavola);
                AssetDatabase.ImportAsset(file);
                var m = (TextureImporter)AssetImporter.GetAtPath(file);
                m.alphaIsTransparency = true; m.mipmapEnabled = true; m.wrapMode = TextureWrapMode.Clamp; m.npotScale = TextureImporterNPOTScale.None; m.maxTextureSize = 2048; m.textureCompression = TextureImporterCompression.CompressedHQ;
                m.SaveAndReimport();
                fatte += $"{capo} {quanti}, ";
            }
        }
        finally { Object.DestroyImmediate(padre.gameObject); Object.DestroyImmediate(c.gameObject); Object.DestroyImmediate(t); }
        return fatte;
    }
}
