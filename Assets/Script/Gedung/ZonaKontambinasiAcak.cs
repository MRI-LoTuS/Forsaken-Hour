using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Membuat zona kontaminasi di titik acak pada NavMesh. Jalan di Start, setelah NavMesh jadi.
public class ZonaKontaminasiAcak : MonoBehaviour
{
    [Header("Jumlah dan ukuran")]
    public int jumlah = 5;
    public Vector2 diameter = new Vector2(5f, 8f);   // meter, tidak ikut skala gedung
    public float laju = 4f;                          // kontaminasi per detik

    [Header("Penempatan")]
    public float jarakMinDariPemain = 25f;
    public float jarakAntarZona = 14f;
    public float jarakDariTepi = 1.5f;
    public int seed = 0;                             // 0 = acak tiap run

    [Header("Penanda")]
    public Texture2D tekstur;
    public Material material;                        // opsional. Kosong = Sprites/Default
    public Color warna = new Color(1f, 1f, 1f, 0.9f);
    public bool cahaya = true;
    public Color warnaCahaya = new Color(0.45f, 0.8f, 0.15f);
    public float intensitasCahaya = 1.2f;

    void Start() { Bangun(); }

    void Bangun()
    {
        var tri = NavMesh.CalculateTriangulation();
        if (tri.indices.Length < 3)
        {
            Debug.LogWarning("[Kontaminasi] NavMesh kosong. Zona tidak dibuat.");
            return;
        }

        var rnd = new System.Random(seed != 0 ? seed : System.Environment.TickCount * 7 + 13);

        // Segitiga datar saja, dibobot menurut luas.
        var awal = new List<int>();
        var kum = new List<float>();
        float total = 0f;
        for (int i = 0; i + 2 < tri.indices.Length; i += 3)
        {
            Vector3 a = tri.vertices[tri.indices[i]];
            Vector3 b = tri.vertices[tri.indices[i + 1]];
            Vector3 c = tri.vertices[tri.indices[i + 2]];
            Vector3 n = Vector3.Cross(b - a, c - a);
            float luas = n.magnitude * 0.5f;
            if (luas < 0.01f) continue;
            if (Mathf.Abs(n.normalized.y) < 0.98f) continue;
            total += luas;
            awal.Add(i);
            kum.Add(total);
        }
        if (awal.Count == 0) return;

        Transform pemain = CariPemain();
        var titik = new List<Vector3>();
        int coba = 0;
        while (titik.Count < jumlah && coba++ < 600)
        {
            float t = (float)rnd.NextDouble() * total;
            int k = kum.BinarySearch(t);
            if (k < 0) k = ~k;
            if (k >= awal.Count) k = awal.Count - 1;
            int i = awal[k];

            Vector3 p = AcakDalam(tri.vertices[tri.indices[i]], tri.vertices[tri.indices[i + 1]],
                                  tri.vertices[tri.indices[i + 2]], rnd);

            if (pemain != null && (p - pemain.position).sqrMagnitude < jarakMinDariPemain * jarakMinDariPemain) continue;

            bool dekat = false;
            foreach (var q in titik)
                if ((q - p).sqrMagnitude < jarakAntarZona * jarakAntarZona) { dekat = true; break; }
            if (dekat) continue;

            NavMeshHit tepi;
            if (NavMesh.FindClosestEdge(p, out tepi, NavMesh.AllAreas) && tepi.distance < jarakDariTepi) continue;

            titik.Add(p);
        }

        foreach (var p in titik) Buat(p, rnd);
        Debug.Log("[Kontaminasi] " + titik.Count + " zona dibuat (diminta " + jumlah + ").");
    }

    void Buat(Vector3 p, System.Random rnd)
    {
        float d = Mathf.Lerp(diameter.x, diameter.y, (float)rnd.NextDouble());

        var go = new GameObject("ZonaKontaminasi");
        go.transform.position = p;

        var bola = go.AddComponent<SphereCollider>();
        bola.radius = d * 0.5f;
        bola.center = new Vector3(0f, 1f, 0f);       // setinggi dada pemain
        var zona = go.AddComponent<ZonaKontaminasi>();
        zona.lajuPerDetik = laju;

        // Genangan di lantai
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Penanda";
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(go.transform, false);
        q.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        q.transform.localRotation = Quaternion.Euler(90f, (float)rnd.NextDouble() * 360f, 0f);
        q.transform.localScale = new Vector3(d * 1.5f, d * 1.5f, 1f);

        Material m = material != null ? new Material(material) : new Material(Shader.Find("Sprites/Default"));
        if (tekstur != null)
        {
            m.mainTexture = tekstur;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tekstur);
        }
        m.color = warna;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);

        var rend = q.GetComponent<Renderer>();
        rend.sharedMaterial = m;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        // Cahaya hijau redup
        if (cahaya)
        {
            var lg = new GameObject("Cahaya");
            lg.transform.SetParent(go.transform, false);
            lg.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = d * 1.4f;
            l.color = warnaCahaya;
            l.intensity = intensitasCahaya;
            l.shadows = LightShadows.None;
        }
    }

    static Vector3 AcakDalam(Vector3 a, Vector3 b, Vector3 c, System.Random r)
    {
        float u = (float)r.NextDouble(), v = (float)r.NextDouble();
        if (u + v > 1f) { u = 1f - u; v = 1f - v; }
        return a + u * (b - a) + v * (c - a);
    }

    static Transform CariPemain()
    {
        var m = FindFirstObjectByType<playerMovement>();
        return m != null ? m.transform : null;
    }
}