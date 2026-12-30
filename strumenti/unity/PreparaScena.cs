using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// Sistema la scena di gioco: toglie l'arena fissa e aggiunge ciò che la costruisce dai dati, il menu e la stanza.
// Si può rilanciare: non crea doppioni. unity command script run --file ../strumenti/unity/PreparaScena.cs --entry PreparaScena.Tutto
public static class PreparaScena
{
    const string Radice = "Assets/Sumigassen/";

    public static string Tutto()
    {
        var scena = EditorSceneManager.GetActiveScene();
        foreach (string nome in new[] { "Arena", "Partenze" })
        {
            GameObject vecchio = GameObject.Find(nome);
            if (vecchio != null) Object.DestroyImmediate(vecchio);
        }

        GameObject sessione = GameObject.Find("Sessione");
        var stanza = sessione.GetComponent<Sumi.Rete.Stanza>();
        Collega(stanza, "prefabGiocatore", AssetDatabase.LoadAssetAtPath<GameObject>(Radice + "Personaggi/Giocatore.prefab"));
        Collega(stanza, "prefabIncontro", AssetDatabase.LoadAssetAtPath<GameObject>(Radice + "Personaggi/Incontro.prefab"));
        Collega(stanza, "prefabTorneo", PrefabTorneo());
        Collega(sessione.GetComponent<Sumi.Rete.AvvioSessione>(), "stanza", stanza);

        var aspetto = Prendi<Sumi.Aspetto.AspettoArena>("Aspetto dell'arena");
        Collega(aspetto, "inchiostro", AssetDatabase.LoadAssetAtPath<Shader>(Radice + "Shader/Inchiostro.shader"));
        Collega(aspetto, "velo", AssetDatabase.LoadAssetAtPath<Shader>(Radice + "Shader/Velo.shader"));

        var scelta = GameObject.Find("Schermata di scelta").GetComponent<UIDocument>();
        var hud = GameObject.Find("Interfaccia").GetComponent<UIDocument>();
        var menu = Prendi<Sumi.Interfaccia.Menu>("Menu");
        var foglio = menu.GetComponent<UIDocument>();
        foglio.panelSettings = hud.panelSettings;
        foglio.sortingOrder = Mathf.Max(scelta.sortingOrder, hud.sortingOrder) + 10;
        Collega(menu, "stileComune", AssetDatabase.LoadAssetAtPath<StyleSheet>(Radice + "Interfaccia/Hud.uss"));
        Collega(menu, "stile", AssetDatabase.LoadAssetAtPath<StyleSheet>(Radice + "Interfaccia/Menu.uss"));

        EditorSceneManager.MarkSceneDirty(scena);
        EditorSceneManager.SaveScene(scena);
        return $"scelta {scelta.sortingOrder}, hud {hud.sortingOrder}, menu {foglio.sortingOrder}";
    }

    // Il prefab del torneo nasce da quello dell'incontro, così ha le stesse impostazioni di rete.
    static GameObject PrefabTorneo()
    {
        const string Dove = Radice + "Personaggi/Torneo.prefab";
        var fatto = AssetDatabase.LoadAssetAtPath<GameObject>(Dove);
        if (fatto != null) return fatto;
        AssetDatabase.CopyAsset(Radice + "Personaggi/Incontro.prefab", Dove);
        GameObject g = PrefabUtility.LoadPrefabContents(Dove);
        g.name = "Torneo";
        Object.DestroyImmediate(g.GetComponent<Sumi.Rete.IncontroInRete>());
        g.AddComponent<Sumi.Rete.TorneoInRete>();
        PrefabUtility.SaveAsPrefabAsset(g, Dove);
        PrefabUtility.UnloadPrefabContents(g);
        return AssetDatabase.LoadAssetAtPath<GameObject>(Dove);
    }

    static T Prendi<T>(string nome) where T : Component
    {
        var c = Object.FindFirstObjectByType<T>();
        return c != null ? c : new GameObject(nome).AddComponent<T>();
    }

    static void Collega(Object dove, string campo, Object cosa)
    {
        var o = new SerializedObject(dove);
        SerializedProperty p = o.FindProperty(campo);
        if (p == null) throw new System.Exception($"{dove.GetType().Name}.{campo} non esiste");
        if (cosa == null) throw new System.Exception($"manca la risorsa per {dove.GetType().Name}.{campo}");
        p.objectReferenceValue = cosa;
        o.ApplyModifiedPropertiesWithoutUndo();
    }
}
