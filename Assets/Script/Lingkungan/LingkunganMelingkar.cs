using System.Collections.Generic;
using UnityEngine;

// Cincin gundukan di sekeliling gedung + pohon 2D (billboard).
// Dibuat saat scene mulai. Letakkan di ROOT scene, bukan di bawah model gedung.
public class LingkunganMelingkar : MonoBehaviour
{
    [Header("Bentuk")]
    public Transform pusat;               // kosong = pakai posisi objek ini
    public float radiusDalam = 170f;      // jarak dari pusat ke kaki gundukan
    public float lebar = 80f;             // lebar lereng ke arah luar
    public float tinggi = 45f;            // tinggi puncak gundukan
    public float variasi = 0.3f;          // 0 = rata, 1 = sangat tidak rata
    public int segmen = 96;
    public int seed = 7;

    [Header("Tanah")]
    public bool buatTanah = true;         // alas rata dari pusat sampai kaki gundukan
    public float turunTanah = 0.1f;       // tanah sedikit di bawah lantai gedung
    public bool denganCollider = true;    // pemain tidak bisa memanjat keluar

    [Header("Bahan")]
    public Material bahanGundukan;        // URP Lit, warna gelap
    public Material bahanPohon;           // URP, Alpha Clipping ON, Render Face Both
    public Texture2D[] gambarPohon;       // siluet pohon (PNG transparan)

    [Header("Pohon")]
    public int jumlahPohon = 250;
    public Vector2 tinggiPohon = new Vector2(10f, 22f);

    [Header("Kabut (opsional)")]
    public bool aturKabut = true;
    public Color warnaKabut = new Color(0.05f, 0.07f, 0.12f);
    public float kepadatanKabut = 0.006f;
    [Header("Malam")]
    public bool aturLangit = true;
    public Material langit;                    // Langit_Malam
    public bool aturAmbien = false;            // nyalakan hanya kalau interior tidak diatur sendiri
    public Color warnaAmbien = new Color(0.03f, 0.04f, 0.07f);
    [Range(0f, 1f)] public float pantulan = 0.1f;

    readonly List<Transform> pohon = new List<Transform>();
    Transform kamera;

    Vector3 Pusat { get { return pusat != null ? pusat.position : transform.position; } }

    void Start()
    {
        BangunGundukan();
        BangunPohon();
        TerapkanSuasana();
    }

    void TerapkanSuasana()
    {
        if (aturLangit)
        {
            if (langit != null) RenderSettings.skybox = langit;
            RenderSettings.reflectionIntensity = pantulan;
        }

        if (aturAmbien)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = warnaAmbien;
        }

        if (aturKabut)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = warnaKabut;
            RenderSettings.fogDensity = kepadatanKabut;
        }
    }

    // ---------- Bentuk tanah ----------

    float TinggiDi(float sudut, float r)
    {
        float t = Mathf.Clamp01((r - radiusDalam) / lebar);
        float lereng = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.5f));

        float nx = Mathf.Cos(sudut) * 1.7f + seed * 13.1f;
        float nz = Mathf.Sin(sudut) * 1.7f + seed * 7.3f;
        float derau = Mathf.PerlinNoise(nx, nz);               // 0..1
        float pengali = 1f - variasi + variasi * 2f * derau;   // sekitar 1

        return lereng * tinggi * pengali;
    }

    void BangunGundukan()
    {
        // Jari-jari yang disampel: alas rata, lalu lereng
        var radius = new List<float>();
        if (buatTanah) { radius.Add(0f); radius.Add(radiusDalam * 0.5f); }
        const int langkah = 10;
        for (int k = 0; k <= langkah; k++)
            radius.Add(Mathf.Lerp(radiusDalam, radiusDalam + lebar, k / (float)langkah));

        int R = radius.Count;
        int S = Mathf.Max(8, segmen);
        var v = new Vector3[(S + 1) * R];
        var uv = new Vector2[v.Length];

        for (int s = 0; s <= S; s++)
        {
            float sudut = (s % S) / (float)S * Mathf.PI * 2f;
            for (int r = 0; r < R; r++)
            {
                float jarak = radius[r];
                float y = jarak >= radiusDalam ? TinggiDi(sudut, jarak) : -turunTanah;
                v[s * R + r] = new Vector3(Mathf.Cos(sudut) * jarak, y, Mathf.Sin(sudut) * jarak);
                uv[s * R + r] = new Vector2(s * 0.25f, r * 0.25f);
            }
        }

        var tri = new List<int>();
        for (int s = 0; s < S; s++)
            for (int r = 0; r < R - 1; r++)
            {
                int a = s * R + r, b = s * R + r + 1;
                int c = (s + 1) * R + r, d = (s + 1) * R + r + 1;
                tri.Add(a); tri.Add(c); tri.Add(b);
                tri.Add(c); tri.Add(d); tri.Add(b);
            }

        var mesh = new Mesh { name = "GundukanMelingkar" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.triangles = tri.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("Gundukan");
        go.transform.SetParent(transform, false);
        go.transform.position = Pusat;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = bahanGundukan;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        if (denganCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    // ---------- Pohon 2D ----------

    static Mesh BuatQuad()
    {
        var m = new Mesh { name = "QuadPohon" };
        m.vertices = new[]
        {
            new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
            new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f)
        };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateNormals();
        return m;
    }

    void BangunPohon()
    {
        if (bahanPohon == null || gambarPohon == null || gambarPohon.Length == 0) return;

        var quad = BuatQuad();
        var rnd = new System.Random(seed);

        // satu bahan per gambar, supaya tiap pohon bisa beda bentuk
        var bahan = new Material[gambarPohon.Length];
        for (int i = 0; i < bahan.Length; i++)
        {
            bahan[i] = new Material(bahanPohon);
            bahan[i].mainTexture = gambarPohon[i];
            if (bahan[i].HasProperty("_BaseMap")) bahan[i].SetTexture("_BaseMap", gambarPohon[i]);
        }

        var induk = new GameObject("Pohon").transform;
        induk.SetParent(transform, false);

        for (int i = 0; i < jumlahPohon; i++)
        {
            float sudut = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float t = 0.1f + 0.8f * (float)rnd.NextDouble();
            float jarak = radiusDalam + lebar * t;
            float y = TinggiDi(sudut, jarak) - 0.5f;

            var g = new GameObject("p");
            g.transform.SetParent(induk, false);
            g.transform.position = Pusat + new Vector3(Mathf.Cos(sudut) * jarak, y, Mathf.Sin(sudut) * jarak);

            float tg = Mathf.Lerp(tinggiPohon.x, tinggiPohon.y, (float)rnd.NextDouble());
            g.transform.localScale = new Vector3(tg * 0.7f, tg, 1f);

            g.AddComponent<MeshFilter>().sharedMesh = quad;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bahan[rnd.Next(bahan.Length)];
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            pohon.Add(g.transform);
        }
    }

    void LateUpdate()
    {
        if (pohon.Count == 0) return;
        if (kamera == null)
        {
            if (Camera.main == null) return;
            kamera = Camera.main.transform;
        }

        Vector3 k = kamera.position;
        for (int i = 0; i < pohon.Count; i++)
        {
            Vector3 arah = pohon[i].position - k;
            arah.y = 0f;
            if (arah.sqrMagnitude > 0.01f)
                pohon[i].rotation = Quaternion.LookRotation(arah);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 p = Pusat;
        const int n = 64;
        for (int i = 0; i < n; i++)
        {
            float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
            Gizmos.DrawLine(p + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radiusDalam,
                            p + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radiusDalam);
        }
    }
}