using UnityEditor;
using UnityEngine;

public static class CariScriptHilang
{
    [MenuItem("Forsaken Hour/Bersihkan/Cari Script Hilang")]
    public static void Cari()
    {
        int total = 0;

        // Objek di scene yang terbuka
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            if (n > 0)
            {
                total += n;
                Debug.LogWarning("Script hilang di scene: " + Jalur(t), t.gameObject);
            }
        }

        // Prefab di folder Assets
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            var jalur = AssetDatabase.GUIDToAssetPath(guid);
            var akar = AssetDatabase.LoadAssetAtPath<GameObject>(jalur);
            if (akar == null) continue;
            foreach (var t in akar.GetComponentsInChildren<Transform>(true))
            {
                int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (n > 0)
                {
                    total += n;
                    Debug.LogWarning("Script hilang di prefab: " + jalur + " > " + t.name, akar);
                }
            }
        }

        Debug.Log("Selesai. Total script hilang: " + total);
    }

    static string Jalur(Transform t)
    {
        string hasil = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            hasil = t.name + "/" + hasil;
        }
        return hasil;
    }

    // Hanya untuk objek di scene. Prefab dibersihkan dengan tangan.
    [MenuItem("Forsaken Hour/Bersihkan/Hapus Script Hilang di Scene")]
    public static void HapusDiScene()
    {
        int total = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int n = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            total += n;
        }
        if (total > 0)
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("Script hilang dihapus dari scene: " + total + ". Simpan scene dengan Ctrl+S.");
    }
}