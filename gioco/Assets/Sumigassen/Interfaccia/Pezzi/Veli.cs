using Sumi.Aspetto;
using Sumi.Regole;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Ciò che gli incantesimi fanno agli occhi di chi gioca: luce accecante, buio, fumo, silenzio, comandi al contrario.
    /// Con l'opzione per ridurre i lampi i bianchi diventano grigi e niente si muove.
    /// </summary>
    public class Veli : VisualElement
    {
        static Texture2D bordo;
        readonly VisualElement pieno = new(), cornice = new();
        readonly Label avviso = new();
        float bianco, buio, fumo, colore;

        public Veli()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("hud");
            foreach (VisualElement e in new[] { pieno, cornice }) { e.pickingMode = PickingMode.Ignore; e.AddToClassList("hud"); Add(e); }
            cornice.style.backgroundImage = Bordo();
            cornice.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            avviso.AddToClassList("velo-avviso");
            avviso.pickingMode = PickingMode.Ignore;
            Add(avviso);
        }

        // Trasparente al centro e pieno ai lati.
        static Texture2D Bordo()
        {
            if (bordo != null) return bordo;
            const int Lato = 128;
            bordo = new Texture2D(Lato, Lato, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var p = new Color32[Lato * Lato];
            for (int y = 0; y < Lato; y++)
                for (int x = 0; x < Lato; x++)
                {
                    float d = new Vector2((x + 0.5f) / Lato - 0.5f, (y + 0.5f) / Lato - 0.5f).magnitude * 2f;
                    p[y * Lato + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.15f, d))));
                }
            bordo.SetPixels32(p);
            bordo.Apply();
            return bordo;
        }

        public void Aggiorna(in StatoCombattente s, uint ora)
        {
            float t = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            bool riduci = OpzioniGioco.RiduciLampi;
            bianco = Mathf.Lerp(bianco, s.Ha(Stato.Accecato, ora) ? 1f : 0f, t);
            buio = Mathf.Lerp(buio, s.Ha(Stato.NelBuio, ora) ? 1f : 0f, t);
            fumo = Mathf.Lerp(fumo, s.Ha(Stato.NelFumo, ora) ? 1f : 0f, t);

            Color velo = riduci ? new Color(0.62f, 0.61f, 0.58f) : new Color(1f, 0.98f, 0.9f);
            float alfa = bianco * 0.9f;
            if (fumo > alfa) { velo = new Color(0.42f, 0.4f, 0.42f); alfa = fumo * 0.72f; }
            if (buio * 0.45f > alfa) { velo = new Color(0.05f, 0.04f, 0.08f); alfa = buio * 0.45f; }
            pieno.style.backgroundColor = velo.ConAlfa(alfa);
            pieno.Mostra(alfa > 0.01f);

            (Color c, float forza) = buio > 0.05f ? (new Color(0.03f, 0.02f, 0.06f), buio)
                : s.Ha(Stato.Distorto, ora) || s.Ha(Stato.Invertito, ora) || s.Ha(Stato.Terrorizzato, ora) || s.Ha(Stato.Burattino, ora) ? (new Color(0.42f, 0.16f, 0.62f), 0.75f)
                : s.Ha(Stato.Sospeso, ora) ? (new Color(0.05f, 0.3f, 0.6f), 0.8f)
                : s.Ha(Stato.Silenziato, ora) || s.Ha(Stato.Esausto, ora) ? (new Color(0.3f, 0.3f, 0.36f), 0.65f)
                : s.vita > 0f && s.vita < Numeri.Vita * 0.2f ? (Tavolozza.Sigillo, 0.35f) : (Color.clear, 0f);
            colore = Mathf.Lerp(colore, forza, t);
            if (forza > 0f) cornice.style.unityBackgroundImageTintColor = c;
            cornice.style.opacity = colore;
            cornice.Mostra(colore > 0.01f);

            avviso.Scrivi(s.Ha(Stato.Invertito, ora) ? "Comandi invertiti" : s.Ha(Stato.Terrorizzato, ora) ? "Stai scappando" : s.Ha(Stato.Burattino, ora) ? "Non comandi il tuo corpo"
                : s.Ha(Stato.Esausto, ora) ? "L'ultimate è fallita: sei senza forze" : s.Ha(Stato.Silenziato, ora) ? "Silenziato: puoi solo attaccare in mischia" : s.Ha(Stato.Accecato, ora) ? "Accecato"
                : s.Ha(Stato.Sospeso, ora) ? "Sospeso nell'acqua" : s.Ha(Stato.Appesantito, ora) ? "Non puoi saltare né scattare" : s.Ha(Stato.Incatenato, ora) ? "Incatenato: non puoi allontanarti" : "");
            avviso.Mostra(avviso.text.Length > 0 && s.vita > 0f);
        }
    }
}
