using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Importa il manichino fatto in Blender e controlla il suo scheletro. I personaggi non passano da qui: li cuce il gioco (ControllaGuardaroba.cs).</summary>
public static class ProvaModelli
{
    const string Cartella = "Assets/Sumigassen/Modelli/";

    public static string Importa()
    {
        var s = new StringBuilder();
        AssetDatabase.Refresh();
        foreach (string nome in new[] { "Manichino" })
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

}
