using UnityEditor;
using UnityEngine;

public static class TambahColliderPintu
{
    [MenuItem("Forsaken Hour/Gedung/Tambah Collider Pintu")]
    public static void Jalankan()
    {
        int pintuCount = 0, tambah = 0, sudahAda = 0;

        foreach (var p in Object.FindObjectsByType<Pintu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            pintuCount++;
            foreach (var mf in p.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                if (mf.GetComponent<Collider>() != null) { sudahAda++; continue; }
                var mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                mc.sharedMesh = mf.sharedMesh;
                tambah++;
            }
        }

        EditorUtility.SetDirty(Object.FindFirstObjectByType<Pintu>());
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[Pintu] " + pintuCount + " pintu diperiksa. Collider ditambah: " + tambah + ", sudah ada: " + sudahAda + ". Simpan scene.");
    }
}