using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PasangPintuOtomatis
{
    [MenuItem("Forsaken Hour/Gedung/Pasang Semua Pintu Otomatis")]
    public static void Jalankan()
    {
        // 1. Kumpulkan potongan bernama Pintu*. Pilih instance gedung di Hierarchy agar terbatas padanya.
        IEnumerable<Renderer> kandidat = Selection.gameObjects.Length > 0
            ? Selection.gameObjects.SelectMany(g => g.GetComponentsInChildren<Renderer>())
            : Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

        var potong = new List<Renderer>();
        foreach (var r in kandidat)
            if (r.name.StartsWith("Pintu") && r.GetComponentInParent<Pintu>() == null)
                potong.Add(r);

        if (potong.Count == 0)
        {
            Debug.LogError("[Pintu] Tidak ada potongan bernama Pintu*. Pilih instance gedung di Hierarchy lalu coba lagi.");
            return;
        }
        Undo.IncrementCurrentGroup();
        int grupUndo = Undo.GetCurrentGroup();

        // 2. Kelompokkan potongan yang saling menempel.
        int n = potong.Count;
        var induk = new int[n];
        for (int i = 0; i < n; i++) induk[i] = i;
        int Cari(int a) { while (induk[a] != a) { induk[a] = induk[induk[a]]; a = induk[a]; } return a; }

        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                var bi = potong[i].bounds; bi.Expand(0.04f);
                if (bi.Intersects(potong[j].bounds)) induk[Cari(i)] = Cari(j);
            }

        var kelompok = new Dictionary<int, List<Renderer>>();
        for (int i = 0; i < n; i++)
        {
            int k = Cari(i);
            if (!kelompok.ContainsKey(k)) kelompok[k] = new List<Renderer>();
            kelompok[k].Add(potong[i]);
        }

        // 3. Lebar tengah, untuk mengenali pintu ganda.
        var lebarList = kelompok.Values.Select(g => Lebar(Gab(g))).OrderBy(x => x).ToList();
        float tengah = lebarList[lebarList.Count / 2];

        int tunggal = 0, ganda = 0;
        int nomor = 1;

        foreach (var g in kelompok.Values)
        {
            var b = Gab(g);
            bool lebarX = b.size.x >= b.size.z;
            float lebar = Lebar(b);

            if (lebar > 1.1f * tengah)
            {
                // Pintu ganda: bagi dua menurut pusat.
                float c = lebarX ? b.center.x : b.center.z;
                var kiri = g.Where(r => Pusat(r, lebarX) < c).ToList();
                var kanan = g.Where(r => Pusat(r, lebarX) >= c).ToList();
                if (kiri.Count == 0 || kanan.Count == 0) { Buat(g, lebarX, -1, nomor++); tunggal++; continue; }
                var p1 = Buat(kiri, lebarX, -1, nomor++);
                var p2 = Buat(kanan, lebarX, 1, nomor++);
                p1.pasangan = p2;
                p2.pasangan = p1;
                ganda++;
            }
            else
            {
                // Pintu tunggal: engsel di sisi yang jauh dari gagang.
                int sisi = -1;
                if (g.Count > 1)
                {
                    var gagang = g.OrderBy(r => Volume(r.bounds)).First();
                    var gb = gagang.bounds;
                    float maks = Mathf.Max(gb.size.x, Mathf.Max(gb.size.y, gb.size.z));
                    if (maks < 0.3f * lebar)
                    {
                        float c = lebarX ? b.center.x : b.center.z;
                        sisi = Pusat(gagang, lebarX) > c ? -1 : 1;
                    }
                }
                Buat(g, lebarX, sisi, nomor++);
                tunggal++;
            }
        }
        Undo.CollapseUndoOperations(grupUndo);


        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[Pintu] Selesai: " + tunggal + " pintu tunggal, " + ganda + " pintu ganda. Simpan scene.");
    }

    static Pintu Buat(List<Renderer> g, bool lebarX, int sisi, int nomor)
    {
        var b = Gab(g);
        var h = new Vector3(b.center.x, b.min.y, b.center.z);
        if (lebarX) h.x = sisi < 0 ? b.min.x : b.max.x;
        else h.z = sisi < 0 ? b.min.z : b.max.z;

        var e = new GameObject("Daun_Pintu_" + nomor);
        Undo.RegisterCreatedObjectUndo(e, "Pasang Pintu");
        e.transform.SetParent(g[0].transform.parent, true);
        e.transform.SetPositionAndRotation(h, Quaternion.identity);

        foreach (var r in g) Undo.SetTransformParent(r.transform, e.transform, "Pasang Pintu");

        foreach (var mf in e.GetComponentsInChildren<MeshFilter>())
            if (mf.GetComponent<Collider>() == null)
                Undo.AddComponent<MeshCollider>(mf.gameObject).sharedMesh = mf.sharedMesh;

        var p = Undo.AddComponent<Pintu>(e);
        p.engsel = e.transform;

        var mod = Undo.AddComponent<NavMeshModifier>(e);
        mod.ignoreFromBuild = true;   // NavMesh tetap melewati bukaan pintu
        return p;
    }

    static Bounds Gab(List<Renderer> g)
    {
        var b = g[0].bounds;
        for (int i = 1; i < g.Count; i++) b.Encapsulate(g[i].bounds);
        return b;
    }

    static float Lebar(Bounds b) { return Mathf.Max(b.size.x, b.size.z); }
    static float Pusat(Renderer r, bool x) { return x ? r.bounds.center.x : r.bounds.center.z; }
    static float Volume(Bounds b) { return b.size.x * b.size.y * b.size.z; }
}