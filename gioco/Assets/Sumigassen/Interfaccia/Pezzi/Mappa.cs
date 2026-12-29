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
        readonly List<Rect> ostacoli = new();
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
                if (ostacoli.Count == 0) LeggiArena();
                entita.Clear();
                entita.AddRange(Object.FindObjectsByType<EntitaInRete>());
            }
            MarkDirtyRepaint();
        }

        void LeggiArena()
        {
            GameObject arena = GameObject.Find("Arena");
            if (arena == null) return;
            foreach (Collider c in arena.GetComponentsInChildren<Collider>())
            {
                Bounds b = c.bounds;
                if (b.size.x > 25f || b.max.y < 0.5f) continue;
                ostacoli.Add(Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
            }
        }

        Vector2 Punto(Vector3 m) => new Vector2((m.x / MezzaArena * 0.46f + 0.5f) * layout.width, (0.5f - m.z / MezzaArena * 0.46f) * layout.height);
        float Scala => layout.width * 0.46f / MezzaArena;

        void Disegna(MeshGenerationContext c)
        {
            if (layout.width < 10) return;
            Painter2D p = c.painter2D;
            Quadro(p, Punto(new Vector3(-MezzaArena, 0, MezzaArena)), Punto(new Vector3(MezzaArena, 0, -MezzaArena)), new Color(0.89f, 0.88f, 0.84f), true);
            foreach (Rect o in ostacoli) Quadro(p, Punto(new Vector3(o.xMin, 0, o.yMax)), Punto(new Vector3(o.xMax, 0, o.yMin)), new Color(0.55f, 0.55f, 0.58f), false);

            uint ora = PersonaggioInRete.Locale != null ? AnimaFigura.OraDi(PersonaggioInRete.Locale) : 0;
            foreach (EntitaInRete e in entita)
            {
                if (e == null) continue;
                DatiEntita d = e.Dati;
                Color colore = (Schede.Trova(d.spell)?.sottoclasse == Sottoclasse.Lava ? Tavolozza.Fuoco : new Color(0.4f, 0.72f, 0.95f)).ConAlfa(0.55f);
                if (d.genere == (int)GenereEntita.Zona || d.genere == (int)GenereEntita.Segno) Tondo(p, Punto(e.transform.position), Mathf.Min(d.raggio, MezzaArena) * Scala, colore, false);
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
                if (x != PersonaggioInRete.Locale && x.Combattente.vita > 0f) Tondo(p, Punto(x.transform.position), 8f, Tavolozza.Sigillo, true);

            PersonaggioInRete io = PersonaggioInRete.Locale;
            if (io == null) return;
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
