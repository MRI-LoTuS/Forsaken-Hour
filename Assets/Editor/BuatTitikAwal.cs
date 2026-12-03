using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuatTitikAwal
{
    [MenuItem("Forsaken Hour/Level/Buat Titik Awal Prodi")]
    static void Buat()
    {
        var db = GameDatabase.Instance;
        var sp = Object.FindFirstObjectByType<PlayerSpawner>();
        if (db == null || sp == null) { Debug.LogError("GameDatabase atau PlayerSpawner tidak ditemukan di scene ini."); return; }

        var induk = GameObject.Find("TitikAwalProdi");
        if (induk == null)
        {
            induk = new GameObject("TitikAwalProdi");
            Undo.RegisterCreatedObjectUndo(induk, "Titik Awal Prodi");
        }

        Vector3 dasar = sp.spawnPoint != null ? sp.spawnPoint.position : sp.transform.position;
        Quaternion rot = sp.spawnPoint != null ? sp.spawnPoint.rotation : sp.transform.rotation;

        int i = 0, baru = 0;
        foreach (var pr in db.semuaProdi)
        {
            if (pr == null) continue;
            string nama = "Awal_" + pr.id;
            if (induk.transform.Find(nama) == null)
            {
                var go = new GameObject(nama);
                Undo.RegisterCreatedObjectUndo(go, "Titik Awal");
                go.transform.SetParent(induk.transform, false);
                go.transform.SetPositionAndRotation(dasar + Vector3.right * (1.5f * i), rot);
                go.AddComponent<TitikAwalProdi>().idProdi = pr.id;
                baru++;
            }
            i++;
        }

        EditorSceneManager.MarkSceneDirty(induk.scene);
        Selection.activeGameObject = induk;
        Debug.Log("[6D] " + baru + " titik awal dibuat. Pindahkan tiap titik ke depan lab prodinya.");
    }
}