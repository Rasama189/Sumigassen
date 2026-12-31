using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Sumi.Aspetto;
using Sumi.Regole;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Importa corpo, manichino e completo fatti in Blender, controlla lo scheletro e li fotografa nell'arena accanto al personaggio di oggi. Non salva niente nella scena.</summary>
public static class ProvaModelli
{
    const string Cartella = "Assets/Sumigassen/Modelli/";

    public static string Importa()
    {
        var s = new StringBuilder();
        AssetDatabase.Refresh();
        foreach (string nome in new[] { "Personaggio", "Manichino" })
        {
            var m = (ModelImporter)AssetImporter.GetAtPath(Cartella + nome + ".fbx");
            m.animationType = ModelImporterAnimationType.Human; m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importNormals = ModelImporterNormals.Import; m.importAnimation = false; m.importCameras = m.importLights = false; m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; m.skinWeights = ModelImporterSkinWeights.Standard;
            // Le ossa del corpo umano, dette per nome: così l'importazione non deve indovinarle.
            var nomi = new Dictionary<string, string> { ["Hips"] = "Bacino", ["Spine"] = "Vita", ["Chest"] = "Petto", ["Neck"] = "Collo", ["Head"] = "Testa" };
            foreach (var (l, x) in new[] { ("Left", ".S"), ("Right", ".D") })
                foreach (var (a, b) in new[] { ("Shoulder", "Clavicola"), ("UpperArm", "Braccio"), ("LowerArm", "Avambraccio"), ("Hand", "Mano"), ("UpperLeg", "Coscia"), ("LowerLeg", "Gamba"), ("Foot", "Piede") }) nomi[l + a] = b + x;
            m.autoGenerateAvatarMappingIfUnspecified = false; m.SaveAndReimport();
            // Il riferimento dell'avatar ha le braccia aperte a T: il modello nasce con le braccia a 45 gradi.
            GameObject prova = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Cartella + nome + ".fbx")); prova.name = nome; prova.hideFlags = HideFlags.HideAndDontSave;
            foreach (var (x, v) in new[] { (".S", Vector3.left), (".D", Vector3.right) }) { Transform[] tt = prova.GetComponentsInChildren<Transform>(); Transform br = tt.First(t => t.name == "Braccio" + x), av = tt.First(t => t.name == "Avambraccio" + x); br.rotation = Quaternion.FromToRotation(av.position - br.position, v) * br.rotation; }
            HumanDescription d = m.humanDescription; d.skeleton = prova.GetComponentsInChildren<Transform>().Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray(); Object.DestroyImmediate(prova);
            d.human = nomi.Select(n => new HumanBone { humanName = n.Key, boneName = n.Value, limit = new HumanLimit { useDefaultValues = true } }).ToArray();
            m.humanDescription = d; m.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Cartella + nome + ".fbx").OfType<Avatar>().FirstOrDefault();
            var o = AssetDatabase.LoadAssetAtPath<GameObject>(Cartella + nome + ".fbx"); Bounds b_ = default; int tri = 0, parti = 0;
            foreach (var r in o.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (parti++ == 0) b_ = r.bounds; else b_.Encapsulate(r.bounds); tri += r.sharedMesh.triangles.Length / 3; }
            s.Append($"{nome}: avatar {(avatar == null ? "manca" : $"valido {avatar.isValid} umano {avatar.isHuman}")}, parti {parti}, triangoli {tri}, alto {b_.size.y:0.00} m, scala {o.transform.localScale.x}, ossa {o.GetComponentsInChildren<Transform>().Length}, umane {m.humanDescription.human.Length} | ");
        }
        return s.ToString();
    }

    static Dictionary<string, Material> materiali;
    static Material Di(string nome, Shader sh)
    {
        nome = Regex.Replace(nome, @"\.\d+$", ""); if (materiali.TryGetValue(nome, out Material m)) return m;
        string j = File.ReadAllText("../modelli/colori.json"); Match q = Regex.Match(j, "\"" + Regex.Escape(nome) + "\": \\{\\s*\"colore\": \"(#\\w+)\",\\s*\"ombra\": \"(#\\w+)\",\\s*\"piatto\": (\\w+)");
        if (!q.Success) throw new Exception("Colore sconosciuto: " + nome);
        m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; ColorUtility.TryParseHtmlString(q.Groups[1].Value, out Color c); ColorUtility.TryParseHtmlString(q.Groups[2].Value, out Color o); bool piatto = q.Groups[3].Value == "true";
        m.SetColor("_BaseColor", c); m.SetColor("_Ombra", piatto ? Color.white : o); m.SetFloat("_Spessore", piatto ? 0 : 0.006f); if (nome == "contorno") m.SetFloat("_Spessore", 0); return materiali[nome] = m;
    }

    static GameObject Nuovo(string quale, Shader sh, Transform padre, Vector3 dove, float gira, params string[] nascosti)
    {
        var o = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Cartella + quale + ".fbx"), padre); o.transform.SetPositionAndRotation(dove, Quaternion.identity);
        foreach (var r in o.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => Di(m.name, sh)).ToArray(); r.enabled = !nascosti.Contains(r.name); }
        return o;
    }

    // Le stesse pose del gioco sulle ossa nuove: quanto gira ogni perno, applicato alla posizione di riposo.
    static void Atteggia(GameObject o, Posa p, float gira, bool pugni)
    {
        Transform T(string n) => o.GetComponentsInChildren<Transform>().First(t => t.name == n);
        var riposo = o.GetComponentsInChildren<Transform>().ToDictionary(t => t, t => t.rotation); Quaternion E(Vector3 v) => Quaternion.Euler(v);
        void Gira(string n, Quaternion q) { Transform t = T(n); t.rotation = q * riposo[t]; }
        Transform b = T("Bacino"); b.position += new Vector3(0, p.quota, p.avanti);
        Quaternion bacino = E(p.bacino), petto = bacino * E(p.petto), testa = petto * E(p.testa);
        Gira("Bacino", bacino); Gira("Vita", bacino * Quaternion.Slerp(Quaternion.identity, E(p.petto), 0.5f)); Gira("Petto", petto); Gira("Collo", Quaternion.Slerp(petto, testa, 0.45f)); Gira("Testa", testa);
        foreach (var (l, s, sp, go, an, gi) in new[] { (".S", -1f, p.spallaS, p.gomitoS, p.ancaS, p.ginocchioS), (".D", 1f, p.spallaD, p.gomitoD, p.ancaD, p.ginocchioD) })
        {
            Quaternion appeso = Quaternion.FromToRotation(new Vector3(s, -1, 0), Vector3.down), braccio = petto * E(sp), avam = braccio * E(go);
            Gira("Clavicola" + l, petto); Gira("Braccio" + l, braccio * appeso); Gira("Avambraccio" + l, avam * appeso); Quaternion mano = avam * appeso;
            if (l == ".D") { Vector3 lama = E(new Vector3(90 + p.punta.x, p.punta.y, 0)) * Vector3.up; mano = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(mano * Vector3.forward, lama), 75) * mano; }
            Gira("Mano" + l, mano); float k = pugni ? 1 : 0.18f; Quaternion d1 = mano * Quaternion.AngleAxis(78 * k * s, Vector3.back), d2 = d1 * Quaternion.AngleAxis(88 * k * s, Vector3.back); Gira("Dita1" + l, d1); Gira("Dita2" + l, d2);
            Quaternion coscia = bacino * E(an), gamba = coscia * E(gi); Gira("Coscia" + l, coscia); Gira("Gamba" + l, gamba); Gira("Piede" + l, Quaternion.Slerp(Quaternion.identity, gamba, 0.35f));
        }
        // Il mantello segue la schiena quando ci si piega e si scosta dalla gamba che va indietro.
        float schiena = p.bacino.x + p.petto.x, indietro = 5 + 0.8f * Mathf.Max(0, p.ancaS.x, p.ancaD.x);
        foreach (var (i, k, q) in new[] { (1, 1f, 0.5f), (2, 0.9f, 0.9f), (3, 0.35f, 1.1f) }) Gira("Mantello" + i, E(new Vector3(Mathf.Max(k * schiena, q * indietro), p.bacino.y + p.petto.y * (1.1f - 0.3f * i), 0)));
        o.transform.rotation = Quaternion.Euler(0, gira, 0);
    }

    static void Scatta(string dove, Vector3 da, Vector3 a, float campo, int largo = 1100, int alto = 760)
    {
        var c = new GameObject("prova") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); c.transform.position = da; c.transform.LookAt(a); c.fieldOfView = campo; c.nearClipPlane = 0.05f; c.farClipPlane = 300;
        var r = new RenderTexture(largo, alto, 24) { antiAliasing = 4 }; c.targetTexture = r; c.Render(); RenderTexture.active = r; var f = new Texture2D(largo, alto, TextureFormat.RGB24, false); f.ReadPixels(new Rect(0, 0, largo, alto), 0, 0); RenderTexture.active = null;
        File.WriteAllBytes(dove, f.EncodeToPNG()); c.targetTexture = null; Object.DestroyImmediate(c.gameObject); Object.DestroyImmediate(r); Object.DestroyImmediate(f);
    }

    public static string Foto(string cartella)
    {
        if (EditorApplication.isPlaying) return "il gioco è acceso";
        var scena = EditorSceneManager.GetActiveScene(); bool sporca = scena.isDirty; if (sporca) return "la scena ha modifiche non salvate: non la tocco";
        materiali = new(); Shader sh = Shader.Find("Sumi/Inchiostro"); var gruppo = new GameObject("Prova modelli") { hideFlags = HideFlags.DontSave }; Figura vecchia = null;
        try
        {
            Vector3 centro = Vector3.zero; if (Physics.Raycast(new Vector3(0, 30, 0), Vector3.down, out RaycastHit h, 60)) centro = h.point;
            vecchia = new Figura(gruppo.transform, sh, Sottoclasse.LamaDelVento); vecchia.Contorna(Tavolozza.China, 0.014f); Posa.Guardia(0, false).Applica(vecchia); vecchia.radice.SetPositionAndRotation(centro + Vector3.left * 0.95f, Quaternion.Euler(0, 180, 0));
            GameObject nuovo = Nuovo("Personaggio", sh, gruppo.transform, centro, 0, "capelli cima"); Atteggia(nuovo, Posa.Guardia(0, false), 180, true); nuovo.transform.position = centro + Vector3.right * 0.75f;
            Scatta(cartella + "/unity_vicino.png", centro + new Vector3(0.6f, 1.45f, -4.2f), centro + Vector3.up * 0.95f, 34);
            Scatta(cartella + "/unity_spalle.png", centro + new Vector3(1.9f, 2.0f, 4.6f), centro + Vector3.up * 1.0f, 42);
            Scatta(cartella + "/unity_volto.png", centro + new Vector3(0.55f, 1.62f, -1.5f), centro + new Vector3(0.75f, 1.55f, 0), 32, 760, 760);
            Object.DestroyImmediate(nuovo); Object.DestroyImmediate(vecchia.radice.gameObject); vecchia = null;
            GameObject legno = Nuovo("Manichino", sh, gruppo.transform, centro + Vector3.up * 0.12f, 0); Atteggia(legno, new Posa { spallaS = new Vector3(0, 0, -9), spallaD = new Vector3(0, 0, 9), gomitoS = new Vector3(-10, 0, 0), gomitoD = new Vector3(-10, 0, 0) }, 200, false);
            Scatta(cartella + "/unity_manichino.png", centro + new Vector3(0.6f, 1.45f, -4.2f), centro + Vector3.up * 1.0f, 34, 760, 1000);
            return "fatte";
        }
        finally { if (vecchia != null) Object.DestroyImmediate(vecchia.radice.gameObject); Object.DestroyImmediate(gruppo); foreach (Material m in materiali.Values) Object.DestroyImmediate(m); if (scena.isDirty && !sporca) EditorSceneManager.OpenScene(scena.path); }
    }
}
