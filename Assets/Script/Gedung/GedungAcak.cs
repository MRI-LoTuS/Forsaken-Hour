using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

// Mengacak gedung saat run dimulai: varian ruangan, NavMesh, titik kunci, item, dan tempat sembunyi.
[DefaultExecutionOrder(-200)]
public class GedungAcak : MonoBehaviour
{
    public static GedungAcak Instance { get; private set; }

    [Header("Ruangan")]
    public RuangSlot[] slot;                 // kosong = cari otomatis di anak-anak

    [Header("NavMesh (satu per Agent Type)")]
    public NavMeshSurface[] permukaan;

    [Header("Aktifkan setelah NavMesh jadi")]
    public GameObject[] aktifSetelahBake;    // Stalker dan objek lain yang butuh NavMesh

    [Header("Item")]
    public GameObject[] prefabItem;
    public int jumlahItem = 6;

    [Header("Tempat sembunyi")]
    public GameObject prefabSembunyi;
    public int jumlahSembunyi = 4;

    [Header("Acak")]
    [Tooltip("0 = acak tiap run. Isi angka untuk mengulang susunan yang sama (uji coba).")]
    public int seed = 0;

    public readonly List<Transform> titikKunci = new List<Transform>();

    System.Random acak;

    void Awake()
    {
        Instance = this;

        int s = seed != 0 ? seed : System.Environment.TickCount;
        acak = new System.Random(s);
        Debug.Log("[Gedung] seed=" + s);

        if (slot == null || slot.Length == 0) slot = GetComponentsInChildren<RuangSlot>(true);
        foreach (var r in slot) if (r != null) r.Pilih(acak);

        BakeNavMesh();
        KumpulkanTitik();

        foreach (var g in aktifSetelahBake) if (g != null) g.SetActive(true);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void BakeNavMesh()
    {
        if (permukaan == null) return;
        foreach (var p in permukaan)
            if (p != null) p.BuildNavMesh();
    }

    void KumpulkanTitik()
    {
        var kunci = new List<Transform>();
        var item = new List<Transform>();
        var sembunyi = new List<Transform>();

        // Hanya titik di objek yang aktif (varian terpilih dan cangkang)
        foreach (var t in FindObjectsByType<TitikAcak>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            switch (t.jenis)
            {
                case JenisTitik.Kunci: kunci.Add(t.transform); break;
                case JenisTitik.Item: item.Add(t.transform); break;
                case JenisTitik.Sembunyi: sembunyi.Add(t.transform); break;
            }
        }

        titikKunci.Clear();
        titikKunci.AddRange(kunci);

        Sebar(item, prefabItem, jumlahItem);
        Sebar(sembunyi, prefabSembunyi != null ? new[] { prefabSembunyi } : null, jumlahSembunyi);
    }

    void Sebar(List<Transform> titik, GameObject[] prefab, int jumlah)
    {
        if (prefab == null || prefab.Length == 0 || titik.Count == 0) return;

        var sah = new List<GameObject>();
        foreach (var p in prefab)
        {
            if (p == null) continue;
            if (Terlarang(p))
            {
                Debug.LogWarning("[Gedung] prefab '" + p.name + "' dilewati (item khusus atau kunci). Hapus dari daftar Prefab Item.");
                continue;
            }
            sah.Add(p);
        }
        if (sah.Count == 0) return;

        Kocok(titik);
        int n = Mathf.Min(jumlah, titik.Count);
        for (int i = 0; i < n; i++)
            Instantiate(sah[acak.Next(sah.Count)], titik[i].position, titik[i].rotation);
    }

    static bool Terlarang(GameObject p)
    {
        var pk = p.GetComponent<Pickup>();
        if (pk == null) return false;
        return pk.khusus != JenisKhusus.Tidak
            || pk.adalahKunci
            || pk.namaItem == "Blueprint"
            || pk.namaItem == "Komponen";
    }

    void Kocok(List<Transform> daftar)
    {
        for (int i = daftar.Count - 1; i > 0; i--)
        {
            int j = acak.Next(i + 1);
            var sementara = daftar[i];
            daftar[i] = daftar[j];
            daftar[j] = sementara;
        }
    }

}