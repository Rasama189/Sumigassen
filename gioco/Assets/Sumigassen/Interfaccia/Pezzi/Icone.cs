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
        public const string Aria = "|M2 9H14C18 9 18 3 14.5 3.5M2 13H20C24 13 23 20 18.5 18.5M2 17H11C14 17 14 21.5 11 21";
        public const string Terra = "M2 20L8 8L12 14L16 5L22 20Z|M5 20L9 14M14 20L17 11";
        public const string Oscurita = "M15 2C8 3 5 8 5 12C5 17 9 22 16 22C12 19 10 16 10 12C10 8 12 4 15 2Z|M19 7L20 9L22 10L20 11L19 13L18 11L16 10L18 9Z";
        public const string Luce = "M12 7C15 7 17 9 17 12C17 15 15 17 12 17C9 17 7 15 7 12C7 9 9 7 12 7Z|M12 1V4M12 20V23M1 12H4M20 12H23M4.2 4.2L6.3 6.3M17.7 17.7L19.8 19.8M19.8 4.2L17.7 6.3M6.3 17.7L4.2 19.8";
        public const string Danno = "M3 21C8 12 13 7 21 3C18 11 13 16 3 21Z|M4 12L7 9M13 20L16 17";
        public const string Controllo = "M12 8L15 10L15 14L12 16L9 14L9 10Z|M12 3V21M4 7.5L20 16.5M20 7.5L4 16.5";
        public const string Terreno = "M2 21H22L20 14L18 21H16L13 5L10 21L7 12L4 21Z";
        public const string Difesa = "M12 2L20 5V12Q20 19 12 22Q4 19 4 12V5Z";
        public const string Potenziamento = "|M4 13L12 5L20 13M4 20L12 12L20 20";
        public const string Ultimate = "M12 1L14.6 8.2L22 6L17.2 12L22 18L14.6 15.8L12 23L9.4 15.8L2 18L6.8 12L2 6L9.4 8.2Z";
        public const string Fulmineo = "M14 1L4 13.5H11L9 23L20 9.5H12.5Z";
        public const string Orologio = "|M12 3C17 3 21 7 21 12C21 17 17 21 12 21C7 21 3 17 3 12C3 7 7 3 12 3M12 7V12L15.5 14.5";
        public const string Vuoto = "|M5 12H19M12 5V19";
        public const string Scatto = "|M3 7H12M1 12H10M3 17H12M13 5L20 12L13 19";
        public const string Salto = "|M12 21V5M5 12L12 4L19 12";
        public const string Schivata = "|M4 20Q19 20 18 7M12 11L18 4L22 12";
        public const string Scudo = "|M12 3L20 6V12Q20 19 12 22Q4 19 4 12V6Z";

        static readonly Dictionary<string, List<(char c, float[] n)>> lette = new();

        /// <summary>L'icona propria della spell; finché non c'è, quella del suo tipo.</summary>
        public static string Di(Spell s) => IconeSpell.Di(s.id) ?? s.genere switch
        {
            Genere.Danno => Danno, Genere.Controllo => Controllo, Genere.Terreno => Terreno, Genere.Difesa => Difesa,
            Genere.Potenziamento => Potenziamento, _ => Ultimate
        };

        public static string Di(Elemento e) => e switch
        {
            Elemento.Fuoco => Fuoco, Elemento.Acqua => Acqua, Elemento.Aria => Aria, Elemento.Terra => Terra, Elemento.Oscurita => Oscurita, _ => Luce
        };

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
                // Con la regola pari-dispari un contorno dentro l'altro diventa un buco.
                p.Fill(FillRule.OddEven);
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
