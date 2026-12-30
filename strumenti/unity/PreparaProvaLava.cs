using System.IO;
using Sumi.Prototipo;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Crea la scena di prova della lava e la compila in pubblica/ProvaLava. La scena del gioco resta com'è.
public static class PreparaProvaLava
{
    const string Scena = "Assets/Sumigassen/Scene/ProvaLava.unity", Gioco = "Assets/Sumigassen/Scene/ArenaDiProva.unity";

    public static string Crea()
    {
        if (SceneManager.GetActiveScene().isDirty) return "La scena aperta ha modifiche non salvate: mi fermo.";
        Scene gioco = EditorSceneManager.OpenScene(Gioco, OpenSceneMode.Single);
        Light sole = null;
        foreach (Light l in Object.FindObjectsByType<Light>()) if (l.type == LightType.Directional) sole = l;
        var (rotazione, forza, colore, ombra) = (sole.transform.rotation, sole.intensity, sole.color, sole.shadowStrength);
        var (modo, cielo, ambiente) = (RenderSettings.ambientMode, RenderSettings.skybox, RenderSettings.ambientLight);

        Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = modo;
        RenderSettings.skybox = cielo;
        RenderSettings.ambientLight = ambiente;
        var luce = new GameObject("Sole").AddComponent<Light>();
        luce.type = LightType.Directional;
        luce.transform.rotation = rotazione;
        luce.intensity = forza;
        luce.color = colore;
        luce.shadows = LightShadows.Soft;
        luce.shadowStrength = ombra;

        var foglio = GameObject.CreatePrimitive(PrimitiveType.Cube);
        foglio.name = "Foglio";
        foglio.transform.position = new Vector3(0f, -0.25f, 5f);
        foglio.transform.localScale = new Vector3(30f, 0.5f, 34f);
        foglio.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Sumigassen/Materiali/Carta.mat");

        var occhio = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        occhio.gameObject.AddComponent<AudioListener>();
        occhio.clearFlags = CameraClearFlags.SolidColor;
        occhio.backgroundColor = new Color(0.87f, 0.92f, 0.95f);
        occhio.fieldOfView = 52f;

        var documento = new GameObject("Pannello").AddComponent<UIDocument>();
        documento.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Sumigassen/Interfaccia/Pannello.asset");

        var prova = new SerializedObject(new GameObject("Prova").AddComponent<ProvaLava>());
        foreach (string n in new[] { "Inchiostro", "Materia", "Velo" })
            prova.FindProperty(n.ToLowerInvariant()).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/Sumigassen/Shader/{n}.shader");
        prova.FindProperty("occhio").objectReferenceValue = occhio;
        prova.FindProperty("documento").objectReferenceValue = documento;
        prova.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(s, Scena);
        return "creata";
    }

    public static string Compila()
    {
        const string Dove = "../pubblica/ProvaLava";
        if (Directory.Exists(Dove)) Directory.Delete(Dove, true);
        BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scena }, locationPathName = Dove + "/ProvaLava.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
        });
        return $"{r.summary.result}, {r.summary.totalErrors} errori, {r.summary.totalTime.TotalSeconds:F0} s";
    }
}
