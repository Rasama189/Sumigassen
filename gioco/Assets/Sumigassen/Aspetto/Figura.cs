using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Un personaggio in scena: i perni che le pose fanno girare, il corpo cucito da <see cref="Sarto"/> che li segue, e l'arma in mano.
    /// </summary>
    public sealed class Figura
    {
        public readonly Transform radice, bacino, petto, testa, spallaS, gomitoS, manoS, spallaD, gomitoD, manoD, ancaS, ginocchioS, ancaD, ginocchioD;
        /// <summary>L'arma o l'oggetto in mano, se c'è.</summary>
        public Transform Arma { get; private set; }
        Transform seconda;
        readonly Transform pugnoS, pugnoD;

        readonly List<Material> materiali = new();
        readonly List<Renderer> pezzi = new();
        static readonly int LampoId = Shader.PropertyToID("_Lampo"), ContornoId = Shader.PropertyToID("_Contorno"), SpessoreId = Shader.PropertyToID("_Spessore"), ColoreId = Shader.PropertyToID("_BaseColor"), VeloId = Shader.PropertyToID("_Velo");
        readonly Dictionary<Material, Color> colori = new();

        readonly Mesh forma;
        readonly Material vestito;
        readonly SkinnedMeshRenderer corpo;
        readonly Transform[] ossa;
        readonly int[] padri;
        readonly Vector3[] perni, posti;
        readonly Quaternion[] giri;
        readonly Dictionary<string, int> numero = new();
        /// <summary>Quanto sono chiuse le mani, da 0 a 1.</summary>
        readonly float chiusaS, chiusaD;
        readonly float altezza;

        public Figura(Transform padre, Shader inchiostro, Sottoclasse chi, int aspetto = 0, Abito abito = default, Capo[] soloQuesti = null, bool diLegno = false)
        {
            Stile stile = Stili.Di(chi, aspetto);
            inchiostroSuo = inchiostro;
            abito = Guardaroba.Vero(abito, chi);
            Sarto.Fatto fatto = Sarto.Cuci(abito, stile, (int)chi, soloQuesti, diLegno);
            (forma, padri, perni, altezza) = (fatto.forma, fatto.padri, fatto.perni, fatto.altezza);
            for (int i = 0; i < fatto.ossa.Length; i++) numero[fatto.ossa[i]] = i;

            // I perni stanno dove il corpo ha le articolazioni.
            Vector3 anca = Perno_("Bacino"), spalla = Perno_("Braccio.D"), gomito = Perno_("Avambraccio.D"), polso = Perno_("Mano.D"), coscia = Perno_("Coscia.D"), ginocchio = Perno_("Gamba.D"), capo = Perno_("Testa");
            Vector3 centroPetto = new(0f, 0.97f, anca.z);
            radice = Perno(padre, "Figura", Vector3.zero);
            radice.localScale = Vector3.one * altezza;
            bacino = Perno(radice, "Bacino", new Vector3(0, 0.92f, 0));
            petto = Perno(bacino, "Petto", new Vector3(0, 0.05f, 0));
            testa = Perno(petto, "Testa", capo - centroPetto);
            spallaS = Perno(petto, "Spalla S", new Vector3(-spalla.x, spalla.y - 0.97f, spalla.z));
            spallaD = Perno(petto, "Spalla D", new Vector3(spalla.x, spalla.y - 0.97f, spalla.z));
            float sopra = Vector3.Distance(spalla, gomito), sotto = Vector3.Distance(gomito, polso);
            gomitoS = Perno(spallaS, "Gomito S", new Vector3(0, -sopra, 0));
            gomitoD = Perno(spallaD, "Gomito D", new Vector3(0, -sopra, 0));
            manoS = Perno(gomitoS, "Mano S", new Vector3(0, -sotto, 0));
            manoD = Perno(gomitoD, "Mano D", new Vector3(0, -sotto, 0));
            pugnoS = Perno(manoS, "Pugno S", new Vector3(0, -0.045f, 0));
            pugnoD = Perno(manoD, "Pugno D", new Vector3(0, -0.045f, 0));
            ancaS = Perno(bacino, "Anca S", new Vector3(-coscia.x, coscia.y - 0.92f, 0));
            ancaD = Perno(bacino, "Anca D", new Vector3(coscia.x, coscia.y - 0.92f, 0));
            ginocchioS = Perno(ancaS, "Ginocchio S", new Vector3(0, ginocchio.y - coscia.y, 0));
            ginocchioD = Perno(ancaD, "Ginocchio D", new Vector3(0, ginocchio.y - coscia.y, 0));

            vestito = new Material(Resources.Load<Shader>("Vestito")) { hideFlags = HideFlags.DontSave };
            materiali.Add(vestito);
            var pelle = new GameObject("Corpo").transform;
            pelle.SetParent(radice, false);
            ossa = new Transform[perni.Length];
            posti = new Vector3[perni.Length];
            giri = new Quaternion[perni.Length];
            for (int i = 0; i < ossa.Length; i++) { ossa[i] = Perno(pelle, fatto.ossa[i], perni[i]); giri[i] = Quaternion.identity; }
            corpo = pelle.gameObject.AddComponent<SkinnedMeshRenderer>();
            corpo.sharedMesh = forma;
            corpo.bones = ossa;
            corpo.rootBone = pelle;
            corpo.localBounds = forma.bounds;
            corpo.sharedMaterial = vestito;
            pezzi.Add(corpo);

            bool pugni = stile.arma is Aspetto.Arma.Guanti or Aspetto.Arma.PugniGrandi or Aspetto.Arma.Pietre or Aspetto.Arma.Artigli or Aspetto.Arma.ArtigliDOsso or Aspetto.Arma.Bracciali;
            bool conArma = soloQuesti == null || System.Array.IndexOf(soloQuesti, Capo.Arma) >= 0;
            // Un aspetto diverso è già cucito con il corpo: qui servono solo i perni da impugnare.
            if (conArma && abito[Capo.Arma] > 0)
            {
                if (stile.mosse != Mosse.Pugni) Impugna("Arma");
                if (stile.arma is Aspetto.Arma.DueSpade or Aspetto.Arma.Pugnali or Aspetto.Arma.LameDiLuce) Seconda();
            }
            else if (conArma)
            {
                Material scuro = Nuovo(inchiostro, new Color(0.19f, 0.2f, 0.25f), new Color(0.6f, 0.58f, 0.7f));
                Material vivo = Nuovo(inchiostro, stile.vivo, Color.white * 0.8f, luce: 0.7f);
                Material materia = Nuovo(inchiostro, stile.materiale, new Color(0.62f, 0.6f, 0.75f), luce: stile.luce);
                Arma_(stile.arma, materia, vivo, scuro);
            }
            chiusaD = Arma != null ? 1f : pugni ? 0.95f : 0.22f;
            chiusaS = seconda != null ? 1f : pugni ? 0.95f : stile.arma is Aspetto.Arma.Lancia or Aspetto.Arma.Bastone ? 0.7f : stile.arma == Aspetto.Arma.MartelloEScudo ? 0.9f : 0.22f;
            Segui();
        }

        Vector3 Perno_(string osso) => perni[numero[osso]];

        // ---------- il corpo segue i perni ----------

        Vector3 primaDove, venticello;
        float primaVerso;
        bool mosso;

        /// <summary>Porta ossa, mani e mantello dove dicono i perni. Va chiamato dopo ogni posa: lo fa già <see cref="Posa.Applica"/>.</summary>
        public void Segui()
        {
            Quaternion io = Quaternion.identity, qBacino = bacino.localRotation, qPetto = qBacino * petto.localRotation, qTesta = qPetto * testa.localRotation;
            Gira("Bacino", qBacino, bacino.localPosition - new Vector3(0f, 0.92f, 0f));
            Gira("Vita", qBacino * Quaternion.Slerp(io, petto.localRotation, 0.5f));
            Gira("Petto", qPetto);
            Gira("Collo", Quaternion.Slerp(qPetto, qTesta, 0.45f));
            Gira("Testa", qTesta);
            Mantello(qBacino, qPetto);
            Braccio(".S", -1f, spallaS, gomitoS, manoS, seconda, chiusaS, qPetto);
            Braccio(".D", 1f, spallaD, gomitoD, manoD, Arma, chiusaD, qPetto);
            Gamba(".S", ancaS, ginocchioS, qBacino);
            Gamba(".D", ancaD, ginocchioD, qBacino);
            testa.position = radice.TransformPoint(posti[numero["Testa"]]);
        }

        void Gira(string osso, Quaternion verso, Vector3 inPiu = default)
        {
            int i = numero[osso], p = padri[i];
            Vector3 dove = p < 0 ? perni[i] + inPiu : posti[p] + giri[p] * (perni[i] - perni[p]);
            posti[i] = dove;
            giri[i] = verso;
            ossa[i].SetLocalPositionAndRotation(dove, verso);
        }

        void Braccio(string lato, float s, Transform spalla, Transform gomito, Transform mano, Transform arma, float chiusa, Quaternion qPetto)
        {
            Quaternion appeso = Quaternion.FromToRotation(new Vector3(s, -1f, 0f), Vector3.down), qSpalla = qPetto * spalla.localRotation, qGomito = qSpalla * gomito.localRotation;
            // La clavicola sale con il braccio quando supera l'orizzontale: la spalla non si strozza.
            float su = Mathf.Clamp01(((spalla.localRotation * Vector3.down).y + 0.15f) / 1.1f);
            Gira("Clavicola" + lato, qPetto * Quaternion.AngleAxis(30f * su * s, Vector3.forward));
            Gira("Braccio" + lato, qSpalla * appeso);
            Gira("Avambraccio" + lato, qGomito * appeso);
            Quaternion q = qGomito * appeso;
            if (arma != null)
            {
                // La mano si gira per tenere il manico come si deve, fin dove un polso arriva.
                Vector3 lama = Quaternion.Inverse(radice.rotation) * arma.up;
                q = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(q * Vector3.forward, lama), 75f) * q;
            }
            Gira("Mano" + lato, q);
            Quaternion d1 = q * Quaternion.AngleAxis(78f * chiusa * s, Vector3.back), d2 = d1 * Quaternion.AngleAxis(88f * chiusa * s, Vector3.back);
            Gira("Dita1" + lato, d1);
            Gira("Dita2" + lato, d2);
            Gira("Pollice" + lato, q * Quaternion.AngleAxis(-50f * chiusa * s, new Vector3(s, -1f, 0f).normalized) * Quaternion.AngleAxis(30f * chiusa * s, Vector3.back));
            Gira("Arma" + lato, arma != null ? Quaternion.Inverse(radice.rotation) * arma.rotation : q);
            // I perni si appoggiano sulle ossa vere: ciò che è attaccato alle mani ci resta.
            spalla.position = radice.TransformPoint(posti[numero["Braccio" + lato]]);
            gomito.position = radice.TransformPoint(posti[numero["Avambraccio" + lato]]);
            mano.position = radice.TransformPoint(posti[numero["Mano" + lato]]);
            if (arma != null) arma.position = radice.TransformPoint(posti[numero["Arma" + lato]]);
        }

        void Gamba(string lato, Transform anca, Transform ginocchio, Quaternion qBacino)
        {
            Quaternion coscia = qBacino * anca.localRotation, gamba = coscia * ginocchio.localRotation;
            Gira("Coscia" + lato, coscia);
            Gira("Gamba" + lato, gamba);
            Gira("Piede" + lato, Quaternion.Slerp(Quaternion.identity, gamba, 0.35f));
            anca.position = radice.TransformPoint(posti[numero["Coscia" + lato]]);
            ginocchio.position = radice.TransformPoint(posti[numero["Gamba" + lato]]);
        }

        // Il mantello segue la schiena quando ci si piega, si scosta dalla gamba che va indietro e resta indietro quando si corre.
        void Mantello(Quaternion qBacino, Quaternion qPetto)
        {
            float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.1f);
            Vector3 qui = radice.position, v = mosso ? (qui - primaDove) / dt : Vector3.zero;
            float verso = radice.eulerAngles.y, giro = mosso ? Mathf.DeltaAngle(primaVerso, verso) / dt : 0f;
            (primaDove, primaVerso, mosso) = (qui, verso, true);
            // Un teletrasporto non è una corsa.
            if (v.sqrMagnitude > 900f) v = Vector3.zero;
            v = Quaternion.Inverse(radice.rotation) * v;
            venticello = Vector3.Lerp(venticello, new Vector3(Mathf.Clamp(v.x, -12f, 12f) + Mathf.Clamp(giro * 0.02f, -6f, 6f), Mathf.Clamp(v.y, -9f, 9f), Mathf.Clamp(v.z, -6f, 12f)), 1f - Mathf.Exp(-7f * dt));

            float schiena = Gradi(qPetto.eulerAngles.x), dietro = 5f + 0.8f * Mathf.Max(0f, Gradi(ancaS.localEulerAngles.x), Gradi(ancaD.localEulerAngles.x)), corre = Mathf.Max(0f, venticello.z) * 3.6f + Mathf.Max(0f, -venticello.y) * 5f;
            float y = qPetto.eulerAngles.y, onda = Mathf.Sin(Time.time * 1.7f) * 1.5f + Mathf.Sin(Time.time * 9f) * Mathf.Min(4f, corre * 0.12f);
            for (int i = 1; i <= 3; i++)
            {
                float k = i == 1 ? 1f : i == 2 ? 0.9f : 0.35f, q = i == 1 ? 0.5f : i == 2 ? 0.9f : 1.1f;
                float x = Mathf.Min(85f, Mathf.Max(k * schiena, q * dietro) + corre * (0.55f + 0.25f * i) + onda * i * 0.6f);
                Gira(i == 1 ? "Mantello1" : i == 2 ? "Mantello2" : "Mantello3", Quaternion.Euler(0f, y, 0f) * Quaternion.Euler(x, 0f, Mathf.Clamp(venticello.x * -1.6f * i, -24f, 24f)));
            }
        }

        static float Gradi(float x) => x > 180f ? x - 360f : x;

        // ---------- armi ----------

        void Arma_(Arma quale, Material m, Material vivo, Material scuro)
        {
            Transform[] mani = { pugnoS, pugnoD };
            switch (quale)
            {
                case Aspetto.Arma.Guanti:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Roccia, m, new Vector3(0, -0.03f, 0), new Vector3(0.115f, 0.13f, 0.115f), new Vector3(0, 20, 0));
                        Pezzo(mano, Forme.Roccia, m, new Vector3(0, 0.11f, 0), new Vector3(0.088f, 0.09f, 0.088f), new Vector3(0, 50, 0));
                        Pezzo(mano, Forme.Cristallo, vivo, new Vector3(0, -0.04f, 0.09f), new Vector3(0.05f, 0.09f, 0.05f), new Vector3(20, 0, 0));
                        Pezzo(mano, Forme.Cristallo, vivo, new Vector3(0.06f, 0.03f, 0.06f), new Vector3(0.035f, 0.07f, 0.035f), new Vector3(0, 0, -25));
                    }
                    break;
                case Aspetto.Arma.PugniGrandi:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Uovo, m, new Vector3(0, -0.05f, 0), new Vector3(0.17f, 0.19f, 0.17f));
                        Pezzo(mano, Forme.Uovo, m, new Vector3(0.05f, 0.1f, 0.03f), new Vector3(0.12f, 0.13f, 0.12f));
                        Pezzo(mano, Forme.Punta, m, new Vector3(-0.08f, -0.14f, 0.02f), new Vector3(0.07f, 0.14f, 0.07f), new Vector3(180, 0, 0));
                        Pezzo(mano, Forme.Uovo, vivo, new Vector3(0.1f, 0.12f, 0.08f), new Vector3(0.03f, 0.03f, 0.03f));
                    }
                    break;
                case Aspetto.Arma.Pietre:
                    foreach (Transform mano in mani) Pezzo(mano, Forme.Roccia, m, new Vector3(0, 0.1f, 0), new Vector3(0.085f, 0.09f, 0.085f));
                    foreach (Transform piede in new[] { ginocchioS, ginocchioD })
                    {
                        Pezzo(piede, Forme.Roccia, m, new Vector3(0, -0.4f, 0.03f), new Vector3(0.12f, 0.1f, 0.16f));
                        Pezzo(piede, Forme.Roccia, m, new Vector3(0, -0.2f, 0.05f), new Vector3(0.09f, 0.12f, 0.07f), new Vector3(0, 40, 0));
                    }
                    Pezzo(petto, Forme.Roccia, m, new Vector3(-0.2f, 0.47f, 0), new Vector3(0.11f, 0.08f, 0.12f));
                    Pezzo(petto, Forme.Roccia, m, new Vector3(0.2f, 0.47f, 0), new Vector3(0.11f, 0.08f, 0.12f), new Vector3(0, 40, 0));
                    Pezzo(petto, Forme.Cristallo, vivo, new Vector3(0, 0.3f, 0.16f), new Vector3(0.05f, 0.08f, 0.03f));
                    break;
                case Aspetto.Arma.Palmi:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Tornito("anello del polso", 16, new Vector2(0.075f, -0.015f), new Vector2(0.095f, 0), new Vector2(0.075f, 0.015f)), vivo, new Vector3(0, 0.04f, 0));
                        Pezzo(mano, Forme.Uovo, vivo, new Vector3(0, -0.05f, 0.05f), new Vector3(0.03f, 0.03f, 0.03f));
                    }
                    break;
                case Aspetto.Arma.Sfere:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Uovo, m, new Vector3(0, -0.13f, 0.05f), new Vector3(0.1f, 0.1f, 0.1f));
                        Pezzo(mano, Forme.Tornito("bracciale d'acqua", 16, new Vector2(0.07f, -0.05f), new Vector2(0.1f, 0), new Vector2(0.07f, 0.05f)), vivo, new Vector3(0, 0.08f, 0));
                    }
                    break;
                case Aspetto.Arma.Artigli:
                case Aspetto.Arma.ArtigliDOsso:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Roccia, m, new Vector3(0, 0.02f, 0), new Vector3(0.075f, 0.1f, 0.075f));
                        for (int i = -1; i <= 1; i++) Pezzo(mano, Forme.Punta, m, new Vector3(0.035f * i, -0.06f, 0.03f), new Vector3(0.045f, 0.24f, 0.045f), new Vector3(165, 0, 9 * i));
                    }
                    if (quale == Aspetto.Arma.Artigli)
                        for (int i = 0; i < 3; i++) Pezzo(petto, Forme.Punta, vivo, new Vector3(0, 0.42f - 0.15f * i, -0.13f), new Vector3(0.05f, 0.24f - 0.04f * i, 0.13f), new Vector3(-60, 0, 0));
                    else
                        foreach (int v in new[] { -1, 1 }) Pezzo(testa, Forme.Punta, m, new Vector3(0.095f * v, 0.25f, 0f), new Vector3(0.05f, 0.24f, 0.05f), new Vector3(-20, 0, -38 * v));
                    break;
                case Aspetto.Arma.Bracciali:
                    foreach (Transform mano in mani)
                    {
                        Pezzo(mano, Forme.Tornito("bracciale", 12, new Vector2(0.07f, -0.06f), new Vector2(0.088f, -0.05f), new Vector2(0.088f, 0.05f), new Vector2(0.07f, 0.06f)), scuro, new Vector3(0, 0.11f, 0));
                        for (int i = 0; i < 3; i++) Pezzo(mano, Forme.Cristallo, m, Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.1f + Vector3.up * 0.08f, new Vector3(0.025f, 0.12f, 0.025f), new Vector3(24, i * 120, 12));
                    }
                    break;
                case Aspetto.Arma.Nastri:
                    foreach (Transform mano in mani)
                        for (int i = 0; i < 4; i++) Pezzo(mano, Forme.Cristallo, m, new Vector3(0.05f * (i % 2 == 0 ? 1 : -1), -0.06f - 0.1f * i, 0.02f * i), new Vector3(0.05f, 0.12f, 0.008f), new Vector3(10 * i, 25 * i, i % 2 == 0 ? 20 : -20));
                    Pezzo(testa, Forme.Cristallo, m, new Vector3(0, 0.215f, 0.112f), new Vector3(0.026f, 0.06f, 0.005f));
                    break;
                case Aspetto.Arma.Lancia:
                    Impugna("Lancia");
                    Pezzo(Arma, Forme.Tornito("asta", 8, new Vector2(0, -0.75f), new Vector2(0.018f, -0.74f), new Vector2(0.022f, 0.7f), new Vector2(0, 0.72f)), vivo);
                    Pezzo(Arma, Forme.Cristallo, m, new Vector3(0, 0.98f, 0), new Vector3(0.1f, 0.34f, 0.05f));
                    Pezzo(Arma, Forme.Cristallo, m, new Vector3(0.05f, 0.78f, 0), new Vector3(0.05f, 0.15f, 0.04f), new Vector3(0, 0, -35));
                    Pezzo(Arma, Forme.Cristallo, m, new Vector3(-0.05f, 0.78f, 0), new Vector3(0.05f, 0.15f, 0.04f), new Vector3(0, 0, 35));
                    break;
                case Aspetto.Arma.Bastone:
                    Impugna("Bastone");
                    Pezzo(Arma, Forme.Tornito("asta", 8, new Vector2(0, -0.75f), new Vector2(0.018f, -0.74f), new Vector2(0.022f, 0.7f), new Vector2(0, 0.72f)), scuro);
                    Pezzo(Arma, Forme.Tornito("corona", 20, new Vector2(0.15f, -0.02f), new Vector2(0.19f, 0), new Vector2(0.15f, 0.02f)), m, new Vector3(0, 0.92f, 0), default, new Vector3(90, 0, 0));
                    Pezzo(Arma, Forme.Uovo, vivo, new Vector3(0, 0.92f, 0), new Vector3(0.07f, 0.07f, 0.07f));
                    foreach (int v in new[] { -1, 1 }) Pezzo(Arma, Forme.Punta, m, new Vector3(0.14f * v, 0.82f, 0), new Vector3(0.05f, 0.14f, 0.05f), new Vector3(0, 0, 150 * v));
                    break;
                case Aspetto.Arma.Spada:
                    Impugna("Spada");
                    Lama(Arma, m, scuro, 1.05f, 0.05f);
                    Pezzo(Arma, Forme.Cristallo, vivo, new Vector3(0, 0.06f, 0), new Vector3(0.09f, 0.025f, 0.05f));
                    break;
                case Aspetto.Arma.LameFluide:
                    Impugna("Lama");
                    for (int i = 0; i < 6; i++) Pezzo(Arma, Forme.Cristallo, i % 2 == 0 ? m : vivo, new Vector3(0.05f * Mathf.Sin(i * 0.9f) * i * 0.6f, 0.12f + 0.15f * i, 0), new Vector3(0.09f - 0.01f * i, 0.13f, 0.045f), new Vector3(0, 0, -9 * i));
                    Pezzo(pugnoS, Forme.Uovo, vivo, new Vector3(0, -0.1f, 0.03f), new Vector3(0.07f, 0.07f, 0.07f));
                    break;
                case Aspetto.Arma.DueSpade:
                    Impugna("Spada");
                    Lama(Arma, m, vivo, 0.95f, 0.075f);
                    Lama(Seconda(), m, vivo, 0.95f, 0.075f);
                    break;
                case Aspetto.Arma.Pugnali:
                    Impugna("Pugnale");
                    Lama(Arma, m, vivo, 0.42f, 0.05f);
                    Lama(Seconda(), m, vivo, 0.42f, 0.05f);
                    break;
                case Aspetto.Arma.LameDiLuce:
                    Impugna("Lama di luce");
                    foreach (Transform t in new[] { Arma, Seconda() })
                    {
                        Pezzo(t, Forme.Cristallo, m, new Vector3(0, 0.38f, 0), new Vector3(0.07f, 0.4f, 0.035f));
                        Pezzo(t, Forme.Cristallo, vivo, new Vector3(0, 0.02f, 0), new Vector3(0.09f, 0.09f, 0.05f));
                    }
                    for (int i = 0; i < 3; i++) Pezzo(petto, Forme.Cristallo, m, new Vector3(0.24f * (i - 1), 0.55f + (i == 1 ? 0.18f : 0), -0.26f), new Vector3(0.06f, 0.16f, 0.03f), new Vector3(-12, 0, -18 * (i - 1)));
                    break;
                case Aspetto.Arma.MartelloEScudo:
                    Impugna("Martello");
                    Pezzo(Arma, Forme.Tornito("manico", 8, new Vector2(0, -0.35f), new Vector2(0.022f, -0.34f), new Vector2(0.025f, 0.6f), new Vector2(0, 0.62f)), scuro);
                    Pezzo(Arma, Forme.Roccia, m, new Vector3(0, 0.66f, 0), new Vector3(0.13f, 0.12f, 0.24f));
                    Pezzo(Arma, Forme.Cristallo, vivo, new Vector3(0, 0.66f, 0), new Vector3(0.15f, 0.07f, 0.1f));
                    Pezzo(gomitoS, Forme.Tornito("scudo", 24, new Vector2(0, -0.05f), new Vector2(0.27f, -0.02f), new Vector2(0.3f, 0.02f), new Vector2(0.12f, 0.06f), new Vector2(0, 0.08f)), m, new Vector3(-0.09f, -0.18f, 0.04f), default, new Vector3(0, 0, 90));
                    Pezzo(gomitoS, Forme.Cristallo, vivo, new Vector3(-0.16f, -0.18f, 0.04f), new Vector3(0.05f, 0.16f, 0.16f));
                    break;
            }
        }

        void Impugna(string nome)
        {
            Arma = Perno(manoD, nome, new Vector3(0, -0.08f, 0));
            Arma.localRotation = Quaternion.Euler(90, 0, 0);
        }

        // L'arma della mano sinistra: resta puntata in avanti rispetto alla mano.
        Transform Seconda()
        {
            seconda = Perno(manoS, "Seconda", new Vector3(0, -0.08f, 0));
            seconda.localRotation = Quaternion.Euler(75, 0, 0);
            return seconda;
        }

        void Lama(Transform t, Material lama, Material elsa, float lunga, float larga)
        {
            Pezzo(t, Forme.Cristallo, lama, new Vector3(0, 0.08f + lunga / 2f, 0), new Vector3(larga, lunga / 2f, larga * 0.35f));
            Pezzo(t, Forme.Uovo, elsa, new Vector3(0, 0.07f, 0), new Vector3(larga * 1.6f, 0.018f, 0.04f));
            Pezzo(t, Forme.Uovo, elsa, new Vector3(0, -0.05f, 0), new Vector3(0.022f, 0.1f, 0.022f));
        }

        Transform Perno(Transform padre, string nome, Vector3 posizione)
        {
            var t = new GameObject(nome).transform;
            t.SetParent(padre, false);
            t.localPosition = posizione;
            return t;
        }

        void Pezzo(Transform padre, Mesh forma, Material m, Vector3 posizione = default, Vector3 scala = default, Vector3 rotazione = default) =>
            pezzi.Add(Forme.Pezzo(padre, forma.name, forma, m, posizione, scala, rotazione).GetComponent<Renderer>());

        Material Nuovo(Shader shader, Color colore, Color ombra, float luce = 0f)
        {
            var m = new Material(shader) { hideFlags = HideFlags.DontSave };
            m.SetColor(ColoreId, colore);
            m.SetColor("_Ombra", ombra);
            m.SetFloat("_Luce", luce);
            materiali.Add(m);
            colori[m] = colore;
            return m;
        }

        /// <summary>Lampo bianco di quando si viene colpiti, da 0 a 1.</summary>
        public void Lampeggia(float quanto) { foreach (Material m in materiali) m.SetFloat(LampoId, quanto); }

        /// <summary>Il contorno del corpo è più fine di quello dell'arma: i vestiti hanno dettagli piccoli.</summary>
        public void Contorna(Color colore, float spessore) { foreach (Material m in materiali) { m.SetColor(ContornoId, colore); m.SetFloat(SpessoreId, spessore * (m == vestito ? 0.42f : 0.7f)); } }

        /// <summary>Vela tutti i colori verso uno: il gelo, il basalto, il bozzolo.</summary>
        public void Tingi(Color verso, float quanto)
        {
            vestito.SetColor(VeloId, verso.ConAlfa(quanto));
            foreach (var (m, suo) in colori) m.SetColor(ColoreId, Color.Lerp(suo, verso, quanto));
        }

        /// <summary>Alza la figura da terra e la ingrandisce, solo per l'occhio: gli urti restano dove sono.</summary>
        public void Solleva(float metri, float scala)
        {
            radice.localPosition = Vector3.up * metri;
            radice.localScale = Vector3.one * (scala * altezza);
        }

        /// <summary>Scala diversa sui tre assi: serve al disegno che prende corpo.</summary>
        public void Scala(Vector3 scala) => radice.localScale = scala * altezza;

        /// <summary>Da qui in poi si vedono solo i contorni, come in uno schizzo. Non si torna indietro.</summary>
        public void SoloLinee()
        {
            vestito.SetFloat("_Schizzo", 1f);
            foreach (Material m in colori.Keys) { m.SetColor(ColoreId, Color.white); m.SetColor("_Ombra", Color.white); m.SetFloat("_Luce", 0f); }
        }

        Scheletro scheletro;
        Shader inchiostroSuo;

        /// <summary>Per un attimo il corpo diventa una sagoma e si vedono le ossa.</summary>
        public void Radiografa(bool si, bool rovescio)
        {
            if (!si && scheletro == null) return;
            scheletro ??= new Scheletro(this, inchiostroSuo, pezzi);
            scheletro.Mostra(si, rovescio);
        }

        bool mostrata = true;
        public void Mostra(bool visibile) 
        {
            if (visibile == mostrata) return;
            mostrata = visibile;
            foreach (Renderer r in pezzi) r.enabled = visibile;
        }

        /// <summary>
        /// Trasforma la figura, nella posa in cui è, in una statuina ferma: un pezzo solo per ogni materiale.
        /// Forme e materiali vanno distrutti da chi la riceve.
        /// </summary>
        public Transform Fondi(Transform padre, List<Object> daButtare)
        {
            var statuina = new GameObject("Miniatura").transform;
            statuina.SetParent(padre, false);
            var perMateriale = new Dictionary<Material, List<CombineInstance>>();
            var passeggere = new List<Mesh> { forma };
            foreach (Renderer r in pezzi)
            {
                Material m = r.sharedMaterial;
                if (!perMateriale.TryGetValue(m, out List<CombineInstance> suoi)) perMateriale[m] = suoi = new List<CombineInstance>();
                Mesh sua;
                if (r == corpo) { corpo.BakeMesh(sua = new Mesh { hideFlags = HideFlags.DontSave }, true); passeggere.Add(sua); }
                else sua = r.GetComponent<MeshFilter>().sharedMesh;
                suoi.Add(new CombineInstance { mesh = sua, transform = radice.worldToLocalMatrix * r.transform.localToWorldMatrix });
            }
            foreach (var (m, suoi) in perMateriale)
            {
                var unita = new Mesh { name = "Miniatura", hideFlags = HideFlags.DontSave };
                unita.CombineMeshes(suoi.ToArray(), true, true);
                Forme.Pezzo(statuina, "Parte", unita, m);
                daButtare.Add(unita);
            }
            daButtare.AddRange(materiali);
            foreach (Mesh p in passeggere) Object.Destroy(p);
            Object.Destroy(radice.gameObject);
            return statuina;
        }

        public void Distruggi()
        {
            scheletro?.Distruggi();
            foreach (Material m in materiali) Object.Destroy(m);
            Object.Destroy(forma);
            if (radice != null) Object.Destroy(radice.gameObject);
        }
    }
}
