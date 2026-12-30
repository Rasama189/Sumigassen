using System.Collections.Generic;
using System.Globalization;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Le icone dell'anteprima, disegnate su una griglia di 24 per 24. Maiuscole assolute, minuscole relative.</summary>
    [NoAutoStaticsCleanup]
    public static class Icone
    {
        public const string Fuoco = "M12 2C13 7 18 8 18 14C18 18 15 21 12 21C9 21 6 18 6 14C6 11 8 10 8 7C10 8 11 9 11 11C12 9 13 6 12 2Z";
        public const string Acqua = "M12 2C16 8 19 11 19 15C19 19 16 22 12 22C8 22 5 19 5 15C5 11 8 8 12 2Z";
        public const string Danno = "M3 21C8 12 13 7 21 3C18 11 13 16 3 21Z|M4 12L7 9M13 20L16 17";
        public const string Controllo = "M12 8L15 10L15 14L12 16L9 14L9 10Z|M12 3V21M4 7.5L20 16.5M20 7.5L4 16.5";
        public const string Terreno = "M2 21H22L20 14L18 21H16L13 5L10 21L7 12L4 21Z";
        public const string Difesa = "M12 2L20 5V12Q20 19 12 22Q4 19 4 12V5Z";
        public const string Potenziamento = "|M4 13L12 5L20 13M4 20L12 12L20 20";
        public const string Ultimate = "M12 1L14.6 8.2L22 6L17.2 12L22 18L14.6 15.8L12 23L9.4 15.8L2 18L6.8 12L2 6L9.4 8.2Z";
        public const string Vuoto = "|M5 12H19M12 5V19";
        public const string Scatto = "|M3 7H12M1 12H10M3 17H12M13 5L20 12L13 19";
        public const string Salto = "|M12 21V5M5 12L12 4L19 12";
        public const string Schivata = "|M4 20Q19 20 18 7M12 11L18 4L22 12";
        public const string Scudo = "|M12 3L20 6V12Q20 19 12 22Q4 19 4 12V6Z";

        static readonly Dictionary<string, List<(char c, float[] n)>> lette = new();

        public static string Di(Spell s) => s.genere switch
        {
            Genere.Danno => Danno, Genere.Controllo => Controllo, Genere.Terreno => Terreno, Genere.Difesa => Difesa,
            Genere.Potenziamento => Potenziamento, _ => Ultimate
        };

        public static string Di(Elemento e) => e == Elemento.Fuoco ? Fuoco : Acqua;

        /// <summary>Disegna un'icona in un riquadro. Prima della barra verticale c'è la parte piena, dopo quella a tratto.</summary>
        public static void Disegna(Painter2D p, string icona, Rect dove, Color colore, float tratto = 2f)
        {
            string[] parti = icona.Split('|');
            float scala = dove.width / 24f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            if (parti[0].Length > 0)
            {
                p.BeginPath();
                Traccia(p, parti[0], dove.position, scala);
                p.fillColor = colore;
                p.Fill();
            }
            if (parti.Length < 2) return;
            p.BeginPath();
            Traccia(p, parti[1], dove.position, scala);
            p.strokeColor = colore;
            p.lineWidth = tratto * scala;
            p.Stroke();
        }

        static void Traccia(Painter2D p, string testo, Vector2 origine, float scala)
        {
            if (!lette.TryGetValue(testo, out var comandi)) lette[testo] = comandi = Leggi(testo);
            Vector2 qui = default;
            Vector2 P(float x, float y) => origine + new Vector2(x, y) * scala;
            foreach (var (c, n) in comandi)
                switch (c)
                {
                    case 'M': qui = new Vector2(n[0], n[1]); p.MoveTo(P(qui.x, qui.y)); break;
                    case 'L': qui = new Vector2(n[0], n[1]); p.LineTo(P(qui.x, qui.y)); break;
                    case 'H': qui.x = n[0]; p.LineTo(P(qui.x, qui.y)); break;
                    case 'V': qui.y = n[0]; p.LineTo(P(qui.x, qui.y)); break;
                    case 'C': p.BezierCurveTo(P(n[0], n[1]), P(n[2], n[3]), P(n[4], n[5])); qui = new Vector2(n[4], n[5]); break;
                    case 'Q': p.QuadraticCurveTo(P(n[0], n[1]), P(n[2], n[3])); qui = new Vector2(n[2], n[3]); break;
                    case 'Z': p.ClosePath(); break;
                }
        }

        static List<(char, float[])> Leggi(string testo)
        {
            var comandi = new List<(char, float[])>();
            int i = 0;
            while (i < testo.Length)
            {
                char c = testo[i++];
                int inizio = i;
                while (i < testo.Length && !char.IsLetter(testo[i])) i++;
                string[] pezzi = testo.Substring(inizio, i - inizio).Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                comandi.Add((c, System.Array.ConvertAll(pezzi, x => float.Parse(x, CultureInfo.InvariantCulture))));
            }
            return comandi;
        }
    }
}
