using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class TambahGedungAcakLabter
{
    [MenuItem("Forsaken Hour/Gedung/Tambah Spawner ke Labter")]
    static void Jalan()
    {
        if (Object.FindFirstObjectByType<GedungAcak>() != null)
        {
            EditorUtility.DisplayDialog("Spawner Labter", "Scene ini sudah punya GedungAcak.", "OK");
            return;
        }

        var go = new GameObject("GedungAcak");
        Undo.RegisterCreatedObjectUndo(go, "Tambah GedungAcak");
        var ga = go.AddComponent<GedungAcak>();

        var surface = go.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        ga.permukaan = new[] { surface };

        ga.jumlahItem = 999;      // uji: muncul di semua titik. Turunkan nanti.
        ga.jumlahSembunyi = 999;

        Selection.activeGameObject = go;
        Debug.Log("[Labter] GedungAcak dibuat. Isi Prefab Item, Prefab Sembunyi, dan Aktif Setelah Bake di Inspector.");
    }
}