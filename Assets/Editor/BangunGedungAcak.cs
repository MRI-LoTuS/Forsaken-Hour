using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class BangunGedungAcak
{
    static readonly Regex Pola = new Regex(@"^Slot_L(\d)_([WE]\d)__w([\d.]+)_d([\d.]+)");

    [MenuItem("Forsaken Hour/Gedung/Bangun Gedung Acak")]
    public static void Bangun()
    {
        var slotAsli = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (Pola.IsMatch(t.name)) slotAsli.Add(t);
        if (slotAsli.Count == 0)
        {
            Debug.LogError("[Gedung] Tidak ada objek Slot_L*. Seret Gedung_Kelas.fbx (versi 2) ke scene dulu.");
            return;
        }
        slotAsli.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        var semuaNama = new List<string>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.StartsWith("Slot_")) semuaNama.Add(t.name);
        Debug.Log("[Gedung] Slot cocok pola: " + slotAsli.Count + " dari " + semuaNama.Count + " bernama Slot_*");
        foreach (var n in semuaNama)
            if (!Pola.IsMatch(n)) Debug.LogWarning("[Gedung] Nama tidak cocok: " + n);

        var lama = GameObject.Find("GedungAcak");
        if (lama != null) Object.DestroyImmediate(lama);

        var akar = new GameObject("GedungAcak");
        var ga = akar.AddComponent<GedungAcak>();
        var pa = akar.AddComponent<PerabotAcak>();
        pa.papan = Muat("Papan_Tulis");
        pa.mejaDosen = Muat("Meja_Dosen");
        pa.kursiDosen = Muat("Kursi_Dosen");
        pa.kursiAuditorium = Muat("Kursi_Auditorium");
        pa.mejaKomputer = Muat("Meja_Komputer_2_Orang");
        pa.kursiKomputer = Muat("Kursi_Komputer");
        pa.mejaKerja = Muat("Meja_Kerja_Teknik");
        pa.kursiMahasiswa = Muat("Kursi_Mahasiswa");
        pa.loker = Muat("Loker_3_Pintu");
        pa.rak = Muat("Rak_Buku");

        var daftar = new List<RuangSlot>();
        foreach (var s in slotAsli)
        {
            var m = Pola.Match(s.name);
            string kode = m.Groups[2].Value;
            var go = new GameObject("Ruang_L" + m.Groups[1].Value + "_" + kode);
            go.transform.SetParent(akar.transform, false);
            go.transform.position = s.position;

            var u = go.AddComponent<UkuranRuang>();
            float sg = s.lossyScale.x;   // skala gedung (3 untuk model Anda)
            u.lebar = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) * sg;
            u.panjang = float.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) * sg;

            var rs = go.AddComponent<RuangSlot>();
            rs.namaRuang = go.name;
            var varian = new GameObject("Varian");
            varian.transform.SetParent(go.transform, false);
            rs.IsiVarian();
            daftar.Add(rs);
        }

        float skalaGedung = slotAsli[0].lossyScale.x;
        pa.skala = skalaGedung;            // perabot ikut diperbesar
        pa.margin = 1.5f * skalaGedung;    // jarak dari dinding
        pa.lorong = 1.6f * skalaGedung;    // lorong tengah
        Debug.Log("[Gedung] Skala gedung terbaca: " + skalaGedung);

        var surface = akar.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        ga.slot = daftar.ToArray();
        ga.permukaan = new[] { surface };

        EditorUtility.SetDirty(akar);
        EditorSceneManager.MarkAllScenesDirty();
        Selection.activeGameObject = akar;
        Debug.Log("[Gedung] " + daftar.Count + " ruang dibuat. Perabot diisi saat Play. Simpan scene.");
    }

    static GameObject Muat(string nama)
    {
        foreach (var g in AssetDatabase.FindAssets(nama + " t:Model"))
        {
            var jalur = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(jalur) == nama)
                return AssetDatabase.LoadAssetAtPath<GameObject>(jalur);
        }
        Debug.LogWarning("[Gedung] Perabot tidak ditemukan: " + nama);
        return null;
    }
}