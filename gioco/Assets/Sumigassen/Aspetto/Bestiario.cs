using System;
using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sumi.Aspetto
{
    /// <summary>
    /// I corpi delle creature e degli oggetti evocati, fatti con le stesse forme semplici dei personaggi.
    /// Ogni modello restituisce ciò che si muove a ogni fotogramma: tempo dalla nascita e velocità.
    /// </summary>
    public static class Bestiario
    {
        public delegate Material Pieno(Color c, float luce = 0f);
        public delegate Material Velato(Color c, float alfa, float onda);

        static readonly Color Mare = new(0.14f, 0.45f, 0.62f), Pancia = new(0.88f, 0.95f, 0.95f), Osso = new(0.91f, 0.87f, 0.77f), Occhi = new(0.46f, 0.9f, 0.3f);

        public static Action<float, float> Costruisci(Transform t, AspettoCreatura quale, float raggio, Stile stile, Pieno pieno, Velato velato)
        {
            switch (quale)
            {
                case AspettoCreatura.Serpente: return Serpente(t, pieno(Mare, 0.15f), pieno(stile.chiaro, 0.4f), pieno(Color.white, 1f), 9, 0.34f);
                case AspettoCreatura.Leviatano: return Serpente(t, pieno(new Color(0.1f, 0.3f, 0.45f)), pieno(stile.vivo, 0.5f), pieno(Color.white, 1f), 12, 0.8f);
                case AspettoCreatura.Squalo: return Squalo(t, pieno(Mare), pieno(Pancia), pieno(Tavolozza.China), 0.55f);
                case AspettoCreatura.SqualoBianco: return Squalo(t, pieno(new Color(0.55f, 0.63f, 0.7f)), pieno(Color.white), pieno(Tavolozza.Sigillo), 1.15f);
                case AspettoCreatura.Kraken: return Kraken(t, pieno(new Color(0.55f, 0.16f, 0.3f)), pieno(stile.vivo, 0.3f), 8, 3.4f);
                case AspettoCreatura.Tentacolo: return Kraken(t, pieno(new Color(0.55f, 0.16f, 0.3f)), pieno(stile.vivo, 0.3f), 1, 1.7f);
                case AspettoCreatura.Mano: return Mani(t, pieno(stile.materiale), 1, 1.4f, 0f);
                case AspettoCreatura.NonMorti: return Folla(t, pieno(Osso), pieno(Occhi, 1f));
                case AspettoCreatura.Segugio: return Segugio(t, pieno(new Color(0.2f, 0.14f, 0.2f)), pieno(Occhi, 1f));
                case AspettoCreatura.Succube: return Alato(t, pieno(new Color(0.72f, 0.2f, 0.45f)), pieno(new Color(0.25f, 0.1f, 0.2f)), pieno(Occhi, 1f), 1f, true);
                case AspettoCreatura.Demone: return Alato(t, pieno(new Color(0.42f, 0.12f, 0.16f)), pieno(new Color(0.13f, 0.08f, 0.12f)), pieno(Occhi, 1f), 1.9f, true);
                case AspettoCreatura.Angelo: return Alato(t, pieno(new Color(1f, 0.96f, 0.85f), 0.4f), pieno(Color.white, 0.6f), pieno(Tavolozza.Oro, 1f), 1.15f, false);
                case AspettoCreatura.Cristallo:
                    Transform c = Forme.Pezzo(t, "Cristallo", Forme.Cristallo, velato(new Color(0.75f, 0.95f, 1f), 0.6f, 0.4f), Vector3.up * 1.1f, new Vector3(0.6f, 0.85f, 0.6f));
                    Forme.Pezzo(t, "Cuore", Forme.Cristallo, pieno(new Color(1f, 0.75f, 0.92f), 1f), Vector3.up * 1.1f, new Vector3(0.22f, 0.4f, 0.22f));
                    return (e, _) => { t.localRotation = Quaternion.Euler(0, e * 70f, 0); c.localPosition = Vector3.up * (1.1f + Mathf.Sin(e * 2.4f) * 0.08f); };
                case AspettoCreatura.Specchi:
                    Forme.Pezzo(t, "Specchio", Forme.Cristallo, velato(new Color(0.8f, 0.95f, 1f), 0.55f, 0.2f), Vector3.up * 1.2f, new Vector3(1.6f, 1.4f, 0.12f));
                    return null;
                case AspettoCreatura.Portale:
                    Transform porta = Forme.Pezzo(t, "Vortice", Forme.Disco, velato(new Color(0.35f, 0.75f, 0.25f), 0.85f, 1f), Vector3.up * 1.6f, new Vector3(1.4f, 1f, 1.7f), new Vector3(90, 0, 0));
                    for (int i = 0; i < 10; i++) Forme.Pezzo(t, "Osso", Forme.Punta, pieno(Osso), Quaternion.Euler(0, 0, i * 36f) * Vector3.up * 1.65f + Vector3.up * 1.6f, new Vector3(0.35f, 0.7f, 0.35f), new Vector3(0, 0, i * 36f));
                    return (e, _) => porta.localScale = new Vector3(1.4f, 1f, 1.7f) * (1f + Mathf.Sin(e * 7f) * 0.05f);
                case AspettoCreatura.Sole:
                    Transform sole = Forme.Pezzo(t, "Sole", Forme.Uovo, pieno(new Color(1f, 0.72f, 0.2f), 1.6f), Vector3.up * 4f, Vector3.one);
                    Transform corona = Forme.Pezzo(t, "Corona", Forme.Uovo, velato(new Color(1f, 0.85f, 0.4f), 0.35f, 1f), Vector3.up * 4f, Vector3.one);
                    return (e, _) => { float g = Mathf.Lerp(0.3f, 2.6f, e / 3.6f); sole.localScale = Vector3.one * g; corona.localScale = Vector3.one * (g * 1.35f + Mathf.Sin(e * 14f) * 0.08f); };
                default: return null;
            }
        }

        static Action<float, float> Serpente(Transform t, Material corpo, Material cresta, Material occhi, int anelli, float grosso)
        {
            var pezzi = new List<Transform>();
            for (int i = 0; i < anelli; i++)
            {
                float g = grosso * Mathf.Lerp(1.1f, 0.35f, i / (anelli - 1f));
                Transform p = Forme.Pezzo(t, "Anello", Forme.Uovo, corpo, default, new Vector3(g, g, g * 1.3f));
                Forme.Pezzo(p, "Cresta", Forme.Punta, cresta, new Vector3(0, 0.7f, 0), new Vector3(0.35f, 0.8f, 0.7f), new Vector3(-25, 0, 0));
                pezzi.Add(p);
            }
            foreach (int v in new[] { -1, 1 }) Forme.Pezzo(pezzi[0], "Occhio", Forme.Uovo, occhi, new Vector3(0.55f * v, 0.4f, 0.65f), Vector3.one * 0.2f);
            Forme.Pezzo(pezzi[0], "Muso", Forme.Punta, corpo, new Vector3(0, 0f, 0.6f), new Vector3(0.9f, 1.1f, 0.6f), new Vector3(90, 0, 0));
            return (e, _) =>
            {
                for (int i = 0; i < pezzi.Count; i++)
                    pezzi[i].localPosition = new Vector3(Mathf.Sin(e * 7f - i * 0.7f) * grosso * 0.9f * Mathf.Min(1f, i * 0.4f), grosso * (1.9f + Mathf.Cos(e * 5f - i * 0.8f) * 0.8f) * Mathf.Lerp(1.4f, 0.4f, i / (float)pezzi.Count), -i * grosso * 1.15f);
            };
        }

        static Action<float, float> Squalo(Transform t, Material sopra, Material sotto, Material denti, float g)
        {
            var c = new GameObject("Squalo").transform;
            c.SetParent(t, false);
            c.localScale = Vector3.one * g;
            Forme.Pezzo(c, "Corpo", Forme.Uovo, sopra, new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.45f, 1.35f));
            Forme.Pezzo(c, "Pancia", Forme.Uovo, sotto, new Vector3(0, 0.42f, 0.08f), new Vector3(0.44f, 0.36f, 1.25f));
            Forme.Pezzo(c, "Pinna", Forme.Punta, sopra, new Vector3(0, 0.9f, -0.1f), new Vector3(0.14f, 0.75f, 0.6f), new Vector3(-22, 0, 0));
            foreach (int v in new[] { -1, 1 })
            {
                Forme.Pezzo(c, "Pinna", Forme.Punta, sopra, new Vector3(0.4f * v, 0.45f, 0.2f), new Vector3(0.35f, 0.7f, 0.1f), new Vector3(-35, 0, -105 * v));
                Forme.Pezzo(c, "Occhio", Forme.Uovo, denti, new Vector3(0.33f * v, 0.68f, 0.85f), Vector3.one * 0.07f);
            }
            for (int i = -2; i <= 2; i++) Forme.Pezzo(c, "Dente", Forme.Punta, sotto, new Vector3(0.09f * i, 0.36f, 1.18f - 0.04f * Mathf.Abs(i)), new Vector3(0.08f, 0.16f, 0.06f), new Vector3(180, 0, 0));
            Transform coda = Forme.Pezzo(c, "Coda", Forme.Punta, sopra, new Vector3(0, 0.55f, -1.25f), new Vector3(0.12f, 0.8f, 0.45f), new Vector3(-55, 0, 0));
            return (e, v) =>
            {
                c.localRotation = Quaternion.Euler(0, Mathf.Sin(e * 11f) * 9f, 0);
                coda.localRotation = Quaternion.Euler(-55, Mathf.Sin(e * 11f - 1f) * 35f, 0);
            };
        }

        static Action<float, float> Kraken(Transform t, Material pelle, Material ventose, int quanti, float alto)
        {
            var tutti = new List<List<Transform>>();
            for (int k = 0; k < quanti; k++)
            {
                var pezzi = new List<Transform>();
                Quaternion giro = Quaternion.Euler(0, k * 360f / quanti, 0);
                for (int i = 0; i < 8; i++)
                {
                    float g = Mathf.Lerp(0.34f, 0.08f, i / 7f) * alto * 0.42f;
                    Transform p = Forme.Pezzo(t, "Pezzo", Forme.Uovo, pelle, default, new Vector3(g, g * 1.4f, g), giro.eulerAngles);
                    if (i % 2 == 0) Forme.Pezzo(p, "Ventosa", Forme.Uovo, ventose, new Vector3(0, 0, -0.85f), new Vector3(0.45f, 0.35f, 0.3f));
                    pezzi.Add(p);
                }
                tutti.Add(pezzi);
            }
            if (quanti > 1) Forme.Pezzo(t, "Testa", Forme.Uovo, pelle, Vector3.up * 0.6f, new Vector3(1.1f, 1.5f, 1.1f));
            return (e, _) =>
            {
                float su = Mathf.SmoothStep(0, 1, e / 0.35f);
                for (int k = 0; k < tutti.Count; k++)
                {
                    Vector3 fuori = Quaternion.Euler(0, k * 360f / tutti.Count, 0) * Vector3.forward;
                    for (int i = 0; i < 8; i++)
                    {
                        float f = i / 7f;
                        tutti[k][i].localPosition = fuori * ((quanti > 1 ? 1f : 0f) + Mathf.Sin(f * 2.6f + e * 4f + k) * 0.35f * f * alto * 0.5f) + Vector3.up * (f * alto * su - 0.2f);
                    }
                }
            };
        }

        static Action<float, float> Mani(Transform t, Material m, int quante, float alto, float raggio)
        {
            for (int k = 0; k < quante; k++)
            {
                Vector3 p = quante == 1 ? Vector3.zero : Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * raggio * Mathf.Sqrt(Random.value);
                Forme.Pezzo(t, "Braccio", Forme.Colonna, m, p, new Vector3(0.16f, alto, 0.16f));
                for (int i = -2; i <= 2; i++) Forme.Pezzo(t, "Dito", Forme.Punta, m, p + new Vector3(0.07f * i, alto, 0), new Vector3(0.07f, 0.3f, 0.07f), new Vector3(0, 0, -14 * i));
            }
            return (e, _) => t.localScale = new Vector3(1, Mathf.SmoothStep(0, 1, e / 0.4f) * (1 + Mathf.Sin(e * 6f) * 0.06f), 1);
        }

        static Action<float, float> Folla(Transform t, Material osso, Material occhi)
        {
            const int Quanti = 26;
            var tutti = new List<(Transform corpo, Vector3 posto, float fase)>();
            for (int i = 0; i < Quanti; i++)
            {
                var c = new GameObject("Scheletro").transform;
                c.SetParent(t, false);
                Forme.Pezzo(c, "Busto", Forme.Punta, osso, Vector3.up * 0.16f, new Vector3(0.12f, 0.26f, 0.09f));
                Forme.Pezzo(c, "Cranio", Forme.Uovo, osso, new Vector3(0, 0.47f, 0.02f), new Vector3(0.09f, 0.1f, 0.095f));
                foreach (int v in new[] { -1, 1 })
                {
                    Forme.Pezzo(c, "Gamba", Forme.Punta, osso, new Vector3(0.045f * v, 0.2f, 0), new Vector3(0.05f, 0.22f, 0.05f), new Vector3(180, 0, 0));
                    Forme.Pezzo(c, "Braccio", Forme.Punta, osso, new Vector3(0.08f * v, 0.36f, 0.05f), new Vector3(0.045f, 0.24f, 0.045f), new Vector3(80, 12 * v, 0));
                    Forme.Pezzo(c, "Occhio", Forme.Uovo, occhi, new Vector3(0.035f * v, 0.48f, 0.105f), Vector3.one * 0.02f);
                }
                tutti.Add((c, Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * 0.33f * Mathf.Sqrt(i + 0.6f), Random.value * 6f));
            }
            return (e, _) =>
            {
                foreach (var (c, posto, fase) in tutti)
                {
                    float su = Mathf.SmoothStep(-0.6f, 0f, (e - fase * 0.06f) / 0.5f);
                    c.localPosition = posto + new Vector3(Mathf.Sin(e * 2f + fase) * 0.12f, su + Mathf.Abs(Mathf.Sin(e * 9f + fase)) * 0.09f, Mathf.Cos(e * 2.6f + fase) * 0.12f);
                    c.localRotation = Quaternion.Euler(0, Mathf.Sin(e * 3f + fase) * 25f, Mathf.Sin(e * 9f + fase) * 9f);
                }
            };
        }

        static Action<float, float> Segugio(Transform t, Material pelo, Material fuoco)
        {
            Forme.Pezzo(t, "Corpo", Forme.Uovo, pelo, new Vector3(0, 0.62f, -0.05f), new Vector3(0.25f, 0.27f, 0.6f));
            Forme.Pezzo(t, "Petto", Forme.Uovo, pelo, new Vector3(0, 0.7f, 0.3f), new Vector3(0.28f, 0.32f, 0.3f));
            Transform testa = Forme.Pezzo(t, "Testa", Forme.Uovo, pelo, new Vector3(0, 0.95f, 0.66f), new Vector3(0.17f, 0.18f, 0.3f));
            foreach (int v in new[] { -1, 1 })
            {
                Forme.Pezzo(testa, "Orecchio", Forme.Punta, pelo, new Vector3(0.6f * v, 0.7f, -0.4f), new Vector3(0.6f, 1.5f, 0.4f), new Vector3(-30, 0, -12 * v));
                Forme.Pezzo(testa, "Occhio", Forme.Uovo, fuoco, new Vector3(0.55f * v, 0.3f, 0.55f), new Vector3(0.2f, 0.16f, 0.14f));
            }
            for (int i = 0; i < 5; i++) Forme.Pezzo(t, "Criniera", Forme.Punta, fuoco, new Vector3(0, 0.95f - 0.04f * i, 0.35f - 0.2f * i), new Vector3(0.1f, 0.34f, 0.16f), new Vector3(-50, 0, 0));
            var zampe = new List<Transform>();
            foreach (var p in new[] { new Vector2(-0.16f, 0.35f), new Vector2(0.16f, 0.35f), new Vector2(-0.16f, -0.4f), new Vector2(0.16f, -0.4f) })
            {
                var perno = new GameObject("Zampa").transform;
                perno.SetParent(t, false);
                perno.localPosition = new Vector3(p.x, 0.6f, p.y);
                Forme.Pezzo(perno, "Osso", Forme.Arto(0.55f, 0.09f, 0.055f), pelo);
                zampe.Add(perno);
            }
            return (e, v) => { for (int i = 0; i < 4; i++) zampe[i].localRotation = Quaternion.Euler(Mathf.Sin(e * 16f + (i is 0 or 3 ? 0 : Mathf.PI)) * Mathf.Clamp(v * 9f, 6f, 45f), 0, 0); };
        }

        static Action<float, float> Alato(Transform t, Material corpo, Material scuro, Material occhi, float g, bool corna)
        {
            var c = new GameObject("Corpo").transform;
            c.SetParent(t, false);
            c.localScale = Vector3.one * g;
            Forme.Pezzo(c, "Veste", Forme.Punta, scuro, new Vector3(0, 1.05f, 0), new Vector3(0.45f, 0.95f, 0.45f), new Vector3(180, 0, 0));
            Forme.Pezzo(c, "Busto", Forme.Uovo, corpo, new Vector3(0, 1.25f, 0), new Vector3(0.25f, 0.33f, 0.19f));
            Forme.Pezzo(c, "Testa", Forme.Uovo, corpo, new Vector3(0, 1.72f, 0.03f), new Vector3(0.15f, 0.17f, 0.15f));
            var ali = new List<(Transform, int)>();
            foreach (int v in new[] { -1, 1 })
            {
                Forme.Pezzo(c, "Occhio", Forme.Uovo, occhi, new Vector3(0.06f * v, 1.74f, 0.17f), new Vector3(0.035f, 0.022f, 0.02f));
                Forme.Pezzo(c, "Braccio", Forme.Arto(0.5f, 0.09f, 0.06f), corpo, new Vector3(0.28f * v, 1.42f, 0.03f), default, new Vector3(-55, 0, 12 * v));
                if (corna) Forme.Pezzo(c, "Corno", Forme.Punta, scuro, new Vector3(0.1f * v, 1.83f, 0), new Vector3(0.08f, 0.34f, 0.08f), new Vector3(-12, 0, -30 * v));
                var ala = new GameObject("Ala").transform;
                ala.SetParent(c, false);
                ala.localPosition = new Vector3(0.12f * v, 1.4f, -0.16f);
                for (int i = 0; i < 4; i++) Forme.Pezzo(ala, "Piuma", Forme.Punta, scuro, new Vector3(0.1f * i * v, 0.05f * i, 0), new Vector3(0.24f, 1f - 0.13f * i, 0.05f), new Vector3(0, 0, (-50 - 26 * i) * v));
                ali.Add((ala, v));
            }
            if (!corna) Forme.Pezzo(c, "Aureola", Forme.Anello, occhi, new Vector3(0, 2.02f, 0), Vector3.one * 0.24f);
            return (e, _) =>
            {
                c.localPosition = Vector3.up * (0.12f + Mathf.Sin(e * 3f) * 0.08f);
                foreach (var (ala, v) in ali) ala.localRotation = Quaternion.Euler(0, Mathf.Sin(e * 7f) * 22f * v, 0);
            };
        }
    }
}
