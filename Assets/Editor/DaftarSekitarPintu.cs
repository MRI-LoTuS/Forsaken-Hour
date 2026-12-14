using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class DaftarSekitarPintu
{
    [MenuItem("Forsaken Hour/Gedung/Daftar Objek di Sekitar Pintu")]
    public static void Jalankan()
    {
        var semuaPintu = Object.FindObjectsByType<Pintu>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var hitung = new Dictionary<string, int>();

        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.GetComponentInParent<Pintu>() != null) continue;
            var titik = r.bounds.center;

            foreach (var p in semuaPintu)
            {
                var rs = p.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                b.Expand(0.4f);
                if (!b.Contains(titik)) continue;

                // Kelompokkan menurut awalan nama (tanpa angka dan titik).
                string nama = r.name;
                int k = nama.IndexOf('.');
                if (k > 0) nama = nama.Substring(0, k);
                nama = nama.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');

                int n;
                hitung.TryGetValue(nama, out n);
                hitung[nama] = n + 1;
                break;
            }
        }

        var baris = new List<string>();
        foreach (var kv in hitung) baris.Add(kv.Key + " x" + kv.Value);
        Debug.Log("[Pintu] Objek di sekitar pintu yang belum ikut daun: "
            + (baris.Count == 0 ? "(tidak ada)" : string.Join(", ", baris)));
    }
}