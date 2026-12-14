using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Membuat pasangan trapdoor acak tiap sesi, hanya untuk prodi Arsitek.
// Trapdoor baru terlihat dan bisa dipakai setelah blueprint diambil.
public class TrapdoorPengatur : MonoBehaviour
{
    public static bool Terbuka { get; private set; }

    struct Pasang { public string nama; public Vector3 a, b; public Quaternion ra, rb; }

    [Header("Umum")]
    [SerializeField] int jumlahPasangan = 2;
    [SerializeField] string idProdi = "arsitek";
    [SerializeField] GameObject prefabTrapdoor;      // opsional. Kosong = kotak sederhana
    [SerializeField] Vector3 ukuran = new Vector3(3f, 0.15f, 3f);
    [SerializeField] Color warna = new Color(0.25f, 0.16f, 0.08f);

    [Header("Titik acak otomatis")]
    [SerializeField] bool otomatis = true;
    [SerializeField] float jarakCekNavMesh = 2f;
    [SerializeField] float jarakBebasItem = 2f;
    [SerializeField] float bedaLantaiMin = 8f;           // beda tinggi minimum untuk "lantai lain"
    [SerializeField] float jarakAntarLantaiMaks = 30f;   // jarak datar maksimum antar lantai
    [SerializeField] float bedaSamaLantaiMaks = 3f;      // beda tinggi maksimum untuk "lantai yang sama"
    [SerializeField] float jarakSebelahMin = 12f;        // jarak datar ruang sebelah
    [SerializeField] float jarakSebelahMaks = 45f;
    [SerializeField] float jarakMinAntarTrapdoor = 10f;

    [Header("Cadangan: penanda manual (anak bernama X_A dan X_B)")]
    [SerializeField] Transform indukTitik;

    readonly List<Trapdoor> semua = new List<Trapdoor>();
    bool terlangganan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Terbuka = false; }

    void Awake() { Terbuka = false; }

    void Start()
    {
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || prodi.id != idProdi) return;

        Physics.SyncTransforms();

        var daftar = otomatis ? PasanganOtomatis() : new List<Pasang>();
        if (daftar.Count == 0) daftar = PasanganPenanda();
        if (daftar.Count == 0)
        {
            Debug.LogWarning("TrapdoorPengatur: tidak ada pasangan yang bisa dibuat");
            return;
        }

        foreach (var p in daftar)
        {
            Trapdoor ta = Buat(p.a, p.ra, p.nama + "_A");
            Trapdoor tb = Buat(p.b, p.rb, p.nama + "_B");
            ta.pasangan = tb;
            tb.pasangan = ta;
            Debug.Log("[Trapdoor] " + p.nama + ": " + p.a.ToString("F1") + " <-> " + p.b.ToString("F1"));
        }

        AbilityEvents.OnPickupKhusus += SaatPickup;
        terlangganan = true;
    }

    void OnDestroy()
    {
        if (terlangganan) AbilityEvents.OnPickupKhusus -= SaatPickup;
        Terbuka = false;
    }

    void SaatPickup(JenisKhusus jenis)
    {
        if (jenis != JenisKhusus.Blueprint || Terbuka) return;
        Terbuka = true;
        foreach (var t in semua) if (t != null) t.Tampilkan(true);
        HudData.Notif("Blueprint menunjukkan jalan rahasia. Cari trapdoor di lantai.");
    }

    // ---------- Mode otomatis ----------
    List<Pasang> PasanganOtomatis()
    {
        var hasil = new List<Pasang>();
        var titik = new List<Vector3>();

        foreach (var t in FindObjectsByType<TitikAcak>(FindObjectsSortMode.None))
        {
            if (t.jenis != JenisTitik.Item) continue;
            if (!NavMesh.SamplePosition(t.transform.position, out NavMeshHit h, jarakCekNavMesh, NavMesh.AllAreas)) continue;
            if (ItemDekat(h.position)) continue;
            titik.Add(h.position);
        }
        if (titik.Count < 2) return hasil;

        var lantai = new List<Vector2Int>();
        var sebelah = new List<Vector2Int>();
        for (int i = 0; i < titik.Count; i++)
            for (int j = i + 1; j < titik.Count; j++)
            {
                float dy = Mathf.Abs(titik[i].y - titik[j].y);
                float h = Vector2.Distance(new Vector2(titik[i].x, titik[i].z), new Vector2(titik[j].x, titik[j].z));
                if (dy >= bedaLantaiMin)
                {
                    if (h <= jarakAntarLantaiMaks) lantai.Add(new Vector2Int(i, j));
                }
                else if (dy <= bedaSamaLantaiMaks && h >= jarakSebelahMin && h <= jarakSebelahMaks)
                    sebelah.Add(new Vector2Int(i, j));
            }

        Kocok(lantai);
        Kocok(sebelah);

        var dipakai = new List<Vector3>();
        int il = 0, isb = 0;
        bool giliranLantai = Random.value < 0.5f;

        while (hasil.Count < jumlahPasangan && (il < lantai.Count || isb < sebelah.Count))
        {
            Vector2Int pr;
            if ((giliranLantai && il < lantai.Count) || isb >= sebelah.Count) pr = lantai[il++];
            else pr = sebelah[isb++];
            giliranLantai = !giliranLantai;

            Vector3 a = titik[pr.x], b = titik[pr.y];
            if (Dekat(a, dipakai) || Dekat(b, dipakai)) continue;

            dipakai.Add(a);
            dipakai.Add(b);
            hasil.Add(new Pasang
            {
                nama = "Acak" + hasil.Count,
                a = a,
                b = b,
                ra = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                rb = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)
            });
        }

        Debug.Log("[Trapdoor] titik=" + titik.Count + " kandidatLantai=" + lantai.Count
                  + " kandidatSebelah=" + sebelah.Count + " dibuat=" + hasil.Count);
        return hasil;
    }

    bool Dekat(Vector3 p, List<Vector3> daftar)
    {
        foreach (var d in daftar)
            if (Vector3.Distance(p, d) < jarakMinAntarTrapdoor) return true;
        return false;
    }

    bool ItemDekat(Vector3 pos)
    {
        foreach (var c in Physics.OverlapSphere(pos, jarakBebasItem))
            if (c.GetComponentInParent<Pickup>() != null) return true;
        return false;
    }

    // ---------- Mode cadangan: penanda manual ----------
    List<Pasang> PasanganPenanda()
    {
        var hasil = new List<Pasang>();
        if (indukTitik == null)
        {
            var g = GameObject.Find("TitikTrapdoor");
            if (g != null) indukTitik = g.transform;
        }
        if (indukTitik == null) return hasil;

        var a = new Dictionary<string, Transform>();
        var b = new Dictionary<string, Transform>();
        foreach (Transform t in indukTitik)
        {
            string n = t.name;
            if (n.EndsWith("_A")) a[n.Substring(0, n.Length - 2)] = t;
            else if (n.EndsWith("_B")) b[n.Substring(0, n.Length - 2)] = t;
        }

        var nama = new List<string>();
        foreach (var k in a.Keys)
        {
            if (!b.ContainsKey(k)) continue;
            if (!NavMesh.SamplePosition(a[k].position, out NavMeshHit h1, jarakCekNavMesh, NavMesh.AllAreas)) continue;
            if (!NavMesh.SamplePosition(b[k].position, out NavMeshHit h2, jarakCekNavMesh, NavMesh.AllAreas)) continue;
            nama.Add(k);
        }
        Kocok(nama);

        for (int i = 0; i < nama.Count && hasil.Count < jumlahPasangan; i++)
        {
            string k = nama[i];
            hasil.Add(new Pasang { nama = k, a = a[k].position, b = b[k].position, ra = a[k].rotation, rb = b[k].rotation });
        }
        return hasil;
    }

    static void Kocok<T>(List<T> l)
    {
        for (int i = l.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = l[i]; l[i] = l[j]; l[j] = tmp;
        }
    }

    Trapdoor Buat(Vector3 posisi, Quaternion rotasi, string nama)
    {
        GameObject go;
        if (prefabTrapdoor != null)
        {
            go = Instantiate(prefabTrapdoor, posisi, rotasi);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetPositionAndRotation(posisi + Vector3.up * (ukuran.y * 0.5f), rotasi);
            go.transform.localScale = ukuran;
            var r = go.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", warna);
            r.SetPropertyBlock(mpb);
        }

        go.name = "Trapdoor_" + nama;
        var td = go.GetComponent<Trapdoor>();
        if (td == null) td = go.AddComponent<Trapdoor>();
        td.posisiLantai = posisi;
        semua.Add(td);
        return td;
    }
}