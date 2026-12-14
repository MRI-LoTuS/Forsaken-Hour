using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class BuatAnimatorPemain
{
    // Sesuai playerMovement: walkSpeed, runSpeed, crouchSpeed
    const float KecJalan = 5f, KecLari = 8f, KecJongkok = 3f;

    [MenuItem("Forsaken Hour/Karakter/Buat Animator Pemain")]
    static void Buat()
    {
        var fbx = AssetDatabase.FindAssets("Mahasiswa_Pemain t:Model", new[] { "Assets/Art/Karakter" })
                               .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith(".fbx"));
        if (fbx == null) { Debug.LogWarning("Mahasiswa_Pemain.fbx tidak ditemukan di Assets/Art/Karakter"); return; }

        var semua = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                                 .Where(k => !k.name.StartsWith("__preview__")).ToList();
        AnimationClip Cari(string nama)
        {
            return semua.FirstOrDefault(k => k.name == nama || k.name.EndsWith("|" + nama));
        }

        var idle = Cari("Pemain_Idle"); var jalan = Cari("Pemain_Jalan"); var lari = Cari("Pemain_Lari");
        var jDiam = Cari("Pemain_Jongkok_Diam"); var jJalan = Cari("Pemain_Jongkok_Jalan");
        if (idle == null || jalan == null || lari == null || jDiam == null || jJalan == null)
        { Debug.LogWarning("Klip pemain tidak lengkap di " + fbx); return; }

        System.IO.Directory.CreateDirectory("Assets/Art/Karakter/Animator");
        var c = ControllerPembantu.Ambil("Assets/Art/Karakter/Animator/Pemain.controller");
        c.AddParameter("Kecepatan", AnimatorControllerParameterType.Float);
        c.AddParameter("Jongkok", AnimatorControllerParameterType.Bool);
        var sm = c.layers[0].stateMachine;

        // Berdiri: Idle, Jalan, Lari. timeScale menurunkan kecepatan putar klip (klip dibuat untuk 1 dan 2,9 m/s).
        var berdiri = new BlendTree
        {
            name = "Berdiri",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Kecepatan",
            useAutomaticThresholds = false
        };
        berdiri.AddChild(idle, 0f);
        berdiri.AddChild(jalan, KecJalan);
        berdiri.AddChild(lari, KecLari);
        AturTimeScale(berdiri, 1f, 1.8f, 1.5f);
        AssetDatabase.AddObjectToAsset(berdiri, c);

        // Jongkok: diam dan jalan
        var jongkok = new BlendTree
        {
            name = "Jongkok",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Kecepatan",
            useAutomaticThresholds = false
        };
        jongkok.AddChild(jDiam, 0f);
        jongkok.AddChild(jJalan, KecJongkok);
        AturTimeScale(jongkok, 1f, 2.5f);
        AssetDatabase.AddObjectToAsset(jongkok, c);

        var sBerdiri = sm.AddState("Berdiri"); sBerdiri.motion = berdiri; sm.defaultState = sBerdiri;
        var sJongkok = sm.AddState("Jongkok"); sJongkok.motion = jongkok;

        var t1 = sBerdiri.AddTransition(sJongkok);
        t1.AddCondition(AnimatorConditionMode.If, 0, "Jongkok");
        t1.hasExitTime = false; t1.duration = 0.15f;

        var t2 = sJongkok.AddTransition(sBerdiri);
        t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Jongkok");
        t2.hasExitTime = false; t2.duration = 0.15f;

        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        Debug.Log("Animator Pemain dibuat: Assets/Art/Karakter/Animator/Pemain.controller");
    }

    static void AturTimeScale(BlendTree bt, params float[] skala)
    {
        var anak = bt.children;
        for (int i = 0; i < anak.Length && i < skala.Length; i++) anak[i].timeScale = skala[i];
        bt.children = anak;
    }
}