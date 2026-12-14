using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BangunPustakaSuara
{
    const string Jalur = "Assets/Resources/PustakaSuara.asset";

    [MenuItem("Forsaken Hour/Audio/Bangun Pustaka Suara")]
    public static void Bangun()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        var p = AssetDatabase.LoadAssetAtPath<PustakaSuara>(Jalur);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<PustakaSuara>();
            AssetDatabase.CreateAsset(p, Jalur);
        }

        var nama = new List<string>();
        var klip = new List<AudioClip>();
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            var jalur = AssetDatabase.GUIDToAssetPath(guid);
            var k = AssetDatabase.LoadAssetAtPath<AudioClip>(jalur);
            if (k == null) continue;
            nama.Add(Path.GetFileNameWithoutExtension(jalur));
            klip.Add(k);
        }

        p.nama = nama.ToArray();
        p.klip = klip.ToArray();
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        Debug.Log("[Audio] Pustaka suara dibuat: " + nama.Count + " klip");
    }
}

// Bangun ulang pustaka otomatis sebelum build.
public class PustakaSuaraBuild : IPreprocessBuildWithReport
{
    public int callbackOrder { get { return 0; } }
    public void OnPreprocessBuild(BuildReport laporan) { BangunPustakaSuara.Bangun(); }
}