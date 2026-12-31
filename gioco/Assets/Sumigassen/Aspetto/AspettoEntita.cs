using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Disegna ciò che le spell lasciano nell'arena, a partire dai soli dati arrivati dalla rete.
    /// La forma viene dal genere, i colori e i detriti dallo stile della sottoclasse.
    /// </summary>
    [RequireComponent(typeof(EntitaInRete))]
    public class AspettoEntita : MonoBehaviour
    {
        const int CatenaFusa = 108, Eruzione = 106, FrustaDiFango = 1008, Arpione = 1208;

        [SerializeField] Shader inchiostro;
        [SerializeField] Shader velo;
        [SerializeField] Shader materia;

        EntitaInRete entita;
        DatiEntita dati;
        Spell spell;
        Stile stile;
        Transform corpo;
        readonly List<Material> materiali = new();
        Material principale;
        LineRenderer catena;
        System.Action<float, float> anima;
        Figura copia;
        Colata colata, pozza;
        CorpoFluido fluido;
        AspettoCombo combo;

        bool atterrata, indurita;
        float orologio, nata, prossimaGoccia, passo, velocita;
        Vector3 precedente;
        Color colore, chiaro;
        GenereEntita genere;
        AspettoCreatura aspetto;

        void Start()
        {
            entita = GetComponent<EntitaInRete>();
            dati = entita.Dati;
            nata = Time.time;
            spell = Schede.Trova(dati.spell);
            stile = Stili.DiSpell(dati.spell);
            colore = stile.effetto;
            chiaro = stile.chiaro;
            genere = (GenereEntita)dati.genere;
            aspetto = (AspettoCreatura)dati.aspetto;
            precedente = transform.position;
            corpo = new GameObject("Corpo").transform;
            corpo.SetParent(transform, false);

            // Le arene che non si stanno guardando non si disegnano.
            if (IncontroInRete.Attuale != null && entita.Incontro != IncontroInRete.Attuale.Stato.numero) { enabled = false; return; }

            switch (genere)
            {
                case GenereEntita.Proiettile: Proiettile(); break;
                case GenereEntita.Zona: Zona(); break;
                case GenereEntita.Striscia: Striscia(); break;
                case GenereEntita.Muro: Muro(); break;
                case GenereEntita.Segno: Segno(); break;
                case GenereEntita.Lampo: Lampo(); break;
                case GenereEntita.Raggio: Raggio(); break;
                case GenereEntita.Linea: Linea(); break;
                case GenereEntita.Stella: Stella(); break;
                case GenereEntita.Creatura: Creatura(); break;
                case GenereEntita.Colata: NasceColata(); break;
                case GenereEntita.Combo: if (TutteLeCombo.Trova(dati.aspetto) is { } quale) combo = new AspettoCombo(corpo, quale, dati.raggio, (c, l) => Pieno(c, l), (c, a, o) => Velato(c, a, o)); break;
            }
        }

        void OnDestroy()
        {
            if (colata != null)
            {
                if (enabled && gameObject.scene.isLoaded) CrollaColata();
                colata.Distruggi();
            }
            // Un proiettile che sparisce ha colpito qualcosa: lo si vede dagli schizzi.
            if (enabled && nata > 0f && gameObject.scene.isLoaded && genere is GenereEntita.Proiettile or GenereEntita.Creatura or GenereEntita.Stella)
                Scintille.Scoppio(transform.position - Vector3.up * 0.1f, 0.3f, colore, chiaro, genere == GenereEntita.Creatura ? 26 : 14);
            copia?.Distruggi();
            fluido?.Distruggi();
            pozza?.Distruggi();
            foreach (Material m in materiali) Destroy(m);
        }

        void Update()
        {
            float eta = Time.time - nata, dt = Mathf.Max(Time.deltaTime, 0.0001f);
            velocita = Mathf.Lerp(velocita, (transform.position - precedente).magnitude / dt, 0.25f);
            precedente = transform.position;
            switch (genere)
            {
                case GenereEntita.Proiettile: AvanzaProiettile(); break;
                case GenereEntita.Zona or GenereEntita.Striscia or GenereEntita.Muro: AvanzaTerreno(eta); break;
                case GenereEntita.Segno: AvanzaSegno(eta); break;
                case GenereEntita.Lampo or GenereEntita.Linea: AvanzaLampo(eta); break;
                case GenereEntita.Raggio: AvanzaRaggio(eta); break;
                case GenereEntita.Stella: corpo.localRotation = Quaternion.Euler(0, eta * 90f, 0); break;
                case GenereEntita.Creatura: AvanzaCreatura(eta); break;
                case GenereEntita.Colata: AvanzaColata(); break;
                case GenereEntita.Combo: combo?.Aggiorna(eta); break;
            }
        }

        void LateUpdate() { colata?.Mostra(); pozza?.Mostra(); }

        static uint Ora => (Netcode.IsServerRole ? Netcode.Tick : Netcode.InterpolationTick) is { IsValid: true } t ? t.TickIndexForValidTick : 0;

        // ---------- proiettili ----------

        bool Tira => dati.spell is CatenaFusa or FrustaDiFango or Arpione;

        void Proiettile()
        {
            float g = Mathf.Clamp(dati.raggio * 1.7f, 0.45f, 2.2f);
            if (Tira && spell.sottoclasse == Sottoclasse.Lava)
            {
                fluido = new CorpoFluido(materia, spell.sottoclasse, 0.3f, Mathf.Repeat(dati.inizio * 0.137f, 1f), false);
                return;
            }
            if (Tira)
            {
                Forme.Pezzo(corpo, "Gancio", Forme.Roccia, Pieno(stile.materiale), default, Vector3.one * 0.24f);
                for (int i = 0; i < 3; i++) Forme.Pezzo(corpo, "Punta", Forme.Punta, Pieno(colore, 0.8f), default, new Vector3(0.16f, 0.42f, 0.16f), new Vector3(90, i * 120, 0));
                catena = gameObject.AddComponent<LineRenderer>();
                catena.sharedMaterial = Pieno(colore, 0.6f);
                catena.widthMultiplier = 0.11f;
                catena.positionCount = 2;
                return;
            }
            if (spell?.sottoclasse == Sottoclasse.BestieMarine && spell.nome != "Onda dei predatori") { SqualoVolante(g); return; }
            if (spell != null && Peso.Molle(spell.sottoclasse))
            {
                // Onde larghe, oppure palle con la coda. Le lame d'ombra e i filamenti restano sottili.
                bool onda = dati.larghezza > 0f || spell.nome.StartsWith("Onda");
                float r = onda ? Mathf.Max(0.5f, dati.raggio) : Mathf.Clamp(dati.raggio * (stile.materia == Materia.Ombra ? 0.55f : 0.95f), 0.16f, 1.1f);
                fluido = new CorpoFluido(materia, spell.sottoclasse, r, Mathf.Repeat(dati.inizio * 0.137f, 1f), onda);
                return;
            }
            switch (stile.materia)
            {
                case Materia.Roccia or Materia.Fango:
                    Forme.Pezzo(corpo, "Masso", stile.materia == Materia.Fango ? Forme.Uovo : Forme.Roccia, Pieno(colore), default, Vector3.one * g * 0.55f, new Vector3(20, 40, 0));
                    for (int i = 0; i < 4; i++) Forme.Pezzo(corpo, "Pezzo", Forme.Roccia, Pieno(chiaro), Quaternion.Euler(0, 0, i * 90) * Vector3.right * g * 0.5f + Vector3.back * 0.3f * g, Vector3.one * g * 0.16f);
                    break;
                case Materia.Acqua or Materia.Vento:
                    // Una mezzaluna di traverso: onde e lame d'aria.
                    for (int i = -3; i <= 3; i++) Forme.Pezzo(corpo, "Onda", Forme.Cristallo, Pieno(i % 2 == 0 ? colore : chiaro, 0.4f), new Vector3(i * g * 0.17f, 0, -Mathf.Abs(i) * g * 0.13f), new Vector3(g * 0.13f, g * 0.24f, g * 0.13f), new Vector3(75, 0, i * 9));
                    break;
                case Materia.Osso:
                    Forme.Pezzo(corpo, "Teschio", Forme.Uovo, Pieno(stile.materiale), default, new Vector3(0.24f, 0.27f, 0.27f));
                    foreach (int v in new[] { -1, 1 }) Forme.Pezzo(corpo, "Occhio", Forme.Uovo, Pieno(colore, 1f), new Vector3(0.09f * v, 0.04f, 0.2f), Vector3.one * 0.07f);
                    break;
                case Materia.Fuoco or Materia.Luce:
                    bool raggio = stile.materia == Materia.Luce;
                    Forme.Pezzo(corpo, "Cuore", raggio ? Forme.Cristallo : Forme.Uovo, Pieno(chiaro, 1.2f), default, raggio ? new Vector3(0.14f, 1.5f, 0.14f) : Vector3.one * g * 0.35f, new Vector3(90, 0, 0));
                    Forme.Pezzo(corpo, "Alone", raggio ? Forme.Cristallo : Forme.Uovo, Velato(colore, 0.45f, 0.6f), default, raggio ? new Vector3(0.3f, 1.8f, 0.3f) : Vector3.one * g * 0.55f, new Vector3(90, 0, 0));
                    break;
                default:
                    Forme.Pezzo(corpo, "Punta", Forme.Cristallo, Pieno(colore, 0.5f), default, new Vector3(0.3f, 0.85f, 0.3f) * g, new Vector3(90, 0, 0));
                    Forme.Pezzo(corpo, "Coda", Forme.Cristallo, Pieno(chiaro, 0.8f), Vector3.back * 0.45f * g, new Vector3(0.16f, 0.7f, 0.16f) * g, new Vector3(90, 0, 0));
                    break;
            }
        }

        void SqualoVolante(float g)
        {
            Forme.Pezzo(corpo, "Corpo", Forme.Uovo, Pieno(stile.effetto), Vector3.down * 0.4f, new Vector3(0.24f, 0.22f, 0.6f) * Mathf.Max(1f, g * 0.8f));
            Forme.Pezzo(corpo, "Pinna", Forme.Punta, Pieno(stile.effetto), Vector3.down * 0.25f, new Vector3(0.1f, 0.6f, 0.4f) * Mathf.Max(1f, g * 0.8f), new Vector3(-25, 0, 0));
            Forme.Pezzo(corpo, "Muso", Forme.Punta, Pieno(chiaro, 0.3f), new Vector3(0, -0.42f, 0.5f), new Vector3(0.2f, 0.5f, 0.16f), new Vector3(90, 0, 0));
        }

        void AvanzaProiettile()
        {
            if (fluido != null)
            {
                float eta = Time.time - nata;
                PersonaggioInRete chi = Tira ? Trova(dati.autore) : null;
                fluido.Aggiorna(transform.position, transform.forward, eta, dati.larghezza > 0f ? 1f + dati.larghezza * eta / Mathf.Max(0.3f, dati.raggio) : 1f, chi != null ? chi.transform.position + Vector3.up * 1.15f + transform.forward * 0.4f : null);
                return;
            }
            bool gira = stile.materia is not (Materia.Acqua or Materia.Vento or Materia.Osso) && spell?.sottoclasse != Sottoclasse.BestieMarine;
            if (gira) corpo.localRotation *= Quaternion.Euler(0, 0, 720f * Time.deltaTime);
            // Alcune onde si allargano mentre avanzano: la crescita viaggia nella larghezza.
            if (dati.larghezza > 0f) corpo.localScale = Vector3.one * (1f + dati.larghezza * (Time.time - nata) / Mathf.Max(0.3f, dati.raggio));
            if (Time.time >= prossimaGoccia)
            {
                prossimaGoccia = Time.time + 0.02f;
                Scintille.Goccia(transform.position, -transform.forward * 2f + Random.insideUnitSphere * 0.6f, Random.value < 0.5f ? colore : chiaro, 0.1f, 0.25f);
            }
            if (catena == null) return;
            PersonaggioInRete autore = Trova(dati.autore);
            catena.enabled = autore != null;
            if (autore == null) return;
            catena.SetPosition(0, autore.transform.position + Vector3.up * 1.15f);
            catena.SetPosition(1, transform.position);
        }

        static PersonaggioInRete Trova(int numero)
        {
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (p.Numero == numero) return p;
            return null;
        }

        // ---------- colate di lava ----------

        static readonly Color Fumo = new(0.95f, 0.96f, 0.98f), Sasso = new(0.36f, 0.31f, 0.32f);

        void NasceColata()
        {
            Sagoma s = entita.Sagoma;
            float seme = Mathf.Repeat(dati.inizio * 0.137f + s.centro.x * 0.31f + s.centro.z * 0.17f, 1f);
            colata = new Colata(materia, s, dati.origine, seme, p => Quota(p, s.centro.y));
            
            // Chi entra a metà partita trova la roccia già fatta, senza scoppi vecchi.
            orologio = (float)Ora - dati.tocca;
            atterrata = orologio > 30f;
            indurita = dati.calore.Fase(Ora) == FaseMateria.Roccia;
            if (!atterrata && dati.origine.y > s.centro.y) Suoni.Fai("lancio.lava", dati.origine, 0.6f);
        }

        // L'altezza di ciò che sta sotto un punto, personaggi esclusi: ci cadono gli schizzi e ciò che cola dai bordi.
        static readonly RaycastHit[] sotto = new RaycastHit[8];
        static float Quota(Vector3 p, float da)
        {
            int quanti = Physics.RaycastNonAlloc(new Vector3(p.x, da + 1.2f, p.z), Vector3.down, sotto, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float q = da - 6f;
            for (int i = 0; i < quanti; i++) if (sotto[i].collider is not CharacterController && sotto[i].point.y > q) q = sotto[i].point.y;
            return q;
        }

        void AvanzaColata()
        {
            DatiEntita d = entita.Dati;
            // Il tempo scorre liscio con i fotogrammi e si riallinea piano a quello della rete.
            float vero = (float)Ora - d.tocca;
            orologio += Time.deltaTime * Tempo.IstantiAlSecondo;
            orologio = Mathf.Abs(vero - orologio) > 12f ? vero : Mathf.Lerp(orologio, vero, 0.05f);
            uint ora = d.tocca + (uint)Mathf.Max(0f, orologio);
            float aTerra = orologio * Tempo.Istante, freddo = d.calore.Freddo(ora);
            Sagoma s = entita.Sagoma;
            colata.Aggiorna(aTerra, freddo, d.velocita > 0f ? Mathf.Max(0f, aTerra) * d.velocita : float.MaxValue, d.crepe);

            if (!atterrata && aTerra >= 0f)
            {
                atterrata = true;
                float grande = s.forma == FormaMateria.Altopiano ? 1f : 0.55f;
                Scintille.Scoppio(s.centro, Mathf.Min(s.Ingombro, 3f), colore, chiaro, Mathf.RoundToInt(26 * grande + 10));
                Scossa.Dai(s.forma == FormaMateria.Altopiano ? 0.4f : 0.12f);
                Suoni.Fai("impatto.lava", s.centro, 0.6f + 0.4f * grande, Random.Range(0.85f, 1.05f));
            }
            bool roccia = freddo >= 1f;
            if (roccia != indurita)
            {
                indurita = roccia;
                Suoni.Fai(roccia ? "impatto.roccia" : "lancio.lava", s.centro, 0.55f, roccia ? 0.8f : 0.9f);
                if (!roccia) Scintille.Scoppio(s.centro, Mathf.Min(s.Ingombro, 3f), colore, chiaro, 26);
            }
            if (freddo > 0.75f || Time.time < prossimaGoccia) return;
            // Finché è calda sputa braci.
            prossimaGoccia = Time.time + 0.08f;
            Vector3 p = colata.PuntoACaso();
            Scintille.Goccia(p, Vector3.up * Random.Range(0.8f, 2.4f), Random.value < 0.5f ? colore : chiaro, Random.Range(0.05f, 0.12f), Random.Range(0.3f, 0.6f));
        }

        // Quando cede si sbriciola: i sassi cadono fino a ciò che c'è sotto.
        void CrollaColata()
        {
            Sagoma s = entita.Sagoma;
            int quanti = s.forma == FormaMateria.Altopiano ? 34 : s.forma == FormaMateria.Pozza ? 12 : 20;
            for (int i = 0; i < quanti; i++)
            {
                Vector3 p = colata.PuntoACaso();
                Macerie.Sasso(inchiostro, i % 4 == 0 ? Sasso * 0.7f : Sasso, p, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.5f, 3f), Random.Range(-1.5f, 1.5f)), Random.Range(0.12f, 0.34f), s.centro.y > 0.3f ? 0.08f : s.centro.y + 0.08f);
            }
            if (indurita) Suoni.Fai("impatto.roccia", s.centro, 0.9f, 0.7f);
            Scossa.Dai(0.08f);
        }

        // Il vapore è bianco e denso: chi c'è dentro non si vede.
        void Vapore()
        {
            principale = Velato(Fumo, 0.35f, onda: 1f);
            Forme.Pezzo(corpo, "Velo", Forme.Disco, principale, Vector3.up * 0.05f, new Vector3(dati.raggio, 1, dati.raggio));
            Material a = Pieno(Fumo), b = Pieno(new Color(0.82f, 0.86f, 0.92f));
            foreach (Material m in new[] { a, b }) m.SetFloat("_Spessore", 0f);
            int quante = Mathf.RoundToInt(dati.raggio * 8f);
            for (int i = 0; i < quante; i++)
            {
                float r = Mathf.Sqrt((i + 0.5f) / quante) * dati.raggio * 0.92f;
                Vector3 p = Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * r;
                Forme.Pezzo(corpo, "Vapore", Forme.Uovo, i % 3 == 0 ? b : a, p + Vector3.up * Random.Range(0.4f, 1.9f), Vector3.one * Random.Range(0.75f, 1.25f));
            }
            Suoni.Fai("impatto.acqua", transform.position, 0.8f, 1.3f);
            for (int i = 0; i < 16; i++)
            {
                Vector2 c = Random.insideUnitCircle * dati.raggio;
                Macerie.Nube(inchiostro, Fumo, transform.position + new Vector3(c.x, 0.4f, c.y), new Vector3(c.x * 0.4f, Random.Range(1.4f, 3f), c.y * 0.4f), Random.Range(0.3f, 0.7f), Random.Range(1f, 2.4f));
            }
        }

        // ---------- terreno ----------

        void Zona()
        {
            if (aspetto == AspettoCreatura.Vapore) { Vapore(); return; }
            bool denso = stile.materia is Materia.Fango or Materia.Roccia, aura = spell?.genere is Genere.Difesa || spell?.superiore == true && dati.raggio < 5f;
            principale = Velato(colore, denso ? 0.94f : aura ? 0.25f : 0.6f, onda: 1f);
            Forme.Pezzo(corpo, "Pozza", Forme.Disco, principale, Vector3.up * 0.03f, new Vector3(dati.raggio, 1, dati.raggio));
            if (aspetto == AspettoCreatura.Globo)
            {
                Forme.Pezzo(corpo, "Cupola", Forme.Cupola, Velato(colore, 0.22f, 0.5f), default, new Vector3(dati.raggio, dati.raggio * 0.75f, dati.raggio));
                Forme.Pezzo(corpo, "Nucleo", Forme.Uovo, Pieno(chiaro, 1f), Vector3.up * 1.1f, Vector3.one * 0.35f);
                return;
            }
            if (stile.materia is Materia.Fango or Materia.Acqua && dati.raggio < 12f && !aura) Allaga();
            if (stile.materia == Materia.Fumo && dati.raggio is > 2f and < 9f) { Nuvola(); return; }
            Sparpaglia(Mathf.Min(aura ? 0 : 26, Mathf.RoundToInt(dati.raggio * (denso ? 3f : 4f))), _ =>
            {
                float a = Random.value * Mathf.PI * 2f, r = Mathf.Sqrt(Random.value) * dati.raggio * 0.94f;
                return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            });
        }

        // Fango e acqua a terra hanno spessore: una massa che si apre, con le onde e il bordo gonfio.
        void Allaga()
        {
            var d = dati;
            d.forma = (int)(dati.raggio > 4.2f ? FormaMateria.Altopiano : FormaMateria.Pozza);
            d.altezza = stile.materia == Materia.Fango ? 0.22f : 0.14f;
            d.profilo1 = d.profilo2 = d.profilo3 = d.profilo4 = uint.MaxValue;
            float y = transform.position.y;
            pozza = new Colata(materia, new Sagoma(d, transform.position, transform.forward), transform.position + Vector3.up * 0.6f, Mathf.Repeat(dati.inizio * 0.137f, 1f), p => Quota(p, y), spell?.sottoclasse ?? default);
            corpo.GetChild(0).gameObject.SetActive(false);
        }

        // Il fumo deve nascondere davvero: palle dense, alte più di una persona.
        void Nuvola()
        {
            Material a = Pieno(new Color(0.42f, 0.39f, 0.42f)), b = Pieno(new Color(0.56f, 0.53f, 0.55f));
            foreach (Material m in new[] { a, b }) m.SetFloat("_Spessore", 0f);
            int quante = Mathf.RoundToInt(dati.raggio * 7f);
            for (int i = 0; i < quante; i++)
            {
                float r = Mathf.Sqrt((i + 0.5f) / quante) * dati.raggio * 0.9f;
                Vector3 p = Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * r;
                float g = Mathf.Lerp(1.5f, 0.85f, r / dati.raggio);
                Forme.Pezzo(corpo, "Fumo", Forme.Uovo, i % 3 == 0 ? b : a, p + Vector3.up * Random.Range(0.4f, 1.5f), Vector3.one * g * Random.Range(0.8f, 1.1f));
            }
        }

        void Striscia()
        {
            principale = Velato(colore, stile.materia is Materia.Roccia or Materia.Fango ? 0.94f : 0.62f, onda: 1f);
            Forme.Pezzo(corpo, "Colata", Forme.Striscia, principale, Vector3.up * 0.035f, new Vector3(dati.larghezza, 1, 0.01f));
        }

        void Muro()
        {
            principale = Velato(colore, dati.solido ? 0.2f : 0.45f, onda: 1f);
            float alto = dati.altezza > 0f ? dati.altezza : 2.6f;
            if (aspetto == AspettoCreatura.Montagna)
            {
                Material pietra = Pieno(stile.materiale), neve = Pieno(Color.white);
                Forme.Pezzo(corpo, "Monte", Forme.Punta, pietra, default, new Vector3(dati.larghezza * 1.25f, alto, 2.6f));
                Forme.Pezzo(corpo, "Cima", Forme.Punta, neve, Vector3.up * alto * 0.62f, new Vector3(dati.larghezza * 0.55f, alto * 0.42f, 1.15f));
                Forme.Pezzo(corpo, "Spalla", Forme.Punta, pietra, new Vector3(dati.larghezza * 0.42f, 0, 0.1f), new Vector3(dati.larghezza * 0.7f, alto * 0.6f, 1.8f), new Vector3(0, 40, 0));
                return;
            }
            Material roccia = Pieno(stile.materiale), secondo = Pieno(chiaro);
            int colonne = Mathf.Max(2, Mathf.RoundToInt(dati.larghezza / 0.55f));
            for (int i = 0; i < colonne; i++)
            {
                float x = (i + 0.5f) / colonne * dati.larghezza - dati.larghezza / 2f;
                Forme.Pezzo(corpo, "Colonna", Forme.Colonna, i % 3 == 1 ? secondo : roccia, new Vector3(x, -0.1f, Random.Range(-0.1f, 0.1f)), new Vector3(0.36f, alto * Random.Range(0.86f, 1.04f), dati.solido ? 0.5f : 0.34f), new Vector3(Random.Range(-5f, 5f), Random.value * 90f, Random.Range(-5f, 5f)));
            }
            Forme.Pezzo(corpo, "Base", Forme.Striscia, principale, new Vector3(0, 0.03f, -0.8f), new Vector3(dati.larghezza + 0.6f, 1, 1.6f));
        }

        void Sparpaglia(int quanti, System.Func<int, Vector3> dove)
        {
            Mesh forma = stile.materia is Materia.Roccia or Materia.Fango or Materia.Fumo or Materia.Fuoco ? Forme.Roccia : stile.materia == Materia.Acqua ? Forme.Uovo : Forme.Punta;
            bool punta = forma == Forme.Punta, lame = aspetto == AspettoCreatura.Lame, mani = aspetto == AspettoCreatura.Mano, meduse = aspetto == AspettoCreatura.Meduse;
            Material m = meduse ? Velato(new Color(1f, 0.6f, 0.75f), 0.6f, 0.4f) : stile.materia == Materia.Roccia && spell?.sottoclasse != Sottoclasse.Lava ? Pieno(colore) : punta ? Pieno(stile.materiale, 0.35f) : Pieno(stile.materiale);
            for (int i = 0; i < quanti; i++)
            {
                float g = Random.Range(0.1f, 0.24f) * (lame ? 1.5f : 1f);
                Vector3 p = dove(i) + Vector3.up * (meduse ? Random.Range(0.6f, 1.5f) : 0.02f), storto = new Vector3(Random.Range(-14f, 14f), Random.value * 360f, Random.Range(-14f, 14f));
                if (meduse) { Forme.Pezzo(corpo, "Medusa", Forme.Cupola, m, p, Vector3.one * g * 1.3f); Forme.Pezzo(corpo, "Filo", Forme.Punta, m, p, new Vector3(g * 0.8f, g * 3f, g * 0.8f), new Vector3(180, 0, 0)); }
                else if (mani) { Forme.Pezzo(corpo, "Mano", Forme.Colonna, m, p, new Vector3(0.12f, 0.75f, 0.12f), storto); Forme.Pezzo(corpo, "Dita", Forme.Punta, m, p + Vector3.up * 0.7f, new Vector3(0.24f, 0.3f, 0.1f), storto); }
                else Forme.Pezzo(corpo, "Pezzo", forma, m, p, punta ? new Vector3(g, g * (lame ? 5f : 2.6f), g) : new Vector3(g, g * 0.6f, g), storto);
            }
        }

        void AvanzaTerreno(float eta)
        {
            uint ora = Ora;
            // Il raggio e la durata possono cambiare: per esempio quando il cielo grigio allarga i fumi.
            DatiEntita d = entita.Dati;
            float resta = Tempo.Mancano(d.fine, ora), cresciuta = dati.raggio > 0f ? d.raggio / dati.raggio : 1f;
            float nasce = Mathf.SmoothStep(0f, 1f, eta / 0.22f), svanisce = Mathf.Clamp01(1f - resta / 0.5f);
            principale.SetFloat("_Sciolto", svanisce);
            if (pozza != null)
            {
                pozza.Aggiorna(eta, 0f, float.MaxValue, 0);
                // Alla fine viene assorbita dal foglio.
                pozza.Oggetto.localScale = new Vector3(1f, Mathf.Max(0.02f, 1f - svanisce), 1f);
            }

            if (genere == GenereEntita.Striscia)
                corpo.GetChild(0).localScale = new Vector3(d.larghezza, 1f, Mathf.Max(0.01f, d.LunghezzaOra(ora)));
            else if (genere == GenereEntita.Muro)
                corpo.localScale = new Vector3(1f, Mathf.Max(0.01f, nasce * (1f - svanisce)), 1f);
            else
                corpo.localScale = new Vector3(nasce * cresciuta, Mathf.Max(0.01f, nasce * (1f - svanisce)), nasce * cresciuta);

            if (stile.materia == Materia.Lampo && genere == GenereEntita.Zona && Random.value < Time.deltaTime * 9f)
            {
                Vector3 Bordo() => transform.position + Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward * d.raggio * Random.Range(0.6f, 1f) + Vector3.up * Random.Range(0.06f, 0.3f);
                Folgori.Fai(inchiostro, Bordo(), Bordo(), 0.05f, 0.16f, 1);
            }
            if (Time.time < prossimaGoccia) return;
            prossimaGoccia = Time.time + (d.raggio > 8f ? 0.03f : 0.09f);
            Vector3 punto = genere switch
            {
                GenereEntita.Striscia => transform.TransformPoint(new Vector3((Random.value - 0.5f) * d.larghezza, 0.1f, Random.value * d.LunghezzaOra(ora))),
                GenereEntita.Muro => transform.TransformPoint(new Vector3((Random.value - 0.5f) * d.larghezza, Random.value * 2.2f, 0f)),
                _ => transform.position + Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * (Mathf.Sqrt(Random.value) * d.raggio)
            };
            Scintille.Goccia(punto, Vector3.up * Random.Range(0.8f, 2.4f), Random.value < 0.5f ? colore : chiaro, Random.Range(0.06f, 0.14f), Random.Range(0.3f, 0.6f));
        }

        // ---------- segni, scoppi e linee ----------

        void Segno()
        {
            principale = Velato(Tavolozza.Sigillo, 0.18f, onda: 0f);
            Forme.Pezzo(corpo, "Bordo", Forme.Disco, principale, Vector3.up * 0.04f, new Vector3(dati.raggio, 1, dati.raggio));
            Forme.Pezzo(corpo, "Interno", Forme.Disco, principale, Vector3.up * 0.05f, Vector3.one * 0.01f);
            var cade = new GameObject("Cade").transform;
            cade.SetParent(corpo, false);
            float g = Mathf.Clamp(dati.raggio * 0.4f, 0.6f, 2f);
            if (aspetto is AspettoCreatura.Sole or AspettoCreatura.Globo) return;
            if (aspetto == AspettoCreatura.Leviatano)
            {
                // Non cade dal cielo: emerge da sotto.
                for (int i = 0; i < 9; i++) Forme.Pezzo(cade, "Dente", Forme.Punta, Pieno(Color.white), Quaternion.Euler(0, i * 40, 0) * Vector3.forward * dati.raggio * 0.75f, new Vector3(0.5f, 1.6f, 0.5f), new Vector3(0, i * 40, 0));
                Forme.Pezzo(cade, "Gola", Forme.Cupola, Pieno(stile.effetto), Vector3.down * 0.3f, new Vector3(dati.raggio * 0.9f, 0.9f, dati.raggio * 0.9f));
                return;
            }
            Mesh forma = stile.materia is Materia.Roccia or Materia.Fuoco or Materia.Fango ? Forme.Roccia : Forme.Cristallo;
            Forme.Pezzo(cade, "Cade", forma, Pieno(aspetto == AspettoCreatura.Colonna ? stile.materiale : chiaro, 0.5f), default, forma == Forme.Roccia ? Vector3.one * g : new Vector3(g * 0.75f, g * 1.7f, g * 0.75f));
        }

        void AvanzaSegno(float eta)
        {
            float durata = Mathf.Max(0.1f, Tempo.Secondi(dati.fine - dati.inizio)), t = Mathf.Clamp01(eta / durata);
            corpo.GetChild(1).localScale = new Vector3(dati.raggio * t, 1f, dati.raggio * t);
            bool sotto = aspetto == AspettoCreatura.Leviatano;
            corpo.GetChild(2).localPosition = sotto ? Vector3.up * Mathf.Lerp(-3f, 0.3f, Mathf.InverseLerp(0.55f, 1f, t)) : Vector3.up * Mathf.Lerp(11f, 0.8f, Mathf.InverseLerp(0.55f, 1f, t));
        }

        // Il Fulmine non usa colonne né cupole: cade una saetta vera, e le scariche corrono a terra.
        void LampoDelFulmine()
        {
            principale = Velato(colore, 0.35f, onda: 0.4f);
            Forme.Pezzo(corpo, "Onda", Forme.Anello, principale, Vector3.up * 0.06f, new Vector3(dati.raggio * 1.15f, 1f, dati.raggio * 1.15f));
            Vector3 qui = transform.position;
            // Il segno piccolo è quello di chi è stato colpito dalla mano: la saetta c'è già, qui si vedono solo le scariche.
            if (dati.raggio < 1.25f) { for (int i = 0; i < 3; i++) Folgori.Addosso(inchiostro, qui, 1.1f, 0.06f); }
            else Folgori.DalCielo(inchiostro, qui, dati.raggio, dati.raggio > 3f ? 1.5f : 1f);
            if (dati.raggio > 3f)
                for (int i = 0; i < 9; i++) Folgori.Fai(inchiostro, qui + Vector3.up * 1.2f, qui + Quaternion.Euler(0f, i * 40f + Random.Range(-12f, 12f), 0f) * Vector3.forward * dati.raggio + Vector3.up * 0.1f, 0.13f, 0.4f, 3);
            Scintille.Scoppio(qui, dati.raggio, colore, chiaro, Mathf.RoundToInt(Mathf.Lerp(14, 70, dati.raggio / 6f)));
            if (dati.raggio >= 1.25f) Scossa.Dai(spell?.Ultimate == true ? 0.33f : 0.18f);
        }

        void Lampo()
        {
            if (stile.materia == Materia.Lampo) { LampoDelFulmine(); return; }
            bool colonna = dati.spell == Eruzione && dati.raggio > 2f || stile.materia is Materia.Lampo && dati.raggio < 3f || spell?.nome == "Miracolo" && dati.raggio > 2f;
            // Gli scoppi grandi restano bassi e leggeri, per non coprire la vista di chi ci sta dentro.
            bool grande = dati.raggio > 6f;
            principale = Velato(colore, grande ? 0.3f : 0.6f, onda: 0.4f);
            if (colonna)
            {
                float alta = stile.materia == Materia.Lampo ? 14f : 9f, sottile = stile.materia == Materia.Lampo ? 0.25f : 0.75f;
                Forme.Pezzo(corpo, "Colonna", Forme.Colonna, principale, default, new Vector3(dati.raggio * sottile, alta, dati.raggio * sottile));
                Forme.Pezzo(corpo, "Cuore", Forme.Colonna, Pieno(chiaro, 1f), default, new Vector3(dati.raggio * sottile * 0.5f, alta * 0.9f, dati.raggio * sottile * 0.5f));
            }
            else Forme.Pezzo(corpo, "Cupola", Forme.Cupola, principale, default, new Vector3(dati.raggio, grande ? 1.1f : Mathf.Min(dati.raggio, 3f), dati.raggio));
            Forme.Pezzo(corpo, "Onda", Forme.Anello, principale, Vector3.up * 0.06f, new Vector3(dati.raggio * 1.15f, 1f, dati.raggio * 1.15f));

            bool punte = stile.materia is Materia.Cristallo or Materia.Roccia or Materia.Osso && spell?.sottoclasse != Sottoclasse.Lava;
            if (punte && dati.raggio > 1.5f)
            {
                Material m = Pieno(stile.materiale, 0.25f);
                int quante = Mathf.RoundToInt(Mathf.Lerp(8, 30, dati.raggio / 9f));
                for (int i = 0; i < quante; i++)
                {
                    float a = i * Mathf.PI * 2f / quante, r = dati.raggio * Random.Range(0.55f, 0.98f);
                    Forme.Pezzo(corpo, "Punta", Forme.Punta, m, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector3(0.4f, Random.Range(0.8f, 1.7f), 0.4f), new Vector3(Mathf.Sin(a) * 24f, 0, -Mathf.Cos(a) * 24f));
                }
            }
            Scintille.Scoppio(transform.position, dati.raggio, colore, chiaro, Mathf.RoundToInt(Mathf.Lerp(12, 100, dati.raggio / 11f)));
            if (dati.raggio > 2f) Scossa.Dai(spell?.Ultimate == true ? 0.33f : 0.14f);
        }

        void Linea()
        {
            if (stile.materia == Materia.Lampo)
            {
                principale = Velato(colore, 0.3f, onda: 0.5f);
                Vector3 da = transform.position + Vector3.up * 1.1f, a = da + transform.forward * dati.lunghezza;
                Folgori.Fai(inchiostro, da, a, 0.42f, 0.5f, 9);
                for (int i = 0; i < 3; i++) Folgori.Fai(inchiostro, da, a + Random.insideUnitSphere * dati.larghezza, 0.12f, 0.4f, 4);
                Scossa.Dai(0.25f);
                return;
            }
            principale = Velato(colore, 0.75f, onda: 0.5f);
            float alta = dati.larghezza < 0.45f ? 0.9f : 1f;
            Forme.Pezzo(corpo, "Taglio", Forme.Cristallo, principale, new Vector3(0, alta, dati.lunghezza / 2f), new Vector3(dati.larghezza, dati.lunghezza / 2f, dati.larghezza), new Vector3(90, 0, 0));
            Forme.Pezzo(corpo, "Cuore", Forme.Cristallo, Pieno(chiaro, 1.2f), new Vector3(0, alta, dati.lunghezza / 2f), new Vector3(dati.larghezza * 0.4f, dati.lunghezza / 2f, dati.larghezza * 0.4f), new Vector3(90, 0, 0));
            for (int i = 0; i < Mathf.Min(24, dati.lunghezza * 1.5f); i++) Scintille.Goccia(transform.position + Vector3.up * alta + transform.forward * Random.value * dati.lunghezza, Random.insideUnitSphere * 3f, chiaro, 0.1f, 0.35f);
        }

        void AvanzaLampo(float eta)
        {
            float t = Mathf.Clamp01(eta / 0.55f), apre = 1f - Mathf.Pow(1f - Mathf.Clamp01(eta / 0.16f), 3f);
            float chiude = Mathf.Lerp(1f, 0.15f, Mathf.InverseLerp(0.35f, 1f, t));
            corpo.localScale = genere == GenereEntita.Linea ? new Vector3(apre * chiude, apre * chiude, 1f) : new Vector3(apre, apre * chiude, apre);
            if (genere == GenereEntita.Linea) corpo.localPosition = Vector3.up * (1f - apre * chiude);
            principale.SetFloat("_Sciolto", Mathf.InverseLerp(0.25f, 1f, t));
        }

        // ---------- raggi, stelle e creature ----------

        void Raggio()
        {
            principale = Velato(colore, 0.55f, onda: 1f);
            Forme.Pezzo(corpo, "Raggio", Forme.Tornito("raggio", 14, new Vector2(1, 0), new Vector2(1, 1)), principale, new Vector3(0, 1.1f, 0.5f), new Vector3(dati.larghezza * 0.36f, dati.lunghezza, dati.larghezza * 0.36f), new Vector3(90, 0, 0));
            Forme.Pezzo(corpo, "Cuore", Forme.Tornito("raggio", 14, new Vector2(1, 0), new Vector2(1, 1)), Pieno(chiaro, 1.4f), new Vector3(0, 1.1f, 0.5f), new Vector3(dati.larghezza * 0.15f, dati.lunghezza, dati.larghezza * 0.15f), new Vector3(90, 0, 0));
        }

        void AvanzaRaggio(float eta)
        {
            // Segue chi lancia senza aspettare la rete: altrimenti il proprio raggio resterebbe indietro.
            PersonaggioInRete autore = Trova(dati.autore);
            if (autore != null) corpo.SetPositionAndRotation(autore.transform.position, Quaternion.Euler(0, autore.Azione.angolo, 0));
            float g = Mathf.Clamp01(eta / 0.12f) * (1f + Mathf.Sin(eta * 40f) * 0.08f);
            corpo.localScale = new Vector3(g, 1f, 1f);
            for (int i = 0; i < 2; i++) Scintille.Goccia(corpo.position + Vector3.up * 1.1f + corpo.forward * Random.value * dati.lunghezza, Random.insideUnitSphere * 2.5f, Random.value < 0.5f ? colore : chiaro, 0.12f, 0.3f);
        }

        void Stella()
        {
            Material oro = Pieno(new Color(1f, 0.8f, 0.25f), 1.2f);
            for (int i = 0; i < 5; i++) Forme.Pezzo(corpo, "Punta", Forme.Punta, oro, Vector3.up * 0.9f + Quaternion.Euler(0, 0, i * 72) * Vector3.up * 0.06f, new Vector3(0.17f, 0.36f, 0.1f), new Vector3(0, 0, i * 72));
            Forme.Pezzo(corpo, "Alone", Forme.Disco, Velato(new Color(1f, 0.85f, 0.4f), 0.35f, 0f), Vector3.up * 0.04f, new Vector3(0.55f, 1, 0.55f));
        }

        // Le copie devono essere indistinguibili da chi le ha fatte: usano la stessa figura e le stesse pose.
        static bool Copia(AspettoCreatura a) => a is AspettoCreatura.CopiaDiLuce or AspettoCreatura.OmbraGemella or AspettoCreatura.SosiaDiFumo or AspettoCreatura.DoppioDArgilla;

        void Creatura()
        {
            if (Copia(aspetto))
            {
                PersonaggioInRete autore = Trova(dati.autore);
                copia = autore != null ? new Figura(corpo, inchiostro, autore.Sottoclasse, autore.Aspetto, autore.Abito) : new Figura(corpo, inchiostro, spell?.sottoclasse ?? default);
                copia.Contorna(Tavolozza.China, 0.014f);
                if (aspetto == AspettoCreatura.OmbraGemella) copia.Tingi(Tavolozza.China, 0.8f);
                if (aspetto == AspettoCreatura.DoppioDArgilla) copia.Tingi(stile.effetto, 0.85f);
                return;
            }
            anima = Bestiario.Costruisci(corpo, aspetto, dati.raggio, stile, (c, l) => Pieno(c, l), (c, a, o) => Velato(c, a, o));
        }

        void AvanzaCreatura(float eta)
        {
            float svanisce = Mathf.Clamp01(Tempo.Mancano(dati.fine, Ora) / 0.35f);
            if (copia == null)
            {
                corpo.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, eta / 0.3f) * svanisce;
                anima?.Invoke(eta, velocita);
                return;
            }
            bool lancia = stile.mosse != Mosse.Pugni;
            passo += velocita * Time.deltaTime * 2.1f;
            // Ogni tanto fingono un attacco, sfasate tra loro.
            float ciclo = Mathf.Repeat(eta + dati.inizio % 97 * 0.05f, 2.6f);
            Posa p = velocita > 0.6f ? Posa.Corsa(passo, Mathf.Clamp01(velocita / 5f), lancia) : Posa.Guardia(Time.time, lancia);
            if (ciclo < 0.5f) { (Posa carica, Posa colpo) = Posa.AttaccoBase((int)(eta * 0.7f) % 3, stile.mosse); p = Posa.Tra(carica, colpo, Mathf.InverseLerp(0.25f, 0.4f, ciclo)); }
            p.Applica(copia);
        }

        // ---------- materiali ----------

        Material Pieno(Color c, float luce = 0f)
        {
            var m = new Material(inchiostro);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Ombra", new Color(0.6f, 0.55f, 0.72f));
            m.SetFloat("_Luce", luce);
            materiali.Add(m);
            return m;
        }

        Material Velato(Color c, float alfa, float onda)
        {
            var m = new Material(velo);
            m.SetColor("_BaseColor", c.ConAlfa(alfa));
            m.SetColor("_Chiaro", chiaro);
            m.SetFloat("_Onda", onda);
            materiali.Add(m);
            return m;
        }
    }
}
