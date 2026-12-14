using UnityEditor;
using UnityEngine;

public static class BangunRuangKecil
{
    // nama, x, y (koordinat Blender), lebar, panjang, tipe (0 toilet, 1 gudang)
    struct Baris { public string n; public float x, y, w, l; public int t; public Baris(string n, float x, float y, float w, float l, int t) { this.n = n; this.x = x; this.y = y; this.w = w; this.l = l; this.t = t; } }

    static readonly Baris[] L1 = {
        new Baris("WK1", -17.73f, -20.22f, 3.51f, 4.04f, 1), new Baris("WK2", -13.91f, -20.22f, 3.16f, 4.04f, 0),
        new Baris("WK3", -10.33f, -20.13f, 3.02f, 3.87f, 0), new Baris("EK1", 9.00f, 19.69f, 3.02f, 3.87f, 0),
        new Baris("EK2", 12.53f, 19.73f, 3.16f, 3.96f, 0),  new Baris("EK3", 17.13f, 19.73f, 5.07f, 3.96f, 1) };
    static readonly Baris[] L23 = {
        new Baris("WK1", -18.64f, -20.22f, 5.33f, 4.04f, 1), new Baris("WK2", -13.91f, -20.22f, 3.16f, 4.04f, 0),
        new Baris("WK3", -10.33f, -20.13f, 3.02f, 3.87f, 0), new Baris("EK1", 8.98f, 19.69f, 3.07f, 3.87f, 0),
        new Baris("EK2", 12.53f, 19.78f, 3.16f, 4.04f, 0),  new Baris("EK3", 17.91f, 19.78f, 6.62f, 4.04f, 1) };
    static readonly float[] LantaiZ = { 1.54f, 6.16f, 11.48f };

    static GameObject M(string folder, string n)
    {
        var g = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/" + folder + "/" + n + ".fbx");
        if (g == null) Debug.LogWarning("Model tidak ketemu: Assets/Art/" + folder + "/" + n + ".fbx");
        return g;
    }

    [MenuItem("Forsaken Hour/Gedung/Bangun Ruang Kecil (Toilet dan Gudang)")]
    static void Jalan()
    {
        var g = Selection.activeTransform;
        if (g == null) { EditorUtility.DisplayDialog("Ruang Kecil", "Pilih dulu objek gedung (Gedung_Kelas) di Hierarchy.", "OK"); return; }

        string namaRoot = "RuangKecil_" + g.name;
        var lama = GameObject.Find(namaRoot);
        if (lama != null) Undo.DestroyObjectImmediate(lama);

        float s = g.lossyScale.x;
        var root = new GameObject(namaRoot);
        Undo.RegisterCreatedObjectUndo(root, "Bangun Ruang Kecil");
        root.transform.position = g.position;
        root.transform.rotation = g.rotation;

        int jumlah = 0;
        for (int lt = 0; lt < 3; lt++)
        {
            var tabel = lt == 0 ? L1 : L23;
            foreach (var b in tabel)
            {
                var go = new GameObject("Ruang_L" + (lt + 1) + "_" + b.n);
                go.transform.SetParent(root.transform, false);
                // Blender (x,y,z) -> Unity lokal (-x, z, -y)
                go.transform.position = g.TransformPoint(new Vector3(-b.x, LantaiZ[lt], -b.y));
                go.transform.rotation = g.rotation;

                var rk = go.AddComponent<RuangKecil>();
                rk.tipe = b.t == 1 ? TipeRuangKecil.Gudang : TipeRuangKecil.Toilet;
                rk.lebar = b.w; rk.panjang = b.l; rk.skala = s;

                rk.klosetDuduk = M("Toilet", "Kloset_Duduk");
                rk.klosetJongkok = M("Toilet", "Kloset_Jongkok");
                rk.sekatBilik = M("Toilet", "Sekat_Bilik_Toilet");
                rk.pintuBilik = M("Toilet", "Pintu_Bilik_Toilet");
                rk.wastafel = M("Toilet", "Wastafel");
                rk.cermin = M("Toilet", "Cermin_Dinding");
                rk.dispenserSabun = M("Toilet", "Dispenser_Sabun");
                rk.dispenserTisu = M("Toilet", "Dispenser_Tisu");
                rk.tempatSampah = M("Toilet", "Tempat_Sampah_Toilet");
                rk.bakAir = M("Toilet", "Bak_Air_dan_Gayung");
                rk.emberPel = M("Toilet", "Ember_dan_Alat_Pel");
                rk.rak = M("Gudang", "Rak_Besi_Terbuka");
                rk.kardus = M("Gudang", "Kardus");
                rk.drum = M("Gudang", "Drum_Besi");
                rk.tabungGas = M("Gudang", "Tabung_Gas");
                rk.tangga = M("Gudang", "Tangga_Lipat");
                rk.sapuPel = M("Gudang", "Sapu_dan_Alat_Pel");
                rk.proyektor = M("Gudang", "Proyektor_Lama");
                jumlah++;
            }
        }
        Selection.activeGameObject = root;
        Debug.Log("[RuangKecil] " + jumlah + " ruang dibuat di " + namaRoot + " (skala " + s + ").");
    }

    [MenuItem("Forsaken Hour/Gedung/Pratinjau Ruang Kecil")]
    static void Pratinjau()
    {
        foreach (var r in Object.FindObjectsByType<RuangKecil>(FindObjectsSortMode.None)) r.Bangun();
    }

    [MenuItem("Forsaken Hour/Gedung/Hapus Pratinjau Ruang Kecil")]
    static void HapusPratinjau()
    {
        foreach (var r in Object.FindObjectsByType<RuangKecil>(FindObjectsSortMode.None)) r.Hapus();
    }
}