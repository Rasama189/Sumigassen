using Sumi.Aspetto;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Collega gli shader del lancio al personaggio e i suoni alla scena del gioco. Si può ripetere senza danni.
public static class PreparaEffetti
{
    public static string Tutto()
    {
        const string P = "Assets/Sumigassen/Personaggi/Giocatore.prefab";
        GameObject g = PrefabUtility.LoadPrefabContents(P);
        var figura = new SerializedObject(g.GetComponent<AnimaFigura>());
        figura.FindProperty("materia").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Sumigassen/Shader/Materia.shader");
        figura.FindProperty("segno").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Sumigassen/Shader/Segno.shader");
        figura.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(g, P);
        PrefabUtility.UnloadPrefabContents(g);

        const string E = "Assets/Sumigassen/Personaggi/Entita.prefab";
        GameObject ent = PrefabUtility.LoadPrefabContents(E);
        var aspetto = new SerializedObject(ent.GetComponent<AspettoEntita>());
        aspetto.FindProperty("materia").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Sumigassen/Shader/Materia.shader");
        aspetto.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(ent, E);
        PrefabUtility.UnloadPrefabContents(ent);

        var scena = EditorSceneManager.OpenScene("Assets/Sumigassen/Scene/ArenaDiProva.unity");
        GameObject dove = Object.FindAnyObjectByType<Scintille>().gameObject;
        Suoni suoni = dove.TryGetComponent(out Suoni s) ? s : dove.AddComponent<Suoni>();
        var so = new SerializedObject(suoni);
        so.FindProperty("raccolta").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RaccoltaSuoni>("Assets/Sumigassen/Suoni/Raccolta.asset");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scena);
        return "fatto su " + dove.name + ", orecchie " + Object.FindObjectsByType<AudioListener>().Length;
    }
}
