using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForsakenHour.LaptopEditor
{
    // Potong klip FBX laptop otomatis saat impor.
    public class ImportLaptopFBX : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("Laptop_Informatika_Anim")) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.importCameras = false; mi.importLights = false; mi.importAnimation = true;
            mi.animationCompression = ModelImporterAnimationCompression.Off;
            if (mi.defaultClipAnimations.Length == 0) return;
            string take = mi.defaultClipAnimations[0].takeName;
            (string n, int a, int b, bool l)[] k =
            {
                ("Angkat", 0, 14, false), ("Buka", 15, 40, false), ("Diam", 41, 88, true), ("Ketik", 89, 136, true),
                ("Pindah", 137, 152, false), ("Tutup", 153, 176, false), ("Turun", 177, 190, false)
            };
            mi.clipAnimations = k.Select(x => new ModelImporterClipAnimation
            {
                name = x.n, takeName = take, firstFrame = x.a, lastFrame = x.b, loopTime = x.l, loopPose = x.l
            }).ToArray();
        }
    }

    public static class SiapkanLaptop
    {
        const string Fbx = "Assets/Laptop/Laptop_Informatika_Anim.fbx";

        [MenuItem("Forsaken Hour/Laptop/Siapkan Prefab")]
        public static void Siapkan()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            if (model == null) { Debug.LogError("FBX tidak ada di " + Fbx); return; }

            // Potong klip lewat importer (lebih andal daripada AssetPostprocessor pada impor pertama)
            var mi = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            var bawaan = mi.defaultClipAnimations;
            string take = bawaan.Length > 0 ? bawaan[0].takeName : "Scene";
            (string n, int a, int b, bool l)[] bagian =
            {
                ("Angkat", 0, 14, false), ("Buka", 15, 40, false), ("Diam", 41, 88, true), ("Ketik", 89, 136, true),
                ("Pindah", 137, 152, false), ("Tutup", 153, 176, false), ("Turun", 177, 190, false)
            };
            mi.clipAnimations = bagian.Select(x => new ModelImporterClipAnimation
            {
                name = x.n,
                takeName = take,
                firstFrame = x.a,
                lastFrame = x.b,
                loopTime = x.l,
                loopPose = x.l
            }).ToArray();
            mi.SaveAndReimport();
            model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);

            // Animator Controller: satu state per klip
            var klip = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            string pc = "Assets/Laptop/LaptopViewmodel.controller";
            AssetDatabase.DeleteAsset(pc);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(pc);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var k in klip) sm.AddState(k.name).motion = k;
            var awal = sm.states.FirstOrDefault(s => s.state.name == "Angkat");
            if (awal.state != null) sm.defaultState = awal.state;

            // Prefab
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = "LaptopViewmodel";
            var anim = go.GetComponent<Animator>(); if (!anim) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            var vm = go.AddComponent<LaptopViewmodel>();
            var so = new SerializedObject(vm);
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("controller").objectReferenceValue = ctrl;
            var tutup = go.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "Laptop_Tutup");
            so.FindProperty("rendererTutup").objectReferenceValue = tutup;
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(go, "Assets/Laptop/LaptopViewmodel.prefab");
            Object.DestroyImmediate(go);
            Debug.Log("[Laptop] Prefab siap: Assets/Laptop/LaptopViewmodel.prefab. Pasang di slot 'Viewmodel' AbilityInformatika.");
        }
    }
}
