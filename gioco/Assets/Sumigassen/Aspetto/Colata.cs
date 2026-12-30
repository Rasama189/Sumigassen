using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Il disegno di una colata di lava, dalla mano alla roccia. Tutto dipende dal tempo e dal seme, non dai fotogrammi passati:
    /// così ogni PC disegna la stessa colata, e chi rientra a metà la ritrova al punto giusto.
    /// La forma su cui si cammina la decide la <see cref="Sagoma"/>: qui la si copre di lava.
    /// </summary>
    public sealed class Colata
    {
        const int Corpo = 30, Schizzi = 11, Stille = 5, Bolle = 5, Raggi = 72, Cerchi = 26;
        const float Cella = 0.09f;

        static readonly int FreddoId = Shader.PropertyToID("_Freddo"), CentroId = Shader.PropertyToID("_Centro"), ScorreId = Shader.PropertyToID("_Scorre"), CrepeId = Shader.PropertyToID("_Crepe");

        readonly Fluido fluido;
        readonly Mesh telo;
        readonly List<Goccia> gocce = new(160);
        readonly Material materiale;
        readonly GameObject oggetto;
        readonly MeshRenderer pelle;
        readonly Sagoma sagoma;
        readonly Getto getto;
        readonly float massa, seme;
        readonly Vector3 davanti, lato;
        readonly System.Func<Vector3, float> suolo;
        readonly float[] quoteSchizzi = new float[Schizzi];
        readonly float[] gocciola;
        readonly int pozza;
        bool misurata, ferma, daMostrare;
        float ultimaForma = float.NegativeInfinity;
        Vector3[] punti;

        public Transform Oggetto => oggetto.transform;
        public Mesh Superficie => telo != null ? telo : fluido.superficie;

        /// <param name="suolo">L'altezza di ciò che sta sotto un punto: serve agli schizzi e a ciò che cola dai bordi.</param>
        /// <param name="chi">Di chi è la materia: cambia i colori. Solo la lava diventa roccia.</param>
        public Colata(Shader materia, Sagoma sagoma, Vector3 origine, float seme, System.Func<Vector3, float> suolo, Sottoclasse chi = Sottoclasse.Lava)
        {
            this.sagoma = sagoma;
            this.seme = seme;
            this.suolo = suolo;
            getto = new Getto(origine, sagoma.centro);
            davanti = sagoma.verso;
            lato = sagoma.lato;
            massa = sagoma.forma switch
            {
                FormaMateria.Blocco => sagoma.raggio * 0.7f,
                FormaMateria.Passerella => 0.6f,
                FormaMateria.Altopiano => 1.4f,
                _ => 0.93f
            };
            float larga = sagoma.raggio / (massa * 2.5f);
            pozza = Mathf.Clamp(Mathf.RoundToInt(40f * larga * larga), 24, 110);
            gocciola = new float[pozza];
            materiale = Peso.Pelle(materia, chi);
            if (sagoma.forma == FormaMateria.Altopiano) telo = Stendi(); else fluido = new Fluido();
            oggetto = new GameObject("Colata");
            oggetto.AddComponent<MeshFilter>().sharedMesh = Superficie;
            pelle = oggetto.AddComponent<MeshRenderer>();
            pelle.sharedMaterial = materiale;
            oggetto.transform.rotation = telo != null ? Quaternion.identity : Quaternion.LookRotation(davanti);
            if (telo != null) oggetto.transform.position = sagoma.centro;
        }

        float Caso(int i, float altro = 0f) => Mathf.Repeat(Mathf.Sin((i + 1) * 12.9898f + seme * 78.233f + altro * 37.719f) * 43758.547f, 1f);

        /// <summary>Quanto dura il volo, dal rilascio a quando la testa tocca terra.</summary>
        public float Volo => getto.Volo;

        /// <param name="aTerra">Secondi da quando ha toccato terra; negativi mentre vola.</param>
        /// <param name="freddo">Da zero, liquida, a uno, roccia.</param>
        /// <param name="arrivata">Per una passerella, fin dove è arrivata.</param>
        public void Aggiorna(float aTerra, float freddo, float arrivata, int crepe)
        {
            // Il conto fatto partire al giro prima è pronto adesso.
            if (daMostrare) { fluido.Finisci(); daMostrare = false; }
            materiale.SetFloat(CrepeId, crepe / 3f);
            float t = aTerra + getto.Volo;
            materiale.SetFloat(FreddoId, freddo);
            materiale.SetFloat(ScorreId, t * Mathf.Lerp(1f, 0f, freddo) + seme);
            Vector3 c = sagoma.forma == FormaMateria.Passerella ? sagoma.centro + davanti * sagoma.lunghezza / 2f : sagoma.centro;
            materiale.SetVector(CentroId, new Vector4(c.x, c.y, c.z, (sagoma.Tonda ? sagoma.raggio : sagoma.forma == FormaMateria.Muro ? sagoma.larghezza / 2f : sagoma.lunghezza / 2f) * 1.15f));
            // Una roccia non cambia più forma: inutile ricalcolarla.
            bool roccia = freddo >= 1f;
            if (roccia && ferma) return;
            // Aperta la massa, si muovono solo le bolle: bastano venti forme al secondo.
            bool calma = aTerra > 1.1f && aTerra > sagoma.lunghezza / 10f;
            if (calma && !roccia && t >= ultimaForma && t - ultimaForma < 0.05f) return;
            ferma = roccia;
            ultimaForma = t;

            if (telo != null) { Allaga(aTerra, freddo); return; }
            gocce.Clear();
            if (t < getto.Arrivo) InVolo(Mathf.Max(0f, t));
            if (aTerra > 0f) ATerra(aTerra, freddo, arrivata);
            fluido.Prepara(gocce, Cella, oggetto.transform.rotation, sagoma, Mathf.SmoothStep(0f, 1f, (freddo - 0.45f) / 0.5f));
            daMostrare = true;
        }

        /// <summary>Da chiamare alla fine del fotogramma: mostra la forma preparata, se il conto ha avuto il tempo di finire.</summary>
        public void Mostra()
        {
            if (!daMostrare) return;
            fluido.Finisci();
            daMostrare = false;
        }

        // ---------- in volo ----------

        void InVolo(float t)
        {
            float testa = getto.Testa(t), coda = getto.Coda(t), distanza = Vector3.Distance(getto.da, getto.a);
            float lungo = (testa - coda) * distanza, tirato = Mathf.Clamp01(lungo / (massa * 5f));
            // Il volume resta lo stesso: più si allunga, più si assottiglia.
            float raggio = massa * Mathf.Sqrt(massa * 1.33f / (lungo + massa * 1.33f));
            float svuota = 1f - Mathf.Clamp01((t - getto.Volo) / (getto.Arrivo - getto.Volo)) * 0.35f;
            for (int i = 0; i < Corpo; i++)
            {
                float u = i / (Corpo - 1f), s = Mathf.Lerp(coda, testa, u);
                // Testa grossa, corpo sottile, un nodo in coda.
                float profilo = Mathf.Lerp(1f, 0.68f + 1.05f * Mathf.Pow(u, 5f) + 0.42f * Mathf.Pow(1f - u, 7f), tirato);
                float nodi = 1f + 0.16f * tirato * Mathf.Sin(u * 17f + seme * 9f - t * 14f);
                Vector3 p = getto.Punto(s);
                float vibra = tirato * Mathf.Sin(u * Mathf.PI);
                p += lato * (vibra * 0.2f * Mathf.Sin(u * 7f - t * 19f + seme)) + Vector3.down * (vibra * (0.1f + lungo * 0.035f));
                // Appena uscita dalla mano è ancora piccola: cresce mentre parte.
                gocce.Add(new Goccia(p, raggio * profilo * nodi * svuota * Mathf.Lerp(0.55f, 1f, t / 0.12f)));
            }
            // Stille che si staccano dal ventre e cadono.
            for (int i = 0; i < Stille; i++)
            {
                float nasce = getto.Volo * Mathf.Lerp(0.35f, 0.95f, Caso(i, 2f)), da = t - nasce;
                if (da < 0f) continue;
                Vector3 p = getto.Punto(Mathf.Lerp(getto.Coda(nasce), getto.Testa(nasce), Mathf.Lerp(0.2f, 0.8f, Caso(i, 3f)))) + Vector3.down * (0.38f + 6f * da * da);
                float sopra = p.y - getto.a.y;
                gocce.Add(new Goccia(p, massa * 0.16f * Mathf.Clamp01(sopra * 4f + 0.3f)));
            }
        }

        // ---------- a terra ----------

        Vector3 VersoPozza(int i, out float r)
        {
            r = Mathf.Sqrt((i + 0.5f) / pozza);
            float a = i * 2.39996f + seme * 6.28f;
            return davanti * Mathf.Cos(a) + lato * Mathf.Sin(a);
        }

        // Il terreno sotto la colata si misura una volta sola, quando tocca.
        void Misura()
        {
            misurata = true;
            for (int i = 0; i < Schizzi; i++) quoteSchizzi[i] = suolo(Schizzo(i, 0.7f, out _, out _));
            if (sagoma.forma != FormaMateria.Pozza) return;
            for (int i = 0; i < pozza; i++)
            {
                Vector3 verso = VersoPozza(i, out _);
                float r = sagoma.RaggioVerso(verso);
                // Dove la pozza è stata fermata da un vuoto, dal bordo colano dita lente.
                gocciola[i] = r > sagoma.raggio * 0.97f ? 0f : Mathf.Max(0f, sagoma.centro.y - suolo(sagoma.centro + verso * (r + 0.35f)));
            }
        }

        Vector3 Schizzo(int i, float via, out float sale, out float grande)
        {
            float a = (i + Caso(i, 4f) * 0.7f) / Schizzi * 6.2832f;
            sale = Mathf.Lerp(3f, 5.6f, Caso(i, 5f));
            grande = massa * Mathf.Lerp(0.13f, 0.27f, Caso(i, 6f));
            Vector3 fuori = davanti * (Mathf.Cos(a) * 1.3f) + lato * Mathf.Sin(a);
            return getto.a + fuori * (massa * 0.5f + via * Mathf.Lerp(2.6f, 4.6f, Caso(i, 7f)) * (0.6f + massa * 0.5f));
        }

        void ATerra(float t, float freddo, float arrivata)
        {
            if (!misurata) Misura();
            float si = Mathf.Clamp01(t / 0.12f), secondo = t - (getto.Arrivo - getto.Volo);
            // Quando arriva la coda la massa riceve un secondo colpo.
            float colpo = secondo > 0f ? Mathf.Exp(-5f * secondo) * Mathf.Sin(13f * secondo) : 0f;
            switch (sagoma.forma)
            {
                case FormaMateria.Pozza: Allarga(t, freddo, si, colpo); break;
                case FormaMateria.Blocco: Innalza(t, si, colpo); break;
                case FormaMateria.Muro: Schiera(t, si, colpo); break;
                case FormaMateria.Passerella: Scorri(t, freddo, si, arrivata); return;
            }
            // La corona di schizzi vola in fuori, ricade e si spegne: non si accumula, così la roccia resta dove si cammina.
            for (int i = 0; i < Schizzi; i++)
            {
                Schizzo(i, 0f, out float sale, out _);
                float dura = (sale + Mathf.Sqrt(Mathf.Max(0f, sale * sale + 32f * (getto.a.y - quoteSchizzi[i])))) / 16f, via = Mathf.Min(t, dura);
                Vector3 p = Schizzo(i, via, out _, out float grande);
                p.y = Mathf.Max(quoteSchizzi[i], getto.a.y + sale * via - 8f * via * via);
                float resta = 1f - Mathf.Clamp01((t - dura - 0.6f) / 1.4f);
                gocce.Add(new Goccia(p, grande * si * resta * (t >= dura ? 1.15f : 1f), t >= dura ? Mathf.Lerp(1f, 0.45f, Mathf.Clamp01((t - dura) * 9f)) : 1f));
            }
        }

        // ---------- pozza ----------

        void Allarga(float t, float freddo, float si, float colpo)
        {
            // Densa: si apre in fretta, passa un poco la misura e torna.
            float apre = 1f - Mathf.Exp(-4.2f * t) * Mathf.Cos(6.5f * t), alta = Mathf.Lerp(1.15f, 0.62f, Mathf.Clamp01(apre)) + colpo * 0.35f;
            for (int i = 0; i < pozza; i++)
            {
                Vector3 verso = VersoPozza(i, out float r);
                float limite = sagoma.RaggioVerso(verso), g = massa * Mathf.Lerp(0.74f, 0.44f, r) * si * (0.92f + 0.16f * Caso(i));
                float lobo = 1f + 0.05f * Mathf.Sin(i * 1.7f + seme * 9f);
                Vector3 p = sagoma.centro + verso * Mathf.Min(limite - g * 0.5f, sagoma.raggio * r * lobo * apre);
                gocce.Add(new Goccia(p + Vector3.up * g * 0.12f, g, alta));
                if (gocciola[i] <= 0.2f || r < 0.6f) continue;
                float lunga = Mathf.Min(gocciola[i], massa * Mathf.Lerp(0.5f, 1.3f, Caso(i, 12f))) * Mathf.Clamp01((t - 0.2f) / 1.6f);
                Vector3 fuori = sagoma.centro + verso * limite;
                for (int d = 1; d <= 4; d++) gocce.Add(new Goccia(fuori + Vector3.down * (lunga * d / 4f), massa * (d == 4 ? 0.2f : 0.15f), 1.3f));
            }
            // Il mucchio al centro cede piano sotto il suo peso.
            float mucchio = Mathf.Exp(-2.1f * t) + 0.12f;
            gocce.Add(new Goccia(sagoma.centro + Vector3.up * massa * 0.35f * mucchio, massa * (0.55f + 0.6f * mucchio) * si, 0.85f + colpo * 0.5f));
            Bolli(t, freddo, sagoma.centro, sagoma.raggio * 0.4f, massa * 0.36f, massa * 0.3f);
        }

        // Bolle lente finché è liquida.
        void Bolli(float t, float freddo, Vector3 centro, float largo, float alto, float grande)
        {
            float viva = Mathf.Clamp01(1f - freddo * 1.9f) * Mathf.Clamp01(t - 0.5f);
            if (viva <= 0f) return;
            for (int i = 0; i < Bolle; i++)
            {
                float giro = t / Mathf.Lerp(0.7f, 1.2f, Caso(i, 8f)) + Caso(i, 9f), fase = Mathf.Repeat(giro, 1f);
                int volta = Mathf.FloorToInt(giro);
                float a = Caso(i + volta * 13, 10f) * 6.2832f, r = Mathf.Sqrt(Caso(i + volta * 13, 11f)) * largo;
                float gonfia = fase < 0.85f ? Mathf.Sin(fase / 0.85f * Mathf.PI * 0.5f) : 1f - (fase - 0.85f) / 0.15f;
                gocce.Add(new Goccia(centro + new Vector3(Mathf.Cos(a) * r, alto, Mathf.Sin(a) * r), grande * gonfia * viva));
            }
        }

        // ---------- blocco e muro ----------

        // Prima si raccoglie, poi sale di scatto e si assesta con un piccolo rimbalzo.
        static float Sale(float t) => t < 0.1f ? 0.12f * t / 0.1f : 0.12f + 0.88f * (1f - Mathf.Exp(-5.5f * (t - 0.1f)) * Mathf.Cos(9f * (t - 0.1f)));

        void Innalza(float t, float si, float colpo)
        {
            int piani = Mathf.Clamp(Mathf.RoundToInt(sagoma.altezza / 0.28f), 2, 9), lati = Mathf.Clamp(Mathf.RoundToInt(sagoma.raggio * 6f), 6, 12);
            float g = Mathf.Min(sagoma.raggio * 0.46f, 0.6f), alto = Mathf.Max(0.05f, sagoma.altezza - g * 0.5f) * Sale(t), largo = (sagoma.raggio - g * 0.62f) * (1f + colpo * 0.15f);
            for (int l = 0; l < piani; l++)
            {
                float u = l / (piani - 1f);
                Vector3 asse = sagoma.centro + Vector3.up * (alto * u);
                gocce.Add(new Goccia(asse, g * 1.3f * si, l == piani - 1 ? 0.55f : 1f));
                for (int i = 0; i < lati; i++)
                {
                    float a = (i + l * 0.5f) / lati * 6.2832f + seme * 6f;
                    Vector3 p = asse + (davanti * Mathf.Cos(a) + lato * Mathf.Sin(a)) * (largo * (0.95f + 0.08f * Caso(i + l * 7, 13f)));
                    // La cima resta piana: ci si deve poter salire.
                    gocce.Add(new Goccia(p, g * si, l == piani - 1 ? 0.6f : 1f));
                }
            }
        }

        void Schiera(float t, float si, float colpo)
        {
            const int Piani = 7;
            int file = Mathf.Clamp(Mathf.RoundToInt(sagoma.larghezza * 2.1f), 7, 22);
            float mezzo = sagoma.larghezza / 2f - 0.4f;
            for (int f = 0; f < file; f++)
            {
                float u = f / (file - 1f) * 2f - 1f;
                // Si alza dal centro verso i lati, come una tenda tirata su.
                float sale = Sale(Mathf.Max(0f, t - Mathf.Abs(u) * 0.22f)) * Mathf.Clamp01(t * 8f - Mathf.Abs(u) * 0.8f);
                Vector3 piede = sagoma.centro + lato * (u * mezzo) + davanti * (0.07f * Mathf.Sin(f * 2.1f + seme * 9f));
                piede.y = Mathf.Min(sagoma.centro.y, BaseMuro(u));
                float alto = Mathf.Max(0.1f, sagoma.centro.y + sagoma.altezza - piede.y - 0.25f) * sale;
                for (int l = 0; l < Piani; l++)
                {
                    float v = l / (Piani - 1f);
                    gocce.Add(new Goccia(piede + Vector3.up * (alto * v), massa * Mathf.Lerp(0.58f, 0.5f, v) * si * (1f + colpo * 0.12f), l == Piani - 1 ? 0.6f : 1.1f));
                }
            }
        }

        float BaseMuro(float u) => sagoma.Terreno(u * 0.5f + 0.5f);

        // ---------- passerella ----------

        // La testa avanza grossa e densa, il corpo dietro si abbassa e ondeggia.
        void Scorri(float t, float freddo, float si, float arrivata)
        {
            float lunga = Mathf.Min(arrivata, sagoma.lunghezza), mezzo = sagoma.larghezza / 2f;
            int file = Mathf.Max(2, Mathf.CeilToInt(lunga / 0.5f) + 1);
            for (int f = 0; f < file; f++)
            {
                float x = f / (file - 1f) * lunga, daTesta = lunga - x, davvero = Mathf.Clamp01(daTesta / 1.6f);
                bool inCorsa = lunga < sagoma.lunghezza - 0.01f;
                float testa = inCorsa ? 1f - davvero : 0f, onda = (1f - freddo) * 0.05f * Mathf.Sin(x * 2.3f - t * 5f);
                float largo = mezzo * (0.74f + 0.07f * Mathf.Sin(x * 1.9f + seme * 7f)) * Mathf.Lerp(1f, 0.6f, testa);
                Vector3 asse = sagoma.centro + davanti * Mathf.Clamp(x, 0.35f, Mathf.Max(0.35f, sagoma.lunghezza - 0.35f));
                asse.y = sagoma.Terreno(x / Mathf.Max(0.01f, sagoma.lunghezza)) + 0.12f + onda + testa * 0.28f;
                for (int i = -2; i <= 2; i++)
                    gocce.Add(new Goccia(asse + lato * (i * 0.5f * largo) + Vector3.down * (Mathf.Abs(i) * 0.05f), (0.52f + testa * 0.2f - Mathf.Abs(i) * 0.05f) * si, 0.8f + testa * 0.3f));
            }
            Bolli(t, freddo, sagoma.centro + davanti * lunga * 0.5f, 0.5f, 0.5f, 0.24f);
        }

        // ---------- altopiano ----------

        // Troppo grande per le gocce: è un telo che si gonfia dal centro, con il bordo spesso.
        Mesh Stendi()
        {
            punti = new Vector3[Raggi * (Cerchi + 1) + 1];
            var t = new List<int>(Raggi * Cerchi * 6);
            for (int a = 0; a < Raggi; a++)
            {
                int b = (a + 1) % Raggi;
                t.Add(0); t.Add(1 + a); t.Add(1 + b);
                for (int k = 0; k < Cerchi; k++)
                {
                    int q = 1 + k * Raggi, s = q + Raggi;
                    t.Add(q + a); t.Add(s + a); t.Add(s + b);
                    t.Add(q + a); t.Add(s + b); t.Add(q + b);
                }
            }
            var m = new Mesh { name = "Altopiano", hideFlags = HideFlags.DontSave };
            m.vertices = punti;
            m.SetTriangles(t, 0);
            return m;
        }

        void Allaga(float t, float freddo)
        {
            float apre = t <= 0f ? 0.02f : Mathf.Clamp01(1f - Mathf.Exp(-5f * t) * Mathf.Cos(5f * t)), viva = 1f - Mathf.SmoothStep(0f, 1f, (freddo - 0.4f) / 0.5f);
            float gonfio = t < 0f ? 0f : Mathf.Clamp01(t / 0.25f) * (1f + 0.5f * Mathf.Exp(-3f * t));
            for (int a = 0; a < Raggi; a++)
            {
                float giro = a * 6.28318f / Raggi;
                Vector3 d = davanti * Mathf.Cos(giro) + lato * Mathf.Sin(giro);
                float r = sagoma.RaggioVerso(d) * apre;
                for (int k = 0; k <= Cerchi; k++)
                {
                    // Gli anelli si infittiscono verso il bordo, dove la forma cambia di più.
                    float u = 1f - Mathf.Pow(1f - (k + 1f) / (Cerchi + 1f), 1.6f);
                    Vector3 p = d * (r * u);
                    float alto = sagoma.altezza * Mathf.Clamp01((r - r * u) / sagoma.Rampa) * gonfio;
                    float onde = Mathf.Sin(p.x * 1.3f + t * 1.9f + seme * 9f) * Mathf.Sin(p.z * 1.6f - t * 1.5f) * 0.13f * viva;
                    float labbro = Mathf.Exp(-Mathf.Pow((r - r * u - 1.2f) * 1.3f, 2f)) * 0.16f * viva;
                    float gobba = 0.03f * Mathf.Sin(p.x * 2.7f + p.z * 1.1f) * Mathf.Sin(p.z * 3.1f - p.x * 0.7f);
                    p.y = k == Cerchi ? -0.06f : alto + (onde + labbro + gobba) * Mathf.Clamp01(alto * 3f);
                    punti[1 + k * Raggi + a] = p;
                }
            }
            punti[0] = Vector3.up * (sagoma.altezza * gonfio);
            telo.vertices = punti;
            telo.RecalculateNormals();
            telo.RecalculateBounds();
        }

        /// <summary>Un punto a caso sulla superficie, nel mondo: da lì partono i sassi quando crolla.</summary>
        public Vector3 PuntoACaso()
        {
            Mesh m = Superficie;
            if (m.vertexCount == 0) return sagoma.centro;
            if (vertici == null || vertici.Count != m.vertexCount) m.GetVertices(vertici ??= new List<Vector3>());
            return oggetto.transform.TransformPoint(vertici[Random.Range(0, vertici.Count)]);
        }
        List<Vector3> vertici;

        public void Distruggi()
        {
            fluido?.Distruggi();
            foreach (Object o in new Object[] { telo, materiale, oggetto })
                if (o != null) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
        }
    }
}
