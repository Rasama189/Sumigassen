using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Ciò che si vede mentre un personaggio casta: la materia che si raccoglie, il segno d'inchiostro a terra,
    /// il rilascio, e come tutto si spezza se qualcuno lo ferma. Legge lo stato e non lo cambia mai.
    /// </summary>
    public sealed class Raccolta
    {
        const int Pezzi = 11;
        static readonly int QuantoId = Shader.PropertyToID("_Quanto"), LatiId = Shader.PropertyToID("_Lati"), GiroId = Shader.PropertyToID("_Giro"), RottoId = Shader.PropertyToID("_Rotto"), AlfaId = Shader.PropertyToID("_Alfa"),
            ColoreId = Shader.PropertyToID("_BaseColor"), CentroId = Shader.PropertyToID("_Centro"), ScorreId = Shader.PropertyToID("_Scorre"), SpessoreId = Shader.PropertyToID("_Spessore"), GranaId = Shader.PropertyToID("_Grana");

        /// <summary>Come si raccoglie: una massa che cola, pezzi che si uniscono, o luce che si addensa.</summary>
        enum Modo { Fluida, Solida, Luminosa }

        sealed class Lampo { public Transform corpo; public Material materiale; public float nato, dura, grande; public bool stella; }

        readonly Transform corpo;
        readonly Shader inchiostro, velo, materia;
        readonly Material segno, principale, alone;
        readonly Transform cerchio, nucleo;
        readonly Transform[] schegge = new Transform[Pezzi];
        readonly Fluido fluido;
        readonly Transform oggettoFluido;
        readonly List<Goccia> gocce = new(24);
        readonly List<Lampo> lampi = new();
        readonly Stile stile;
        readonly Modo modo;
        readonly bool lava, bande;
        readonly AudioSource voce;

        uint seguito, impatto, ultimaIstantanea;
        int spellSeguita;
        bool conosciuta;
        float rottoDa = -9f, prossimaScia, quantoPrima;
        Vector3 dove;

        /// <summary>Quanto è avanti il cast, da zero a uno. Meno di zero se non si sta castando.</summary>
        public float Quanto { get; private set; } = -1f;
        /// <summary>Dove sta la materia raccolta in questo momento.</summary>
        public Vector3 Mano { get; private set; }

        public Raccolta(Transform corpo, Sottoclasse chi, Shader inchiostro, Shader velo, Shader materia, Shader disegno)
        {
            this.corpo = corpo;
            this.inchiostro = inchiostro;
            this.velo = velo;
            this.materia = materia;
            stile = Stili.Di(chi);
            lava = chi == Sottoclasse.Lava;
            modo = lava ? Modo.Fluida : stile.materia switch
            {
                Materia.Acqua or Materia.Fango or Materia.Ombra or Materia.Fumo or Materia.Fuoco => Modo.Fluida,
                Materia.Cristallo or Materia.Roccia or Materia.Osso => Modo.Solida,
                _ => Modo.Luminosa
            };

            segno = new Material(disegno);
            segno.SetColor(ColoreId, stile.effetto);
            segno.SetFloat(LatiId, Schede.ElementoDi(chi) switch { Elemento.Fuoco => 3, Elemento.Acqua => 6, Elemento.Aria => 5, Elemento.Terra => 4, Elemento.Oscurita => 7, _ => 8 });
            cerchio = Forme.Pezzo(new GameObject("Segno").transform, "Cerchio", Forme.Disco, segno).parent;

            if (modo == Modo.Fluida)
            {
                bande = Peso.Molle(chi);
                principale = bande ? Peso.Pelle(materia, chi) : Pieno(stile.effetto, 0.35f);
                principale.SetFloat(SpessoreId, 0.014f);
                fluido = new Fluido();
                oggettoFluido = Forme.Pezzo(new GameObject("Raccolta").transform, "Massa", fluido.superficie, principale).parent;
            }
            else
            {
                principale = Pieno(modo == Modo.Solida ? stile.materiale : stile.chiaro, modo == Modo.Solida ? Mathf.Max(0.15f, stile.luce) : 1.2f);
                nucleo = new GameObject("Raccolta").transform;
                Mesh forma = stile.materia == Materia.Cristallo ? Forme.Cristallo : stile.materia is Materia.Roccia or Materia.Osso ? Forme.Roccia : Forme.Cristallo;
                for (int i = 0; i < Pezzi; i++) schegge[i] = Forme.Pezzo(nucleo, "Scheggia", forma, principale);
                if (modo == Modo.Luminosa)
                {
                    alone = new Material(velo);
                    alone.SetColor(ColoreId, stile.effetto.ConAlfa(0.4f));
                    Forme.Pezzo(nucleo, "Alone", Forme.Uovo, alone);
                }
            }
            voce = Suoni.Continuo(corpo, lava ? "carica.lava" : "carica." + stile.materia.ToString().ToLowerInvariant());
            Nascondi();
        }

        Material Pieno(Color c, float luce)
        {
            var m = new Material(inchiostro);
            m.SetColor(ColoreId, c);
            m.SetColor("_Ombra", new Color(0.62f, 0.6f, 0.75f));
            m.SetFloat("_Luce", luce);
            m.SetFloat(SpessoreId, 0.01f);
            return m;
        }

        float Caso(int i, float altro = 0f) => Mathf.Repeat(Mathf.Sin((i + 1) * 12.9898f + seguito % 997 * 0.71f + altro * 37.719f) * 43758.547f, 1f);

        // ---------- ogni fotogramma ----------

        /// <param name="mio">È il personaggio di chi guarda: solo per lui si muove la telecamera.</param>
        public void Aggiorna(Figura figura, in StatoAzione a, in StatoCombattente s, uint ora, float scala, bool siVede, bool mio)
        {
            Avanza();
            bool casta = a.StaCastando(ora);
            Mano = Punto(figura, a.azione > 0 ? AnimaFigura.GestoDi(Schede.Trova(a.azione)) : Posa.Gesto.Lancia, scala);
            // La prima volta si prende nota e basta: chi entra a metà non deve vedere scoppi vecchi.
            if (!conosciuta) { conosciuta = true; ultimaIstantanea = a.inizio; }

            if (casta)
            {
                if (seguito != a.inizio) { seguito = a.inizio; quantoPrima = 0f; if (siVede) Comincia(Schede.Trova(a.azione), mio); }
                impatto = a.impatto;
                spellSeguita = a.azione;
                ultimaIstantanea = a.inizio;
                Spell spell = Schede.Trova(a.azione);
                Quanto = Mathf.Clamp01((ora - a.inizio) / (float)Mathf.Max(1, a.impatto - a.inizio));
                dove = Punto(figura, AnimaFigura.GestoDi(spell), scala);
                if (siVede) Mostra(spell, mio); else Nascondi();
                return;
            }

            Quanto = -1f;
            if (seguito != 0)
            {
                Spell spell = Schede.Trova(spellSeguita);
                Nascondi();
                if (siVede)
                {
                    if (s.interrottoIstante > seguito) Spezza();
                    else if (a.azione == spellSeguita && a.inizio == seguito || ora >= impatto) Rilascia(spell, mio, 0.55f + 0.45f * Mathf.InverseLerp(1f, 2.5f, spell.cast));
                    else Sfuma();
                }
                seguito = 0;
            }
            if (a.azione > 0 && a.inizio != ultimaIstantanea && ora >= a.impatto)
            {
                ultimaIstantanea = a.inizio;
                Spell spell = Schede.Trova(a.azione);
                dove = Punto(figura, AnimaFigura.GestoDi(spell), scala);
                if (siVede && !spell.Castata) Rilascia(spell, mio, 0.3f);
            }
        }

        // Dove si raccoglie la forza dipende dal gesto.
        Vector3 Punto(Figura f, Posa.Gesto gesto, float scala)
        {
            Vector3 mezzo = (f.manoS.position + f.manoD.position) / 2f;
            return gesto switch
            {
                Posa.Gesto.Lancia => f.manoD.position + corpo.forward * 0.24f * scala,
                Posa.Gesto.SuDiSe => corpo.position + Vector3.up * 1.15f * scala + corpo.forward * 0.36f * scala,
                Posa.Gesto.Evoca => mezzo + Vector3.up * 0.4f * scala,
                _ => mezzo + Vector3.up * 0.22f * scala
            };
        }

        void Comincia(Spell spell, bool mio)
        {
            Suoni.Fai(spell.Ultimate ? "inizio.ultimate" : "inizio", dove, mio ? 0.7f : 1f);
        }

        void Mostra(Spell spell, bool mio)
        {
            float k = Quanto, potenza = spell.Ultimate ? 1f : Mathf.InverseLerp(0.6f, 2f, spell.cast) * 0.75f, grande = Mathf.Lerp(0.13f, 0.4f, potenza) * Mathf.Pow(k, 0.6f), t = Time.time;

            // Il segno a terra: più grande per le ultimate.
            cerchio.gameObject.SetActive(true);
            cerchio.position = corpo.position + Vector3.up * 0.05f;
            cerchio.localScale = Vector3.one * Mathf.Lerp(0.95f, 2.1f, spell.Ultimate ? 1f : potenza * 0.4f) * Mathf.Min(1f, 0.55f + k * 4f);
            segno.SetFloat(QuantoId, k);
            segno.SetFloat(GiroId, t * 0.5f + k * k * 2.5f);
            segno.SetFloat(RottoId, 0f);
            segno.SetFloat(AlfaId, Mathf.Clamp01(k * 12f));

            if (modo == Modo.Fluida) Massa(grande, k, t); else Schegge(grande, k, t);

            // Scie che corrono verso la mano, sempre più fitte.
            if (t >= prossimaScia)
            {
                prossimaScia = t + Mathf.Lerp(0.05f, 0.012f, k);
                Vector3 da = Random.onUnitSphere * Random.Range(0.7f, 1.4f) * (0.7f + potenza);
                Scintille.Goccia(dove + da, -da * 6.5f, Random.value < 0.25f ? Tavolozza.China : Random.value < 0.5f ? stile.effetto : stile.chiaro, Random.Range(0.05f, 0.1f), 0.15f);
            }
            // Un attimo prima di partire la mano lampeggia: chi guarda sa che è il momento.
            if (k >= 0.9f && quantoPrima < 0.9f) Stella(dove, grande * 4f, 0.12f, stile.chiaro);
            quantoPrima = k;
            if (mio && spell.Ultimate) Scossa.Dramma();
            Suoni.Regola(voce, Mathf.Lerp(0.25f, 0.9f, k) * (mio ? 0.7f : 1f), Mathf.Lerp(0.8f, 1.35f, k));
        }

        void Massa(float grande, float k, float t)
        {
            oggettoFluido.gameObject.SetActive(true);
            gocce.Clear();
            float batte = 1f + 0.07f * Mathf.Sin(t * 23f) * k;
            gocce.Add(new Goccia(dove, grande * batte));
            for (int i = 0; i < 4; i++)
            {
                float a = t * (2.2f + Caso(i)) + i * 1.57f;
                gocce.Add(new Goccia(dove + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 1.3f + i) * 0.8f, Mathf.Sin(a)) * grande * 0.62f, grande * 0.55f));
            }
            for (int i = 0; i < 7; i++)
            {
                float via = Mathf.Repeat(t * 1.9f + i / 7f, 1f);
                Vector3 da = Quaternion.Euler(Caso(i) * 360f, Caso(i, 1f) * 360f, 0f) * Vector3.forward;
                gocce.Add(new Goccia(dove + da * Mathf.Lerp(0.42f + grande, grande * 0.6f, via * via), Mathf.Max(0.03f, grande * 0.34f) * Mathf.Sin(via * Mathf.PI)));
            }
            // Troppo pesante per stare tutta in mano: qualche goccia cade.
            for (int i = 0; i < 3; i++)
            {
                float giu = Mathf.Repeat(t * 1.3f + i / 3f, 1f);
                gocce.Add(new Goccia(dove + new Vector3((Caso(i, 2f) - 0.5f) * grande, -grande * 0.7f - giu * giu * 1.1f, (Caso(i, 3f) - 0.5f) * grande), grande * 0.24f * (1f - giu)));
            }
            fluido.Aggiorna(gocce, Mathf.Max(0.034f, grande * 0.17f));
            if (!bande) return;
            principale.SetVector(CentroId, new Vector4(dove.x, dove.y, dove.z, 5f));
            principale.SetFloat(ScorreId, t * 1.6f);
            principale.SetFloat(GranaId, Mathf.Lerp(5f, 2.4f, Mathf.InverseLerp(0.08f, 0.4f, grande)));
        }

        void Schegge(float grande, float k, float t)
        {
            nucleo.gameObject.SetActive(true);
            nucleo.position = dove + (stile.materia == Materia.Lampo ? Random.insideUnitSphere * grande * 0.15f : default);
            nucleo.rotation = Quaternion.Euler(t * 40f, t * (90f + 260f * k * k), 0f);
            for (int i = 0; i < Pezzi; i++)
            {
                // I pezzi arrivano uno alla volta e si incastrano nel nucleo.
                float arriva = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(i / (float)Pezzi * 0.75f, i / (float)Pezzi * 0.75f + 0.22f, k));
                Vector3 verso = Quaternion.Euler(0f, i * 137.5f, 0f) * Quaternion.Euler(Mathf.Lerp(-80f, 80f, (i + 0.5f) / Pezzi), 0f, 0f) * Vector3.forward;
                Transform s = schegge[i];
                s.localPosition = verso * Mathf.Lerp(1.1f, grande * 0.5f, arriva);
                s.localRotation = Quaternion.FromToRotation(Vector3.up, verso);
                float g = Mathf.Max(0.05f, grande) * Mathf.Lerp(0.35f, 1f, arriva) * (0.75f + 0.5f * Caso(i));
                s.localScale = arriva <= 0f ? Vector3.zero : modo == Modo.Luminosa ? new Vector3(g * 0.22f, g * 1.1f, g * 0.22f) : stile.materia == Materia.Cristallo ? new Vector3(g * 0.5f, g * 1.15f, g * 0.5f) : Vector3.one * g * 0.62f;
            }
            // Più si carica, più scariche scappano dalla mano.
            if (stile.materia == Materia.Lampo && Random.value < Time.deltaTime * Mathf.Lerp(6f, 26f, k)) Folgori.Fai(inchiostro, dove, dove + Random.onUnitSphere * Mathf.Lerp(0.35f, 1.1f, k), 0.05f + 0.03f * k, 0.12f, 1);
            if (modo == Modo.Luminosa) nucleo.GetChild(Pezzi).localScale = Vector3.one * grande * (1.5f + 0.15f * Mathf.Sin(t * 30f));
        }

        void Nascondi()
        {
            if (Time.time - rottoDa > 0.4f) cerchio.gameObject.SetActive(false);
            if (oggettoFluido != null) oggettoFluido.gameObject.SetActive(false);
            if (nucleo != null) nucleo.gameObject.SetActive(false);
            Suoni.Regola(voce, 0f, 1f);
        }

        // ---------- come finisce ----------

        void Rilascia(Spell spell, bool mio, float forza)
        {
            if (spell.Ultimate) forza = 1.35f;
            Stella(dove, 1.1f + forza * 1.6f, 0.16f, stile.chiaro);
            Anello(corpo.position + Vector3.up * 0.06f, 1.2f + forza * 2.2f, 0.32f, stile.effetto);
            Vector3 avanti = spell.mira == ModoMira.SuDiSe ? Vector3.up : corpo.forward;
            int quante = Mathf.RoundToInt(10 + forza * 34);
            for (int i = 0; i < quante; i++)
                Scintille.Goccia(dove, (avanti + Random.insideUnitSphere * 0.75f) * Random.Range(4f, 7f + forza * 7f), i % 4 == 0 ? Tavolozza.China : i % 2 == 0 ? stile.effetto : stile.chiaro, Random.Range(0.06f, 0.1f + forza * 0.08f), Random.Range(0.15f, 0.34f));
            if (mio) { Scossa.Spingi(0.12f + forza * 0.4f); Scossa.Dai(0.03f + forza * 0.1f); }
            Suoni.Fai((spell.Ultimate ? "ultimate." : "lancio.") + (lava ? "lava" : stile.materia.ToString().ToLowerInvariant()), dove, 0.55f + forza * 0.45f, Random.Range(0.93f, 1.07f));
        }

        // Fermata dagli altri: la magia va in pezzi, e non deve sembrare nient'altro.
        void Spezza()
        {
            rottoDa = Time.time;
            cerchio.gameObject.SetActive(true);
            Stella(dove, 2.2f, 0.14f, Tavolozza.Difesa);
            Anello(corpo.position + Vector3.up * 1.1f, 1.8f, 0.28f, Tavolozza.Difesa);
            for (int i = 0; i < 54; i++)
                Scintille.Goccia(dove, Random.onUnitSphere * Random.Range(2.5f, 9f) + Vector3.up * 1.5f, i % 3 == 0 ? Tavolozza.Difesa : i % 3 == 1 ? Tavolozza.China : stile.effetto, Random.Range(0.07f, 0.2f), Random.Range(0.25f, 0.6f));
            Suoni.Fai("interrotto", dove);
        }

        void Sfuma()
        {
            for (int i = 0; i < 12; i++) Scintille.Goccia(dove, Random.insideUnitSphere * 2f + Vector3.down * 0.5f, stile.effetto, 0.08f, 0.3f);
            Suoni.Fai("annullato", dove, 0.7f);
        }

        void Stella(Vector3 p, float grande, float dura, Color colore)
        {
            if (OpzioniGioco.RiduciLampi) grande *= 0.45f;
            Material m = Pieno(colore, 1.6f);
            m.SetFloat(SpessoreId, 0f);
            Transform t = new GameObject("Stella").transform;
            t.position = p;
            t.rotation = Random.rotation;
            for (int i = 0; i < 4; i++) Forme.Pezzo(t, "Raggio", Forme.Cristallo, m, default, new Vector3(0.07f, 0.5f, 0.07f), new Vector3(i * 47f, i * 61f, i * 45f));
            Forme.Pezzo(t, "Cuore", Forme.Uovo, m, default, Vector3.one * 0.12f);
            lampi.Add(new Lampo { corpo = t, materiale = m, nato = Time.time, dura = dura, grande = grande, stella = true });
        }

        void Anello(Vector3 p, float grande, float dura, Color colore)
        {
            var m = new Material(velo);
            m.SetColor(ColoreId, colore.ConAlfa(0.85f));
            Transform t = Forme.Pezzo(new GameObject("Onda").transform, "Anello", Forme.Anello, m).parent;
            t.position = p;
            lampi.Add(new Lampo { corpo = t, materiale = m, nato = Time.time, dura = dura, grande = grande });
        }

        void Avanza()
        {
            float rotto = (Time.time - rottoDa) / 0.38f;
            if (rotto < 1f) segno.SetFloat(RottoId, Mathf.Clamp01(rotto));
            else if (Quanto < 0f && cerchio.gameObject.activeSelf) cerchio.gameObject.SetActive(false);
            for (int i = lampi.Count - 1; i >= 0; i--)
            {
                Lampo l = lampi[i];
                float k = (Time.time - l.nato) / l.dura;
                if (k >= 1f) { Object.Destroy(l.corpo.gameObject); Object.Destroy(l.materiale); lampi.RemoveAt(i); continue; }
                l.corpo.localScale = Vector3.one * l.grande * (l.stella ? Mathf.Sin(Mathf.Clamp01(k * 1.4f + 0.25f) * Mathf.PI) : 1f - Mathf.Pow(1f - k, 3f));
                if (!l.stella) l.materiale.SetFloat("_Sciolto", k);
            }
        }

        public void Distruggi()
        {
            foreach (Lampo l in lampi) { if (l.corpo != null) Object.Destroy(l.corpo.gameObject); Object.Destroy(l.materiale); }
            foreach (Transform t in new[] { cerchio, nucleo, oggettoFluido }) if (t != null) Object.Destroy(t.gameObject);
            foreach (Material m in new[] { segno, principale, alone }) if (m != null) Object.Destroy(m);
            fluido?.Distruggi();
            if (voce != null) Object.Destroy(voce.gameObject);
        }
    }
}
