using System;
using System.Diagnostics;
using System.Text;
using Sumi.Aspetto;
using Sumi.Regole;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Cuce ogni pezzo su ogni corporatura e cento personaggi a caso: nomi e file devono combaciare, e niente deve rompersi.
// unity command script run --file ../strumenti/unity/ControllaGuardaroba.cs --entry ControllaGuardaroba.Tutto
public static class ControllaGuardaroba
{
    static string Guaio(Mesh m)
    {
        foreach (Vector3 v in m.vertices) if (!(v.sqrMagnitude < 16f)) return "punto lontano " + v;
        foreach (Vector3 n in m.normals) if (Mathf.Abs(n.sqrMagnitude - 1f) > 0.02f) return "normale sbagliata " + n;
        foreach (BoneWeight w in m.boneWeights) if (Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1f) > 0.02f) return "pesi che non fanno uno";
        return m.triangles.Length < 3000 ? "quasi vuoto" : null;
    }

    public static string Tutto()
    {
        AssetDatabase.Refresh();
        Sarto.Dimentica();
        var r = new StringBuilder();
        Stile stile = Stili.Di(Sottoclasse.Lava);
        int cuciti = 0;
        foreach (Capo c in Enum.GetValues(typeof(Capo)))
        {
            if (c is Capo.Corporatura or Capo.Pelle or Capo.Iride || Guardaroba.ETinta(c)) continue;
            int nomi = c == Capo.Arma ? 36 : Guardaroba.Quanti(c) - (Guardaroba.SiToglie(c) ? 1 : 0);
            if (Sarto.NelFile(c) != nomi) r.Append($"{c}: {nomi} nomi ma {Sarto.NelFile(c)} pezzi. ");
            for (int i = 0; i < Guardaroba.Quanti(c); i++)
                for (int corpo = 0; corpo < 6; corpo++)
                {
                    // Le armi cambiano con la sottoclasse, e i segni e il viso si provano anche sul legno.
                    for (int s = 0; s < (c == Capo.Arma && i > 0 ? Artista.Quante : 1); s++)
                        foreach (bool legno in new[] { false, true })
                        {
                            if (legno && (corpo != 1 || c is not (Capo.Espressione or Capo.Segno))) continue;
                            Mesh m = Sarto.Cuci(new Abito().Con(Capo.Corporatura, corpo).Con(c, i), stile, s, diLegno: legno).forma;
                            if (Guaio(m) is { } g) r.Append($"{(c == Capo.Arma ? Guardaroba.NomeArma(s, i) : Guardaroba.Nome(c, i))} su {Guardaroba.Nome(Capo.Corporatura, corpo)}: {g}. ");
                            Object.DestroyImmediate(m);
                            cuciti++;
                        }
                }
        }
        var caso = new System.Random(1);
        long triangoli = 0;
        int massimo = 0;
        var orologio = Stopwatch.StartNew();
        for (int i = 0; i < 100; i++)
        {
            Mesh m = Sarto.Cuci(Guardaroba.ACaso(caso), stile, i % Artista.Quante).forma;
            int t = (int)m.GetIndexCount(0) / 3;
            triangoli += t;
            massimo = Mathf.Max(massimo, t);
            Object.DestroyImmediate(m);
        }
        return $"{(r.Length == 0 ? "tutto a posto" : r.ToString())} | {cuciti} pezzi cuciti, un personaggio intero in {orologio.ElapsedMilliseconds / 100f:0.0} ms, triangoli in media {triangoli / 100}, al massimo {massimo}";
    }
}
