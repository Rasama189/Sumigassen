using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sumi.Prototipo
{
    /// <summary>
    /// Una stanza vuota per giudicare il movimento della lava. Non c'è rete né combattimento:
    /// si punta, si lancia, si versa l'acqua e si cambia la materia con i cursori.
    /// </summary>
    public class ProvaLava : MonoBehaviour
    {
        const float Dura = 20f;
        const int Massime = 6;
        static readonly Vector3 Mano = new(0.2f, 1.35f, 0.8f);

        [SerializeField] Shader inchiostro, materia, velo;
        [SerializeField] Camera occhio;
        [SerializeField] UIDocument documento;

        sealed class Lancio
        {
            public Colata colata;
            public float t = -Colata.Carica, acqua = float.PositiveInfinity;
            public bool toccata;
        }

        sealed class Sbuffo { public Transform corpo; public Vector3 da, verso; public float nato, dura, grande; }

        readonly List<Lancio> lanci = new();
        readonly List<Sbuffo> vapore = new();
        Figura mago, bersaglio;
        Transform chi, altro, mirino;
        Material nuvola, segno;
        Posa attuale;
        Vector3 mira = new(0f, 0f, 10f);
        float ora, scossa, tenuta = 0.55f, velocita = 22f, massa = 0.72f, ritmo = 1f, giro, fotogrammi = 60f;
        int vista;
        Label stato;
        VisualElement pannello;

        /// <summary>Per le prove automatiche: quante colate ci sono e quanto è fluida la scena.</summary>
        public int Colate => lanci.Count;
        public float AlSecondo => fotogrammi;

        void Start()
        {
            chi = new GameObject("Mago").transform;
            mago = new Figura(chi, inchiostro, Sottoclasse.Lava);
            altro = new GameObject("Bersaglio").transform;
            altro.SetPositionAndRotation(new Vector3(0f, 0f, 13f), Quaternion.Euler(0f, 180f, 0f));
            bersaglio = new Figura(altro, inchiostro, Sottoclasse.Ghiaccio);
            foreach (Figura f in new[] { mago, bersaglio }) f.Contorna(Tavolozza.China, 0.014f);
            attuale = Posa.Guardia(0f, false);

            nuvola = new Material(inchiostro);
            nuvola.SetColor("_BaseColor", new Color(0.96f, 0.97f, 0.98f));
            nuvola.SetColor("_Ombra", new Color(0.78f, 0.82f, 0.9f));
            nuvola.SetFloat("_Spessore", 0.01f);
            segno = new Material(velo);
            segno.SetColor("_BaseColor", Tavolozza.Sigillo.ConAlfa(0.8f));
            mirino = Forme.Pezzo(new GameObject("Mirino").transform, "Cerchio", Forme.Anello, segno, Vector3.up * 0.05f, Vector3.one * 0.7f).parent;
            Interfaccia();
            string[] righe = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(righe, "-misura");
            if (i >= 0 && i + 1 < righe.Length) StartCoroutine(Misura(righe[i + 1]));
        }

        // Sei colate una dopo l'altra: scrive quanto sono durati i fotogrammi e chiude.
        System.Collections.IEnumerator Misura(string dove)
        {
            QualitySettings.vSyncCount = 0;
            yield return new WaitForSecondsRealtime(2f);
            var tempi = new List<float>();
            for (float inizio = Time.unscaledTime, prossima = 0f; Time.unscaledTime - inizio < 7f;)
            {
                float da = Time.unscaledTime - inizio;
                if (lanci.Count < Massime && da >= prossima) { Lancia(new Vector3(-10f + lanci.Count * 4f, 0f, 9f)); prossima = da + 0.62f; }
                tempi.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }
            tempi.Sort();
            System.IO.File.WriteAllText(dove, $"mediana {tempi[tempi.Count / 2]:0.0} ms, peggiore 1% {tempi[(int)(tempi.Count * 0.99f)]:0.0} ms, {tempi.Count / 7} al secondo");
            Application.Quit();
        }

        void OnDestroy()
        {
            foreach (Lancio l in lanci) l.colata.Distruggi();
            Destroy(nuvola);
            Destroy(segno);
        }

        void Update()
        {
            float dt = Time.deltaTime * ritmo;
            ora += dt;
            fotogrammi = Mathf.Lerp(fotogrammi, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            Comandi();
            Muovi(dt);
            Anima(dt);
            Sbuffa(dt);
            Inquadra();
        }

        // ---------- comandi ----------

        void Comandi()
        {
            Mouse mouse = Mouse.current;
            Keyboard tasti = Keyboard.current;
            if (mouse != null)
            {
                Vector2 dove = mouse.position.ReadValue();
                Ray raggio = occhio.ScreenPointToRay(dove);
                if (raggio.direction.y < -0.01f)
                {
                    Vector3 p = raggio.GetPoint(-raggio.origin.y / raggio.direction.y);
                    mira = new Vector3(Mathf.Clamp(p.x, -13f, 13f), 0f, Mathf.Clamp(p.z, -10f, 20f));
                }
                if (mouse.leftButton.wasPressedThisFrame && !SulPannello(dove)) Lancia(mira);
                if (mouse.rightButton.isPressed) giro += mouse.delta.ReadValue().x * 0.25f;
            }
            if (tasti == null) return;
            if (tasti.spaceKey.wasPressedThisFrame) Lancia(mira);
            if (tasti.aKey.wasPressedThisFrame) Acqua();
            if (tasti.vKey.wasPressedThisFrame) CambiaVista();
            if (tasti.cKey.wasPressedThisFrame) Pulisci();
            if (tasti.escapeKey.wasPressedThisFrame) Application.Quit();
        }

        bool SulPannello(Vector2 schermo)
        {
            Vector2 p = RuntimePanelUtils.ScreenToPanel(pannello.panel, new Vector2(schermo.x, Screen.height - schermo.y));
            return pannello.worldBound.Contains(p);
        }

        public void Lancia(Vector3 dove)
        {
            // Un lancio alla volta: finché la massa è in mano non se ne raccoglie un'altra.
            if (lanci.Exists(l => l.t < 0f)) return;
            if (lanci.Count >= Massime) { lanci[0].colata.Distruggi(); lanci.RemoveAt(0); }
            Vector3 verso = dove - chi.position;
            verso.y = 0f;
            if (verso.sqrMagnitude > 0.04f) chi.rotation = Quaternion.LookRotation(verso);
            lanci.Add(new Lancio { colata = new Colata(materia, new Getto(chi.TransformPoint(Mano), dove, tenuta, velocita), massa, Random.value) });
        }

        public void Acqua()
        {
            foreach (Lancio l in lanci)
            {
                float aTerra = l.t - l.colata.Getto.Volo;
                if (!float.IsPositiveInfinity(l.acqua) || Raffredda.Freddo(aTerra) >= 1f) continue;
                l.acqua = aTerra;
                if (aTerra > 0f) Vapora(l.colata);
            }
        }

        public void Pulisci()
        {
            foreach (Lancio l in lanci) l.colata.Distruggi();
            lanci.Clear();
        }

        void CambiaVista() { vista = (vista + 1) % 3; giro = 0f; }

        // ---------- ogni fotogramma ----------

        void Muovi(float dt)
        {
            for (int i = lanci.Count - 1; i >= 0; i--)
            {
                Lancio l = lanci[i];
                l.t += dt;
                l.colata.Aggiorna(l.t, l.acqua);
                if (!l.toccata && l.t >= l.colata.Getto.Volo)
                {
                    l.toccata = true;
                    scossa = 0.2f;
                    if (!float.IsPositiveInfinity(l.acqua)) Vapora(l.colata);
                }
                if (l.t < l.colata.Getto.Volo + Raffredda.Liquida + Raffredda.Crosta + Dura) continue;
                l.colata.Distruggi();
                lanci.RemoveAt(i);
            }
        }

        void Anima(float dt)
        {
            Posa voluta = Posa.Guardia(ora, false);
            float rapida = 10f;
            Lancio ultimo = lanci.Count > 0 ? lanci[^1] : null;
            if (ultimo != null && ultimo.t < ultimo.colata.Getto.Distacco + 0.12f)
            {
                (Posa carica, Posa colpo) = Posa.DiSpell(Posa.Gesto.Lancia);
                (voluta, rapida) = ultimo.t < -0.05f ? (carica, 14f) : (colpo, 40f);
            }
            attuale = Posa.Tra(attuale, voluta, 1f - Mathf.Exp(-rapida * dt));
            attuale.Applica(mago);
            Posa.Guardia(ora + 0.7f, true).Applica(bersaglio);
            mirino.position = mira;
            stato.text = ultimo == null ? "Clicca per lanciare" : Racconta(ultimo);
        }

        static string Racconta(Lancio l)
        {
            Getto g = l.colata.Getto;
            if (l.t < 0f) return "Si raccoglie nella mano";
            if (l.t < g.Distacco) return "La testa parte, la coda resta in mano";
            if (l.t < g.Arrivo) return "La coda viene risucchiata";
            float aTerra = l.t - g.Volo;
            return Raffredda.FaseDi(Raffredda.Freddo(aTerra, l.acqua)) switch
            {
                FaseMateria.Liquida => $"Liquida: brucia ({aTerra:0.0} s)",
                FaseMateria.Crosta => $"Crosta: brucia meno e rallenta ({aTerra:0.0} s)",
                _ => "Roccia: ci si cammina sopra"
            };
        }

        void Inquadra()
        {
            scossa = Mathf.MoveTowards(scossa, 0f, Time.unscaledDeltaTime * 0.7f);
            (Vector3 da, Vector3 a) = vista switch
            {
                0 => (new Vector3(1.6f, 3.6f, -6f), new Vector3(0f, 0.9f, 6f)),
                1 => (new Vector3(-13f, 3.4f, 5f), new Vector3(0f, 1f, 5.5f)),
                _ => (new Vector3(-1.5f, 2.6f, 18f), new Vector3(0f, 1f, 4f))
            };
            var perno = new Vector3(0f, 0f, 5f);
            Quaternion q = Quaternion.Euler(0f, giro, 0f);
            occhio.transform.position = perno + q * (da - perno);
            occhio.transform.LookAt(perno + q * (a - perno));
            occhio.transform.position += occhio.transform.rotation * new Vector3(Mathf.PerlinNoise(ora * 34f, 0f) - 0.5f, Mathf.PerlinNoise(0f, ora * 34f) - 0.5f) * scossa * 2f;
        }

        // ---------- vapore ----------

        void Vapora(Colata c)
        {
            for (int i = 0; i < 26; i++)
            {
                Vector2 p = Random.insideUnitCircle * c.RaggioPozza * 1.1f;
                Transform corpo = Forme.Pezzo(transform, "Vapore", Forme.Uovo, nuvola);
                vapore.Add(new Sbuffo
                {
                    corpo = corpo, da = c.Getto.a + new Vector3(p.x, 0.3f, p.y), verso = new Vector3(p.x * 0.35f, Random.Range(1.2f, 2.6f), p.y * 0.35f),
                    nato = ora + Random.value * 0.35f, dura = Random.Range(1.4f, 3f), grande = Random.Range(0.35f, 0.85f)
                });
            }
        }

        void Sbuffa(float dt)
        {
            for (int i = vapore.Count - 1; i >= 0; i--)
            {
                Sbuffo s = vapore[i];
                float k = (ora - s.nato) / s.dura;
                if (k >= 1f) { Destroy(s.corpo.gameObject); vapore.RemoveAt(i); continue; }
                k = Mathf.Max(0f, k);
                s.corpo.position = s.da + s.verso * (1f - Mathf.Pow(1f - k, 2f)) * 1.3f;
                s.corpo.localScale = Vector3.one * (s.grande * Mathf.Min(1f, k * 7f) * (1f - k * k));
            }
        }

        // ---------- pannello ----------

        void Interfaccia()
        {
            VisualElement radice = documento.rootVisualElement;
            pannello = new VisualElement();
            VisualElement p = pannello;
            p.style.position = Position.Absolute;
            p.style.left = p.style.top = 24;
            p.style.width = 400;
            p.style.paddingLeft = p.style.paddingRight = 20;
            p.style.paddingTop = p.style.paddingBottom = 16;
            p.style.backgroundColor = Tavolozza.Carta;
            radice.Add(p);

            stato = Testo(p, "", 24, true);
            stato.style.height = 66;
            Cursore(p, "Allungamento", 0.15f, 0.9f, () => tenuta, v => tenuta = v);
            Cursore(p, "Velocità del lancio", 10f, 40f, () => velocita, v => velocita = v);
            Cursore(p, "Quantità di lava", 0.4f, 1.1f, () => massa, v => massa = v);
            Cursore(p, "Tempo (a sinistra: rallentatore)", 0.1f, 1f, () => ritmo, v => ritmo = v);
            Bottone(p, "Acqua sopra (A)", Acqua);
            Bottone(p, "Cambia vista (V)", CambiaVista);
            Bottone(p, "Pulisci (C)", Pulisci);
            Testo(p, "Clic o Spazio: lancia. Tasto destro: gira la vista. Esc: esci.", 16, false).style.marginTop = 10;
        }

        static Label Testo(VisualElement dove, string testo, int grande, bool forte)
        {
            var l = new Label(testo);
            l.style.fontSize = grande;
            l.style.color = Tavolozza.China;
            l.style.whiteSpace = WhiteSpace.Normal;
            if (forte) l.style.unityFontStyleAndWeight = FontStyle.Bold;
            dove.Add(l);
            return l;
        }

        static void Cursore(VisualElement dove, string nome, float min, float max, System.Func<float> leggi, System.Action<float> scrivi)
        {
            Testo(dove, nome, 17, false).style.marginTop = 8;
            var s = new Slider(min, max) { value = leggi(), focusable = false };
            s.style.height = 26;
            s.RegisterValueChangedCallback(e => scrivi(e.newValue));
            dove.Add(s);
        }

        static void Bottone(VisualElement dove, string nome, System.Action quando)
        {
            var b = new Button(quando) { text = nome, focusable = false };
            b.style.height = 42;
            b.style.fontSize = 19;
            b.style.marginTop = 8;
            b.style.marginLeft = b.style.marginRight = 0;
            b.style.backgroundColor = Tavolozza.China;
            b.style.color = Color.white;
            dove.Add(b);
        }
    }
}
