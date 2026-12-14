using System.Collections.Generic;
using UnityEngine;

public enum ModeIsi { Dinding, DindingBaris, Baris, Acak, DuaKolom, DepanTengah, DindingTengah }

public enum FungsiRuang
{
    Bengkel, MekanikSipil, ProsesTeknologi, Elektronika, Karakterisasi, Thermal, GudangMaterial,
    Kimia, Fisika, KantorAsisten, Industri, Bioproses, StudioDesain, LabKomputer, KuliahUmum, LPPM, Lobi
}

[System.Serializable]
public class IsiRuang
{
    public string nama;
    public GameObject prefab;
    public ModeIsi mode = ModeIsi.Dinding;
    public int min = 1, max = 1;
    [Range(0f, 1f)] public float peluang = 1f;
    public int putar = 0;              // 0, 90, 180, 270. Memutar arah depan model.
    public float jarakBaris = 1.0f;    // mode Baris: lorong antar baris
    public float jarakKolom = 0.3f;    // mode Baris: celah antar benda
    public float lorong = 1.4f;        // mode DuaKolom: lebar lorong tengah
    public int kolomPerBlok = 0;       // mode DuaKolom: 0 = isi sebanyak muat

    [Header("Kursi pasangan (opsional)")]
    public GameObject kursi;
    public int kursiJumlah = 1;
    public float kursiJarak = 0.35f;
    public bool kursiDiDepan = false;
    public int putarKursi = 0;
}

[DefaultExecutionOrder(-300)]
public class RuangLabter : MonoBehaviour
{
    public FungsiRuang fungsi;
    public float lebar = 9f;       // sumbu x (satuan model)
    public float panjang = 10f;    // sumbu z (satuan model)
    public float skala = 3f;
    public int seed = 0;
    public bool bangunSaatMain = true;

    [Tooltip("Zona yang harus kosong. Isi: x0, z0, x1, z1 dalam satuan model, relatif ke pusat ruang.")]
    public Vector4[] zonaBebas;

    [Header("Titik acak")]
    public bool jumlahOtomatis = true;
    public int jumlahKunci = 1, jumlahItem = 3, jumlahSembunyi = 1;

    public List<IsiRuang> daftar = new List<IsiRuang>();

    System.Random rnd;
    Quaternion R = Quaternion.identity;
    Vector3 pusat;
    float W, D;
    Transform isi;
    Vector2 akhirO, akhirF;
    readonly List<Vector4> terpakai = new List<Vector4>();
    static readonly Dictionary<GameObject, Bounds> cache = new Dictionary<GameObject, Bounds>();

    float A(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
    int I(int n) { return rnd.Next(n); }
    bool P(float p) { return rnd.NextDouble() < p; }

    void Awake() { if (Application.isPlaying && bangunSaatMain) Bangun(); }

    [ContextMenu("Hapus Isi")]
    public void Hapus()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i);
            if (c.name != "Isi" && c.name != "Varian") continue;
            c.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject);
        }
    }

    [ContextMenu("Bangun Sekarang")]
    public void Bangun()
    {
        Hapus();
        rnd = new System.Random(seed != 0 ? seed : (System.Environment.TickCount ^ GetInstanceID()));
        isi = new GameObject("Isi").transform;
        isi.SetParent(transform, false);
        terpakai.Clear();

        var zona = CariPintu();
        pusat = transform.position;
        pusat.y = LantaiY(pusat);
        terpakai.AddRange(zona);

        if (zonaBebas != null)
        {
            var inv = Quaternion.Inverse(R);
            foreach (var z in zonaBebas)
            {
                var a = inv * new Vector3(z.x, 0, z.y);
                var b = inv * new Vector3(z.z, 0, z.w);
                terpakai.Add(new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z),
                                         Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)));
            }
        }

        foreach (var e in daftar)
        {
            if (e == null || e.prefab == null) continue;
            if (!P(e.peluang)) continue;
            int n = e.min + I(Mathf.Max(0, e.max - e.min) + 1);
            if (n <= 0) continue;
            switch (e.mode)
            {
                case ModeIsi.Dinding: for (int i = 0; i < n; i++) AcakDinding(e); break;
                case ModeIsi.DindingBaris: IsiDindingBaris(e, n); break;
                case ModeIsi.Baris: IsiBaris(e, n); break;
                case ModeIsi.DuaKolom: IsiDuaKolom(e, n); break;
                case ModeIsi.DepanTengah: DepanTengah(e); break;
                case ModeIsi.DindingTengah: DindingTengah(e); break;
                default: for (int i = 0; i < n; i++) AcakPusat(e); break;
            }
        }
        BuatTitik();
        Debug.Log("[RuangLabter] " + name + " (" + fungsi + "): " + isi.childCount + " benda");
    }

    // ---------- Pintu dan bingkai ----------
    List<Vector4> CariPintu()
    {
        var hasil = new List<Vector4>();
        var dekat = new List<Vector2>();
        float hx = lebar / 2f, hz = panjang / 2f, terbaik = 999f;
        int sisi = -1;

        foreach (var p in FindObjectsByType<Pintu>(FindObjectsSortMode.None))
        {
            Vector3 w = p.transform.position;
            if (Mathf.Abs(w.y - transform.position.y) > 3f * skala) continue;
            Vector3 l = transform.InverseTransformPoint(w) / skala;
            if (Mathf.Abs(l.x) > hx + 0.4f || Mathf.Abs(l.z) > hz + 0.4f) continue;
            float dx = hx - Mathf.Abs(l.x), dz = hz - Mathf.Abs(l.z);
            float d; int s;
            if (Mathf.Abs(dx) < Mathf.Abs(dz)) { d = Mathf.Abs(dx); s = l.x > 0 ? 3 : 2; }
            else { d = Mathf.Abs(dz); s = l.z > 0 ? 1 : 0; }
            if (d > 0.7f) continue;
            dekat.Add(new Vector2(l.x, l.z));
            if (d < terbaik) { terbaik = d; sisi = s; }
        }
        if (sisi < 0) { Debug.LogWarning("[RuangLabter] " + name + ": pintu tidak ketemu. Dipakai sisi -Z."); sisi = 0; }

        switch (sisi)
        {
            case 0: R = Quaternion.identity; W = lebar; D = panjang; break;
            case 1: R = Quaternion.Euler(0, 180, 0); W = lebar; D = panjang; break;
            case 2: R = Quaternion.LookRotation(Vector3.right); W = panjang; D = lebar; break;
            default: R = Quaternion.LookRotation(Vector3.left); W = panjang; D = lebar; break;
        }

        var inv = Quaternion.Inverse(R);
        foreach (var d in dekat)
        {
            var f = inv * new Vector3(d.x, 0, d.y);
            hasil.Add(new Vector4(f.x - 1.5f, f.z - 1.5f, f.x + 1.5f, f.z + 1.5f));
        }
        return hasil;
    }

    float LantaiY(Vector3 p)
    {
        var o = new Vector3(p.x, transform.position.y + 0.6f * skala, p.z);
        var hits = Physics.RaycastAll(o, Vector3.down, 3f * skala, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.transform.IsChildOf(transform)) continue;
            if (h.distance < best) best = h.distance;
        }
        return best < float.MaxValue ? o.y - best : transform.position.y;
    }

    Vector3 Dunia(float u, float v) { return pusat + R * new Vector3(u * skala, 0, v * skala); }

    // ---------- Batas model ----------
    static Bounds Batas(GameObject g)
    {
        Bounds c;
        if (cache.TryGetValue(g, out c)) return c;
        var inv = g.transform.worldToLocalMatrix;
        bool ada = false; Bounds r = new Bounds();
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var m = inv * mf.transform.localToWorldMatrix;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var e = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                var pt = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, e));
                if (!ada) { r = new Bounds(pt, Vector3.zero); ada = true; } else r.Encapsulate(pt);
            }
        }
        if (!ada) r = new Bounds(Vector3.up * 0.5f, Vector3.one);
        cache[g] = r;
        return r;
    }

    // batas setelah diputar kelipatan 90 derajat di sumbu Y
    static Bounds B(GameObject g, int derajat)
    {
        var b = Batas(g);
        int k = ((derajat / 90) % 4 + 4) % 4;
        if (k == 0) return b;
        Vector3 c = b.center, s = b.size;
        switch (k)
        {
            case 1: c = new Vector3(c.z, c.y, -c.x); break;
            case 2: c = new Vector3(-c.x, c.y, -c.z); break;
            default: c = new Vector3(-c.z, c.y, c.x); break;
        }
        if (k % 2 == 1) s = new Vector3(s.z, s.y, s.x);
        return new Bounds(c, s);
    }

    static void Box(GameObject g, Bounds b)
    {
        var bc = g.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = b.size;
    }

    // ---------- Penempatan ----------
    Vector4 Kotak(Bounds b, Vector2 o, Vector2 f)
    {
        var r = new Vector2(f.y, -f.x);
        float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
        float[] xs = { b.min.x, b.max.x }, zs = { b.min.z, b.max.z };
        foreach (var cx in xs) foreach (var cz in zs)
        {
            var q = o + r * cx + f * cz;
            x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x);
            y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y);
        }
        return new Vector4(x0, y0, x1, y1);
    }

    bool Kosong(Vector4 k, float gap)
    {
        if (k.x < -W / 2f - 0.03f || k.z > W / 2f + 0.03f || k.y < -D / 2f - 0.03f || k.w > D / 2f + 0.03f) return false;
        foreach (var t in terpakai)
            if (k.x < t.z + gap && k.z > t.x - gap && k.y < t.w + gap && k.w > t.y - gap) return false;
        return true;
    }

    GameObject Pasang(GameObject pf, Vector2 o, Vector2 f, float yaw)
    {
        var q = R * Quaternion.LookRotation(new Vector3(f.x, 0, f.y)) * Quaternion.Euler(0, yaw, 0);
        var b = Batas(pf);
        // model yang titik asalnya bukan di lantai: naikkan agar sisi bawah menyentuh lantai
        float naik = b.min.y < 0.9f ? -b.min.y * skala : 0f;
        var go = Instantiate(pf, Dunia(o.x, o.y) + Vector3.up * naik, q, isi);
        go.name = pf.name;
        go.transform.localScale = Vector3.one * skala;
        return go;
    }

    // dinding: 0 belakang (v=+D/2), 1 kiri (u=-W/2), 2 kanan (u=+W/2), 3 depan (v=-D/2)
    GameObject CobaDinding(GameObject pf, int dinding, float a, int putar, bool coll)
    {
        Vector2 f, p;
        switch (dinding)
        {
            case 0: f = new Vector2(0, -1); p = new Vector2(a, D / 2f); break;
            case 1: f = new Vector2(1, 0); p = new Vector2(-W / 2f, a); break;
            case 2: f = new Vector2(-1, 0); p = new Vector2(W / 2f, a); break;
            default: f = new Vector2(0, 1); p = new Vector2(a, -D / 2f); break;
        }
        var bb = B(pf, putar);
        var r = new Vector2(f.y, -f.x);
        Vector2 o = p + f * (-bb.min.z + 0.02f) - r * bb.center.x;
        bool tinggi = bb.min.y > 0.9f;
        if (!tinggi)
        {
            var k = Kotak(bb, o, f);
            if (!Kosong(k, 0.04f)) return null;
            terpakai.Add(k);
        }
        var go = Pasang(pf, o, f, putar);
        if (coll && !tinggi) Box(go, Batas(pf));
        akhirO = o; akhirF = f;
        return go;
    }

    GameObject CobaPusat(GameObject pf, float uc, float vc, Vector2 f, int putar, float goyang, float gap)
    {
        var bb = B(pf, putar);
        var r = new Vector2(f.y, -f.x);
        Vector2 o = new Vector2(uc, vc) - r * bb.center.x - f * bb.center.z;
        var k = Kotak(bb, o, f);
        if (!Kosong(k, gap)) return null;
        terpakai.Add(k);
        var go = Pasang(pf, o, f, putar + goyang);
        Box(go, Batas(pf));
        return go;
    }

    // kursi untuk benda di tengah ruang (pusat benda = uc, vc)
    void KursiPusat(IsiRuang e, float uc, float vc, Vector2 f, Bounds bb)
    {
        if (e.kursi == null) return;
        var r = new Vector2(f.y, -f.x);
        float sgn = e.kursiDiDepan ? 1f : -1f;
        Vector2 hadap = e.kursiDiDepan ? -f : f;
        int n = Mathf.Max(1, e.kursiJumlah);
        for (int i = 0; i < n; i++)
        {
            float lat = n == 1 ? 0f : (i == 0 ? -1f : 1f) * bb.size.x * 0.25f;
            Vector2 pos = new Vector2(uc, vc) + r * lat + f * sgn * (bb.size.z / 2f + e.kursiJarak);
            Pasang(e.kursi, pos, hadap, e.putarKursi);
        }
    }

    // kursi untuk benda di dinding (memakai akhirO dan akhirF dari CobaDinding)
    void KursiDinding(IsiRuang e, int putar)
    {
        if (e.kursi == null) return;
        var bb = B(e.prefab, putar);
        var f = akhirF;
        var r = new Vector2(f.y, -f.x);
        Vector2 pusatBenda = akhirO + r * bb.center.x;
        int n = Mathf.Max(1, e.kursiJumlah);
        for (int i = 0; i < n; i++)
        {
            float lat = n == 1 ? 0f : (i == 0 ? -1f : 1f) * bb.size.x * 0.25f;
            Vector2 pos = pusatBenda + r * lat + f * (bb.max.z + e.kursiJarak);
            Pasang(e.kursi, pos, -f, e.putarKursi);
        }
    }

    // ---------- Mode isi ----------
    void AcakDinding(IsiRuang e)
    {
        var bb = B(e.prefab, e.putar);
        for (int t = 0; t < 25; t++)
        {
            int d = I(4);
            float len = (d == 0 || d == 3) ? W : D;
            float half = bb.size.x / 2f;
            float lo = -len / 2f + half + 0.1f, hi = len / 2f - half - 0.1f;
            if (hi < lo) continue;
            var go = CobaDinding(e.prefab, d, A(lo, hi), e.putar, true);
            if (go != null) { KursiDinding(e, e.putar); return; }
        }
    }

    void IsiDindingBaris(IsiRuang e, int n)
    {
        var bb = B(e.prefab, e.putar);
        float w = bb.size.x;
        var urut = new List<int> { 0, 1, 2, 3 };
        for (int i = urut.Count - 1; i > 0; i--) { int j = I(i + 1); int s = urut[i]; urut[i] = urut[j]; urut[j] = s; }
        int ditaruh = 0;
        foreach (int d in urut)
        {
            if (ditaruh >= n) break;
            if (d == 3 && !P(0.5f)) continue;
            if ((d == 1 || d == 2) && !P(0.75f)) continue;
            float len = (d == 0 || d == 3) ? W : D;
            float a = -len / 2f + w / 2f + 0.05f;
            while (a + w / 2f <= len / 2f && ditaruh < n)
            {
                if (P(0.9f) && CobaDinding(e.prefab, d, a, e.putar, true) != null)
                {
                    ditaruh++;
                    KursiDinding(e, e.putar);
                }
                a += w + A(0.02f, 0.25f);
            }
        }
    }

    // baris menghadap dinding belakang (v positif). Bagian depan dan belakang dibiarkan lapang.
    void IsiBaris(IsiRuang e, int n)
    {
        var bb = B(e.prefab, e.putar);
        float w = bb.size.x, d = bb.size.z;
        var f = new Vector2(0, 1);
        float vAwal = -D / 2f + 1.9f + d / 2f, vAkhir = D / 2f - 2.2f - d / 2f;
        float uAwal = -W / 2f + 0.8f + w / 2f, uAkhir = W / 2f - 0.8f - w / 2f;
        int ditaruh = 0;
        for (float v = vAwal; v <= vAkhir && ditaruh < n; v += d + e.jarakBaris)
            for (float u = uAwal; u <= uAkhir && ditaruh < n; u += w + e.jarakKolom)
            {
                if (!P(0.93f)) continue;
                var go = CobaPusat(e.prefab, u, v, f, e.putar, 0f, 0.12f);
                if (go == null) continue;
                ditaruh++;
                KursiPusat(e, u, v, f, bb);
            }
    }

    // dua blok meja kiri dan kanan, lorong di tengah, semua menghadap dinding belakang
    void IsiDuaKolom(IsiRuang e, int n)
    {
        var bb = B(e.prefab, e.putar);
        float w = bb.size.x, d = bb.size.z;
        var f = new Vector2(0, 1);
        float lor = Mathf.Max(0.8f, e.lorong);
        float sisi = 0.7f;
        float lebarBlok = (W - 2f * sisi - lor) / 2f;
        int perBlok = Mathf.Max(1, Mathf.FloorToInt((lebarBlok + e.jarakKolom) / (w + e.jarakKolom)));
        if (e.kolomPerBlok > 0) perBlok = Mathf.Min(perBlok, e.kolomPerBlok);

        float vAwal = -D / 2f + 1.9f + d / 2f;
        float vAkhir = D / 2f - 2.6f - d / 2f;   // sisakan ruang untuk meja dosen
        int ditaruh = 0;
        for (float v = vAwal; v <= vAkhir && ditaruh < n; v += d + e.jarakBaris)
            for (int blok = 0; blok < 2; blok++)
                for (int k = 0; k < perBlok && ditaruh < n; k++)
                {
                    float geser = lor / 2f + w / 2f + k * (w + e.jarakKolom);
                    float u = blok == 0 ? -geser : geser;
                    var go = CobaPusat(e.prefab, u, v, f, e.putar, 0f, 0.05f);
                    if (go == null) continue;
                    ditaruh++;
                    KursiPusat(e, u, v, f, bb);
                }
    }

    // meja dosen di tengah, dekat dinding belakang, menghadap ruangan
    void DepanTengah(IsiRuang e)
    {
        var bb = B(e.prefab, e.putar);
        var f = new Vector2(0, -1);
        float vc = D / 2f - 0.9f - bb.size.z / 2f;   // 0.9 m untuk kursi dosen
        var go = CobaPusat(e.prefab, 0f, vc, f, e.putar, 0f, 0.05f);
        if (go != null) KursiPusat(e, 0f, vc, f, bb);
    }

    // benda dinding di tengah dinding belakang (papan tulis)
    void DindingTengah(IsiRuang e)
    {
        var go = CobaDinding(e.prefab, 0, 0f, e.putar, true);
        if (go == null) AcakDinding(e);
    }

    void AcakPusat(IsiRuang e)
    {
        Vector2[] arah = { new Vector2(0, 1), new Vector2(0, -1), new Vector2(1, 0), new Vector2(-1, 0) };
        for (int t = 0; t < 25; t++)
        {
            float u = A(-W / 2f + 0.8f, W / 2f - 0.8f), v = A(-D / 2f + 0.8f, D / 2f - 0.8f);
            if (CobaPusat(e.prefab, u, v, arah[I(4)], e.putar, A(-10f, 10f), 0.4f) != null) return;
        }
    }

    // ---------- Titik acak ----------
    void BuatTitik()
    {
        int k = jumlahKunci, i = jumlahItem, s = jumlahSembunyi;
        if (jumlahOtomatis)
        {
            float luas = lebar * panjang;
            k = luas > 120f ? 2 : 1;
            i = Mathf.Clamp(Mathf.RoundToInt(luas / 40f), 2, 6);
            s = 1;
        }
        var varian = new GameObject("Varian").transform;
        varian.SetParent(transform, false);
        TitikJenis(varian, JenisTitik.Kunci, k);
        TitikJenis(varian, JenisTitik.Item, i);
        TitikJenis(varian, JenisTitik.Sembunyi, s);
    }

    void TitikJenis(Transform induk, JenisTitik jenis, int jumlah)
    {
        for (int n = 0; n < jumlah; n++)
            for (int t = 0; t < 30; t++)
            {
                float u = A(-W / 2f + 0.4f, W / 2f - 0.4f), v = A(-D / 2f + 0.4f, D / 2f - 0.4f);
                var kotak = new Vector4(u - 0.3f, v - 0.3f, u + 0.3f, v + 0.3f);
                if (!Kosong(kotak, 0.1f)) continue;
                terpakai.Add(kotak);
                var go = new GameObject("Titik_" + jenis);
                go.transform.SetParent(induk, false);
                go.transform.position = Dunia(u, v);
                go.AddComponent<TitikAcak>().jenis = jenis;
                break;
            }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0, 0.1f, 0), new Vector3(lebar * skala, 0.2f, panjang * skala));
    }
}