using UnityEditor;
using UnityEngine;

public static class SiapkanGedungKelas
{
    const string Folder = "Assets/Art/Gedung";
    const string Fbx = Folder + "/Gedung_Kelas.fbx";
    const string Albedo = Folder + "/Tekstur/Lantai_Keramik_Albedo.png";
    const string Normal = Folder + "/Tekstur/Lantai_Keramik_Normal.png";
    const string Mat = Folder + "/Lantai_Keramik.mat";

    [MenuItem("Forsaken Hour/Gedung/Siapkan Material Keramik")]
    public static void Siapkan()
    {
        // Tekstur normal harus bertipe Normal Map
        var ti = AssetImporter.GetAtPath(Normal) as TextureImporter;
        if (ti == null) { Debug.LogError("Tekstur normal tidak ditemukan: " + Normal); return; }
        ti.textureType = TextureImporterType.NormalMap;
        ti.SaveAndReimport();

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, Mat);
        }
        m.shader = shader;
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Albedo));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Normal));
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", 0.6f);
        EditorUtility.SetDirty(m);

        // Pasang ke material "Lantai_Keramik" di FBX
        var mi = AssetImporter.GetAtPath(Fbx) as ModelImporter;
        if (mi == null) { Debug.LogError("FBX tidak ditemukan: " + Fbx); return; }
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Lantai_Keramik"), m);
        mi.SaveAndReimport();

        AssetDatabase.SaveAssets();
        Debug.Log("[Gedung] Material keramik dipasang.");
    }
}