using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Sumi.Aspetto;
using UnityEditor;
using UnityEngine;

// Ricava i suoni del gioco mescolando quelli dei tre pacchetti CC0 di rubberduck (vedi Assets/Sumigassen/Suoni/CREDITI.txt).
// I pacchetti vanno scompattati in Assets/Prova_suoni con i nomi melma__x, rpg__x, cento__x; dopo la cartella si può togliere.
// unity command script run --file ../strumenti/unity/MescolaSuoni.cs --entry MescolaSuoni.Tutti
public static class MescolaSuoni
{
    const int Hz = 44100;
    const string Da = "Assets/Prova_suoni/", A = "Assets/Sumigassen/Suoni/";
    static readonly Dictionary<string, float[]> letti = new();

    // Uno strato: file, volume, tono, ritardo in secondi, durata massima.
    struct S { public string f; public float v, t, r, d; }
    static S s(string f, float v = 1f, float t = 1f, float r = 0f, float d = 9f) => new() { f = f, v = v, t = t, r = r, d = d };

    static float[] Leggi(string nome)
    {
        if (letti.TryGetValue(nome, out float[] m)) return m;
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Da + nome + ".ogg");
        if (c == null) throw new Exception("manca " + nome);
        c.LoadAudioData();
        var d = new float[c.samples * c.channels];
        c.GetData(d, 0);
        m = new float[(int)(c.samples * (float)Hz / c.frequency)];
        float picco = 1e-6f;
        for (int i = 0; i < m.Length; i++)
        {
            float x = i * (float)c.frequency / Hz; int k = Mathf.Min((int)x, c.samples - 2); float q = x - k, v = 0f;
            for (int ch = 0; ch < c.channels; ch++) v += Mathf.Lerp(d[k * c.channels + ch], d[(k + 1) * c.channels + ch], q);
            m[i] = v / c.channels; picco = Mathf.Max(picco, Mathf.Abs(m[i]));
        }
        for (int i = 0; i < m.Length; i++) m[i] /= picco;
        return letti[nome] = m;
    }

    static void Aggiungi(float[] mix, S x, bool gira)
    {
        float[] m = Leggi(x.f); int inizio = (int)(x.r * Hz), quanti = Mathf.Min((int)(m.Length / x.t) - 2, (int)(x.d * Hz)), coda = Mathf.Min(quanti / 3, Hz / 8);
        for (int i = 0; i < quanti; i++)
        {
            int dove = inizio + i;
            if (dove >= mix.Length) { if (!gira) return; dove %= mix.Length; }
            float p = i * x.t; int k = (int)p;
            mix[dove] += Mathf.Lerp(m[k], m[Mathf.Min(k + 1, m.Length - 1)], p - k) * x.v * Mathf.Min(1f, (quanti - i) / (float)coda) * Mathf.Min(1f, i / 60f);
        }
    }

    static void Colpo(string nome, params S[] strati)
    {
        float lunga = 0f;
        foreach (S x in strati) lunga = Mathf.Max(lunga, x.r + Mathf.Min(x.d, Leggi(x.f).Length / (float)Hz / x.t));
        var mix = new float[(int)(lunga * Hz) + 1];
        foreach (S x in strati) Aggiungi(mix, x, false);
        Scrivi(nome, mix, 0.9f);
    }

    // Un giro senza inizio né fine: i pezzi che escono in fondo rientrano da capo.
    static void Giro(string nome, float lunga, params S[] strati)
    {
        var mix = new float[(int)(lunga * Hz)];
        foreach (S x in strati) Aggiungi(mix, x, true);
        Scrivi(nome, mix, 0.55f);
    }

    static S[] Grani(int quanti, float lunga, int seme, float tonoDa, float tonoA, params string[] f)
    {
        var c = new System.Random(seme); var r = new S[quanti];
        for (int i = 0; i < quanti; i++) r[i] = s(f[c.Next(f.Length)], 0.35f + 0.65f * (float)c.NextDouble(), Mathf.Lerp(tonoDa, tonoA, (float)c.NextDouble()), lunga * (i + (float)c.NextDouble()) / quanti);
        return r;
    }

    static S[] Con(S[] a, params S[] b) { var r = new S[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }

    static void Scrivi(string nome, float[] mix, float forte)
    {
        float picco = 1e-6f;
        foreach (float v in mix) picco = Mathf.Max(picco, Mathf.Abs(v));
        using var w = new BinaryWriter(File.Create(A + nome + ".wav"));
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + mix.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Hz); w.Write(Hz * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(mix.Length * 2);
        foreach (float v in mix) w.Write((short)(Mathf.Clamp(v / picco * forte, -1f, 1f) * 32767f));
    }

    public static string Tutti()
    {
        Directory.CreateDirectory(A);
        const string Tuono = "cento__thunder_01", Tonfo = "rpg__misc_02", Soffio = "cento__air_03";

        // Colpi di chi casta, uno per materia. Il secondo gruppo serve alle ultimate: gli stessi, più il tuono.
        var lancio = new Dictionary<string, S[]>
        {
            ["lava"] = new[] { s("melma__slime_09"), s(Tonfo), s("rpg__spell_fire_06", 0.7f, 0.9f) },
            ["fango"] = new[] { s("melma__slime_04", 1f, 0.75f), s("melma__slime_15", 0.7f, 0.9f, 0.04f), s(Tonfo, 0.7f) },
            ["cristallo"] = new[] { s("cento__glass_02", 1f, 1.3f), s(Soffio, 0.6f), s("rpg__item_gem_03", 0.5f, 1.2f) },
            ["roccia"] = new[] { s("rpg__stones_04"), s(Tonfo, 0.9f), s(Soffio, 0.4f, 0.8f) },
            ["osso"] = new[] { s("rpg__item_stone_02", 1f, 1.2f), s("rpg__creature_misc_05", 0.8f, 0.8f) },
            ["acqua"] = new[] { s("melma__splash_07", 1f, 1f, 0f, 0.9f), s(Soffio, 0.6f, 0.9f) },
            ["vento"] = new[] { s("cento__air_02"), s("rpg__blade_02", 0.5f) },
            ["lampo"] = new[] { s("cento__hit_03"), s("cento__metal_hit_01", 0.5f, 1.7f), s(Tuono, 0.8f, 2.2f, 0f, 0.7f) },
            ["fuoco"] = new[] { s("rpg__spell_fire_03", 1f, 1.1f, 0f, 1.1f), s(Tonfo, 0.6f), s(Soffio, 0.4f) },
            ["luce"] = new[] { s("rpg__spell_01"), s("rpg__item_gem_04", 0.5f, 1.2f) },
            ["ombra"] = new[] { s("rpg__creature_monster_03", 1f, 1.4f), s("cento__air_02", 0.6f, 0.7f) },
            ["fumo"] = new[] { s("cento__air_02", 1f, 0.7f), s("rpg__spell_fire_07", 0.8f) }
        };
        foreach (var (materia, strati) in lancio)
        {
            Colpo("lancio." + materia, strati);
            S coda = materia is "cristallo" or "luce" ? s("cento__glass_05", 0.8f, 0.7f, 0.12f) : materia is "acqua" ? s("melma__splash_05", 0.9f, 0.8f, 0.1f) : materia is "vento" ? s("cento__air_01", 0.9f, 0.9f) : s("rpg__stones_03", 0.8f, 0.75f, 0.08f);
            Colpo("ultimate." + materia, Con(strati, coda, s(Tonfo, 1f, 0.6f), s(Tuono, 0.9f, 1.25f, 0.02f, 2.4f)));
        }

        var impatto = new Dictionary<string, S[]>
        {
            ["lava"] = new[] { s("melma__slime_07"), s("cento__hit_02"), s("rpg__spell_fire_07", 0.5f) },
            ["fango"] = new[] { s("melma__slime_16"), s("melma__slime_02", 0.6f, 0.8f) },
            ["cristallo"] = new[] { s("cento__glass_05"), s("cento__hit_01", 0.8f) },
            ["roccia"] = new[] { s("cento__stones_02"), s("cento__hit_02") },
            ["osso"] = new[] { s("cento__stones_01", 0.9f, 1.3f), s("cento__hit_01", 0.8f) },
            ["acqua"] = new[] { s("melma__splash_02"), s("cento__hit_01", 0.7f, 0.9f) },
            ["vento"] = new[] { s("rpg__blade_03"), s("cento__hit_01", 0.7f, 1.1f) },
            ["lampo"] = new[] { s("cento__metal_hit_02"), s("cento__hit_03", 0.9f), s("cento__misc_03", 0.4f) },
            ["fuoco"] = new[] { s("rpg__spell_fire_06"), s("cento__hit_02") },
            ["luce"] = new[] { s("rpg__spell_02"), s("cento__hit_01", 0.7f) },
            ["ombra"] = new[] { s("cento__misc_08"), s("rpg__creature_monster_01", 0.5f, 0.8f) },
            ["fumo"] = new[] { s("rpg__spell_fire_07"), s("cento__misc_24", 0.8f) }
        };
        foreach (var (materia, strati) in impatto) Colpo("impatto." + materia, strati);

        // La raccolta: giri di due o tre secondi che si ripetono finché dura il cast.
        Giro("carica.lava", 4.3f, s("melma__loop_bubbles_1", 1f, 1f, 0f, 4.3f), s("rpg__spell_fire_04", 0.35f, 0.8f, 0.3f), s("rpg__spell_fire_03", 0.35f, 0.8f, 2.2f));
        Giro("carica.fango", 4.3f, s("melma__loop_bubbles_1", 1f, 0.8f, 0f, 4.3f));
        Giro("carica.cristallo", 2.6f, Grani(17, 2.6f, 5, 1.5f, 2.4f, "cento__glass_04", "cento__glass_06", "rpg__item_gem_02"));
        Giro("carica.roccia", 2.6f, Grani(13, 2.6f, 7, 0.7f, 1.1f, "cento__stones_01", "cento__stones_02", "rpg__item_stone_03"));
        Giro("carica.osso", 2.6f, Grani(14, 2.6f, 9, 1.1f, 1.7f, "cento__stones_01", "rpg__item_stone_02", "rpg__item_stone_04"));
        Giro("carica.acqua", 3f, s("melma__loop_bubbles_02", 1f, 1.2f, 0f, 3f), s("melma__splash_12", 0.3f, 0.8f, 1f));
        Giro("carica.vento", 2.4f, s("cento__air_01", 1f, 0.9f), s("cento__air_01", 0.8f, 1.1f, 1.2f));
        Giro("carica.lampo", 2f, Grani(24, 2f, 11, 0.9f, 1.8f, "cento__metal_hit_02", "cento__hit_03", "cento__misc_31"));
        Giro("carica.fuoco", 2.4f, s("rpg__spell_fire_03"), s("rpg__spell_fire_04", 1f, 1f, 1.1f));
        Giro("carica.luce", 2.4f, Grani(12, 2.4f, 13, 1.2f, 2f, "rpg__item_gem_03", "rpg__item_gem_02", "rpg__item_gem_01"));
        Giro("carica.ombra", 2.6f, s("rpg__creature_monster_03", 1f, 0.6f), s("rpg__creature_monster_03", 0.8f, 0.5f, 1.2f), s("cento__air_01", 0.3f, 0.6f));
        Giro("carica.fumo", 2.6f, s("cento__air_01", 1f, 0.6f), s("rpg__spell_fire_05", 0.4f, 0.8f, 1f));

        Colpo("inizio", s(Soffio, 0.7f, 0.85f), s("rpg__item_misc_05", 0.25f, 0.8f));
        Colpo("inizio.ultimate", s(Tuono, 1f, 1.5f, 0f, 1.5f), s(Soffio, 0.8f, 0.6f), s(Tonfo, 0.8f, 0.7f, 0.05f));
        Colpo("interrotto", s("cento__glass_02", 1f, 0.8f), s("cento__metal_hit_01", 0.8f, 0.75f), s(Tonfo, 1f, 0.8f), s("cento__glass_05", 0.7f, 1.1f, 0.06f));
        Colpo("annullato", s("cento__air_02", 1f, 0.65f));
        Colpo("parata", s("cento__metal_hit_01"), s("cento__metal_06", 0.7f, 0.9f), s("cento__hit_01", 0.6f));
        Colpo("parata.vuoto", s(Soffio, 1f, 0.75f));
        Colpo("schivata", s(Soffio, 1f, 1.25f));
        Colpo("blocco", s("rpg__chain_01"), s("cento__metal_03", 0.7f, 0.8f), s(Tonfo, 0.6f));
        Colpo("cura", s("rpg__item_gem_04", 1f, 1.1f), s("rpg__spell_01", 0.35f, 1.5f, 0.05f));
        Colpo("colpo", s("cento__hit_01"), s(Tonfo, 0.5f, 1.3f));
        Colpo("colpo.forte", s("cento__hit_02"), s(Tonfo, 1f, 0.9f), s("rpg__stones_04", 0.3f));
        Colpo("fendente", s("cento__air_03", 1f, 1.4f));

        File.WriteAllText(A + "CREDITI.txt", "Suoni ricavati da tre pacchetti di rubberduck su opengameart.org, licenza CC0 (uso libero, senza obblighi):\n- 40 CC0 water / splash / slime SFX: https://opengameart.org/content/40-cc0-water-splash-slime-sfx\n- 80 CC0 RPG SFX: https://opengameart.org/content/80-cc0-rpg-sfx\n- 100 CC0 SFX #2: https://opengameart.org/content/100-cc0-sfx-2\n\nMescolati e adattati con strumenti/unity/MescolaSuoni.cs. Scaricati il 30 dicembre 2026.\n");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var tutti = new List<AudioClip>();
        foreach (string g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sumigassen/Suoni" })) tutti.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)));
        var r = AssetDatabase.LoadAssetAtPath<RaccoltaSuoni>(A + "Raccolta.asset");
        if (r == null) { r = ScriptableObject.CreateInstance<RaccoltaSuoni>(); AssetDatabase.CreateAsset(r, A + "Raccolta.asset"); }
        r.suoni = tutti.ToArray();
        EditorUtility.SetDirty(r);
        AssetDatabase.SaveAssets();
        return tutti.Count + " suoni";
    }
}
