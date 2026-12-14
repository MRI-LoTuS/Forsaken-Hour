using System.Collections.Generic;
using UnityEngine;

public class UkuranRuang : MonoBehaviour
{
    public float lebar = 10f;
    public float panjang = 10f;
}

// Mengisi tiap ruang dengan perabot acak saat Play. Jalan sebelum GedungAcak.
[DefaultExecutionOrder(-300)]
public class PerabotAcak : MonoBehaviour
{
    [Header("Perabot")]
    public GameObject papan, mejaDosen, kursiDosen, kursiAuditorium, mejaKomputer,
                      kursiKomputer, mejaKerja, kursiMahasiswa, loker, rak;

    [Header("Ukuran")]
    public float skala = 1.3f;       // naikkan agar perabot lebih besar
    public float margin = 1.5f;      // jarak dari dinding (jalur ke pintu)
    public float lorong = 1.6f;      // lorong tengah

    [Header("Acak")]
    public int seed = 0;             // 0 = beda tiap run
    public bool izinkanLab = false;   // true hanya untuk Labter
    [Range(0f, 0.8f)] public float peluangKursiKosong = 0.2f;

    [Header("Putaran koreksi (derajat)")]
    public float putarKursi, putarMeja, putarPapan, putarLoker;

    readonly Dictionary<GameObject, Bounds> cache = new Dictionary<GameObject, Bounds>();
    System.Random r;
    bool balik;

    void Awake()
    {
        int dasar = seed != 0 ? seed : System.Environment.TickCount;
        var ruang = GetComponentsInChildren<UkuranRuang>(true);
        for (int i = 0; i < ruang.Length; i++)
        {
            r = new System.Random(unchecked(dasar * 31 + i * 7919));
            Isi(ruang[i]);
        }
        Debug.Log("[Perabot] " + ruang.Length + " ruang diisi, seed=" + dasar);
    }

    void Isi(UkuranRuang u)
    {
        Transform v = u.transform.childCount > 0 ? u.transform.GetChild(0) : null;
        if (v == null)
        {
            var g = new GameObject("Varian");
            g.transform.SetParent(u.transform, false);
            v = g.transform;
        }
        for (int i = v.childCount - 1; i >= 0; i--)
        {
            var c = v.GetChild(i);
            c.SetParent(null);
            Destroy(c.gameObject);
        }

        balik = r.Next(2) == 0;                 // papan tulis di ujung mana
        var terisi = new List<Vector2>();
        double pilih = r.NextDouble();
        if (izinkanLab)
        {
            if (pilih < 0.35) Kuliah(v, u.lebar, u.panjang, terisi);
            else if (pilih < 0.60) Lab(v, u.lebar, u.panjang, terisi);
            else if (pilih < 0.85) Berantakan(v, u.lebar, u.panjang, terisi);
            else Gudang(v, u.lebar, u.panjang, terisi);
        }
        else
        {
            // Gedung kelas: tanpa komputer
            if (pilih < 0.50) Kuliah(v, u.lebar, u.panjang, terisi);
            else if (pilih < 0.80) Berantakan(v, u.lebar, u.panjang, terisi);
            else Gudang(v, u.lebar, u.panjang, terisi);
        }

        TitikSemua(v, u.lebar, u.panjang, terisi);
    }

    // ---------- Gaya ruang ----------

    void Depan(Transform v, float d, List<Vector2> terisi, out float zMeja)
    {
        float zD = d / 2f;
        Taruh(papan, v, 0f, zD - Ukuran(papan).z / 2f - 0.05f, 180f + putarPapan, 0.9f * skala);
        zMeja = zD - 0.5f - 1.4f * skala;
        Taruh(mejaDosen, v, 0f, zMeja, 180f + putarMeja, 0f);
        Taruh(kursiDosen, v, 0f, zMeja + 0.9f * skala, 180f + putarKursi, 0f);
        terisi.Add(new Vector2(0f, zMeja));
    }

    void Kuliah(Transform v, float w, float d, List<Vector2> terisi)
    {
        float zMeja; Depan(v, d, terisi, out zMeja);
        float lebarBlok = (w - 2f * margin - lorong) / 2f;
        float pitchX = Ukuran(kursiAuditorium).x + 0.4f * skala;
        int perBlok = Mathf.Max(1, Mathf.FloorToInt(lebarBlok / pitchX));
        float pitchZ = Ukuran(kursiAuditorium).z + 0.9f * skala;
        int langkahLorong = 4 + r.Next(3);
        float zMin = -d / 2f + margin;

        int baris = 0;
        for (float z = zMeja - 1.6f * skala; z >= zMin; z -= pitchZ, baris++)
        {
            if (baris % langkahLorong == langkahLorong - 1) continue;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < perBlok; i++)
                {
                    if (r.NextDouble() < peluangKursiKosong) continue;
                    float x = s * (lorong / 2f + (i + 0.5f) * pitchX);
                    Taruh(kursiAuditorium, v, x + Jit(0.04f), z + Jit(0.05f), putarKursi + Jit(6f), 0f);
                    terisi.Add(new Vector2(x, z));
                }
        }
    }

    void Lab(Transform v, float w, float d, List<Vector2> terisi)
    {
        float zMeja; Depan(v, d, terisi, out zMeja);
        float lebarBlok = (w - 2f * margin - lorong) / 2f;
        float lebarMeja = Ukuran(mejaKomputer).x + 0.2f * skala;
        int perBlok = Mathf.Max(1, Mathf.FloorToInt(lebarBlok / lebarMeja));
        float zMejaK = Ukuran(mejaKomputer).z, zKursi = Ukuran(kursiKomputer).z;
        float pitchZ = zMejaK + zKursi + 0.5f * skala;
        float geserKursi = zMejaK / 2f + zKursi / 2f + 0.05f;
        int langkahLorong = 3 + r.Next(2);
        float zMin = -d / 2f + margin;

        int baris = 0;
        for (float z = zMeja - 2f * skala; z >= zMin; z -= pitchZ, baris++)
        {
            if (baris % langkahLorong == langkahLorong - 1) continue;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < perBlok; i++)
                {
                    if (r.NextDouble() < peluangKursiKosong * 0.5f) continue;
                    float x = s * (lorong / 2f + (i + 0.5f) * lebarMeja);
                    Taruh(mejaKomputer, v, x, z, putarMeja, 0f);
                    float dx = Ukuran(mejaKomputer).x * 0.25f;
                    if (r.NextDouble() > 0.15) Taruh(kursiKomputer, v, x - dx, z - geserKursi, putarKursi + Jit(20f), 0f);
                    if (r.NextDouble() > 0.15) Taruh(kursiKomputer, v, x + dx, z - geserKursi, putarKursi + Jit(20f), 0f);
                    terisi.Add(new Vector2(x, z - geserKursi * 0.5f));
                }
        }
    }

    void Berantakan(Transform v, float w, float d, List<Vector2> terisi)
    {
        Taruh(papan, v, 0f, d / 2f - Ukuran(papan).z / 2f - 0.05f, 180f + putarPapan, 0.9f * skala);
        for (int i = 0; i < 2 + r.Next(3); i++) PasangDinding(v, w, d, terisi, loker);
        for (int i = 0; i < 1 + r.Next(3); i++) PasangDinding(v, w, d, terisi, rak);

        int meja = 5 + r.Next(5);
        for (int i = 0; i < meja; i++)
        {
            Vector2 pos;
            if (!CariBebas(w, d, terisi, 1.1f * skala + Ukuran(mejaKerja).x / 2f, margin + 0.5f, out pos)) break;
            Taruh(mejaKerja, v, pos.x, pos.y, r.Next(24) * 15f + putarMeja, 0f);
            terisi.Add(pos);
        }
        int kursi = 8 + r.Next(7);
        for (int i = 0; i < kursi; i++)
        {
            Vector2 pos;
            if (!CariBebas(w, d, terisi, 0.9f * skala, margin, out pos)) break;
            Taruh(kursiMahasiswa, v, pos.x, pos.y, r.Next(24) * 15f + putarKursi, 0f);
            terisi.Add(pos);
        }
    }

    void Gudang(Transform v, float w, float d, List<Vector2> terisi)
    {
        for (int sisi = -1; sisi <= 1; sisi += 2)
        {
            float z = -d / 2f + margin;
            while (true)
            {
                var pre = r.Next(2) == 0 ? rak : loker;
                if (pre == null) break;
                var uk = Ukuran(pre);
                if (z + uk.x > d / 2f - margin) break;
                if (r.NextDouble() > 0.2)
                {
                    float x = sisi * (w / 2f - uk.z / 2f - 0.1f);
                    Taruh(pre, v, x, z + uk.x / 2f, (sisi < 0 ? 90f : -90f) + putarLoker, 0f);
                    terisi.Add(new Vector2(x, z + uk.x / 2f));
                }
                z += uk.x + 0.1f;
            }
        }
        int meja = 2 + r.Next(3);
        for (int i = 0; i < meja; i++)
        {
            Vector2 pos;
            if (!CariBebas(w, d, terisi, 1.6f * skala, margin + 1.2f, out pos)) break;
            Taruh(mejaKerja, v, pos.x, pos.y, r.Next(4) * 90f + putarMeja, 0f);
            terisi.Add(pos);
        }
        int kursi = 3 + r.Next(4);
        for (int i = 0; i < kursi; i++)
        {
            Vector2 pos;
            if (!CariBebas(w, d, terisi, 0.9f * skala, margin + 0.5f, out pos)) break;
            Taruh(kursiMahasiswa, v, pos.x, pos.y, r.Next(24) * 15f + putarKursi, 0f);
            terisi.Add(pos);
        }
    }

    void PasangDinding(Transform v, float w, float d, List<Vector2> terisi, GameObject pre)
    {
        if (pre == null) return;
        var uk = Ukuran(pre);
        int sisi = r.Next(2) == 0 ? -1 : 1;
        for (int coba = 0; coba < 20; coba++)
        {
            float z = (float)(r.NextDouble() * (d - 2f * margin - uk.x) - (d - 2f * margin - uk.x) / 2f);
            float x = sisi * (w / 2f - uk.z / 2f - 0.1f);
            var c = new Vector2(x, z);
            bool ok = true;
            foreach (var t in terisi) if ((t - c).sqrMagnitude < (uk.x + 0.2f) * (uk.x + 0.2f)) { ok = false; break; }
            if (!ok) continue;
            Taruh(pre, v, x, z, (sisi < 0 ? 90f : -90f) + putarLoker, 0f);
            terisi.Add(c);
            return;
        }
    }

    // ---------- Titik acak ----------

    void TitikSemua(Transform v, float w, float d, List<Vector2> terisi)
    {
        var t = new List<Vector2>(terisi);
        for (int i = 0; i < 2; i++) TitikBebas(v, JenisTitik.Kunci, w, d, t);
        for (int i = 0; i < 3; i++) TitikBebas(v, JenisTitik.Item, w, d, t);

        for (int coba = 0; coba < 30; coba++)
        {
            float x = (r.Next(2) == 0 ? -1f : 1f) * (w / 2f - 0.9f);
            float z = (float)(r.NextDouble() * (d - 4f) - (d - 4f) / 2f);
            var c = new Vector2(x, z);
            bool ok = true;
            foreach (var p in t) if ((p - c).sqrMagnitude < 1.4f * 1.4f) { ok = false; break; }
            if (!ok) continue;
            Titik(v, JenisTitik.Sembunyi, x, z, 0f);
            return;
        }
    }

    void TitikBebas(Transform v, JenisTitik jenis, float w, float d, List<Vector2> terisi)
    {
        Vector2 pos;
        if (!CariBebas(w, d, terisi, 1.1f, 1.0f, out pos)) return;
        terisi.Add(pos);
        Titik(v, jenis, pos.x, pos.y, 0.15f);
    }

    void Titik(Transform v, JenisTitik jenis, float x, float z, float y)
    {
        if (balik) { x = -x; z = -z; }
        var go = new GameObject(jenis + "_" + v.childCount);
        go.transform.SetParent(v, false);
        var xz = v.position + new Vector3(x, 0f, z);
        go.transform.position = new Vector3(xz.x, LantaiY(xz, v) + y, xz.z);
        go.AddComponent<TitikAcak>().jenis = jenis;
    }

    bool CariBebas(float w, float d, List<Vector2> terisi, float jarak, float mg, out Vector2 hasil)
    {
        float xMin = -w / 2f + mg, xMax = w / 2f - mg, zMin = -d / 2f + mg, zMax = d / 2f - mg;
        for (int i = 0; i < 200; i++)
        {
            var c = new Vector2(xMin + (float)r.NextDouble() * (xMax - xMin), zMin + (float)r.NextDouble() * (zMax - zMin));
            bool ok = true;
            foreach (var t in terisi)
                if ((t - c).sqrMagnitude < jarak * jarak) { ok = false; break; }
            if (ok) { hasil = c; return true; }
        }
        hasil = Vector2.zero;
        return false;
    }

    // ---------- Pembantu ----------

    float Jit(float a) { return (float)(r.NextDouble() * 2.0 - 1.0) * a; }

    // Batas prefab pada skala 1, pivot di titik nol.
    Bounds Batas(GameObject p)
    {
        Bounds b;
        if (cache.TryGetValue(p, out b)) return b;
        var tmp = Instantiate(p, Vector3.zero, Quaternion.identity);
        var rs = tmp.GetComponentsInChildren<Renderer>();
        b = rs.Length > 0 ? rs[0].bounds : new Bounds(Vector3.zero, Vector3.one * 0.5f);
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        DestroyImmediate(tmp);
        cache[p] = b;
        return b;
    }

    Vector3 Ukuran(GameObject p)
    {
        return p == null ? Vector3.one : Batas(p).size * skala;
    }

    // Pusat perabot di (x, z), dasarnya di lantai + naik.
    void Taruh(GameObject p, Transform v, float x, float z, float yaw, float naik)
    {
        if (p == null) return;
        if (balik) { x = -x; z = -z; yaw += 180f; }

        var b = Batas(p);
        var ps = p.transform.localScale;
        var go = Instantiate(p, v);
        go.transform.localScale = ps * skala;

        var rot = Quaternion.Euler(0f, yaw, 0f);
        var pos = v.position + new Vector3(x, 0f, z) - rot * new Vector3(b.center.x, 0f, b.center.z) * skala;
        float yLantai = LantaiY(v.position + new Vector3(x, 0f, z), v);
        pos.y = yLantai + naik - b.min.y * skala;
        go.transform.SetPositionAndRotation(pos, rot);

        var bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(b.center.x / ps.x, b.center.y / ps.y, b.center.z / ps.z);
        bc.size = new Vector3(b.size.x / ps.x, b.size.y / ps.y, b.size.z / ps.z);
    }

    // Tinggi lantai sebenarnya di titik (x, z). Mengabaikan perabot sendiri.
    float LantaiY(Vector3 xz, Transform v)
    {
        var asal = new Vector3(xz.x, v.position.y + 0.3f, xz.z);
        var hits = Physics.RaycastAll(asal, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
        float jarakTerdekat = float.MaxValue;
        float y = v.position.y;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider.transform.IsChildOf(transform)) continue;   // abaikan perabot
            if (hits[i].distance < jarakTerdekat)
            {
                jarakTerdekat = hits[i].distance;
                y = hits[i].point.y;
            }
        }
        return y;
    }
}