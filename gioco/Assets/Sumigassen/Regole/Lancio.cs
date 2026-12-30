using System;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// I mattoni con cui sono fatte le spell. Una scheda li combina: per esempio un'area più tre pozze.
    /// Aggiungere un mattone qui lo rende disponibile a tutte le sottoclassi.
    /// </summary>
    public sealed class Lancio
    {
        readonly Combattimento c;
        readonly uint istanza;
        readonly float forza;
        internal bool haColpito;

        public Combattente Autore { get; }
        public Spell Spell { get; }
        /// <summary>Dove si è mirato, entro la portata e a terra.</summary>
        public Vector3 Punto { get; }
        /// <summary>Il centro dell'arena.</summary>
        public Vector3 Centro => c.centro;
        /// <summary>Verso dove si è mirato, in orizzontale.</summary>
        public Vector3 Verso { get; }

        internal Lancio(Combattimento c, Combattente autore, Spell spell)
        {
            this.c = c;
            Autore = autore;
            Spell = spell;
            istanza = autore.a.inizio;
            forza = spell.conCarica ? Mathf.Lerp(Spell.DannoSenzaCarica, 1f, autore.a.carica) : 1f;
            Verso = Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward;
            Punto = spell.portata > 0f ? c.Limita(autore, autore.a.mira, spell.portata) : autore.posizione;
        }

        /// <summary>Un punto sulla circonferenza attorno a un centro. Giro va da 0 a 1.</summary>
        public Vector3 Attorno(Vector3 centro, float raggio, float giro) =>
            centro + Quaternion.Euler(0f, giro * 360f, 0f) * Verso * raggio;

        public void Dopo(float secondi, Action cosa) => c.Programma(secondi, cosa);

        // ---------- colpi ----------

        /// <summary>Colpo in mischia davanti a sé.</summary>
        public void Mischia(float portata, float angolo, Effetti e, Action<Combattente> poi = null) =>
            haColpito |= c.Mischia(Autore, portata, angolo, e.Con(forza), Spell.id, istanza, poi);

        /// <summary>Colpo che raggiunge da solo il bersaglio agganciato, se è in vista.</summary>
        public void ColpisciBersaglio(Effetti e, Action<Combattente> poi = null)
        {
            Combattente v = c.TrovaBersaglio(Autore, Spell.portata);
            if (v == null || c.MuroInMezzo(Autore, Autore.Petto, v.Petto)) return;
            c.Sospendi(Autore, v, e.Con(forza), Spell.id, istanza, Autore.posizione, false, poi);
            Lampo(v.posizione, 1.2f);
            haColpito = true;
        }

        /// <summary>Colpisce subito qualcuno che è già stato preso: la seconda parte di una spell, senza difesa.</summary>
        public void Colpisci(Combattente v, Effetti e, float lampo = 0f)
        {
            if (!v.Vivo) return;
            Vector3 verso = v.posizione - Autore.posizione;
            verso.y = 0f;
            c.ApplicaEffetti(Autore, v, e.Con(forza), Spell.id, istanza, verso.sqrMagnitude > 0.01f ? verso.normalized : Verso, false);
            if (lampo > 0f) Lampo(v.posizione, lampo);
        }

        /// <summary>Colpisce tutti entro un raggio.</summary>
        public void Area(Vector3 centro, float raggio, Effetti e, bool ghiaccio = false, Action<Combattente> poi = null)
        {
            Lampo(centro, raggio);
            foreach (Combattente v in c.Combattenti)
            {
                if (v == Autore || !v.Vivo) continue;
                Vector3 d = v.posizione - centro;
                if (Mathf.Abs(d.y) > 3f) continue;
                d.y = 0f;
                if (d.magnitude > raggio + 0.4f) continue;
                c.Sospendi(Autore, v, e.Con(forza), Spell.id, istanza, centro, false, poi);
                haColpito = true;
            }
        }

        public void Proiettile(float velocita, float raggio, Effetti e, int quanti = 1, float intervallo = 0f, float apertura = 0f)
        {
            haColpito = true; // La serie si azzera quando il proiettile manca, non adesso.
            for (int i = 0; i < quanti; i++)
            {
                float scarto = quanti == 1 ? 0f : Mathf.Lerp(-apertura, apertura, i / (quanti - 1f));
                if (i == 0) Spara(scarto); else Dopo(i * intervallo, () => Spara(scarto));
            }

            void Spara(float scarto)
            {
                Vector3 partenza = Autore.Petto + Verso * 0.6f;
                Vector3 meta = Autore.a.mira + Vector3.up;
                Vector3 verso = meta - partenza;
                // Mirando ai propri piedi il proiettile partirebbe verso terra: si tiene quasi orizzontale.
                verso = verso.sqrMagnitude > 1f ? verso.normalized : Verso;
                verso.y = Mathf.Clamp(verso.y, -0.5f, 0.5f);
                verso = Quaternion.Euler(0f, scarto, 0f) * verso.normalized;
                Entita p = c.Crea(GenereEntita.Proiettile, Autore, Spell, partenza, verso, Spell.portata / velocita + 0.5f);
                p.istanza = istanza;
                p.dati.velocita = velocita;
                p.dati.raggio = raggio;
                p.portata = Spell.portata;
                p.effetti = e.Con(forza);
                c.Mostra(p);
            }
        }

        /// <summary>Avvisa a terra e dopo un po' colpisce chi è rimasto lì. Non si para: bisogna spostarsi.</summary>
        public void CadeDallAlto(Vector3 punto, float raggio, float tra, Effetti e)
        {
            haColpito = true;
            Entita segno = c.Crea(GenereEntita.Segno, Autore, Spell, punto, Verso, tra);
            segno.dati.raggio = raggio;
            c.Mostra(segno);
            Dopo(tra, () =>
            {
                Lampo(punto, raggio);
                foreach (Combattente v in c.Combattenti)
                {
                    Vector3 d = v.posizione - punto;
                    d.y = 0f;
                    if (v != Autore && d.magnitude <= raggio + 0.3f) Colpisci(v, e);
                }
            });
        }

        // ---------- terreno ----------

        public void Zona(Vector3 centro, float raggio, float durata, bool lava = false, bool ghiaccio = false, float dannoAlSecondo = 0f, float rallenta = 0f, bool scivola = false, bool ovunque = false)
        {
            Entita z = c.Crea(GenereEntita.Zona, Autore, Spell, centro, Verso, durata);
            z.dati.raggio = raggio;
            Terreno(z, lava, ghiaccio, dannoAlSecondo, rallenta, scivola);
            z.ovunque = ovunque;
            c.Mostra(z);
        }

        public void Striscia(float lunghezza, float larghezza, float durata, float velocita, bool lava = false, bool ghiaccio = false, float dannoAlSecondo = 0f, float rallenta = 0f, bool scivola = false, bool veloceChiLancia = false)
        {
            Entita z = c.Crea(GenereEntita.Striscia, Autore, Spell, Autore.posizione, Verso, durata);
            z.dati.lunghezza = lunghezza;
            z.dati.larghezza = larghezza;
            z.dati.velocita = velocita;
            Terreno(z, lava, ghiaccio, dannoAlSecondo, rallenta, scivola);
            z.veloceChiLancia = veloceChiLancia;
            c.Mostra(z);
        }

        public void Muro(Vector3 centro, float larghezza, float durata, float dannoAlSecondo)
        {
            Vector3 verso = centro - Autore.posizione;
            verso.y = 0f;
            Entita m = c.Crea(GenereEntita.Muro, Autore, Spell, centro, verso.sqrMagnitude > 0.1f ? verso.normalized : Verso, durata);
            m.dati.larghezza = larghezza;
            m.lava = true;
            m.dannoAlSecondo = dannoAlSecondo;
            c.Mostra(m);
        }

        static void Terreno(Entita z, bool lava, bool ghiaccio, float dannoAlSecondo, float rallenta, bool scivola)
        {
            z.lava = lava;
            z.ghiaccio = ghiaccio;
            z.dannoAlSecondo = dannoAlSecondo;
            z.rallenta = rallenta;
            z.scivola = scivola;
        }

        // ---------- su di sé ----------

        public void Scudo(float quanto, float durata, float quotaRestituita = 0f, float rallentaInMischia = 0f)
        {
            Autore.s.scudo = quanto;
            Autore.s.scudoFino = c.Ora + Tempo.Istanti(durata);
            Autore.scudoAssorbito = 0f;
            Autore.scudoQuotaRestituita = quotaRestituita;
            Autore.scudoRallentaInMischia = rallentaInMischia;
        }

        public void CuoreDiMagma(float durata) => Autore.s.cuoreDiMagmaFino = c.Ora + Tempo.Istanti(durata);
        public void CuoreGelido(float durata) => Autore.s.cuoreGelidoFino = c.Ora + Tempo.Istanti(durata);

        public void FormaDiBasalto(float durata)
        {
            Autore.s.basaltoFino = c.Ora + Tempo.Istanti(durata);
            Autore.s.radicatoFino = 0;
        }

        public void Bozzolo(float durata, float cura)
        {
            Autore.s.bozzoloFino = c.Ora + Tempo.Istanti(durata);
            Autore.s.bruciaFino = 0;
            for (int i = 1; i <= 4; i++) Dopo(durata * i / 4f, () => c.Cura(Autore, cura / 4f));
        }

        // ---------- particolari ----------

        /// <summary>Passa l'effetto agli altri avversari vicini a chi è stato colpito.</summary>
        public void Contagia(Combattente da, float raggio, Effetti e)
        {
            foreach (Combattente v in c.Combattenti)
                if (v != Autore && v != da && Vector3.Distance(v.posizione, da.posizione) <= raggio) Colpisci(v, e);
        }

        /// <summary>Fa scoppiare tutto il ghiaccio di chi lancia. Chi è vicino a più pezzi viene colpito una volta sola.</summary>
        public void EsplodiGhiaccio(float raggio, Effetti e)
        {
            foreach (Combattente v in c.Combattenti)
            {
                if (v == Autore || !v.Vivo || !c.VicinoAlGhiaccio(Autore, v, raggio)) continue;
                c.Sospendi(Autore, v, e.Con(forza), Spell.id, istanza, v.posizione - Autore.fronte, false, null);
                Lampo(v.posizione, raggio);
                haColpito = true;
            }
            foreach (Entita g in new System.Collections.Generic.List<Entita>(c.Entita))
            {
                if (!g.ghiaccio || g.autore != Autore || g.finita) continue;
                if (!g.ovunque) Lampo(g.posizione, raggio);
                g.finita = true;
            }
        }

        /// <summary>Solo da vedere: uno scoppio nel punto indicato.</summary>
        public void Lampo(Vector3 dove, float raggio)
        {
            Entita l = c.Crea(GenereEntita.Lampo, Autore, Spell, dove, Verso, 0.6f);
            l.dati.raggio = raggio;
            c.Mostra(l);
        }
    }
}
