using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Cosa diventa la massa quando tocca terra.</summary>
    public enum FormaLava { Pozza, Colonna, Muro }

    /// <summary>
    /// Una colata di lava, dalla mano alla roccia. Tutto dipende dal tempo e dal seme, non dai fotogrammi passati:
    /// così ogni PC disegna la stessa colata, e chi rientra a metà la ritrova al punto giusto.
    /// </summary>
    public sealed class Colata
    {
        public const float Carica = 0.55f;
        const int Corpo = 30, Schizzi = 11, Stille = 5, Bolle = 5, Passi = 7;
        /// <summary>Oltre questo salto, in metri, la lava si ferma sul bordo e cola; contro un gradino più alto si ferma e basta.</summary>
        const float SaltoGiu = 0.45f, SaltoSu = 0.6f;

        static readonly int FreddoId = Shader.PropertyToID("_Freddo"), CentroId = Shader.PropertyToID("_Centro"), ScorreId = Shader.PropertyToID("_Scorre");

        readonly Fluido fluido = new();
        readonly List<Goccia> gocce = new(128);
        readonly Material materiale;
        readonly GameObject oggetto;
        readonly float massa, seme, larghezza;
        readonly FormaLava forma;
        readonly System.Func<Vector3, float> suolo;
        // Il terreno sotto la colata, misurato una volta sola quando tocca: per ogni goccia della pozza, lungo il suo raggio.
        float[] quote, limiti, sotto;
        readonly float[] quoteSchizzi = new float[Schizzi];
        int pozza;
        Vector3 davanti, lato;
        bool ferma;
        float ultimaForma = float.NegativeInfinity;

        public Getto Getto { get; private set; }
        public Transform Oggetto => oggetto.transform;
        public Mesh Superficie => fluido.superficie;
        public float RaggioPozza => forma switch
        {
            FormaLava.Colonna => massa * 1.5f,
            FormaLava.Muro => massa * 2.6f * larghezza,
            _ => massa * 2.5f * larghezza
        };
        public int Vertici => fluido.Vertici;

        /// <param name="massa">Raggio in metri della palla di lava raccolta tutta insieme.</param>
        /// <param name="larghezza">Quanto si allarga rispetto al normale.</param>
        /// <param name="suolo">L'altezza di ciò che sta sotto un punto. Se manca, il terreno è piatto.</param>
        public Colata(Shader materia, Getto getto, float massa, float seme, FormaLava forma = FormaLava.Pozza, float larghezza = 1f, System.Func<Vector3, float> suolo = null)
        {
            this.massa = massa;
            this.seme = seme;
            this.forma = forma;
            this.larghezza = larghezza;
            this.suolo = suolo;
            materiale = new Material(materia) { hideFlags = HideFlags.DontSave };
            oggetto = new GameObject("Colata");
            oggetto.AddComponent<MeshFilter>().sharedMesh = fluido.superficie;
            oggetto.AddComponent<MeshRenderer>().sharedMaterial = materiale;
            Punta(getto);
        }

        /// <summary>Cambia la partenza finché la massa è ancora in mano.</summary>
        public void Punta(Getto getto)
        {
            Getto = getto;
            davanti = getto.a - getto.da;
            davanti.y = 0f;
            davanti = davanti.sqrMagnitude > 0.01f ? davanti.normalized : Vector3.forward;
            lato = Vector3.Cross(Vector3.up, davanti);
            oggetto.transform.rotation = Quaternion.LookRotation(davanti);
        }

        float Caso(int i, float altro = 0f) => Mathf.Repeat(Mathf.Sin((i + 1) * 12.9898f + seme * 78.233f + altro * 37.719f) * 43758.547f, 1f);

        /// <param name="t">Secondi dal rilascio. Negativi mentre la massa si raccoglie nella mano.</param>
        /// <param name="acquaDa">A quanti secondi, dopo aver toccato terra, è arrivata l'acqua.</param>
        /// <returns>Quanto è fredda, da zero a uno.</returns>
        public float Aggiorna(float t, float acquaDa = float.PositiveInfinity)
        {
            float freddo = Raffredda.Freddo(t - Getto.Volo, acquaDa);
            materiale.SetFloat(FreddoId, freddo);
            materiale.SetFloat(ScorreId, t * Mathf.Lerp(1f, 0f, freddo) + seme);
            Vector3 centro = CentroPozza;
            materiale.SetVector(CentroId, new Vector4(centro.x, centro.y, centro.z, RaggioPozza * 1.15f));
            // Una roccia non cambia più forma: inutile ricalcolarla.
            if (freddo >= 1f && ferma) return freddo;
            ferma = freddo >= 1f;
            // Aperta la pozza, si muovono solo le bolle: bastano venticinque forme al secondo.
            bool calma = t > Getto.Volo + 1.1f;
            if (calma && !ferma && t >= ultimaForma && t - ultimaForma < 0.04f) return freddo;
            ultimaForma = t;

            gocce.Clear();
            if (t < 0f) InMano(t);
            else
            {
                if (t < Getto.Arrivo) InVolo(t);
                if (t > Getto.Volo) ATerra(t - Getto.Volo, freddo);
            }
            Quaternion inverso = Quaternion.Inverse(oggetto.transform.rotation);
            for (int i = 0; i < gocce.Count; i++) { Goccia g = gocce[i]; g.centro = inverso * g.centro; gocce[i] = g; }
            fluido.Aggiorna(gocce, 0.09f);
            return freddo;
        }

        // Una pozza scivola un poco in avanti con lo slancio; ciò che si costruisce resta dove si è puntato.
        Vector3 CentroPozza => Getto.a + davanti * (forma == FormaLava.Pozza ? massa * 0.35f : 0f);

        // ---------- in mano ----------

        void InMano(float t)
        {
            float k = Mathf.Clamp01((t + Carica) / Carica), pieno = Mathf.Pow(k, 0.6f);
            gocce.Add(new Goccia(Getto.da, massa * 0.5f * pieno * (1f + 0.06f * Mathf.Sin(t * 31f))));
            // Gocce che arrivano da intorno e si fondono nella palla.
            for (int i = 0; i < 7; i++)
            {
                float via = Mathf.Repeat(k * 2.2f + i / 7f, 1f);
                Vector3 da = Quaternion.Euler(Caso(i) * 360f, Caso(i, 1f) * 360f, 0f) * Vector3.forward;
                gocce.Add(new Goccia(Getto.da + da * massa * Mathf.Lerp(1.5f, 0.3f, via * via), massa * 0.17f * Mathf.Sin(via * Mathf.PI) * k));
            }
        }

        // ---------- in volo ----------

        void InVolo(float t)
        {
            float testa = Getto.Testa(t), coda = Getto.Coda(t), distanza = Vector3.Distance(Getto.da, Getto.a);
            float lungo = (testa - coda) * distanza, tirato = Mathf.Clamp01(lungo / (massa * 5f));
            // Il volume resta lo stesso: più si allunga, più si assottiglia.
            float raggio = massa * Mathf.Sqrt(massa * 1.33f / (lungo + massa * 1.33f));
            float svuota = 1f - Mathf.Clamp01((t - Getto.Volo) / (Getto.Arrivo - Getto.Volo)) * 0.35f;
            for (int i = 0; i < Corpo; i++)
            {
                float u = i / (Corpo - 1f), s = Mathf.Lerp(coda, testa, u);
                // Testa grossa, corpo sottile, un nodo in coda.
                float profilo = Mathf.Lerp(1f, 0.68f + 1.05f * Mathf.Pow(u, 5f) + 0.42f * Mathf.Pow(1f - u, 7f), tirato);
                float nodi = 1f + 0.16f * tirato * Mathf.Sin(u * 17f + seme * 9f - t * 14f);
                Vector3 p = Getto.Punto(s);
                float vibra = tirato * Mathf.Sin(u * Mathf.PI);
                p += lato * (vibra * 0.2f * Mathf.Sin(u * 7f - t * 19f + seme)) + Vector3.down * (vibra * (0.1f + lungo * 0.035f));
                gocce.Add(new Goccia(p, raggio * profilo * nodi * svuota));
            }
            // Stille che si staccano dal ventre e cadono.
            for (int i = 0; i < Stille; i++)
            {
                float nasce = Getto.Volo * Mathf.Lerp(0.35f, 0.95f, Caso(i, 2f)), da = t - nasce;
                if (da < 0f) continue;
                Vector3 p = Getto.Punto(Mathf.Lerp(Getto.Coda(nasce), Getto.Testa(nasce), Mathf.Lerp(0.2f, 0.8f, Caso(i, 3f)))) + Vector3.down * (0.38f + 6f * da * da);
                float sopra = p.y - Getto.a.y;
                gocce.Add(new Goccia(p, massa * 0.16f * Mathf.Clamp01(sopra * 4f + 0.3f)));
            }
        }

        // ---------- a terra ----------

        float Sotto(Vector3 p) => suolo != null ? suolo(p) : Getto.a.y;

        Vector3 VersoPozza(int i, out float r)
        {
            r = Mathf.Sqrt((i + 0.5f) / pozza);
            float a = i * 2.39996f + seme * 6.28f;
            float lobo = 1f + 0.17f * Mathf.Sin(3f * a + seme * 11f) + 0.11f * Mathf.Sin(5f * a - seme * 7f);
            return (davanti * (Mathf.Cos(a) * 1.12f) + lato * (Mathf.Sin(a) * 0.94f)) * (r * lobo * 0.86f);
        }

        // Densa com'è, la lava segue i dislivelli piccoli, si ferma sui bordi alti e contro le pareti.
        void Misura()
        {
            pozza = Mathf.Clamp(Mathf.RoundToInt(40f * larghezza * larghezza), 24, 120);
            quote = new float[pozza * (Passi + 1)];
            limiti = new float[pozza];
            sotto = new float[pozza];
            float mia = Getto.a.y;
            for (int i = 0; i < pozza; i++)
            {
                Vector3 verso = VersoPozza(i, out _) * RaggioPozza * 1.12f;
                float prima = mia;
                limiti[i] = 1f;
                sotto[i] = 0f;
                for (int k = 0; k <= Passi; k++)
                {
                    float qui = k == 0 ? mia : Sotto(CentroPozza + verso * (k / (float)Passi));
                    if (qui < prima - SaltoGiu || qui > prima + SaltoSu)
                    {
                        limiti[i] = (k - 0.6f) / Passi;
                        sotto[i] = Mathf.Max(0f, prima - qui);
                        for (; k <= Passi; k++) quote[i * (Passi + 1) + k] = prima;
                        break;
                    }
                    quote[i * (Passi + 1) + k] = prima = qui;
                }
            }
            for (int i = 0; i < Schizzi; i++) quoteSchizzi[i] = Sotto(Schizzo(i, 0.7f, out _, out _));
        }

        Vector3 Schizzo(int i, float via, out float sale, out float grande)
        {
            float a = (i + Caso(i, 4f) * 0.7f) / Schizzi * 6.2832f;
            sale = Mathf.Lerp(3f, 5.6f, Caso(i, 5f));
            grande = massa * Mathf.Lerp(0.13f, 0.27f, Caso(i, 6f));
            Vector3 fuori = davanti * (Mathf.Cos(a) * 1.3f) + lato * Mathf.Sin(a);
            return Getto.a + fuori * (massa * 0.5f + via * Mathf.Lerp(2.6f, 4.6f, Caso(i, 7f)) * (0.6f + massa * 0.5f));
        }

        void ATerra(float t, float freddo)
        {
            if (quote == null) Misura();
            float si = Mathf.Clamp01(t / 0.12f), secondo = t - (Getto.Arrivo - Getto.Volo);
            // Quando arriva la coda la massa riceve un secondo colpo.
            float colpo = secondo > 0f ? Mathf.Exp(-5f * secondo) * Mathf.Sin(13f * secondo) : 0f;
            if (forma == FormaLava.Pozza) Allarga(t, freddo, si, colpo);
            else if (forma == FormaLava.Colonna) Innalza(t, si, colpo);
            else Schiera(t, si, colpo);

            // La corona di schizzi vola in fuori, ricade e resta come una goccia a sé.
            for (int i = 0; i < Schizzi; i++)
            {
                Schizzo(i, 0f, out float sale, out _);
                float dura = (sale + Mathf.Sqrt(Mathf.Max(0f, sale * sale + 32f * (Getto.a.y - quoteSchizzi[i])))) / 16f, via = Mathf.Min(t, dura);
                Vector3 p = Schizzo(i, via, out _, out float grande);
                p.y = Mathf.Max(quoteSchizzi[i], Getto.a.y + sale * via - 8f * via * via);
                bool posata = t >= dura;
                gocce.Add(new Goccia(p, grande * si * (posata ? 1.15f : 1f), posata ? Mathf.Lerp(1f, 0.5f, Mathf.Clamp01((t - dura) * 9f)) : 1f));
            }
        }

        // ---------- pozza ----------

        void Allarga(float t, float freddo, float si, float colpo)
        {
            // Densa: si apre in fretta, passa un poco la misura e torna.
            float apre = 1f - Mathf.Exp(-4.2f * t) * Mathf.Cos(6.5f * t);
            float raggio = RaggioPozza * apre, alta = Mathf.Lerp(1.15f, 0.62f, Mathf.Clamp01(apre)) + colpo * 0.35f;
            Vector3 centro = Getto.a + davanti * massa * 0.35f * Mathf.Clamp01(apre);

            for (int i = 0; i < pozza; i++)
            {
                Vector3 verso = VersoPozza(i, out float r);
                float quanto = Mathf.Min(apre / 1.12f, limiti[i]), passo = Mathf.Clamp(quanto * Passi, 0f, Passi - 0.001f);
                int k = (int)passo, q = i * (Passi + 1) + k;
                Vector3 p = centro + verso * (RaggioPozza * 1.12f * quanto);
                p.y = Mathf.Lerp(quote[q], quote[q + 1], passo - k);
                float g = massa * Mathf.Lerp(0.74f, 0.44f, r) * si * (0.92f + 0.16f * Caso(i));
                gocce.Add(new Goccia(p + Vector3.up * g * 0.12f, g, alta));
                if (sotto[i] <= 0f || i % 2 != 0 || apre / 1.12f < limiti[i]) continue;
                // Dal bordo colano dita lente, che si fermano raffreddandosi.
                float lunga = Mathf.Min(sotto[i], massa * Mathf.Lerp(0.5f, 1.3f, Caso(i, 12f))) * Mathf.Clamp01((t - 0.2f) / 1.6f);
                Vector3 fuori = verso.normalized * g * 0.55f;
                for (int d = 1; d <= 4; d++) gocce.Add(new Goccia(p + fuori + Vector3.down * (lunga * d / 4f), massa * (d == 4 ? 0.2f : 0.15f), 1.3f));
            }
            // Il mucchio al centro cede piano sotto il suo peso.
            float mucchio = Mathf.Exp(-2.1f * t) + 0.12f;
            gocce.Add(new Goccia(centro + Vector3.up * massa * 0.35f * mucchio, massa * (0.55f + 0.6f * mucchio) * si, 0.85f + colpo * 0.5f));

            // Bolle lente finché è liquida.
            float viva = Mathf.Clamp01(1f - freddo * 1.9f) * Mathf.Clamp01(t - 0.5f);
            for (int i = 0; i < Bolle; i++)
            {
                float giro = t / Mathf.Lerp(0.7f, 1.2f, Caso(i, 8f)) + Caso(i, 9f), fase = Mathf.Repeat(giro, 1f);
                int volta = Mathf.FloorToInt(giro);
                float a = Caso(i + volta * 13, 10f) * 6.2832f, r = Mathf.Sqrt(Caso(i + volta * 13, 11f)) * raggio * 0.4f;
                float gonfia = fase < 0.85f ? Mathf.Sin(fase / 0.85f * Mathf.PI * 0.5f) : 1f - (fase - 0.85f) / 0.15f;
                gocce.Add(new Goccia(centro + new Vector3(Mathf.Cos(a) * r, massa * 0.36f, Mathf.Sin(a) * r), massa * 0.3f * gonfia * viva));
            }
        }

        // ---------- colonna e muro ----------

        // Prima si raccoglie, poi sale di scatto e si assesta con un piccolo rimbalzo.
        static float Sale(float t) => t < 0.1f ? 0.12f * t / 0.1f : 0.12f + 0.88f * (1f - Mathf.Exp(-5.5f * (t - 0.1f)) * Mathf.Cos(9f * (t - 0.1f)));

        void Innalza(float t, float si, float colpo)
        {
            const int Piani = 8, Lati = 6;
            float alto = massa * 2.5f * Sale(t), largo = massa * 0.62f * (1f + colpo * 0.25f);
            for (int l = 0; l < Piani; l++)
            {
                float u = l / (Piani - 1f), stringe = Mathf.Lerp(1.12f, 0.92f, u);
                Vector3 asse = Getto.a + Vector3.up * (alto * u + massa * 0.1f);
                gocce.Add(new Goccia(asse, massa * 0.6f * si, l == Piani - 1 ? 0.55f : 1f));
                for (int i = 0; i < Lati; i++)
                {
                    float a = (i + l * 0.5f) / Lati * 6.2832f + seme * 6f;
                    Vector3 p = asse + (davanti * Mathf.Cos(a) + lato * Mathf.Sin(a)) * (largo * stringe * (0.94f + 0.14f * Caso(i + l * 7, 13f)));
                    // La cima resta piana: ci si deve poter salire.
                    gocce.Add(new Goccia(p, massa * Mathf.Lerp(0.48f, 0.42f, u) * si, l == Piani - 1 ? 0.6f : 1f));
                }
            }
        }

        void Schiera(float t, float si, float colpo)
        {
            const int Piani = 6;
            int file = Mathf.Clamp(Mathf.RoundToInt(11f * larghezza), 7, 22);
            float mezzo = massa * 2.3f * larghezza;
            for (int f = 0; f < file; f++)
            {
                float u = f / (file - 1f) * 2f - 1f;
                // Si alza dal centro verso i lati, come una tenda tirata su.
                float sale = Sale(Mathf.Max(0f, t - Mathf.Abs(u) * 0.22f)) * Mathf.Clamp01(t * 8f - Mathf.Abs(u) * 0.8f);
                Vector3 piede = Getto.a + lato * (u * mezzo) + davanti * (massa * 0.12f * Mathf.Sin(f * 2.1f + seme * 9f));
                piede.y = Mathf.Clamp(Sotto(piede), Getto.a.y - 2.5f, Getto.a.y + 1.5f);
                float alto = (Getto.a.y - piede.y) * Mathf.Clamp01(sale) + massa * (2.1f + 0.22f * Mathf.Sin(f * 1.7f + seme * 5f)) * sale;
                for (int l = 0; l < Piani; l++)
                {
                    float v = l / (Piani - 1f);
                    gocce.Add(new Goccia(piede + Vector3.up * (alto * v + massa * 0.1f), massa * Mathf.Lerp(0.62f, 0.5f, v) * si * (1f + colpo * 0.12f), l == Piani - 1 ? 0.6f : 1f));
                }
            }
        }

        public void Distruggi()
        {
            fluido.Distruggi();
            if (Application.isPlaying) { Object.Destroy(materiale); Object.Destroy(oggetto); }
            else { Object.DestroyImmediate(materiale); Object.DestroyImmediate(oggetto); }
        }
    }
}
