using Sumi.Aspetto;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Un pezzo di carta strappata: lo sfondo di quasi tutto l'HUD.</summary>
    public class Foglietto : VisualElement
    {
        readonly int seme;
        Color carta = Tavolozza.Carta;

        public Foglietto(int seme = 1)
        {
            this.seme = seme;
            AddToClassList("foglietto");
            generateVisualContent += Disegna;
            pickingMode = PickingMode.Ignore;
        }

        public Color Carta { get => carta; set { if (carta == value) return; carta = value; MarkDirtyRepaint(); } }

        void Disegna(MeshGenerationContext c)
        {
            Rect r = new Rect(0, 0, layout.width, layout.height);
            if (r.width < 4 || r.height < 4) return;
            Painter2D p = c.painter2D;
            var caso = new System.Random(seme);
            float S() => (float)caso.NextDouble() * 5f;
            int orizzontali = Mathf.Max(3, Mathf.RoundToInt(r.width / 70f)), verticali = Mathf.Max(2, Mathf.RoundToInt(r.height / 45f));
            p.BeginPath();
            p.MoveTo(new Vector2(S(), S()));
            for (int i = 1; i <= orizzontali; i++) p.LineTo(new Vector2(r.width * i / orizzontali - (i == orizzontali ? S() : 0), S()));
            for (int i = 1; i <= verticali; i++) p.LineTo(new Vector2(r.width - S(), r.height * i / verticali - (i == verticali ? S() : 0)));
            for (int i = orizzontali - 1; i >= 0; i--) p.LineTo(new Vector2(r.width * i / orizzontali + (i == 0 ? S() : 0), r.height - S()));
            for (int i = verticali - 1; i >= 1; i--) p.LineTo(new Vector2(S(), r.height * i / verticali));
            p.ClosePath();
            p.fillColor = carta;
            p.Fill();
        }
    }
}
