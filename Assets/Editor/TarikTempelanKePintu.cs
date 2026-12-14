using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menarik label dan potongan tempelan yang menutup bukaan ke dalam daun pintu terdekat.
public static class TarikTempelanKePintu
{
    // awalan nama, dan seberapa jauh (m) objek boleh berada di luar kotak daun.
    static readonly string[] awalan = { "Latar_Label", "Label", "Part", "Window", "Tag", "Knob" };
    static readonly float[] jangkauan = { 0.8f, 0.8f, 0.8f, 0.1f, 0.8f, 0.8f };

    [MenuItem("Forsaken Hour/Gedung/Tarik Tempelan ke Pintu")]
    public static void Jalankan()
    {
        var semuaPintu = Object.FindObjectsByType<Pintu>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (semuaPintu.Length == 0)
        {
            Debug.LogError("[Pintu] Belum ada komponen Pintu di scene. Jalankan Pasang Semua Pintu Otomatis dulu.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int grup = Undo.GetCurrentGroup();

        // Kandidat: objek berawalan tertentu yang belum menjadi bagian pintu.
        var kandidat = new List<Renderer>();
        var jarakKandidat = new List<float>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.GetComponentInParent<Pintu>() != null) continue;
            for (int a = 0; a < awalan.Length; a++)
                if (r.name.StartsWith(awalan[a]))
                {
                    kandidat.Add(r);
                    jarakKandidat.Add(jangkauan[a]);
                    break;
                }
        }

        int pindah = 0;
        var nama = new List<string>();

        foreach (var p in semuaPintu)
        {
            var rs = p.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) continue;
            var dasar = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) dasar.Encapsulate(rs[i].bounds);
            float tinggiDaun = dasar.size.y;

            for (int i = kandidat.Count - 1; i >= 0; i--)
            {
                var r = kandidat[i];
                var b = dasar;
                b.Expand(jarakKandidat[i]);
                if (!b.Contains(r.bounds.center)) continue;

                var kb = r.bounds.size;
                if (Mathf.Max(kb.x, Mathf.Max(kb.y, kb.z)) > tinggiDaun * 1.05f) continue;   // terlalu besar: bukan tempelan

                Undo.SetTransformParent(r.transform, p.engsel, "Tarik Tempelan ke Pintu");
                kandidat.RemoveAt(i);
                jarakKandidat.RemoveAt(i);
                pindah++;
                if (nama.Count < 30) nama.Add(r.name);
            }
        }

        Undo.CollapseUndoOperations(grup);
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[Pintu] " + pindah + " objek tempelan dipindah ke daun pintu: " + string.Join(", ", nama) + ". Simpan scene.");
    }
}