using UnityEditor;
using UnityEngine;

public static class BersihkanRemapMaterial
{
    [MenuItem("Forsaken Hour/Model/Hapus Remap Material (FBX terpilih)")]
    static void Jalankan()
    {
        int jumlah = 0;
        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) continue;

            var peta = imp.GetExternalObjectMap();
            foreach (var kv in peta)
            {
                if (kv.Key.type == typeof(Material))
                {
                    imp.RemoveRemap(kv.Key);
                    jumlah++;
                }
            }
            imp.SaveAndReimport();
            Debug.Log("[Remap] dibersihkan: " + path);
        }
        Debug.Log("[Remap] total tautan dihapus: " + jumlah);
    }
}