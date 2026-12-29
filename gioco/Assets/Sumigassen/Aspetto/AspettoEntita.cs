using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Disegna ciò che le spell lasciano nell'arena, a partire dai soli dati arrivati dalla rete.</summary>
    [RequireComponent(typeof(EntitaInRete))]
    public class AspettoEntita : MonoBehaviour
    {
        const int EraGlaciale = 206, CatenaFusa = 108, Eruzione = 106, Cataclisma = 112;

        [SerializeField] Shader inchiostro;
        [SerializeField] Shader velo;

        EntitaInRete entita;
        DatiEntita dati;
        Transform corpo;
        readonly List<Material> materiali = new();
        Material principale;
        LineRenderer catena;
        float nata, prossimaGoccia;
        bool lava;
        Color colore, chiaro;

        void Start()
        {
            entita = GetComponent<EntitaInRete>();
            dati = entita.Dati;
            nata = Time.time;
            lava = Schede.Trova(dati.spell)?.sottoclasse == Sottoclasse.Lava;
            colore = lava ? Tavolozza.Fuoco : new Color(0.55f, 0.82f, 0.98f);
            chiaro = lava ? Tavolozza.Brace : Color.white;
            corpo = new GameObject("Corpo").transform;
            corpo.SetParent(transform, false);

            switch ((GenereEntita)dati.genere)
            {
                case GenereEntita.Proiettile: Proiettile(); break;
                case GenereEntita.Zona: Zona(); break;
                case GenereEntita.Striscia: Striscia(); break;
                case GenereEntita.Muro: Muro(); break;
                case GenereEntita.Segno: Segno(); break;
                case GenereEntita.Lampo: Lampo(); break;
            }
        }

        void OnDestroy()
        {
            // Un proiettile che sparisce ha colpito qualcosa: lo si vede dagli schizzi.
            if (dati.genere == (int)GenereEntita.Proiettile && nata > 0f && gameObject.scene.isLoaded) Scintille.Scoppio(transform.position - Vector3.up * 0.1f, 0.2f, colore, chiaro, 14);
            foreach (Material m in materiali) Destroy(m);
        }

        void Update()
        {
            float eta = Time.time - nata;
            switch ((GenereEntita)dati.genere)
            {
                case GenereEntita.Proiettile: AvanzaProiettile(); break;
                case GenereEntita.Zona:
                case GenereEntita.Striscia:
                case GenereEntita.Muro: AvanzaTerreno(eta); break;
                case GenereEntita.Segno: AvanzaSegno(eta); break;
                case GenereEntita.Lampo: AvanzaLampo(eta); break;
            }
        }

        static uint Ora => (Netcode.IsServerRole ? Netcode.Tick : Netcode.InterpolationTick) is { IsValid: true } t ? t.TickIndexForValidTick : 0;

        // ---------- proiettili ----------

        void Proiettile()
        {
            if (dati.spell == CatenaFusa)
            {
                Forme.Pezzo(corpo, "Gancio", Forme.Roccia, Pieno(Tavolozza.Basalto), default, Vector3.one * 0.24f);
                for (int i = 0; i < 3; i++) Forme.Pezzo(corpo, "Punta", Forme.Punta, Pieno(Tavolozza.Fuoco, 0.8f), default, new Vector3(0.16f, 0.42f, 0.16f), new Vector3(90, i * 120, 0));
                catena = gameObject.AddComponent<LineRenderer>();
                catena.sharedMaterial = Pieno(Tavolozza.Fuoco, 0.9f);
                catena.widthMultiplier = 0.11f;
                catena.positionCount = 2;
                return;
            }
            float grande = dati.spell == 203 ? 1f : 0.55f;
            Forme.Pezzo(corpo, "Punta", Forme.Cristallo, Pieno(colore, 0.5f), default, new Vector3(0.3f, 0.85f, 0.3f) * grande, new Vector3(90, 0, 0));
            Forme.Pezzo(corpo, "Coda", Forme.Cristallo, Pieno(Color.white, 0.8f), Vector3.back * 0.45f * grande, new Vector3(0.16f, 0.7f, 0.16f) * grande, new Vector3(90, 0, 0));
        }

        void AvanzaProiettile()
        {
            corpo.localRotation *= Quaternion.Euler(0, 0, 720f * Time.deltaTime);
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

        // ---------- terreno ----------

        void Zona()
        {
            principale = Velato(lava ? 0.94f : 0.6f, onda: 1f);
            Forme.Pezzo(corpo, "Pozza", Forme.Disco, principale, Vector3.up * 0.03f, new Vector3(dati.raggio, 1, dati.raggio));
            int quanti = Mathf.Min(26, Mathf.RoundToInt(dati.raggio * (lava ? 3f : 4f)));
            Sparpaglia(quanti, _ =>
            {
                float a = Random.value * Mathf.PI * 2f, r = Mathf.Sqrt(Random.value) * dati.raggio * 0.94f;
                return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            });
        }

        void Striscia()
        {
            principale = Velato(lava ? 0.94f : 0.62f, onda: 1f);
            Forme.Pezzo(corpo, "Colata", Forme.Striscia, principale, Vector3.up * 0.035f, new Vector3(dati.larghezza, 1, 0.01f));
        }

        void Muro()
        {
            Material roccia = Pieno(Tavolozza.Basalto), fuoco = Pieno(Tavolozza.Fuoco, 0.9f);
            int colonne = Mathf.RoundToInt(dati.larghezza / 0.55f);
            for (int i = 0; i < colonne; i++)
            {
                float x = (i + 0.5f) / colonne * dati.larghezza - dati.larghezza / 2f, alta = Random.Range(1.9f, 2.7f);
                Forme.Pezzo(corpo, "Colonna", Forme.Colonna, i % 3 == 1 ? fuoco : roccia, new Vector3(x, -0.1f, Random.Range(-0.1f, 0.1f)), new Vector3(0.36f, alta, 0.34f), new Vector3(Random.Range(-5f, 5f), Random.value * 90f, Random.Range(-5f, 5f)));
            }
            principale = Velato(0.45f, onda: 1f);
            Forme.Pezzo(corpo, "Brace", Forme.Striscia, principale, new Vector3(0, 0.03f, -0.8f), new Vector3(dati.larghezza + 0.6f, 1, 1.6f));
        }

        // Rocce per la lava, cristalli per il ghiaccio.
        void Sparpaglia(int quanti, System.Func<int, Vector3> dove)
        {
            Material m = lava ? Pieno(Tavolozza.Basalto) : Pieno(Tavolozza.Gelo, 0.35f);
            for (int i = 0; i < quanti; i++)
            {
                float g = Random.Range(0.1f, 0.24f);
                Forme.Pezzo(corpo, "Pezzo", lava ? Forme.Roccia : Forme.Punta, m, dove(i) + Vector3.up * 0.02f, lava ? new Vector3(g, g * 0.6f, g) : new Vector3(g, g * 2.6f, g), new Vector3(Random.Range(-14f, 14f), Random.value * 360f, Random.Range(-14f, 14f)));
            }
        }

        void AvanzaTerreno(float eta)
        {
            uint ora = Ora;
            float resta = Tempo.Mancano(dati.fine, ora);
            float nasce = Mathf.SmoothStep(0f, 1f, eta / 0.22f), svanisce = Mathf.Clamp01(1f - resta / 0.5f);
            principale.SetFloat("_Sciolto", svanisce);

            if (dati.genere == (int)GenereEntita.Striscia)
                corpo.GetChild(0).localScale = new Vector3(dati.larghezza, 1f, Mathf.Max(0.01f, dati.LunghezzaOra(ora)));
            else if (dati.genere == (int)GenereEntita.Muro)
                corpo.localScale = new Vector3(1f, Mathf.Max(0.01f, nasce * (1f - svanisce)), 1f);
            else
                corpo.localScale = new Vector3(nasce, Mathf.Max(0.01f, nasce * (1f - svanisce)), nasce);

            if (Time.time < prossimaGoccia) return;
            prossimaGoccia = Time.time + (dati.raggio > 8f ? 0.03f : 0.09f);
            Vector3 punto = dati.genere switch
            {
                (int)GenereEntita.Striscia => transform.TransformPoint(new Vector3((Random.value - 0.5f) * dati.larghezza, 0.1f, Random.value * dati.LunghezzaOra(ora))),
                (int)GenereEntita.Muro => transform.TransformPoint(new Vector3((Random.value - 0.5f) * dati.larghezza, Random.value * 2.2f, 0f)),
                _ => transform.position + Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * (Mathf.Sqrt(Random.value) * dati.raggio)
            };
            Scintille.Goccia(punto, Vector3.up * Random.Range(0.8f, 2.4f), Random.value < 0.5f ? colore : chiaro, Random.Range(0.06f, 0.14f), Random.Range(0.3f, 0.6f));
        }

        // ---------- segni e scoppi ----------

        void Segno()
        {
            principale = Velato(0.18f, onda: 0f);
            principale.SetColor("_BaseColor", Tavolozza.Sigillo.ConAlfa(0.18f));
            Forme.Pezzo(corpo, "Bordo", Forme.Disco, principale, Vector3.up * 0.04f, new Vector3(dati.raggio, 1, dati.raggio));
            Forme.Pezzo(corpo, "Interno", Forme.Disco, principale, Vector3.up * 0.05f, Vector3.one * 0.01f);
            Forme.Pezzo(corpo, "Stalattite", Forme.Cristallo, Pieno(Tavolozza.Gelo, 0.4f), Vector3.up * 9f, new Vector3(0.75f, 1.5f, 0.75f));
        }

        void AvanzaSegno(float eta)
        {
            float durata = Mathf.Max(0.1f, Tempo.Secondi(dati.fine - dati.inizio)), t = Mathf.Clamp01(eta / durata);
            corpo.GetChild(1).localScale = new Vector3(dati.raggio * t, 1f, dati.raggio * t);
            corpo.GetChild(2).localPosition = Vector3.up * Mathf.Lerp(9f, 0.8f, Mathf.InverseLerp(0.6f, 1f, t));
        }

        void Lampo()
        {
            bool colonna = dati.spell == Eruzione && dati.raggio > 2f;
            // Gli scoppi grandi restano bassi e leggeri, per non coprire la vista di chi ci sta dentro.
            bool grande = dati.raggio > 6f;
            principale = Velato(grande ? 0.3f : 0.6f, onda: 0.4f);
            if (colonna)
            {
                Forme.Pezzo(corpo, "Colonna", Forme.Colonna, principale, default, new Vector3(dati.raggio * 0.75f, 9f, dati.raggio * 0.75f));
                Forme.Pezzo(corpo, "Cuore", Forme.Colonna, Pieno(Tavolozza.Brace, 1f), default, new Vector3(dati.raggio * 0.4f, 8f, dati.raggio * 0.4f));
            }
            else Forme.Pezzo(corpo, "Cupola", Forme.Cupola, principale, default, new Vector3(dati.raggio, grande ? 1.1f : Mathf.Min(dati.raggio, 3f), dati.raggio));
            Forme.Pezzo(corpo, "Onda", Forme.Anello, principale, Vector3.up * 0.06f, new Vector3(dati.raggio * 1.15f, 1f, dati.raggio * 1.15f));

            if (!lava && dati.raggio > 1.5f)
            {
                Material ghiaccio = Pieno(Tavolozza.Gelo, 0.4f);
                int punte = Mathf.RoundToInt(Mathf.Lerp(8, 30, dati.raggio / 9f));
                for (int i = 0; i < punte; i++)
                {
                    float a = i * Mathf.PI * 2f / punte, r = dati.raggio * Random.Range(0.55f, 0.98f);
                    Forme.Pezzo(corpo, "Punta", Forme.Punta, ghiaccio, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector3(0.4f, Random.Range(0.8f, 1.7f), 0.4f), new Vector3(Mathf.Sin(a) * 24f, 0, -Mathf.Cos(a) * 24f));
                }
            }
            Scintille.Scoppio(transform.position, dati.raggio, colore, chiaro, Mathf.RoundToInt(Mathf.Lerp(16, 110, dati.raggio / 11f)));
            if (dati.raggio > 2f) Scossa.Dai(dati.spell is Eruzione or EraGlaciale or Cataclisma ? 0.35f : 0.14f);
        }

        void AvanzaLampo(float eta)
        {
            float t = Mathf.Clamp01(eta / 0.55f), apre = 1f - Mathf.Pow(1f - Mathf.Clamp01(eta / 0.16f), 3f);
            corpo.localScale = new Vector3(apre, apre * Mathf.Lerp(1f, 0.15f, Mathf.InverseLerp(0.35f, 1f, t)), apre);
            principale.SetFloat("_Sciolto", Mathf.InverseLerp(0.25f, 1f, t));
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

        Material Velato(float alfa, float onda)
        {
            var m = new Material(velo);
            m.SetColor("_BaseColor", colore.ConAlfa(alfa));
            m.SetColor("_Chiaro", chiaro);
            m.SetFloat("_Onda", onda);
            materiali.Add(m);
            return m;
        }
    }
}
