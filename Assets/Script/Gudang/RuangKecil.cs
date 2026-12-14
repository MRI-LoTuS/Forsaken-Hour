using System.Collections.Generic;
using UnityEngine;

public enum TipeRuangKecil { Toilet, Gudang }

[DefaultExecutionOrder(-300)]
public class RuangKecil : MonoBehaviour
{
    public TipeRuangKecil tipe;
    public float lebar = 3f;      // sumbu x ruang (satuan model)
    public float panjang = 4f;    // sumbu z ruang (satuan model)
    public float skala = 3f;      // skala gedung
    public int seed = 0;          // 0 = acak tiap main
    public bool bangunSaatMain = true;
    [Header("Titik acak")]
    public bool jumlahOtomatis = true;   // gudang 2/3/1, toilet 1/2/0
    public int jumlahKunci = 1, jumlahItem = 2, jumlahSembunyi = 0;

    [Header("Toilet")]
    public GameObject klosetDuduk, klosetJongkok, sekatBilik, pintuBilik,
        wastafel, cermin, dispenserSabun, dispenserTisu,
        tempatSampah, bakAir, emberPel;

    [Header("Gudang")]
    public GameObject rak, kardus, drum, tabungGas, tangga, sapuPel, proyektor;
    public GameObject lemariSembunyi;   // opsional: prefab Lemari yang bisa untuk sembunyi
    public float putarLemari = 0f;

    System.Random rnd;
    Quaternion R = Quaternion.identity;
    Vector3 pusat;
    float W, D, pintuU;
    int sisiPintu;
    Transform isi;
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
        CariPintu();
        pusat = transform.position;
        pusat.y = LantaiY(pusat);

        // zona masuk: jangan diisi perabot
        terpakai.Add(new Vector4(pintuU - 1.5f, -D / 2f - 0.3f, pintuU + 1.5f, -D / 2f + 1.3f));

        if (tipe == TipeRuangKecil.Toilet) BangunToilet(); else BangunGudang();
        BuatTitik();
        Debug.Log("[RuangKecil] " + name + " (" + tipe + "), sisi pintu " + sisiPintu + ", " + terpakai.Count + " benda");
    }


    // ---------- Titik acak ----------
    void BuatTitik()
    {
        int k = jumlahKunci, i = jumlahItem, s = jumlahSembunyi;
        if (jumlahOtomatis)
        {
            if (tipe == TipeRuangKecil.Gudang) { k = 2; i = 3; s = 1; }
            else { k = 1; i = 2; s = 0; }
        }

        var varian = new GameObject("Varian").transform;
        varian.SetParent(transform, false);
        BuatTitikJenis(varian, JenisTitik.Kunci, k);
        BuatTitikJenis(varian, JenisTitik.Item, i);
        BuatTitikJenis(varian, JenisTitik.Sembunyi, s);
    }

    void BuatTitikJenis(Transform induk, JenisTitik jenis, int jumlah)
    {
        for (int n = 0; n < jumlah; n++)
            for (int t = 0; t < 30; t++)
            {
                float u = A(-W / 2f + 0.4f, W / 2f - 0.4f);
                float v = A(-D / 2f + 0.4f, D / 2f - 0.4f);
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
    // ---------- Pintu dan bingkai ----------
    // Bingkai: sumbu v menjauh dari dinding pintu. u = kanan. Pintu di v = -D/2.
    void CariPintu()
    {
        float terbaik = 999f;
        int s = -1; float lx0 = 0, lz0 = 0;
        float hx = lebar / 2f, hz = panjang / 2f;
        foreach (var p in FindObjectsByType<Pintu>(FindObjectsSortMode.None))
        {
            Vector3 w = p.transform.position;
            if (Mathf.Abs(w.y - transform.position.y) > 2.5f * skala) continue;
            Vector3 l = transform.InverseTransformPoint(w) / skala;
            if (Mathf.Abs(l.x) > hx + 0.3f || Mathf.Abs(l.z) > hz + 0.3f) continue;
            float dx = hx - Mathf.Abs(l.x), dz = hz - Mathf.Abs(l.z);
            float d; int si;
            if (Mathf.Abs(dx) < Mathf.Abs(dz)) { d = Mathf.Abs(dx); si = l.x > 0 ? 3 : 2; }
            else { d = Mathf.Abs(dz); si = l.z > 0 ? 1 : 0; }
            if (d > 0.7f || d >= terbaik) continue;
            terbaik = d; s = si; lx0 = l.x; lz0 = l.z;
        }
        if (s < 0)
        {
            Debug.LogWarning("[RuangKecil] " + name + ": pintu tidak ketemu. Dipakai sisi -Z.");
            s = 0; lx0 = 0; lz0 = 0;
        }
        sisiPintu = s;
        switch (s)
        {
            case 0: R = Quaternion.identity; W = lebar; D = panjang; pintuU = lx0; break;
            case 1: R = Quaternion.Euler(0, 180, 0); W = lebar; D = panjang; pintuU = -lx0; break;
            case 2: R = Quaternion.LookRotation(Vector3.right); W = panjang; D = lebar; pintuU = -lz0; break;
            default: R = Quaternion.LookRotation(Vector3.left); W = panjang; D = lebar; pintuU = lz0; break;
        }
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

    static void Box(GameObject g, Vector3 c, Vector3 s)
    {
        var bc = g.AddComponent<BoxCollider>();
        bc.center = c; bc.size = s;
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
        var go = Instantiate(pf, Dunia(o.x, o.y), q, isi);
        go.name = pf.name;
        go.transform.localScale = Vector3.one * skala;
        return go;
    }

    // dinding: 0 belakang (v=+D/2), 1 kiri (u=-W/2), 2 kanan (u=+W/2), 3 depan (v=-D/2)
    // a = posisi sepanjang dinding (belakang/depan: u, samping: v)
    GameObject CobaDinding(GameObject pf, int dinding, float a, float yaw, bool coll)
    {
        if (pf == null) return null;
        Vector2 f, p;
        switch (dinding)
        {
            case 0: f = new Vector2(0, -1); p = new Vector2(a, D / 2f); break;
            case 1: f = new Vector2(1, 0); p = new Vector2(-W / 2f, a); break;
            case 2: f = new Vector2(-1, 0); p = new Vector2(W / 2f, a); break;
            default: f = new Vector2(0, 1); p = new Vector2(a, -D / 2f); break;
        }
        var b = Batas(pf);
        var r = new Vector2(f.y, -f.x);
        Vector2 o = p + f * (-b.min.z + 0.02f) - r * b.center.x;
        bool tinggi = b.min.y > 0.9f;   // benda dinding atas: tanpa cek dan tanpa collider
        if (!tinggi)
        {
            var k = Kotak(b, o, f);
            if (!Kosong(k, 0.04f)) return null;
            terpakai.Add(k);
        }
        var go = Pasang(pf, o, f, yaw);
        if (coll && !tinggi) Box(go, b.center, b.size);
        return go;
    }

    GameObject CobaPusat(GameObject pf, float uc, float vc, Vector2 f, float yaw, float gap)
    {
        if (pf == null) return null;
        var b = Batas(pf);
        var r = new Vector2(f.y, -f.x);
        Vector2 o = new Vector2(uc, vc) - r * b.center.x - f * b.center.z;
        var k = Kotak(b, o, f);
        if (!Kosong(k, gap)) return null;
        terpakai.Add(k);
        var go = Pasang(pf, o, f, yaw);
        Box(go, b.center, b.size);
        return go;
    }

    // ---------- Toilet ----------
    void BangunToilet()
    {
        if (sekatBilik == null) { Debug.LogWarning("[RuangKecil] sekatBilik kosong."); return; }
        var sb = Batas(sekatBilik);
        float bs = sb.size.x;
        int n = Mathf.Clamp(Mathf.FloorToInt((W - 1.0f) / bs), 1, 4);
        int sisi = I(2) == 0 ? -1 : 1;   // bilik rapat ke kiri (-1) atau kanan (+1)
        float u0 = sisi < 0 ? -W / 2f + bs / 2f + 0.02f : W / 2f - bs / 2f - 0.02f;

        for (int i = 0; i < n; i++)
        {
            var st = CobaDinding(sekatBilik, 0, u0 - sisi * i * bs, 0, false);
            if (st == null) continue;
            // dinding bilik (tipis)
            float t = 0.05f;
            Box(st, new Vector3(sb.center.x, sb.center.y, sb.min.z + t / 2f), new Vector3(sb.size.x, sb.size.y, t));
            Box(st, new Vector3(sb.min.x + t / 2f, sb.center.y, sb.center.z), new Vector3(t, sb.size.y, sb.size.z));
            Box(st, new Vector3(sb.max.x - t / 2f, sb.center.y, sb.center.z), new Vector3(t, sb.size.y, sb.size.z));

            var kf = (klosetJongkok == null || P(0.65f)) ? klosetDuduk : klosetJongkok;
            if (kf != null)
            {
                var kb = Batas(kf);
                var k = Instantiate(kf, st.transform);
                k.name = kf.name;
                k.transform.localPosition = new Vector3(-kb.center.x, 0, sb.min.z + 0.04f - kb.min.z);
                k.transform.localRotation = Quaternion.identity;
                k.transform.localScale = Vector3.one;
                Box(k, kb.center, kb.size);
            }
            if (pintuBilik != null)
            {
                var pb = Batas(pintuBilik);
                float hs = P(0.5f) ? 1f : -1f;
                float ang = P(0.4f) ? 0f : A(50f, 95f);
                var pv = new GameObject("EngselBilik").transform;
                pv.SetParent(st.transform, false);
                pv.localPosition = new Vector3(hs * pb.max.x, 0, 0);
                pv.localRotation = Quaternion.Euler(0, hs * ang, 0);
                var pd = Instantiate(pintuBilik, pv);
                pd.name = pintuBilik.name;
                pd.transform.localPosition = new Vector3(-hs * pb.max.x, 0, 0);
                pd.transform.localRotation = Quaternion.identity;
                pd.transform.localScale = Vector3.one;
                Box(pd, pb.center, pb.size);
            }
        }

        // area cuci tangan di dinding samping yang bebas
        int dB = sisi < 0 ? 2 : 1;
        int jml = 1 + I(2);
        float a0 = -D / 2f + 1.75f + A(0f, 0.25f);
        float aAkhir = a0;
        for (int i = 0; i < jml; i++)
        {
            float a = a0 + i * 0.95f;
            if (CobaDinding(wastafel, dB, a, 0, true) == null) break;
            CobaDinding(cermin, dB, a, 0, false);
            CobaDinding(dispenserSabun, dB, a + 0.45f, 0, false);
            aAkhir = a;
        }
        CobaDinding(dispenserTisu, dB, aAkhir + 0.85f, 0, false);

        // benda sudut
        var lain = new List<GameObject>();
        if (P(0.5f)) lain.Add(bakAir);
        if (P(0.6f)) lain.Add(emberPel);
        lain.Add(tempatSampah);
        foreach (var it in lain)
        {
            if (it == null) continue;
            for (int k = 0; k < 12; k++)
            {
                int d = P(0.7f) ? 0 : (P(0.5f) ? dB : 3);
                float len = (d == 0 || d == 3) ? W : D;
                if (CobaDinding(it, d, A(-len / 2f + 0.3f, len / 2f - 0.3f), 0, true) != null) break;
            }
        }
    }

    // ---------- Gudang ----------
    void BangunGudang()
    {
        float[] peluang = { 1f, 0.8f, 0.8f, 0.5f };
        if (rak != null)
        {
            float w = Batas(rak).size.x;
            for (int d = 0; d < 4; d++)
            {
                if (!P(peluang[d])) continue;
                float len = (d == 0 || d == 3) ? W : D;
                float a = -len / 2f + w / 2f + 0.05f;
                while (a + w / 2f <= len / 2f)
                {
                    if (P(0.85f)) CobaDinding(rak, d, a, 0, true);
                    a += w + A(0.02f, 0.3f);
                }
            }
        }

        if (lemariSembunyi != null)
        {
            for (int k = 0; k < 15; k++)
            {
                int d = I(3);
                float len = d == 0 ? W : D;
                var go = CobaDinding(lemariSembunyi, d, A(-len / 2f + 0.5f, len / 2f - 0.5f), putarLemari, true);
                if (go != null)
                {
                    if (go.GetComponent<RataLantai>() == null) go.AddComponent<RataLantai>();
                    break;
                }
            }
        }

        SebarPusat(kardus, 2 + I(3));
        SebarPusat(proyektor, P(0.6f) ? 1 : 0);
        SebarDinding(drum, 1 + I(3));
        SebarDinding(tabungGas, 1 + I(3));
        SebarDinding(tangga, P(0.6f) ? 1 : 0);
        SebarDinding(sapuPel, P(0.6f) ? 1 : 0);
    }

    void SebarPusat(GameObject pf, int jumlah)
    {
        if (pf == null) return;
        Vector2[] arah = { new Vector2(0, 1), new Vector2(0, -1), new Vector2(1, 0), new Vector2(-1, 0) };
        for (int n = 0; n < jumlah; n++)
            for (int t = 0; t < 20; t++)
            {
                float u = A(-W / 2f + 0.7f, W / 2f - 0.7f), v = A(-D / 2f + 0.7f, D / 2f - 0.7f);
                if (CobaPusat(pf, u, v, arah[I(4)], A(-8f, 8f), 0.4f) != null) break;
            }
    }

    void SebarDinding(GameObject pf, int jumlah)
    {
        if (pf == null) return;
        for (int n = 0; n < jumlah; n++)
            for (int t = 0; t < 20; t++)
            {
                int d = I(4);
                float len = (d == 0 || d == 3) ? W : D;
                if (CobaDinding(pf, d, A(-len / 2f + 0.4f, len / 2f - 0.4f), A(-6f, 6f), true) != null) break;
            }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = tipe == TipeRuangKecil.Toilet ? Color.cyan : Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0, 0.1f, 0), new Vector3(lebar * skala, 0.2f, panjang * skala));
    }
}