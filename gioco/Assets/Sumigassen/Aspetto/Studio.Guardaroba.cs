using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;

namespace Sumi.Aspetto
{
    // Il manichino snodato sulla scrivania, e il disegnatore che lo copia sul foglio finché il personaggio non si alza e va sullo scaffale.
    public partial class Studio
    {
        static readonly Vector3 PostoManichino = new(1.5f, 0.783f, 0.66f);
        const float ScalaManichino = 0.25f, CampoLargo = 47f, CampoStretto = 27f;
        static readonly Capo[] Nudo = { };

        Transform postoManichino;
        Figura manichino;
        Sottoclasse manichinoChi;
        int manichinoAspetto = -1;
        Abito manichinoAbito;
        bool manichinoVestito, sulManichino, occhioAcceso;
        int inquadra;
        float giraManichino, giraVoluto;

        /// <summary>Avvicina la telecamera al manichino e lo veste. Va chiamato finché il guardaroba resta aperto.</summary>
        public void Personalizza(Sottoclasse chi, int aspetto, Abito abito)
        {
            sulManichino = true;
            if (manichino != null && manichinoVestito && manichinoChi == chi && manichinoAspetto == aspetto && manichinoAbito.Equals(abito)) return;
            (manichinoChi, manichinoAspetto, manichinoAbito, manichinoVestito) = (chi, aspetto, abito, true);
            RifaiManichino();
        }

        /// <summary>Il guardaroba è chiuso: il manichino torna di legno nudo.</summary>
        public void LasciaManichino()
        {
            if (!sulManichino) return;
            sulManichino = manichinoVestito = false;
            (giraVoluto, inquadra) = (0f, 0);
            RifaiManichino();
        }

        public void GiraManichino(float gradi) => giraVoluto += gradi;

        /// <summary>Che cosa guardare da vicino: 0 tutto, 1 il viso, 2 il busto, 3 le gambe, 4 la schiena, 5 le mani.</summary>
        public void Inquadra(int cosa)
        {
            inquadra = cosa;
            giraVoluto = giraManichino + Mathf.DeltaAngle(giraManichino, cosa == 4 ? 165f : 0f);
        }

        void RifaiManichino()
        {
            if (postoManichino == null)
            {
                postoManichino = new GameObject("Manichino").transform;
                postoManichino.SetParent(transform, false);
                postoManichino.localPosition = PostoManichino;
                postoManichino.localScale = Vector3.one * ScalaManichino;
            }
            manichino?.Distruggi();
            manichino = new Figura(postoManichino, inchiostro, manichinoChi, Mathf.Max(0, manichinoAspetto), manichinoVestito ? manichinoAbito : new Abito().Con(Capo.Corporatura, 1).Con(Capo.Pelle, 1), manichinoVestito ? null : Nudo, diLegno: true);
            manichino.Contorna(Tavolozza.China, 0.0034f);
            PosaManichino();
        }

        // Le braccia un poco aperte, come quelli veri: così si vede ogni pezzo.
        void PosaManichino()
        {
            manichino.radice.localRotation = Quaternion.Euler(0f, 196f + giraManichino, 0f);
            new Posa
            {
                punta = new Vector2(42f, 26f), spallaS = new Vector3(-6f, 0f, -20f), gomitoS = new Vector3(-16f, 0f, 0f), spallaD = new Vector3(-6f, 0f, 20f), gomitoD = new Vector3(-16f, 0f, 0f),
                testa = new Vector3(-3f, 0f, 0f), ancaS = new Vector3(0f, 0f, -2f), ancaD = new Vector3(0f, 0f, 2f)
            }.Applica(manichino);
        }

        // La telecamera va dove serve senza scatti. La prima volta che si accende è già al suo posto.
        void Vai(Vector3 da, Quaternion giro, float campo, float rapida)
        {
            float t = occhioAcceso ? 1f - Mathf.Exp(-rapida * Time.unscaledDeltaTime) : 1f;
            Transform o = occhio.transform;
            o.localPosition = Vector3.Lerp(o.localPosition, da, t);
            o.localRotation = Quaternion.Slerp(o.localRotation, giro, t);
            occhio.fieldOfView = Mathf.Lerp(occhio.fieldOfView, campo, t);
            occhioAcceso = true;
        }

        void GuardaLaStanza(Vector3 respiro)
        {
            giraManichino = Mathf.Lerp(giraManichino, giraVoluto, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
            if (manichino == null) RifaiManichino();
            if (!sulManichino) { Vai(Dietro + respiro, Quaternion.LookRotation(Avanti - Dietro - respiro), CampoLargo, 4.5f); return; }
            PosaManichino();
            // Sempre da dietro la spalla di chi disegna: il foglio con le scelte copre la sinistra, il manichino sta a destra.
            (float quota, float lontano) = inquadra switch { 1 => (0.405f, 0.62f), 2 => (0.30f, 0.98f), 3 => (0.11f, 1.02f), 5 => (0.235f, 0.86f), _ => (0.225f, 1.62f) };
            Vector3 centro = PostoManichino + Vector3.up * quota, da = centro + new Vector3(-0.30f, 0.19f, -1f).normalized * lontano;
            Vai(da, Quaternion.LookRotation(centro - da) * Quaternion.Euler(0f, -14.6f, 0f), CampoStretto, 5f);
        }

        // ---------- dal manichino al foglio, e dal foglio allo scaffale ----------

        const float InizioLinee = 0.75f, FineLinee = 3.2f, FineColore = 4.1f, InPiedi = 4.75f, SulloScaffale = 5.55f, FineDisegno = 5.85f;

        Schizzo schizzo;
        Figura nato;
        Sottoclasse natoChi;
        float disegnaDa;

        /// <summary>Vero mentre il disegnatore copia il personaggio.</summary>
        public bool StaDisegnando => schizzo != null;

        /// <summary>Il disegnatore copia il personaggio sul foglio: linee, colore, e poi la figura si alza.</summary>
        public void Disegna(Sottoclasse chi, int aspetto, Abito abito)
        {
            SmettiDiDisegnare();
            LasciaManichino();
            disegno?.Cancella();
            schizzo = new Schizzo(foglio, LatoFoglio * 0.93f, inchiostro, chi, aspetto, abito);
            nato = new Figura(transform, inchiostro, chi, aspetto, abito);
            nato.Contorna(Tavolozza.China, 0.0042f);
            nato.Mostra(false);
            natoChi = chi;
            // La miniatura di prima lascia il posto a quella che sta per arrivare.
            if (miniature.TryGetValue((int)chi, out Transform posto)) posto.localScale = Vector3.zero;
            disegnaDa = Time.unscaledTime;
            Suoni.Fai("inizio", Camera.main != null ? Camera.main.transform.position : default, 0.4f);
        }

        /// <summary>Chi ha fretta salta alla fine.</summary>
        public void SaltaIlDisegno() { if (StaDisegnando) FinitoDiDisegnare(); }

        void SmettiDiDisegnare()
        {
            if (schizzo != null && miniature.TryGetValue((int)natoChi, out Transform posto)) posto.localScale = Vector3.one;
            schizzo?.Distruggi();
            nato?.Distruggi();
            schizzo = null;
            nato = null;
        }

        void FinitoDiDisegnare()
        {
            SmettiDiDisegnare();
            if (miniature.TryGetValue((int)natoChi, out Transform posto) && posto.gameObject.activeSelf) Statuina((int)natoChi);
            NuovoSchizzo();
        }

        void DisegnaIlPersonaggio()
        {
            float t = Time.unscaledTime - disegnaDa;
            if (t >= FineDisegno) { FinitoDiDisegnare(); return; }

            Vector3 sopra = CentroFoglio + new Vector3(0.06f, 0.86f, -0.40f), scaffale = new(0.86f, 1.72f, -0.75f);
            bool via = t > InPiedi;
            Vai(via ? scaffale : sopra, via ? Quaternion.LookRotation(new Vector3(0.9f, 1.72f, 1.8f) - scaffale) : Quaternion.LookRotation(CentroFoglio - sopra), CampoLargo, via ? 5f : 6f);

            // La mano parte piano, corre sulle linee e rallenta alla fine.
            float linee = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(InizioLinee, FineLinee, t)), tinta = Mathf.InverseLerp(FineLinee - 0.15f, FineColore, t), su = Mathf.InverseLerp(FineColore, InPiedi, t);
            Vector3 punta = schizzo.Avanza(linee, tinta, Mathf.Clamp01(su * 5f));
            // Mentre stende il colore va avanti e indietro, poi si toglie di mezzo.
            if (t > FineLinee) punta = new Vector3(Mathf.Sin(t * 17f) * 0.09f, 0.003f, Mathf.Lerp(0.2f, -0.22f, tinta));
            Muovi(Vector3.Lerp(punta, new Vector3(0.46f, 0.10f, -0.34f), Morbido(FineColore - 0.12f, FineColore + 0.25f, t)), 0f);
            busto.localRotation = Quaternion.Euler(3f, Mathf.Sin(t * 2f) * 1.2f, 0f);
            testa.localRotation = Quaternion.Euler(26f, 8f, -4f);

            if (su <= 0f) return;
            nato.Mostra(true);
            // Prima è piatto sul foglio, poi prende corpo mentre si alza sui piedi.
            float alza = 1f - Mathf.Pow(1f - su, 3f), rimbalzo = 1f + Mathf.Sin(Mathf.Clamp01(su * 1.2f) * Mathf.PI) * 0.12f, volo = Mathf.InverseLerp(InPiedi, SulloScaffale, t);
            Quaternion sdraiato = Quaternion.LookRotation(Vector3.up, Vector3.forward), inPiedi = Quaternion.LookRotation(Vector3.back, Vector3.up);
            Vector3 piedi = CentroFoglio + schizzo.Piedi + Vector3.up * 0.004f;
            bool haPosto = miniature.TryGetValue((int)natoChi, out Transform posto) && posto.gameObject.activeSelf;
            Vector3 arrivo = haPosto ? posto.localPosition + Vector3.up * 0.018f : piedi;
            Posa.Tra(Posa.Guardia(volo > 0f ? Time.unscaledTime * 1.6f : 0.4f, Stili.Di(natoChi).mosse != Mosse.Pugni), Posa.InAria(volo < 0.5f ? 4f : -4f), haPosto ? Mathf.Clamp01(volo * 6f) * Mathf.Clamp01((1f - volo) * 6f) : 0f).Applica(nato);
            Transform r = nato.radice;
            r.localPosition = Vector3.Lerp(piedi, arrivo, Mathf.SmoothStep(0f, 1f, volo)) + Vector3.up * (Mathf.Sin(volo * Mathf.PI) * (haPosto ? 0.42f : 0.05f));
            r.localRotation = Quaternion.Slerp(sdraiato, inPiedi, alza) * Quaternion.Euler(0f, haPosto ? volo * 360f : 0f, 0f);
            float scala = Mathf.Lerp(schizzo.Scala, 0.205f, volo) * rimbalzo * (haPosto ? 1f : 1f - volo);
            nato.Scala(new Vector3(scala, scala, scala * Mathf.Lerp(0.03f, 1f, Mathf.Clamp01(alza * 1.4f))));
            if (volo > 0f && volo < 1f && Time.unscaledTime > prossimaGoccia)
            {
                prossimaGoccia = Time.unscaledTime + 0.03f;
                Scintille.Goccia(r.position + Vector3.up * 0.12f, Random.insideUnitSphere * 0.25f, Random.value < 0.5f ? Tavolozza.China : Stili.Di(natoChi).effetto, 0.011f, 0.3f);
            }
        }
    }
}
