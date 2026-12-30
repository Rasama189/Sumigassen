using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Lo scheletro da cartone animato: per un attimo il corpo diventa una sagoma e si vedono le ossa, bianco su nero e nero su bianco.
    /// Sta attaccato ai perni della figura, quindi segue qualsiasi posa.
    /// </summary>
    public sealed class Scheletro
    {
        readonly List<GameObject> ossa = new();
        readonly Material osso, buio, sagoma;
        readonly Renderer[] corpo;
        readonly Material[] vestiti;
        bool acceso;

        public Scheletro(Figura f, Shader inchiostro, List<Renderer> pezzi)
        {
            Shader davanti = Resources.Load<Shader>("Ossa");
            osso = new Material(davanti) { hideFlags = HideFlags.DontSave };
            buio = new Material(davanti) { hideFlags = HideFlags.DontSave };
            buio.SetFloat("_Spessore", 0f);
            // Gli occhi e i denti stanno davanti al teschio.
            buio.SetFloat("_Avanti", 1.05f);
            sagoma = new Material(inchiostro) { hideFlags = HideFlags.DontSave };
            sagoma.SetColor("_Ombra", Color.white);
            corpo = pezzi.ToArray();
            vestiti = System.Array.ConvertAll(corpo, r => r.sharedMaterial);

            // Teschio
            Metti(f.testa, Forme.Uovo, osso, new Vector3(0f, 0.2f, 0.02f), new Vector3(0.15f, 0.155f, 0.15f));
            Metti(f.testa, Forme.Cubo, osso, new Vector3(0f, 0.055f, 0.07f), new Vector3(0.13f, 0.09f, 0.11f));
            for (int lato = -1; lato <= 1; lato += 2) Metti(f.testa, Forme.Uovo, buio, new Vector3(0.058f * lato, 0.185f, 0.13f), new Vector3(0.043f, 0.052f, 0.04f));
            Metti(f.testa, Forme.Punta, buio, new Vector3(0f, 0.1f, 0.15f), new Vector3(0.036f, 0.045f, 0.02f));
            for (int i = -2; i <= 2; i++) Metti(f.testa, Forme.Cubo, buio, new Vector3(0.024f * i, 0.045f, 0.125f), new Vector3(0.007f, 0.055f, 0.01f));

            // Spina, costole, clavicole e bacino
            for (int i = 0; i < 6; i++) Metti(f.petto, Forme.Uovo, osso, new Vector3(0f, -0.06f + i * 0.1f, 0f), new Vector3(0.034f, 0.04f, 0.034f));
            for (int i = 0; i < 4; i++)
            {
                float larga = new[] { 0.115f, 0.15f, 0.165f, 0.14f }[i];
                Metti(f.petto, Forme.Tornito("costola", 20, new Vector2(0.86f, -0.09f), new Vector2(1.02f, -0.05f), new Vector2(1.02f, 0.05f), new Vector2(0.86f, 0.09f)), osso, new Vector3(0f, 0.12f + i * 0.085f, 0.01f), new Vector3(larga, larga * 1.2f, larga * 0.72f), new Vector3(8f, 0f, 0f));
            }
            Metti(f.petto, Forme.Cubo, osso, new Vector3(0f, 0.45f, 0.02f), new Vector3(0.4f, 0.034f, 0.04f));
            Metti(f.bacino, Forme.Uovo, osso, new Vector3(0f, 0.01f, 0f), new Vector3(0.155f, 0.075f, 0.09f));

            // Braccia e gambe
            foreach (Transform t in new[] { f.spallaS, f.spallaD }) Metti(t, Lungo(0.27f), osso);
            foreach (Transform t in new[] { f.gomitoS, f.gomitoD }) Metti(t, Lungo(0.25f), osso, default, new Vector3(0.85f, 1f, 0.85f));
            foreach (Transform t in new[] { f.ancaS, f.ancaD }) Metti(t, Lungo(0.41f), osso, default, new Vector3(1.15f, 1f, 1.15f));
            foreach (Transform t in new[] { f.ginocchioS, f.ginocchioD })
            {
                Metti(t, Lungo(0.39f), osso);
                for (int i = -1; i <= 1; i++) Metti(t, Forme.Cubo, osso, new Vector3(0.026f * i, -0.44f, 0.07f), new Vector3(0.019f, 0.026f, 0.15f));
            }
            foreach (Transform t in new[] { f.manoS, f.manoD })
                for (int i = -1; i <= 1; i++) Metti(t, Forme.Cubo, osso, new Vector3(0.026f * i, -0.055f, 0f), new Vector3(0.017f, 0.11f, 0.022f), new Vector3(0f, 0f, 9f * i));
        }

        // Un osso da disegno animato: sottile in mezzo, con due nocche ai capi.
        static Mesh Lungo(float l) => Forme.Tornito($"osso {l}", 10, new Vector2(0f, -l - 0.035f), new Vector2(0.05f, -l - 0.015f), new Vector2(0.052f, -l + 0.02f), new Vector2(0.022f, -l + 0.065f), new Vector2(0.022f, -0.065f), new Vector2(0.052f, -0.02f), new Vector2(0.05f, 0.015f), new Vector2(0f, 0.035f));

        void Metti(Transform padre, Mesh forma, Material m, Vector3 dove = default, Vector3 scala = default, Vector3 giro = default)
        {
            Transform t = Forme.Pezzo(padre, "Osso", forma, m, dove, scala, giro);
            t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.gameObject.SetActive(false);
            ossa.Add(t.gameObject);
        }

        /// <param name="rovescio">Ossa nere su corpo bianco, invece del contrario.</param>
        public void Mostra(bool si, bool rovescio)
        {
            if (si)
            {
                Color chiaro = Color.white, scuro = new(0.03f, 0.03f, 0.045f);
                osso.SetColor("_BaseColor", rovescio ? scuro : chiaro);
                osso.SetColor("_Contorno", rovescio ? chiaro : scuro);
                buio.SetColor("_BaseColor", rovescio ? chiaro : scuro);
                sagoma.SetColor("_BaseColor", rovescio ? chiaro : scuro);
                sagoma.SetFloat("_Luce", rovescio ? 1f : 0f);
                sagoma.SetColor("_Contorno", rovescio ? scuro : chiaro);
                sagoma.SetFloat("_Spessore", 0.034f);
            }
            if (si == acceso) return;
            acceso = si;
            foreach (GameObject o in ossa) if (o != null) o.SetActive(si);
            for (int i = 0; i < corpo.Length; i++) if (corpo[i] != null) corpo[i].sharedMaterial = si ? sagoma : vestiti[i];
        }

        public void Distruggi() { foreach (Material m in new[] { osso, buio, sagoma }) Object.Destroy(m); }
    }
}
