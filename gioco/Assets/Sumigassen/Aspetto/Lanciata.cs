using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// La materia che va da chi lancia al bersaglio. Parte negli ultimi istanti del cast e arriva insieme al colpo:
    /// si vede da dove viene, e se il cast viene fermato si spezza a mezz'aria. Non decide nulla: legge lo stato e disegna.
    /// </summary>
    public sealed class Lanciata
    {
        const int Pezzi = 16;

        readonly PersonaggioInRete io;
        readonly Sottoclasse chi;
        readonly Shader inchiostro, velo, materia;
        readonly Stile stile;
        readonly Peso peso;
        readonly bool molle;
        readonly List<Goccia> gocce = new(80);
        readonly List<Material> materiali = new();
        readonly Transform radice;

        Fluido fluido;
        Material pelle;
        Transform massa;
        Transform[] pezzi;
        LineRenderer[] fili;

        bool attiva, arrivata;
        Spell spell;
        Via via;
        uint inizio, impatto;
        float volo, seme, durata;
        Vector3 da, a, davanti, lato;
        PersonaggioInRete bersaglio;
        uint vista;

        public Lanciata(PersonaggioInRete io, Sottoclasse chi, Shader inchiostro, Shader velo, Shader materia)
        {
            this.io = io;
            this.chi = chi;
            this.inchiostro = inchiostro;
            this.velo = velo;
            this.materia = materia;
            stile = Stili.Di(chi);
            peso = Peso.Di(chi);
            molle = Peso.Molle(chi);
            radice = new GameObject("Lanciata").transform;
            vista = io.Azione.inizio;
        }

        Material Nuovo(Material m) { materiali.Add(m); return m; }

        Material Pieno(Color c, float luce)
        {
            Material m = Nuovo(new Material(inchiostro));
            m.SetColor("_BaseColor", c);
            m.SetColor("_Ombra", new Color(0.62f, 0.6f, 0.75f));
            m.SetFloat("_Luce", luce);
            m.SetFloat("_Spessore", 0.01f);
            return m;
        }

        float Caso(int i, float altro = 0f) => Mathf.Repeat(Mathf.Sin((i + 1) * 12.9898f + seme * 78.233f + altro * 37.719f) * 43758.547f, 1f);

        // ---------- quando parte e quando finisce ----------

        /// <param name="mano">Dove si è raccolta la materia.</param>
        public void Aggiorna(in StatoAzione s, in StatoCombattente c, uint ora, Vector3 mano, bool siVede)
        {
            if (s.azione > 0 && s.inizio != vista) Prova(s, ora, mano, siVede);
            if (!attiva) return;

            float t = (float)ora - impatto;
            // Fermata prima di partire davvero: si disfa dov'è.
            if (t < 0f && (c.interrottoIstante > inizio || s.azione != spell.id || s.inizio != inizio)) { Disfa(); return; }
            t = t * Tempo.Istante + volo;
            if (t > durata || !siVede) { Spegni(); return; }
            if (t < volo) { da = via == Via.Terra ? io.transform.position : mano; Punta(s); }
            if (t >= volo && !arrivata) { arrivata = true; if (via != Via.Ritorno) Arriva(); }

            switch (via)
            {
                case Via.Terra: Corri(t); break;
                case Via.Ritorno: if (t >= volo) Vola(new Getto(a, mano, peso.molla, 0f, 0.3f, 0.3f), t - volo); break;
                default: Vola(new Getto(da, a, peso.molla, 0f, peso.curva, volo), t); break;
            }
        }

        void Prova(in StatoAzione s, uint ora, Vector3 mano, bool siVede)
        {
            Spell x = Schede.Trova(s.azione);
            Via v = Vie.Di(x);
            if (v == Via.Nessuna || !siVede) { vista = s.inizio; return; }
            Vector3 fine = Fine(s, x, v);
            float serve = v == Via.Terra ? Mathf.Clamp(Vector3.Distance(io.transform.position, fine) / 22f, 0.2f, 0.55f) : Mathf.Clamp(Vector3.Distance(mano, fine) / Mathf.Max(1f, peso.velocita), 0.14f, 0.6f);
            float manca = ((float)s.impatto - ora) * Tempo.Istante;
            if (manca > serve) return;
            vista = s.inizio;
            if (manca < -0.1f) return;

            Spegni();
            attiva = true;
            arrivata = false;
            spell = x;
            via = v;
            inizio = s.inizio;
            impatto = s.impatto;
            // Un'istantanea ha solo un attimo: la materia fa in tempo ad arrivare lo stesso, più in fretta.
            volo = Mathf.Min(serve, Mathf.Max(0.12f, (s.impatto - s.inizio) * Tempo.Istante));
            durata = volo + (v == Via.Terra ? 0.7f : v == Via.Ritorno ? 0.55f : stile.materia == Materia.Fumo ? 0.6f : 0.42f);
            seme = Mathf.Repeat(s.inizio * 0.137f, 1f);
            da = v == Via.Terra ? io.transform.position : mano;
            a = fine;
            Orienta();
            Prepara();
        }

        void Punta(in StatoAzione s) { a = Fine(s, spell, via); Orienta(); }

        void Orienta()
        {
            davanti = a - da;
            davanti.y = 0f;
            davanti = davanti.sqrMagnitude > 0.01f ? davanti.normalized : io.transform.forward;
            lato = Vector3.Cross(Vector3.up, davanti);
        }

        // Il petto di chi viene colpito, oppure il punto a terra a cui si mira, entro la portata.
        Vector3 Fine(in StatoAzione s, Spell x, Via v)
        {
            if (x.mira == ModoMira.Bersaglio)
            {
                bersaglio = null;
                foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
                {
                    if (!io.Contro(p) || p.Combattente.vita <= 0f) continue;
                    if (p.Numero == io.Bersaglio) { bersaglio = p; break; }
                    if (bersaglio == null || Vector3.Distance(p.transform.position, io.transform.position) < Vector3.Distance(bersaglio.transform.position, io.transform.position)) bersaglio = p;
                }
                if (bersaglio != null && Vector3.Distance(bersaglio.transform.position, io.transform.position) < x.portata + 1.5f) return bersaglio.transform.position + Vector3.up * (v == Via.Terra ? 0f : 1.05f);
                return io.transform.position + Quaternion.Euler(0f, s.angolo, 0f) * Vector3.forward * x.portata * 0.8f + Vector3.up * (v == Via.Terra ? 0f : 1f);
            }
            Vector3 d = s.mira - io.transform.position;
            float su = d.y;
            d.y = 0f;
            if (d.magnitude > x.portata) d = d.normalized * x.portata;
            return io.transform.position + d + Vector3.up * (su + 0.1f);
        }

        // ---------- cosa si disegna ----------

        void Prepara()
        {
            radice.gameObject.SetActive(true);
            if (via == Via.Terra) { PreparaPezzi(); return; }
            if (molle)
            {
                if (fluido == null)
                {
                    fluido = new Fluido();
                    pelle = Nuovo(Peso.Pelle(materia, chi));
                    pelle.SetFloat("_Spessore", 0.013f);
                    massa = Forme.Pezzo(radice, "Massa", fluido.superficie, pelle);
                }
                massa.gameObject.SetActive(true);
                return;
            }
            if (stile.materia is Materia.Lampo or Materia.Luce) PreparaFili(); else PreparaPezzi();
        }

        void PreparaPezzi()
        {
            if (pezzi == null)
            {
                Mesh forma = stile.materia switch
                {
                    Materia.Cristallo => Forme.Cristallo,
                    Materia.Fumo or Materia.Acqua or Materia.Ombra => Forme.Uovo,
                    Materia.Vento => Forme.Cristallo,
                    Materia.Osso => Forme.Colonna,
                    _ => Forme.Roccia
                };
                Material uno = Pieno(stile.materia is Materia.Osso ? stile.materiale : stile.effetto, stile.materia == Materia.Vento ? 0.5f : 0.15f), due = Pieno(stile.chiaro, 0.5f);
                if (stile.materia == Materia.Fumo) foreach (Material m in new[] { uno, due }) m.SetFloat("_Spessore", 0f);
                if (stile.materia == Materia.Fumo) due.SetColor("_BaseColor", Color.Lerp(stile.effetto, Color.white, 0.25f));
                pezzi = new Transform[Pezzi];
                for (int i = 0; i < Pezzi; i++) pezzi[i] = Forme.Pezzo(radice, "Pezzo", forma, i % 4 == 0 ? due : uno);
            }
            foreach (Transform p in pezzi) { p.gameObject.SetActive(true); p.localScale = Vector3.zero; }
        }

        void PreparaFili()
        {
            if (fili == null)
            {
                fili = new LineRenderer[3];
                for (int i = 0; i < fili.Length; i++)
                {
                    var g = new GameObject("Filo");
                    g.transform.SetParent(radice, false);
                    fili[i] = g.AddComponent<LineRenderer>();
                    fili[i].sharedMaterial = Pieno(i == 0 ? stile.chiaro : stile.effetto, 1.4f);
                    fili[i].numCapVertices = 3;
                }
            }
            foreach (LineRenderer f in fili) f.enabled = true;
        }

        void Vola(in Getto g, float t)
        {
            if (molle) Massa(g, t);
            else if (stile.materia == Materia.Lampo) Saetta(g, t);
            else if (stile.materia == Materia.Luce) Raggio(g, t);
            else if (stile.materia == Materia.Fumo) Sbuffa(g, t);
            else Schegge(g, t);
        }

        // Una massa che si allunga. Quanto si stira, quanto trema e quanto sgocciola lo dice il suo peso.
        void Massa(in Getto g, float t)
        {
            gocce.Clear();
            float testa = g.Testa(t), coda = g.Coda(t), distanza = Vector3.Distance(g.da, g.a), lungo = (testa - coda) * distanza;
            float m = peso.massa * (spell.Ultimate ? 1.6f : spell.Castata ? 1f : 0.8f), tirato = Mathf.Clamp01(lungo / (m * 5f));
            float raggio = Mathf.Max(m * 0.42f, m * Mathf.Sqrt(m * 1.33f / (lungo + m * 1.33f))), svuota = 1f - Mathf.Clamp01((t - g.Volo) / 0.22f);
            // Le gocce devono sempre toccarsi: più è lungo, più ne servono.
            int corpo = Mathf.Clamp(Mathf.CeilToInt(lungo / (raggio * 0.5f)), 10, 70);
            for (int i = 0; i < corpo; i++)
            {
                float u = i / (corpo - 1f), s = Mathf.Lerp(coda, testa, u), vibra = tirato * Mathf.Sin(u * Mathf.PI) * peso.trema;
                float profilo = Mathf.Lerp(1f, 0.66f + 0.95f * Mathf.Pow(u, 5f) + 0.35f * Mathf.Pow(1f - u, 7f), tirato);
                Vector3 p = g.Punto(s) + lato * (vibra * Mathf.Sin(u * 9f - t * peso.ritmo + seme * 6f)) + Vector3.up * (vibra * 0.6f * Mathf.Sin(u * 7f + t * peso.ritmo * 0.8f));
                gocce.Add(new Goccia(p, Mathf.Max(0f, raggio * profilo * svuota)));
            }
            for (int f = 0; f < peso.fili; f++)
            {
                int quante = Mathf.Clamp(Mathf.CeilToInt(lungo / (m * 0.2f)), 8, 46);
                for (int i = 1; i < quante; i++)
                {
                    float u = i / (float)quante, s = Mathf.Lerp(coda, testa, u), giro = u * 7f + f * 6.28f / peso.fili + t * peso.ritmo * 0.4f, via_ = m * (0.9f + 0.7f * peso.trema) * Mathf.Sin(u * Mathf.PI);
                    gocce.Add(new Goccia(g.Punto(s) + (lato * Mathf.Cos(giro) + Vector3.up * Mathf.Sin(giro)) * via_, m * 0.24f * svuota));
                }
            }
            for (int i = 0; i < peso.stille; i++)
            {
                float nasce = g.Volo * Mathf.Lerp(0.25f, 0.95f, Caso(i)), via_ = t - nasce;
                if (via_ < 0f) continue;
                gocce.Add(new Goccia(g.Punto(Mathf.Lerp(g.Coda(nasce), g.Testa(nasce), Caso(i, 1f))) + Vector3.down * (0.15f + 7f * via_ * via_) + lato * ((Caso(i, 2f) - 0.5f) * via_ * 2f), m * 0.2f * Mathf.Clamp01(1f - via_ * 2.2f)));
            }
            if (t > g.Volo && via != Via.Ritorno) Spruzza(g.a, t - g.Volo, m);
            fluido.Aggiorna(gocce, Mathf.Max(0.045f, m * 0.15f));
            pelle.SetFloat("_Scorre", t * 1.8f + seme * 9f);
            pelle.SetVector("_Centro", new Vector4(g.a.x, g.a.y, g.a.z, 30f));
        }

        // Il colpo si apre a corona e ricade.
        void Spruzza(Vector3 dove, float t, float m)
        {
            float spegne = Mathf.Clamp01(1f - t / 0.38f);
            for (int i = 0; i < 9; i++)
            {
                float giro = (i + Caso(i, 3f)) / 9f * 6.283f;
                Vector3 v = (Vector3.up * Mathf.Sin(giro) + lato * Mathf.Cos(giro)) * Mathf.Lerp(2f, 4f, Caso(i, 4f)) - davanti * 1.2f;
                gocce.Add(new Goccia(dove + v * t + Vector3.down * (6f * t * t), m * 0.34f * spegne));
            }
        }

        void Schegge(in Getto g, float t)
        {
            bool vento = stile.materia == Materia.Vento;
            float grande = spell.Ultimate ? 1.6f : 1f;
            for (int i = 0; i < Pezzi; i++)
            {
                // I pezzi viaggiano in fila serrata: il più grande davanti.
                float ritardo = i * 0.009f, k = Mathf.Clamp01((t - ritardo) / g.Volo), dopo = Mathf.Clamp01((t - g.Volo) / 0.16f);
                float giro = i * 2.4f + (vento ? t * 26f : 0f), fuori = (vento ? 0.34f : 0.16f) * (0.3f + 0.7f * Caso(i)) * Mathf.Sin(k * Mathf.PI * 0.8f + 0.3f);
                Transform p = pezzi[i];
                p.position = g.Punto(g.Testa(k * g.Volo)) + (lato * Mathf.Cos(giro) + Vector3.up * Mathf.Sin(giro)) * fuori;
                Vector3 verso = (g.a - g.da).normalized;
                p.rotation = Quaternion.LookRotation(verso) * Quaternion.Euler(90f, vento ? giro * 57f : i * 40f, vento ? 55f : 0f);
                float misura = (i == 0 ? 0.26f : Mathf.Lerp(0.08f, 0.17f, Caso(i, 1f))) * grande * (1f - dopo) * Mathf.Clamp01(t / 0.04f);
                p.localScale = vento ? new Vector3(misura * 0.4f, misura * 3.6f, misura * 1.1f) : stile.materia == Materia.Osso ? new Vector3(misura * 0.4f, misura * 2.6f, misura * 0.4f) : stile.materia == Materia.Cristallo ? new Vector3(misura * 0.55f, misura * 1.9f, misura * 0.55f) : Vector3.one * misura;
            }
        }

        void Sbuffa(in Getto g, float t)
        {
            for (int i = 0; i < Pezzi; i++)
            {
                float nasce = i / (float)Pezzi * g.Volo * 0.6f, eta = t - nasce, k = Mathf.Clamp01(eta / g.Volo), dopo = Mathf.Clamp01((t - g.Volo) / 0.5f);
                Transform p = pezzi[i];
                p.position = g.Punto(g.Testa(k * g.Volo)) + new Vector3(Caso(i) - 0.5f, Caso(i, 1f) * 0.6f, Caso(i, 2f) - 0.5f) * (k * 0.7f + dopo * 1.1f);
                p.localScale = Vector3.one * (eta <= 0f ? 0f : Mathf.Lerp(0.12f, 0.42f, k) * (0.7f + 0.5f * Caso(i, 3f)) * (1f - dopo * dopo) * (spell.Ultimate ? 1.7f : 1f));
            }
        }

        void Saetta(in Getto g, float t)
        {
            const int Punti = 13;
            // Un fulmine non viaggia: c'è o non c'è, e cambia forma a ogni sguardo.
            float vivo = t < g.Volo - 0.05f ? 0f : Mathf.Clamp01(1f - (t - g.Volo - 0.1f) / 0.12f);
            for (int f = 0; f < fili.Length; f++)
            {
                LineRenderer l = fili[f];
                l.enabled = vivo > 0f;
                l.positionCount = Punti;
                l.widthMultiplier = (f == 0 ? 0.13f : 0.06f) * vivo * (spell.Ultimate ? 1.8f : 1f);
                for (int i = 0; i < Punti; i++)
                {
                    float u = i / (Punti - 1f), storto = Mathf.Sin(u * Mathf.PI) * (f == 0 ? 0.35f : 0.6f);
                    l.SetPosition(i, Vector3.Lerp(g.da, g.a, u) + (lato * (Random.value - 0.5f) + Vector3.up * (Random.value - 0.5f)) * storto * 2f);
                }
            }
        }

        void Raggio(in Getto g, float t)
        {
            float vivo = t < g.Volo ? Mathf.Clamp01(t / g.Volo) : Mathf.Clamp01(1f - (t - g.Volo) / 0.24f);
            for (int f = 0; f < fili.Length; f++)
            {
                LineRenderer l = fili[f];
                l.enabled = vivo > 0f;
                l.positionCount = 14;
                l.widthMultiplier = (f == 0 ? 0.16f : 0.045f) * vivo * (spell.Ultimate ? 2f : 1f);
                float testa = g.Testa(t);
                for (int i = 0; i < 14; i++)
                {
                    float u = i / 13f * testa, giro = u * 14f + f * 3.14f + t * 18f;
                    // Due nastri si avvolgono attorno al raggio dritto.
                    l.SetPosition(i, Vector3.Lerp(g.da, g.a, u) + (f == 0 ? default : (lato * Mathf.Cos(giro) + Vector3.up * Mathf.Sin(giro)) * 0.2f * Mathf.Sin(u * Mathf.PI)));
                }
            }
        }

        // Una crepa che corre: i pezzi spuntano uno dopo l'altro e rientrano.
        void Corri(float t)
        {
            float distanza = Vector3.Distance(da, a);
            bool ombra = stile.materia is Materia.Ombra, bassa = ombra || stile.materia is Materia.Acqua or Materia.Fango;
            for (int i = 0; i < Pezzi; i++)
            {
                float u = (i + 1f) / Pezzi, eta = t - u * volo, su = eta < 0f ? 0f : Mathf.Clamp01(eta / 0.07f) * Mathf.Clamp01(1f - (eta - 0.16f) / 0.4f);
                Transform p = pezzi[i];
                Vector3 dove = Vector3.Lerp(da, a, Mathf.Lerp(0.8f / Mathf.Max(1f, distanza), 1f, u)) + lato * ((Caso(i) - 0.5f) * 0.5f);
                float g = Mathf.Lerp(0.16f, 0.34f, u) * (0.8f + 0.4f * Caso(i, 1f)) * (spell.Ultimate ? 1.5f : 1f);
                p.position = dove + Vector3.up * (bassa ? 0.03f : g * 0.5f * su);
                p.rotation = Quaternion.LookRotation(davanti) * Quaternion.Euler(bassa ? 0f : Mathf.Lerp(12f, 30f, Caso(i, 2f)), ombra ? 0f : i * 50f, 0f);
                p.localScale = su <= 0f ? Vector3.zero : bassa ? new Vector3(g * 1.5f, g * (ombra ? 0.12f : 0.8f) * su, g * 1.9f) : new Vector3(g * 0.7f, g * 1.7f * su, g * 0.7f);
                if (eta > 0f && eta < Time.deltaTime * 1.5f) Scintille.Goccia(dove, Vector3.up * 3f + lato * (Caso(i, 3f) - 0.5f) * 3f, i % 2 == 0 ? stile.effetto : stile.chiaro, 0.12f, 0.35f);
            }
        }

        void Arriva()
        {
            int quante = spell.Ultimate ? 40 : 18;
            for (int i = 0; i < quante; i++)
                Scintille.Goccia(a, (-davanti * 0.6f + Random.onUnitSphere) * Random.Range(1.5f, 6f), i % 3 == 0 ? Tavolozza.China : i % 3 == 1 ? stile.effetto : stile.chiaro, Random.Range(0.06f, 0.16f), Random.Range(0.18f, 0.45f));
        }

        void Disfa()
        {
            Getto g = new(da, a, peso.molla, 0f, peso.curva, volo);
            for (int i = 0; i < 26; i++) Scintille.Goccia(g.Punto(i / 26f * 0.6f), Random.insideUnitSphere * 3f, i % 2 == 0 ? stile.effetto : Tavolozza.China, 0.12f, 0.4f);
            Spegni();
        }

        void Spegni()
        {
            attiva = false;
            radice.gameObject.SetActive(false);
            if (massa != null) massa.gameObject.SetActive(false);
            if (pezzi != null) foreach (Transform p in pezzi) p.gameObject.SetActive(false);
            if (fili != null) foreach (LineRenderer f in fili) f.enabled = false;
        }

        public void Distruggi()
        {
            fluido?.Distruggi();
            foreach (Material m in materiali) Object.Destroy(m);
            if (radice != null) Object.Destroy(radice.gameObject);
        }
    }
}
