using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BangunInteriorLabter
{
    struct Baris
    {
        public string nama; public float x, y, w, d;
        public Vector4 bebas;
        public bool kecil; public FungsiRuang fungsi; public TipeRuangKecil tipeKecil;
    }

    static readonly float[] LantaiZ = { 0.84f, 6.16f, 11.48f };

    static void F(List<Baris> t, string n, float x, float y, float w, float d, FungsiRuang f, Vector4 bebas = default(Vector4))
    { t.Add(new Baris { nama = n, x = x, y = y, w = w, d = d, fungsi = f, bebas = bebas }); }

    static void K(List<Baris> t, string n, float x, float y, float w, float d, TipeRuangKecil k)
    { t.Add(new Baris { nama = n, x = x, y = y, w = w, d = d, kecil = true, tipeKecil = k }); }

    static List<Baris> Tabel(int L)
    {
        var t = new List<Baris>();
        if (L == 1)
        {
            F(t, "104", 14.0f, 7.2f, 9.0f, 10.3f, FungsiRuang.Bengkel);
            F(t, "103", 23.2f, 7.2f, 8.9f, 10.3f, FungsiRuang.MekanikSipil);
            F(t, "102", 36.7f, 7.2f, 17.4f, 10.3f, FungsiRuang.Bengkel);
            F(t, "101", 54.4f, 7.2f, 17.4f, 10.3f, FungsiRuang.Bengkel);
            F(t, "105", 24.0f, 30.7f, 9.1f, 10.2f, FungsiRuang.ProsesTeknologi);
            F(t, "106", 33.1f, 30.7f, 8.4f, 10.2f, FungsiRuang.Elektronika);
            F(t, "107", 46.2f, 30.7f, 16.9f, 10.2f, FungsiRuang.Karakterisasi);
            F(t, "108", 63.7f, 30.7f, 17.2f, 10.2f, FungsiRuang.Karakterisasi);
            F(t, "Lobi_A", 86.2f, -0.7f, 8.9f, 4.5f, FungsiRuang.Lobi);
            F(t, "109", 90.55f, -8.7f, 17.5f, 10.8f, FungsiRuang.Thermal,
                new Vector4(-8.75f, -5.4f, -0.35f, -2.9f)); // tepi terbuka ke lengan utara
            F(t, "Lobi_B", 94.9f, 7.8f, 8.8f, 9.0f, FungsiRuang.Lobi);
            F(t, "110", 104.4f, -0.9f, 9.0f, 26.1f, FungsiRuang.GudangMaterial);
            K(t, "Gd_T1", 74.5f, 30.7f, 3.9f, 10.2f, TipeRuangKecil.Gudang);
            K(t, "Gd_T2", 78.5f, 30.6f, 3.6f, 10.2f, TipeRuangKecil.Gudang);
        }
        else if (L == 2)
        {
            F(t, "204", 14.0f, 7.2f, 9.0f, 10.3f, FungsiRuang.KantorAsisten);
            F(t, "203", 23.2f, 7.2f, 8.9f, 10.3f, FungsiRuang.KantorAsisten);
            F(t, "202", 36.7f, 7.2f, 17.4f, 10.3f, FungsiRuang.Fisika);
            F(t, "201", 54.4f, 7.2f, 17.4f, 10.3f, FungsiRuang.Kimia);
            F(t, "205", 24.0f, 30.7f, 9.1f, 10.2f, FungsiRuang.Industri);
            F(t, "206", 33.1f, 30.7f, 8.4f, 10.2f, FungsiRuang.Bioproses);
            F(t, "207", 46.2f, 30.7f, 16.9f, 10.2f, FungsiRuang.StudioDesain);
            F(t, "208", 63.7f, 30.7f, 17.2f, 10.2f, FungsiRuang.LabKomputer);
            F(t, "Lobi_A", 86.2f, -0.7f, 8.9f, 4.5f, FungsiRuang.Lobi);
            F(t, "209A", 91.1f, -0.9f, 17.7f, 26.1f, FungsiRuang.LPPM);
            F(t, "209B", 104.4f, -0.9f, 9.0f, 26.1f, FungsiRuang.LPPM);
            K(t, "WC_T1", 74.5f, 30.7f, 3.9f, 10.2f, TipeRuangKecil.Toilet);
            K(t, "WC_T2", 78.5f, 30.6f, 3.6f, 10.2f, TipeRuangKecil.Toilet);
        }
        else
        {
            F(t, "303", 18.7f, 7.2f, 18.5f, 10.3f, FungsiRuang.LabKomputer);
            F(t, "302", 36.9f, 7.2f, 17.3f, 10.3f, FungsiRuang.LabKomputer);
            F(t, "301", 54.5f, 7.2f, 17.1f, 10.3f, FungsiRuang.LabKomputer);
            F(t, "307", 23.7f, 30.7f, 8.5f, 10.2f, FungsiRuang.LabKomputer);
            F(t, "306", 32.7f, 30.7f, 8.9f, 10.2f, FungsiRuang.LabKomputer);
            F(t, "305", 46.4f, 30.7f, 17.8f, 10.2f, FungsiRuang.LabKomputer);
            F(t, "304", 63.9f, 30.7f, 16.7f, 10.2f, FungsiRuang.LabKomputer);
            K(t, "Gd_T1", 74.5f, 30.7f, 3.9f, 10.2f, TipeRuangKecil.Gudang);
            K(t, "Gd_T2", 78.5f, 30.6f, 3.6f, 10.2f, TipeRuangKecil.Gudang);
        }
        K(t, "WC_B1", 2.0f, 7.9f, 3.3f, 9.0f, TipeRuangKecil.Toilet);
        K(t, "WC_B2", 5.8f, 7.9f, 3.4f, 9.0f, TipeRuangKecil.Toilet);
        return t;
    }

    // ---------- Pencarian model ----------
    static readonly Dictionary<string, GameObject> cari = new Dictionary<string, GameObject>();
    static readonly HashSet<string> hilang = new HashSet<string>();

    static GameObject M(string nama)
    {
        if (string.IsNullOrEmpty(nama)) return null;
        GameObject g;
        if (cari.TryGetValue(nama, out g)) return g;
        foreach (var guid in AssetDatabase.FindAssets(nama + " t:GameObject", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) != nama) continue;
            g = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (g != null) { cari[nama] = g; return g; }
        }
        hilang.Add(nama);
        return null;
    }

    static IsiRuang E(string prefab, ModeIsi mode, int min, int max, int putar = 0, float peluang = 1f,
                      string kursi = null, int kursiJumlah = 1, bool kursiDiDepan = false, float jarakBaris = 1.0f)
    {
        var p = M(prefab);
        if (p == null) return null;
        return new IsiRuang
        {
            nama = prefab,
            prefab = p,
            mode = mode,
            min = min,
            max = max,
            putar = putar,
            peluang = peluang,
            kursi = M(kursi),
            kursiJumlah = kursiJumlah,
            kursiDiDepan = kursiDiDepan,
            jarakBaris = jarakBaris
        };
    }

    static List<IsiRuang> Preset(FungsiRuang f)
    {
        var l = new List<IsiRuang>();
        switch (f)
        {
            case FungsiRuang.Bengkel:
                l.Add(E("Mesin_Bubut", ModeIsi.Dinding, 2, 3));
                l.Add(E("Mesin_Frais", ModeIsi.Dinding, 1, 2));
                l.Add(E("Rak_Alat_Bengkel", ModeIsi.DindingBaris, 3, 8));
                l.Add(E("Meja_Kerja_Bengkel", ModeIsi.Baris, 4, 8, 0, 1f, null, 1, false, 1.6f));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                l.Add(E("Dispenser_Galon", ModeIsi.Dinding, 1, 1, 0, 0.6f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.MekanikSipil:
                l.Add(E("Mesin_Uji_Tarik", ModeIsi.Dinding, 2, 4));
                l.Add(E("Rak_Alat_Bengkel", ModeIsi.DindingBaris, 2, 4));
                l.Add(E("Meja_Kerja_Bengkel", ModeIsi.Baris, 3, 6, 0, 1f, null, 1, false, 1.6f));
                l.Add(E("Lemari_Arsip", ModeIsi.Dinding, 1, 1));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.ProsesTeknologi:
                l.Add(E("Tangki_Bioproses", ModeIsi.Acak, 2, 3));
                l.Add(E("Meja_Lab_Wastafel", ModeIsi.DindingBaris, 2, 4));
                l.Add(E("Panel_Listrik", ModeIsi.Dinding, 1, 1));
                l.Add(E("Meja_Kerja_Bengkel", ModeIsi.Baris, 2, 4, 0, 1f, null, 1, false, 1.6f));
                l.Add(E("Dispenser_Galon", ModeIsi.Dinding, 1, 1, 0, 0.6f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.Elektronika:
                l.Add(E("Rak_Alat_Bengkel", ModeIsi.DindingBaris, 2, 3));
                l.Add(E("Panel_Listrik", ModeIsi.Dinding, 1, 1));
                l.Add(E("Lemari_Arsip", ModeIsi.Dinding, 1, 1));
                l.Add(E("Meja_Osiloskop", ModeIsi.Baris, 6, 12, 0, 1f, "Stool_Lab", 1, false, 1.1f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.Karakterisasi:
                l.Add(E("Meja_Lab_Wastafel", ModeIsi.Dinding, 1, 2));
                l.Add(E("Lemari_Alat_Kaca", ModeIsi.Dinding, 1, 2));
                l.Add(E("Komputer_Kantor", ModeIsi.Dinding, 1, 2, 0, 1f, "Kursi_Dosen", 1, true));
                l.Add(E("Alat_Karakterisasi_SEM", ModeIsi.Dinding, 2, 4));
                l.Add(E("Alat_Karakterisasi_SEM", ModeIsi.Acak, 1, 2));
                l.Add(E("Meja_Osiloskop", ModeIsi.Baris, 2, 4, 0, 1f, "Stool_Lab", 1, false, 1.4f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.Thermal:
                l.Add(E("Tungku_Lab", ModeIsi.Dinding, 3, 5));
                l.Add(E("Meja_Lab_Wastafel", ModeIsi.Dinding, 1, 2));
                l.Add(E("Rak_Alat_Bengkel", ModeIsi.DindingBaris, 2, 3));
                l.Add(E("Panel_Listrik", ModeIsi.Dinding, 1, 1));
                l.Add(E("Meja_Kerja_Bengkel", ModeIsi.Baris, 2, 4, 0, 1f, null, 1, false, 1.8f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.GudangMaterial:
                l.Add(E("Rak_Palet", ModeIsi.DindingBaris, 6, 12));
                l.Add(E("Rak_Besi_Terbuka", ModeIsi.DindingBaris, 2, 4));
                l.Add(E("Drum_Besi", ModeIsi.Dinding, 2, 4));
                l.Add(E("Tabung_Gas", ModeIsi.Dinding, 2, 3));
                l.Add(E("Tangga_Lipat", ModeIsi.Dinding, 1, 1));
                l.Add(E("Kardus", ModeIsi.Acak, 4, 8));
                break;
            case FungsiRuang.Kimia:
                l.Add(E("Lemari_Asam_Fume_Hood", ModeIsi.Dinding, 2, 3));
                l.Add(E("Lemari_Alat_Kaca", ModeIsi.Dinding, 1, 2));
                l.Add(E("Meja_Lab_Wastafel", ModeIsi.Dinding, 1, 1));
                l.Add(E("Meja_Lab_Kimia", ModeIsi.Baris, 6, 12, 0, 1f, "Stool_Lab", 2, false, 1.2f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.Fisika:
                l.Add(E("Lemari_Alat_Kaca", ModeIsi.Dinding, 2, 3));
                l.Add(E("Papan_Tulis", ModeIsi.Dinding, 1, 1));
                l.Add(E("Meja_Lab_Fisika", ModeIsi.Baris, 8, 16, 0, 1f, "Stool_Lab", 2, false, 1.2f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.KantorAsisten:
                l.Add(E("Komputer_Kantor", ModeIsi.Dinding, 3, 4, 0, 1f, "Kursi_Dosen", 1, true));
                l.Add(E("Lemari_Arsip", ModeIsi.Dinding, 2, 3));
                l.Add(E("Rak_Buku", ModeIsi.Dinding, 1, 2));
                l.Add(E("Loker_3_Pintu", ModeIsi.Dinding, 0, 1));
                l.Add(E("Dispenser_Galon", ModeIsi.Dinding, 1, 1, 0, 0.7f));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.Industri:
                l.Add(E("Rak_Alat_Bengkel", ModeIsi.DindingBaris, 2, 4));
                l.Add(E("Lemari_Arsip", ModeIsi.Dinding, 1, 2));
                l.Add(E("Papan_Tulis", ModeIsi.Dinding, 1, 1));
                l.Add(E("Meja_Kerja_Bengkel", ModeIsi.Baris, 4, 8, 0, 1f, null, 1, false, 1.6f));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.Bioproses:
                l.Add(E("Meja_Lab_Wastafel", ModeIsi.DindingBaris, 3, 6));
                l.Add(E("Lemari_Alat_Kaca", ModeIsi.Dinding, 1, 2));
                l.Add(E("Tangki_Bioproses", ModeIsi.Acak, 2, 4));
                l.Add(E("Dispenser_Galon", ModeIsi.Dinding, 1, 1, 0, 0.6f));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.StudioDesain:
                l.Add(E("Plotter_Besar", ModeIsi.Dinding, 1, 1));
                l.Add(E("Lemari_Arsip", ModeIsi.Dinding, 1, 2));
                l.Add(E("Rak_Buku", ModeIsi.Dinding, 1, 2));
                l.Add(E("Meja_Gambar", ModeIsi.Baris, 8, 14, 0, 1f, "Stool_Lab", 1, false, 1.3f));
                l.Add(E("Papan_Proyek_dan_Maket", ModeIsi.Acak, 1, 2));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.LabKomputer:
                l.Add(E("Papan_Tulis", ModeIsi.DindingTengah, 1, 1));
                var md = E("Meja_Dosen", ModeIsi.DepanTengah, 1, 1, 180, 1f, "Kursi_Dosen", 1, false);
                if (md != null) { md.putarKursi = 0; l.Add(md); }
                var dk = E("Meja_Komputer_2_Orang", ModeIsi.DuaKolom, 80, 80, 0, 1f, "Kursi_Komputer", 2, false, 1.0f);
                if (dk != null) { dk.lorong = 1.5f; dk.putar = 180; dk.putarKursi = 0; l.Add(dk); }
                l.Add(E("Dispenser_Galon", ModeIsi.Dinding, 1, 1, 0, 0.6f));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                l.Add(E("Kotak_P3K", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.KuliahUmum:
                l.Add(E("Panggung_dan_Layar_Proyektor", ModeIsi.Dinding, 1, 1, 0, 0.7f));
                l.Add(E("Meja_Dosen", ModeIsi.Dinding, 1, 1, 0, 1f, "Kursi_Dosen", 1, true));
                l.Add(E("Mimbar", ModeIsi.Dinding, 1, 1));
                l.Add(E("Papan_Tulis", ModeIsi.Dinding, 1, 1));
                l.Add(E("Kursi_Mahasiswa", ModeIsi.Baris, 20, 40, 0, 1f, null, 1, false, 0.4f));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                break;
            case FungsiRuang.LPPM:
                l.Add(E("Meja_Resepsionis", ModeIsi.Acak, 1, 1));
                l.Add(E("Komputer_Kantor", ModeIsi.Dinding, 4, 8, 0, 1f, "Kursi_Dosen", 1, true));
                l.Add(E("Lemari_Arsip", ModeIsi.Dinding, 3, 5));
                l.Add(E("Rak_Buku", ModeIsi.Dinding, 1, 2));
                l.Add(E("Sofa_Tunggu_dan_Meja_Kecil", ModeIsi.Dinding, 1, 2));
                l.Add(E("Kursi_Tunggu_4_Dudukan", ModeIsi.Dinding, 1, 2));
                l.Add(E("Dispenser_Galon", ModeIsi.Dinding, 1, 1));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                break;
            default: // Lobi
                l.Add(E("Sofa_Tunggu_dan_Meja_Kecil", ModeIsi.Dinding, 1, 1));
                l.Add(E("Dispenser_Galon", ModeIsi.Dinding, 1, 1));
                l.Add(E("Tempat_Sampah_Besar", ModeIsi.Dinding, 1, 1));
                break;
        }
        l.RemoveAll(x => x == null);
        return l;
    }

    static void IsiKecil(RuangKecil rk)
    {
        rk.klosetDuduk = M("Kloset_Duduk"); rk.klosetJongkok = M("Kloset_Jongkok");
        rk.sekatBilik = M("Sekat_Bilik_Toilet"); rk.pintuBilik = M("Pintu_Bilik_Toilet");
        rk.wastafel = M("Wastafel"); rk.cermin = M("Cermin_Dinding");
        rk.dispenserSabun = M("Dispenser_Sabun"); rk.dispenserTisu = M("Dispenser_Tisu");
        rk.tempatSampah = M("Tempat_Sampah_Toilet"); rk.bakAir = M("Bak_Air_dan_Gayung");
        rk.emberPel = M("Ember_dan_Alat_Pel");
        rk.rak = M("Rak_Besi_Terbuka"); rk.kardus = M("Kardus"); rk.drum = M("Drum_Besi");
        rk.tabungGas = M("Tabung_Gas"); rk.tangga = M("Tangga_Lipat");
        rk.sapuPel = M("Sapu_dan_Alat_Pel"); rk.proyektor = M("Proyektor_Lama");
    }

    // ---------- Menu ----------
    [MenuItem("Forsaken Hour/Gedung/Bangun Interior Labter")]
    static void Jalan()
    {
        var g = Selection.activeTransform;
        if (g == null)
        {
            EditorUtility.DisplayDialog("Interior Labter", "Pilih dulu objek Labter di Hierarchy.", "OK");
            return;
        }

        cari.Clear(); hilang.Clear();
        string namaRoot = "InteriorLabter_" + g.name;
        var lama = GameObject.Find(namaRoot);
        if (lama != null) Undo.DestroyObjectImmediate(lama);

        float s = g.lossyScale.x;
        var root = new GameObject(namaRoot);
        Undo.RegisterCreatedObjectUndo(root, "Bangun Interior Labter");
        root.transform.position = g.position;
        root.transform.rotation = g.rotation;

        int jumlah = 0;
        for (int lt = 1; lt <= 3; lt++)
        {
            foreach (var b in Tabel(lt))
            {
                var go = new GameObject("Ruang_L" + lt + "_" + b.nama);
                go.transform.SetParent(root.transform, false);
                // Blender (x,y,z) -> Unity lokal (-x, z, -y)
                go.transform.position = g.TransformPoint(new Vector3(-b.x, LantaiZ[lt - 1], -b.y));
                go.transform.rotation = g.rotation;

                if (b.kecil)
                {
                    var rk = go.AddComponent<RuangKecil>();
                    rk.tipe = b.tipeKecil; rk.lebar = b.w; rk.panjang = b.d; rk.skala = s;
                    IsiKecil(rk);
                }
                else
                {
                    var rl = go.AddComponent<RuangLabter>();
                    rl.fungsi = b.fungsi; rl.lebar = b.w; rl.panjang = b.d; rl.skala = s;
                    rl.daftar = Preset(b.fungsi);
                    if (b.bebas != Vector4.zero) rl.zonaBebas = new[] { b.bebas };
                }
                jumlah++;
            }
        }
        Selection.activeGameObject = root;
        Debug.Log("[InteriorLabter] " + jumlah + " ruang dibuat di " + namaRoot + " (skala " + s + ").");
        if (hilang.Count > 0) Debug.LogWarning("[InteriorLabter] Model tidak ketemu: " + string.Join(", ", hilang));
    }

    [MenuItem("Forsaken Hour/Gedung/Pratinjau Interior Labter")]
    static void Pratinjau()
    {
        foreach (var r in Object.FindObjectsByType<RuangLabter>(FindObjectsSortMode.None)) r.Bangun();
        foreach (var r in Object.FindObjectsByType<RuangKecil>(FindObjectsSortMode.None)) r.Bangun();
    }

    [MenuItem("Forsaken Hour/Gedung/Hapus Pratinjau Interior Labter")]
    static void HapusPratinjau()
    {
        foreach (var r in Object.FindObjectsByType<RuangLabter>(FindObjectsSortMode.None)) r.Hapus();
        foreach (var r in Object.FindObjectsByType<RuangKecil>(FindObjectsSortMode.None)) r.Hapus();
    }
}