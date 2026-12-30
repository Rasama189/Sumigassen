using System.Collections;
using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sumi.Prototipo
{
    /// <summary>
    /// Una stanza vuota per giudicare la lava: si lancia, si raffredda, si impila e ci si sale sopra.
    /// Non c'è rete né combattimento.
    /// </summary>
    public class ProvaLava : MonoBehaviour
    {
        const float Dura = 20f, AltezzaMassima = 6f, Lontano = 18f;
        /// <summary>Con le regole del gioco conta solo il tempo. Questo serve soltanto quando si toglie anche quello, per non riempire la memoria.</summary>
        const int SenzaTempo = 100;
        static readonly Vector3 Mano = new(0.2f, 1.35f, 0.8f);
        static readonly string[] NomiForme = { "Pozza (1)", "Colonna (2)", "Muro (3)" };

        [SerializeField] Shader inchiostro, materia, velo;
        [SerializeField] Camera occhio;
        [SerializeField] UIDocument documento;

        sealed class Lancio
        {
            public Colata colata;
            public Vector3 mira;
            public float t = -Colata.Carica, acqua = float.PositiveInfinity;
            public bool toccata, solida;
            public MeshCollider corpo;
            /// <summary>Il pezzo su cui si appoggia: se cede quello, crolla anche questo.</summary>
            public Lancio sotto;
        }

        /// <summary>Vapore che sale o sassi che cadono: roba che dura poco e non conta.</summary>
        sealed class Volante { public Transform corpo; public Vector3 da, verso, giro; public float nato, dura, grande; public bool sasso; }

        readonly List<Lancio> lanci = new();
        readonly List<Volante> volanti = new();
        readonly RaycastHit[] urti = new RaycastHit[24];
        Figura mago, bersaglio;
        CharacterController chi;
        Transform altro, mirino;
        Material nuvola, sasso, segno;
        Posa attuale;
        StatoMovimento moto;
        Vector3 mira = new(0f, 0f, 8f), voglia;
        FormaLava forma;
        uint istante;
        bool limiti = true, vuoleSaltare, vuoleScattare, coiTasti;
        float ora, resto, passo, scossa, tenuta = 0.55f, massa = 0.95f, larghezza = 1.25f, ritmo = 1f, giro, sale = 20f, zoom = 8.5f;
        Label stato;
        VisualElement pannello;
        readonly Button[] scelte = new Button[3];
        Button regole;

        // ---------- per le prove automatiche ----------

        public int Colate => lanci.Count;
        public int Solide => lanci.FindAll(l => l.solida).Count;
        public Vector3 Personaggio => chi.transform.position;
        public void Metti(Vector3 dove) { chi.enabled = false; chi.transform.position = dove; chi.enabled = true; moto = default; }
        public void Scegli(int quale) { forma = (FormaLava)quale; Colora(); }
        public void Guarda(float gira, float alza, float lontano) { giro = gira; sale = alza; zoom = lontano; }
        public float Altezza(float x, float z) => Suolo(new Vector3(x, AltezzaMassima, z), out _);
        public void Cammina(Vector3 verso) => voglia = verso;

        void Start()
        {
            var g = new GameObject("Mago");
            chi = g.AddComponent<CharacterController>();
            chi.height = 1.8f;
            chi.radius = 0.4f;
            chi.center = Vector3.up * 0.9f;
            chi.stepOffset = 0.45f;
            chi.slopeLimit = 50f;
            mago = new Figura(g.transform, inchiostro, Sottoclasse.Lava);
            altro = new GameObject("Bersaglio").transform;
            altro.SetPositionAndRotation(new Vector3(0f, 0f, 16f), Quaternion.Euler(0f, 180f, 0f));
            bersaglio = new Figura(altro, inchiostro, Sottoclasse.Ghiaccio);
            foreach (Figura f in new[] { mago, bersaglio }) f.Contorna(Tavolozza.China, 0.014f);
            attuale = Posa.Guardia(0f, false);

            nuvola = Tinta(new Color(0.96f, 0.97f, 0.98f), new Color(0.78f, 0.82f, 0.9f));
            sasso = Tinta(new Color(0.36f, 0.31f, 0.32f), new Color(0.17f, 0.14f, 0.18f));
            segno = new Material(velo);
            segno.SetColor("_BaseColor", Tavolozza.Sigillo.ConAlfa(0.8f));
            mirino = Forme.Pezzo(new GameObject("Mirino").transform, "Cerchio", Forme.Anello, segno, Vector3.up * 0.06f, Vector3.one * 0.7f).parent;
            Interfaccia();
            string[] righe = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(righe, "-misura");
            if (i >= 0 && i + 1 < righe.Length) StartCoroutine(Misura(righe[i + 1]));
        }

        Material Tinta(Color luce, Color ombra)
        {
            var m = new Material(inchiostro);
            m.SetColor("_BaseColor", luce);
            m.SetColor("_Ombra", ombra);
            m.SetFloat("_Spessore", 0.01f);
            return m;
        }

        // Tante colate una dopo l'altra, quante se ne riescono a fare: scrive quanto sono durati i fotogrammi e chiude.
        IEnumerator Misura(string dove)
        {
            const int Prova = 30;
            QualitySettings.vSyncCount = 0;
            yield return new WaitForSecondsRealtime(2f);
            var tempi = new List<float>();
            for (float inizio = Time.unscaledTime, prossima = 0f; Time.unscaledTime - inizio < 22f;)
            {
                float da = Time.unscaledTime - inizio;
                if (lanci.Count < Prova && da >= prossima) { forma = (FormaLava)(lanci.Count % 3); Lancia(new Vector3(-10f + lanci.Count % 6 * 4f, 0f, 4f + lanci.Count / 6 * 3f)); prossima = da + 0.62f; }
                tempi.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }
            tempi.Sort();
            System.IO.File.WriteAllText(dove, $"mediana {tempi[tempi.Count / 2]:0.0} ms, peggiore 1% {tempi[(int)(tempi.Count * 0.99f)]:0.0} ms, {tempi.Count / 22} al secondo");
            Application.Quit();
        }

        void OnDestroy()
        {
            foreach (Lancio l in lanci) l.colata.Distruggi();
            foreach (Material m in new[] { nuvola, sasso, segno }) Destroy(m);
        }

        void Update()
        {
            float dt = Time.deltaTime * ritmo;
            ora += dt;
            Comandi();
            // Il movimento usa le stesse regole del gioco, a sessanta istanti al secondo.
            for (resto = Mathf.Min(resto + dt, 0.1f); resto >= Tempo.Istante; resto -= Tempo.Istante) Cammina();
            Avanza(dt);
            Anima(dt);
            Vola(dt);
        }

        void LateUpdate() => Inquadra();

        // ---------- comandi ----------

        void Comandi()
        {
            Mouse mouse = Mouse.current;
            Keyboard tasti = Keyboard.current;
            if (mouse != null)
            {
                Vector2 dove = mouse.position.ReadValue();
                bool pannelloSotto = SulPannello(dove);
                if (!pannelloSotto) Punta(occhio.ScreenPointToRay(dove));
                if (mouse.leftButton.wasPressedThisFrame && !pannelloSotto) Lancia(mira);
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    giro += d.x * 0.2f;
                    sale = Mathf.Clamp(sale - d.y * 0.15f, 3f, 75f);
                }
                float rotella = mouse.scroll.ReadValue().y;
                if (rotella != 0f) zoom = Mathf.Clamp(zoom - Mathf.Sign(rotella) * 1.2f, 4f, 24f);
            }
            if (tasti == null) return;
            Vector2 v = default;
            if (tasti.wKey.isPressed) v.y++;
            if (tasti.sKey.isPressed) v.y--;
            if (tasti.dKey.isPressed) v.x++;
            if (tasti.aKey.isPressed) v.x--;
            if (tasti.qKey.isPressed) v += new Vector2(-1f, 1f);
            if (tasti.eKey.isPressed) v += Vector2.one;
            if (v != default || coiTasti) voglia = Movimento.Direzione(v, giro);
            coiTasti = v != default;
            if (tasti.spaceKey.wasPressedThisFrame) vuoleSaltare = true;
            if (tasti.leftShiftKey.wasPressedThisFrame) vuoleScattare = true;
            if (tasti.digit1Key.wasPressedThisFrame) Scegli(0);
            if (tasti.digit2Key.wasPressedThisFrame) Scegli(1);
            if (tasti.digit3Key.wasPressedThisFrame) Scegli(2);
            if (tasti.fKey.wasPressedThisFrame) Acqua();
            if (tasti.cKey.wasPressedThisFrame) Pulisci();
            if (tasti.escapeKey.wasPressedThisFrame) Application.Quit();
        }

        bool SulPannello(Vector2 schermo) =>
            pannello.worldBound.Contains(RuntimePanelUtils.ScreenToPanel(pannello.panel, new Vector2(schermo.x, Screen.height - schermo.y)));

        // Si punta su qualunque cosa solida, roccia compresa: è così che si costruisce verso l'alto.
        void Punta(Ray raggio)
        {
            int quanti = Physics.RaycastNonAlloc(raggio, urti, 80f);
            float vicino = float.MaxValue;
            Vector3 p = default;
            for (int i = 0; i < quanti; i++)
                if (urti[i].collider != chi && urti[i].distance < vicino) { vicino = urti[i].distance; p = urti[i].point - (urti[i].normal.y < 0.5f ? urti[i].normal * 0.25f : default); }
            if (vicino == float.MaxValue) return;
            Vector3 d = p - chi.transform.position;
            d.y = 0f;
            if (d.magnitude > Lontano) p = chi.transform.position + d.normalized * Lontano;
            float y = Suolo(new Vector3(p.x, p.y + 1f, p.z), out _);
            if (y > -1f) mira = new Vector3(p.x, y, p.z);
        }

        /// <summary>L'altezza della prima cosa solida sotto un punto, e di quale colata è. Fuori dal foglio c'è il vuoto.</summary>
        float Suolo(Vector3 da, out Lancio chiSotto)
        {
            chiSotto = null;
            int quanti = Physics.RaycastNonAlloc(da + Vector3.up * 0.05f, Vector3.down, urti, 30f);
            float quota = -8f;
            for (int i = 0; i < quanti; i++)
            {
                if (urti[i].collider == chi || urti[i].point.y <= quota) continue;
                quota = urti[i].point.y;
                Collider c = urti[i].collider;
                chiSotto = lanci.Find(l => l.corpo == c);
            }
            return quota;
        }

        public void Lancia(Vector3 dove)
        {
            // Un lancio alla volta: finché la massa è in mano non se ne raccoglie un'altra.
            if (lanci.Exists(l => l.t < 0f)) return;
            if (dove.y > AltezzaMassima) { stato.text = "Troppo in alto: il limite è 6 metri"; return; }
            var nuovo = new Lancio { mira = dove };
            // Sopra una roccia la lava si allarga un po' meno: così si costruisce, invece di colare via tutta.
            float quanto = larghezza * (dove.y > 0.2f && forma == FormaLava.Pozza ? 0.75f : 1f);
            nuovo.colata = new Colata(materia, new Getto(DallaMano(), dove, tenuta), massa, Random.value, forma, quanto, p => Suolo(new Vector3(p.x, dove.y + 2.2f, p.z), out _));
            lanci.Add(nuovo);
            while (!limiti && lanci.Count > SenzaTempo) Crolla(lanci[0]);
        }

        Vector3 DallaMano() => chi.transform.TransformPoint(Mano);

        public void Acqua()
        {
            foreach (Lancio l in lanci)
            {
                float aTerra = l.t - l.colata.Getto.Volo;
                if (l.t < 0f || !float.IsPositiveInfinity(l.acqua) || Raffredda.Freddo(aTerra) >= 1f) continue;
                l.acqua = aTerra;
                if (aTerra > 0f) Vapora(l.colata);
            }
        }

        public void Pulisci()
        {
            foreach (Lancio l in lanci) l.colata.Distruggi();
            lanci.Clear();
        }

        // ---------- personaggio ----------

        void Cammina()
        {
            istante++;
            Transform t = chi.transform;
            moto.aTerra = chi.isGrounded;
            Keyboard tasti = Keyboard.current;
            bool davanti = false;
            int quanti = Physics.RaycastNonAlloc(t.position + Vector3.up * 0.9f, t.forward, urti, 0.75f);
            for (int i = 0; i < quanti; i++) if (urti[i].collider != chi) davanti = true;
            var r = new RichiestaMovimento
            {
                direzione = voglia, fronte = t.forward, salta = vuoleSaltare, scatta = vuoleScattare,
                siAggrappa = tasti != null && tasti.spaceKey.isPressed, pareteDavanti = davanti
            };
            // Chi è dentro la lava ancora molle la sente: prima rallenta, poi quando si indurisce ne viene tirato fuori.
            foreach (Lancio l in lanci) if (l.toccata && !l.solida && Dentro(l)) r.rallentamento = 0.5f;
            vuoleSaltare = vuoleScattare = false;
            chi.Move(Movimento.Avanza(ref moto, r, ParametriMovimento.Base, istante, Tempo.Istante));
            if (t.position.y < -4f) Metti(Vector3.zero);
        }

        bool Dentro(Lancio l)
        {
            Vector3 d = chi.transform.position - l.colata.Getto.a;
            return Mathf.Abs(d.y) < 0.6f && new Vector2(d.x, d.z).magnitude < l.colata.RaggioPozza * 0.8f;
        }

        // ---------- lava ----------

        void Avanza(float dt)
        {
            for (int i = 0; i < lanci.Count; i++)
            {
                Lancio l = lanci[i];
                l.t += dt;
                if (l.t < 0f) l.colata.Punta(new Getto(DallaMano(), l.mira, tenuta));
                float freddo = l.colata.Aggiorna(l.t, l.acqua), aTerra = l.t - l.colata.Getto.Volo;
                if (!l.toccata && aTerra >= 0f)
                {
                    l.toccata = true;
                    scossa = 0.2f;
                    Suolo(l.mira + Vector3.up * 0.3f, out l.sotto);
                    if (!float.IsPositiveInfinity(l.acqua)) Vapora(l.colata);
                }
                // Appena si è assestata altra lava può posarcisi sopra; le persone solo quando è roccia.
                if (l.corpo == null && aTerra > 1.2f || !l.solida && freddo >= 1f) Indurisci(l, freddo >= 1f);
            }
            for (int i = lanci.Count - 1; i >= 0; i--)
                if (i < lanci.Count && limiti && lanci[i].t > lanci[i].colata.Getto.Volo + Raffredda.Liquida + Raffredda.Crosta + Dura) Crolla(lanci[i]);
        }

        void Indurisci(Lancio l, bool roccia)
        {
            if (l.corpo == null) l.corpo = l.colata.Oggetto.gameObject.AddComponent<MeshCollider>();
            l.corpo.sharedMesh = null;
            l.corpo.sharedMesh = l.colata.Superficie;
            Physics.IgnoreCollision(l.corpo, chi, !roccia);
            l.solida = roccia;
            if (!roccia) return;
            // Chi è rimasto dentro si ritrova sopra, mai intrappolato nella pietra.
            Vector3 p = chi.transform.position;
            Physics.SyncTransforms();
            if (l.corpo.Raycast(new Ray(new Vector3(p.x, AltezzaMassima + 4f, p.z), Vector3.down), out RaycastHit h, 20f) && h.point.y > p.y && p.y > l.colata.Getto.a.y - 0.6f && h.point.y - p.y < 3.2f)
                Metti(h.point + Vector3.up * 0.05f);
        }

        // Quando un pezzo cede si sbriciola, e con lui tutto ciò che reggeva.
        void Crolla(Lancio l)
        {
            if (!lanci.Remove(l)) return;
            Vector3[] vertici = l.colata.Superficie.vertices;
            for (int i = 0; i < 16 && vertici.Length > 0; i++)
            {
                Vector3 p = l.colata.Oggetto.TransformPoint(vertici[Random.Range(0, vertici.Length)]);
                Alza(p, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.5f, 3f), Random.Range(-1.5f, 1.5f)), Random.Range(0.12f, 0.34f), 1.3f, true);
            }
            if (l.toccata) scossa = Mathf.Max(scossa, 0.1f);
            l.colata.Distruggi();
            foreach (Lancio sopra in lanci.FindAll(x => x.sotto == l)) Crolla(sopra);
        }

        // ---------- figure ----------

        void Anima(float dt)
        {
            Lancio ultimo = lanci.Count > 0 ? lanci[^1] : null;
            bool lancia = ultimo != null && ultimo.t < ultimo.colata.Getto.Distacco + 0.12f;
            Vector3 verso = lancia ? ultimo.mira - chi.transform.position : voglia;
            verso.y = 0f;
            if (verso.sqrMagnitude > 0.04f) chi.transform.rotation = Quaternion.RotateTowards(chi.transform.rotation, Quaternion.LookRotation(verso), 900f * dt);

            float corre = new Vector2(moto.velocita.x, moto.velocita.z).magnitude;
            passo += corre * dt * 2.1f;
            Posa voluta;
            float rapida = 18f;
            if (lancia)
            {
                (Posa carica, Posa colpo) = Posa.DiSpell(Posa.Gesto.Lancia);
                (voluta, rapida) = ultimo.t < -0.05f ? (carica, 14f) : (colpo, 40f);
            }
            else if (moto.inArrampicata) voluta = Posa.Parete(ora);
            else if (!moto.aTerra && Mathf.Abs(moto.velocita.y) > 2.5f) voluta = Posa.InAria(moto.velocita.y);
            else voluta = corre > 0.4f ? Posa.Corsa(passo, Mathf.Clamp01(corre / 5f), false) : Posa.Guardia(ora, false);
            attuale = Posa.Tra(attuale, voluta, 1f - Mathf.Exp(-rapida * dt));
            attuale.Applica(mago);
            Posa.Guardia(ora + 0.7f, true).Applica(bersaglio);
            mirino.position = mira;
            if (Time.frameCount % 6 == 0) stato.text = (ultimo == null ? "Clicca per lanciare" : Racconta(ultimo)) + $"\nPezzi: {lanci.Count}";
        }

        static string Racconta(Lancio l)
        {
            Getto g = l.colata.Getto;
            if (l.t < 0f) return "Si raccoglie nella mano";
            if (l.t < g.Distacco) return "La testa parte";
            if (l.t < g.Arrivo) return "La coda viene risucchiata";
            float aTerra = l.t - g.Volo;
            return Raffredda.FaseDi(Raffredda.Freddo(aTerra, l.acqua)) switch
            {
                FaseMateria.Liquida => $"Liquida ({aTerra:0.0} s)",
                FaseMateria.Crosta => $"Crosta ({aTerra:0.0} s)",
                _ => "Roccia: puoi salirci"
            };
        }

        void Inquadra()
        {
            scossa = Mathf.MoveTowards(scossa, 0f, Time.unscaledDeltaTime * 0.7f);
            Quaternion q = Quaternion.Euler(sale, giro, 0f);
            Vector3 perno = chi.transform.position + Vector3.up * 1.6f;
            Vector3 p = perno + q * new Vector3(0.6f, 0f, -zoom);
            p.y = Mathf.Max(p.y, 0.4f);
            occhio.transform.SetPositionAndRotation(p + q * new Vector3(Mathf.PerlinNoise(ora * 34f, 0f) - 0.5f, Mathf.PerlinNoise(0f, ora * 34f) - 0.5f) * scossa * 2f, q);
        }

        // ---------- vapore e sassi ----------

        void Vapora(Colata c)
        {
            for (int i = 0; i < 22; i++)
            {
                Vector2 p = Random.insideUnitCircle * c.RaggioPozza;
                Alza(c.Getto.a + new Vector3(p.x, 0.3f, p.y), new Vector3(p.x * 0.35f, Random.Range(1.2f, 2.6f), p.y * 0.35f), Random.Range(0.3f, 0.7f), Random.Range(1f, 2.2f), false);
            }
        }

        void Alza(Vector3 da, Vector3 verso, float grande, float dura, bool sasso) => volanti.Add(new Volante
        {
            corpo = Forme.Pezzo(transform, sasso ? "Sasso" : "Vapore", sasso ? Forme.Roccia : Forme.Uovo, sasso ? this.sasso : nuvola, da, Vector3.one * 0.001f),
            da = da, verso = verso, giro = Random.insideUnitSphere * 400f, nato = ora + (sasso ? 0f : Random.value * 0.3f), dura = dura, grande = grande, sasso = sasso
        });

        void Vola(float dt)
        {
            for (int i = volanti.Count - 1; i >= 0; i--)
            {
                Volante s = volanti[i];
                float eta = Mathf.Max(0f, ora - s.nato), k = eta / s.dura;
                if (k >= 1f) { Destroy(s.corpo.gameObject); volanti.RemoveAt(i); continue; }
                if (s.sasso)
                {
                    Vector3 p = s.da + s.verso * eta + Vector3.down * (9f * eta * eta);
                    p.y = Mathf.Max(0.08f, p.y);
                    s.corpo.position = p;
                    if (p.y > 0.1f) s.corpo.Rotate(s.giro * dt);
                    s.corpo.localScale = Vector3.one * (s.grande * Mathf.Clamp01((1f - k) * 4f));
                    continue;
                }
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
            p.style.left = p.style.top = 20;
            p.style.width = 380;
            p.style.paddingLeft = p.style.paddingRight = 18;
            p.style.paddingTop = p.style.paddingBottom = 12;
            p.style.backgroundColor = Tavolozza.Carta;
            radice.Add(p);

            stato = Testo(p, "", 21, true);
            stato.style.height = 58;
            var riga = new VisualElement();
            riga.style.flexDirection = FlexDirection.Row;
            p.Add(riga);
            for (int i = 0; i < 3; i++)
            {
                int quale = i;
                scelte[i] = Bottone(riga, NomiForme[i], () => Scegli(quale));
                scelte[i].style.flexGrow = 1;
                scelte[i].style.flexBasis = 0;
                scelte[i].style.fontSize = 16;
                if (i > 0) scelte[i].style.marginLeft = 6;
            }
            Cursore(p, "Quantità di lava", 0.4f, 1.5f, () => massa, v => massa = v);
            Cursore(p, "Larghezza della chiazza", 0.6f, 1.8f, () => larghezza, v => larghezza = v);
            Cursore(p, "Allungamento", 0.15f, 0.9f, () => tenuta, v => tenuta = v);
            Cursore(p, "Tempo (a sinistra: rallentatore)", 0.1f, 1f, () => ritmo, v => ritmo = v);
            Bottone(p, "Acqua: roccia subito (F)", Acqua);
            regole = Bottone(p, "", () => { limiti = !limiti; Colora(); });
            Bottone(p, "Pulisci (C)", Pulisci);
            Testo(p, "Clic: lancia dove punti, anche sulla roccia. WASD, Q, E: cammina. Spazio: salta e arrampica. Maiusc: scatto. Tasto destro: gira la vista. Rotella: avvicina. Esc: esci.", 15, false).style.marginTop = 8;
            Colora();
        }

        void Colora()
        {
            for (int i = 0; i < 3; i++) scelte[i].style.backgroundColor = (int)forma == i ? Tavolozza.Sigillo : Tavolozza.China;
            regole.text = limiti ? "Ogni pezzo dura 20 secondi" : "I pezzi non spariscono";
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
            Testo(dove, nome, 16, false).style.marginTop = 6;
            var s = new Slider(min, max) { value = leggi(), focusable = false };
            s.style.height = 24;
            s.RegisterValueChangedCallback(e => scrivi(e.newValue));
            dove.Add(s);
        }

        static Button Bottone(VisualElement dove, string nome, System.Action quando)
        {
            var b = new Button(quando) { text = nome, focusable = false };
            b.style.height = 38;
            b.style.fontSize = 17;
            b.style.marginTop = 6;
            b.style.marginLeft = b.style.marginRight = 0;
            b.style.backgroundColor = Tavolozza.China;
            b.style.color = Color.white;
            dove.Add(b);
            return b;
        }
    }
}
