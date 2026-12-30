using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Sassi che cadono quando la roccia crolla e nubi che salgono: roba che dura poco e che nessuno può toccare.</summary>
    [AutoStaticsCleanup]
    public partial class Macerie : MonoBehaviour
    {
        const int Massimo = 160;

        sealed class Volante { public Transform corpo; public Vector3 da, verso, giro; public float nato, dura, grande, terra; public bool sasso; }

        static Macerie attuale;
        readonly List<Volante> volanti = new();
        readonly Dictionary<Color, Material> tinte = new();

        static Macerie Attuale => attuale != null ? attuale : attuale = new GameObject("Macerie").AddComponent<Macerie>();

        void OnDestroy() { foreach (Material m in tinte.Values) Destroy(m); }

        Material Tinta(Shader inchiostro, Color c)
        {
            if (tinte.TryGetValue(c, out Material m)) return m;
            m = new Material(inchiostro);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Ombra", c * 0.62f + new Color(0f, 0f, 0.06f, 1f));
            m.SetFloat("_Spessore", 0.01f);
            return tinte[c] = m;
        }

        /// <param name="terra">La quota a cui i sassi si fermano.</param>
        public static void Sasso(Shader inchiostro, Color colore, Vector3 da, Vector3 verso, float grande, float terra) =>
            Attuale.Nuovo(Forme.Roccia, inchiostro, colore, new Volante { da = da, verso = verso, grande = grande, dura = Random.Range(0.9f, 1.4f), terra = terra, sasso = true });

        public static void Nube(Shader inchiostro, Color colore, Vector3 da, Vector3 verso, float grande, float dura) =>
            Attuale.Nuovo(Forme.Uovo, inchiostro, colore, new Volante { da = da, verso = verso, grande = grande, dura = dura });

        void Nuovo(Mesh forma, Shader inchiostro, Color colore, Volante v)
        {
            if (volanti.Count >= Massimo) return;
            v.corpo = Forme.Pezzo(transform, "Maceria", forma, Tinta(inchiostro, colore), v.da, Vector3.one * 0.001f);
            v.giro = Random.insideUnitSphere * 400f;
            v.nato = Time.time;
            volanti.Add(v);
        }

        void Update()
        {
            for (int i = volanti.Count - 1; i >= 0; i--)
            {
                Volante v = volanti[i];
                float eta = Time.time - v.nato, k = eta / v.dura;
                if (k >= 1f) { Destroy(v.corpo.gameObject); volanti.RemoveAt(i); continue; }
                if (!v.sasso)
                {
                    v.corpo.position = v.da + v.verso * (1f - Mathf.Pow(1f - k, 2f)) * 1.3f;
                    v.corpo.localScale = Vector3.one * (v.grande * Mathf.Min(1f, k * 7f) * (1f - k * k));
                    continue;
                }
                Vector3 p = v.da + v.verso * eta + Vector3.down * (9f * eta * eta);
                if (p.y > v.terra) v.corpo.Rotate(v.giro * Time.deltaTime);
                p.y = Mathf.Max(v.terra, p.y);
                v.corpo.position = p;
                v.corpo.localScale = Vector3.one * (v.grande * Mathf.Clamp01((1f - k) * 4f));
            }
        }
    }
}
