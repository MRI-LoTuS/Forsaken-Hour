using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class KarakterImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/Art/Karakter/")) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Generic;
        m.importCameras = false;
        m.importLights = false;

        var klip = m.defaultClipAnimations;
        foreach (var k in klip)
        {
            string n = k.name;
            bool ulang = n.EndsWith("_Idle") || n.EndsWith("_Walk") || n.EndsWith("_Run")
                         || n.EndsWith("_Jalan") || n.EndsWith("_Lari") || n.EndsWith("_Diam");
            k.loopTime = ulang;
            k.loopPose = ulang;
        }
        if (klip.Length > 0) m.clipAnimations = klip;
    }
}

public static class BuatAnimatorStalker
{
    [MenuItem("Forsaken Hour/Karakter/Buat Animator Stalker")]
    static void Buat()
    {
        System.IO.Directory.CreateDirectory("Assets/Art/Karakter/Animator");
        foreach (var kode in new[] { "L1", "L2", "L3" })
        {
            var fbx = AssetDatabase.FindAssets("Stalker_" + kode + " t:Model", new[] { "Assets/Art/Karakter" })
                                   .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith(".fbx"));
            if (fbx == null) { Debug.LogWarning("FBX Stalker_" + kode + " tidak ditemukan"); continue; }

            var semua = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                                     .Where(k => !k.name.StartsWith("__preview__")).ToList();
            AnimationClip Cari(string akhir) { return semua.FirstOrDefault(k => k.name.EndsWith(akhir)); }
            var idle = Cari("_Idle"); var walk = Cari("_Walk"); var run = Cari("_Run"); var tangkap = Cari("_Tangkap");
            if (idle == null || walk == null || run == null || tangkap == null)
            { Debug.LogWarning("Klip " + kode + " tidak lengkap di " + fbx); continue; }

            string jalur = "Assets/Art/Karakter/Animator/Stalker_" + kode + ".controller";
            var c = ControllerPembantu.Ambil(jalur);
            c.AddParameter("Kecepatan", AnimatorControllerParameterType.Float);
            c.AddParameter("Tangkap", AnimatorControllerParameterType.Trigger);

            var sm = c.layers[0].stateMachine;
            var bt = new BlendTree
            {
                name = "Gerak",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Kecepatan",
                useAutomaticThresholds = false
            };
            bt.AddChild(idle, 0f);
            bt.AddChild(walk, 3f);      // kecepatan patroli StalkerAI
            bt.AddChild(run, 5.5f);     // kecepatan kejar StalkerAI
            AssetDatabase.AddObjectToAsset(bt, c);

            var gerak = sm.AddState("Gerak"); gerak.motion = bt; sm.defaultState = gerak;
            var tkp = sm.AddState("Tangkap"); tkp.motion = tangkap;
            var t = sm.AddAnyStateTransition(tkp);
            t.AddCondition(AnimatorConditionMode.If, 0, "Tangkap");
            t.duration = 0.1f; t.hasExitTime = false; t.canTransitionToSelf = false;

            EditorUtility.SetDirty(c);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Animator Stalker dibuat di Assets/Art/Karakter/Animator");
    }

    public static class PerbaikiLoopKlip
    {
        [MenuItem("Forsaken Hour/Karakter/Perbaiki Loop Klip")]
        static void Perbaiki()
        {
            int diubah = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Karakter" }))
            {
                string jalur = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetImporter.GetAtPath(jalur) as ModelImporter;
                if (m == null) continue;

                var klip = m.clipAnimations.Length > 0 ? m.clipAnimations : m.defaultClipAnimations;
                bool ubah = false;
                foreach (var k in klip)
                {
                    string n = k.name;
                    bool ulang = n.EndsWith("_Idle") || n.EndsWith("_Walk") || n.EndsWith("_Run")
                                 || n.EndsWith("_Jalan") || n.EndsWith("_Lari") || n.EndsWith("_Diam");
                    if (k.loopTime != ulang || k.loopPose != ulang)
                    {
                        k.loopTime = ulang;
                        k.loopPose = ulang;
                        ubah = true;
                    }
                }
                if (!ubah) continue;

                m.clipAnimations = klip;
                m.SaveAndReimport();
                diubah++;
                Debug.Log("Loop klip diperbaiki: " + jalur);
            }
            Debug.Log("Selesai. FBX diubah: " + diubah);
        }
    }
}