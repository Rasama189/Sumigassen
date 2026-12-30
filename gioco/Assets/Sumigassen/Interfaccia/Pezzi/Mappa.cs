using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>L'arena vista dall'alto: ostacoli, spell a terra e personaggi. Il nord è sempre in alto.</summary>
    public class Mappa : VisualElement
    {
        const float MezzaArena = 15f;
        Vector3 centro;
        readonly List<EntitaInRete> entita = new();
        float prossimaLettura;

        public Mappa()
        {
            AddToClassList("mappa");
            generateVisualContent += Disegna;
            pickingMode = PickingMode.Ignore;
        }

        public void Aggiorna()
        {
            if (Time.unscaledTime >= prossimaLettura)
            {
                prossimaLettura = Time.unscaledTime + 0.2f;
                entita.Clear();
                entita.AddRange(EntitaInRete.Tutte);
            }
            MarkDirtyRepaint();
        }

        Vector2 Punto(Vector3 m) => new Vector2(((m.x - centro.x) / MezzaArena * 0.46f + 0.5f) * layout.width, (0.5f - (m.z - centro.z) / MezzaArena * 0.46f) * layout.height);
        float Scala => layout.width * 0.46f / MezzaArena;

        void Disegna(MeshGenerationContext c)
        {
            if (layout.width < 10) return;
            Painter2D p = c.painter2D;
            IncontroInRete incontro = IncontroInRete.Attuale;
            if (incontro == null) return;
            centro = incontro.Centro;
            Quadro(p, Punto(centro + new Vector3(-MezzaArena, 0, MezzaArena)), Punto(centro + new Vector3(MezzaArena, 0, -MezzaArena)), new Color(0.89f, 0.88f, 0.84f), true);
            foreach (PezzoArena o in incontro.Foglio.pezzi) Ostacolo(p, o);

            uint ora = PersonaggioInRete.Locale != null ? AnimaFigura.OraDi(PersonaggioInRete.Locale) : 0;
            foreach (EntitaInRete e in entita)
            {
                if (e == null || e.Incontro != incontro.Stato.numero) continue;
                DatiEntita d = e.Dati;
                Color colore = Stili.DiSpell(d.spell).effetto.ConAlfa(0.55f);
                if (d.genere is (int)GenereEntita.Zona or (int)GenereEntita.Segno) Tondo(p, Punto(e.transform.position), Mathf.Min(d.raggio, MezzaArena) * Scala, colore, false);
                else if (d.genere == (int)GenereEntita.Colata) Colata(p, e, d, ora);
                else if (d.genere == (int)GenereEntita.Stella) Tondo(p, Punto(e.transform.position), 4f, Tavolozza.Oro, true);
                // Le copie sulla mappa sono uguali a chi le ha fatte, le creature sono più piccole.
                else if (d.genere == (int)GenereEntita.Creatura && MiaONemica(e, out bool nemica)) Tondo(p, Punto(e.transform.position), Copia(d) ? 8f : 5f, nemica ? Tavolozza.Sigillo : Tavolozza.China, true);
                else if (d.genere is (int)GenereEntita.Striscia or (int)GenereEntita.Muro)
                {
                    bool muro = d.genere == (int)GenereEntita.Muro;
                    Vector3 lato = e.transform.right * d.larghezza / 2f, a = muro ? e.transform.position - lato : e.transform.position, b = muro ? e.transform.position + lato : e.transform.position + e.transform.forward * d.LunghezzaOra(ora);
                    p.BeginPath();
                    p.MoveTo(Punto(a));
                    p.LineTo(Punto(b));
                    p.strokeColor = colore;
                    p.lineWidth = (muro ? 0.9f : d.larghezza) * Scala;
                    p.Stroke();
                }
            }

            foreach (PersonaggioInRete x in PersonaggioInRete.Tutti)
                if (x != Vista.Protagonista && Vista.SiVede(x) && x.Incontro == incontro.Stato.numero && x.Combattente.vita > 0f) Tondo(p, Punto(x.transform.position), 8f, Vista.Protagonista != null && Vista.Protagonista.Con(x) ? Tavolozza.Cura : Tavolozza.Sigillo, true);

            PersonaggioInRete io = Vista.Protagonista;
            if (io == null || io.Incontro != incontro.Stato.numero) return;
            Vector2 qui = Punto(io.transform.position);
            float r = io.AngoloVista * Mathf.Deg2Rad;
            Vector2 v = new Vector2(Mathf.Sin(r), -Mathf.Cos(r)), w = new Vector2(-v.y, v.x);
            p.BeginPath();
            p.MoveTo(qui + v * 14f);
            p.LineTo(qui - v * 9f + w * 9f);
            p.LineTo(qui - v * 4f);
            p.LineTo(qui - v * 9f - w * 9f);
            p.ClosePath();
            p.fillColor = Tavolozza.China;
            p.Fill();
            p.strokeColor = Color.white;
            p.lineWidth = 2f;
            p.Stroke();
        }

        // La lava calda è arancione, la roccia grigia come gli altri ostacoli, più scura quanto è alta.
        void Colata(Painter2D p, EntitaInRete e, in DatiEntita d, uint ora)
        {
            Sagoma s = e.Sagoma;
            bool roccia = ora >= d.calore.Roccia;
            Color colore = roccia ? Color.Lerp(new Color(0.62f, 0.6f, 0.62f), new Color(0.3f, 0.28f, 0.32f), (s.centro.y + s.altezza) / Numeri.AltezzaRoccia) : Tavolozza.Fuoco.ConAlfa(0.8f);
            if (s.Tonda) { Tondo(p, Punto(s.centro), s.raggio * Scala, colore, false); return; }
            bool muro = s.forma == FormaMateria.Muro;
            Vector3 a = muro ? s.centro - s.lato * s.larghezza / 2f : s.centro, b = muro ? s.centro + s.lato * s.larghezza / 2f : s.centro + s.verso * Mathf.Min(s.lunghezza, d.Arrivata(ora));
            p.BeginPath();
            p.MoveTo(Punto(a));
            p.LineTo(Punto(b));
            p.strokeColor = colore;
            p.lineWidth = (muro ? Sagoma.MezzoMuro * 2f : s.larghezza) * Scala;
            p.Stroke();
        }

        void Ostacolo(Painter2D p, PezzoArena o)
        {
            Vector3 dove = centro + o.centro;
            var grigio = new Color(0.55f, 0.55f, 0.58f);
            if (o.forma == FormaPezzo.Colonna) { Tondo(p, Punto(dove), o.misura.x / 2f * Scala, grigio, false); return; }
            Quaternion g = Quaternion.Euler(0f, o.giro, 0f);
            Vector3 x = g * Vector3.right * o.misura.x / 2f, z = g * Vector3.forward * o.misura.z / 2f;
            p.BeginPath();
            p.MoveTo(Punto(dove - x - z));
            p.LineTo(Punto(dove + x - z));
            p.LineTo(Punto(dove + x + z));
            p.LineTo(Punto(dove - x + z));
            p.ClosePath();
            p.fillColor = o.forma == FormaPezzo.Rampa ? new Color(0.72f, 0.72f, 0.74f) : grigio;
            p.Fill();
        }

        static bool Copia(DatiEntita d) => (AspettoCreatura)d.aspetto is AspettoCreatura.CopiaDiLuce or AspettoCreatura.OmbraGemella or AspettoCreatura.SosiaDiFumo;

        static bool MiaONemica(EntitaInRete e, out bool nemica)
        {
            PersonaggioInRete io = PersonaggioInRete.Locale;
            nemica = io == null || e.Dati.autore != io.Numero;
            return (AspettoCreatura)e.Dati.aspetto is not (AspettoCreatura.Specchi or AspettoCreatura.Cristallo or AspettoCreatura.Portale or AspettoCreatura.Sole);
        }

        static void Quadro(Painter2D p, Vector2 a, Vector2 b, Color c, bool bordo)
        {
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(new Vector2(b.x, a.y));
            p.LineTo(b);
            p.LineTo(new Vector2(a.x, b.y));
            p.ClosePath();
            p.fillColor = c;
            p.Fill();
            if (!bordo) return;
            p.strokeColor = Tavolozza.China;
            p.lineWidth = 3f;
            p.Stroke();
        }

        static void Tondo(Painter2D p, Vector2 centro, float r, Color c, bool bordo)
        {
            p.BeginPath();
            p.Arc(centro, r, Angle.Degrees(0), Angle.Degrees(360));
            p.ClosePath();
            p.fillColor = c;
            p.Fill();
            if (!bordo) return;
            p.strokeColor = Tavolozza.China;
            p.lineWidth = 2.5f;
            p.Stroke();
        }
    }
}
