using System.Collections.Generic;
using UnityEngine;

// FR-26: menyebar baterai di gedung untuk prodi yang memakai daya (DKV dan Teknik Kimia).
public class BateraiSpawner : MonoBehaviour
{
    [SerializeField] GameObject prefabBaterai;      // harus punya Pickup
    [SerializeField] bool pakaiSemuaTitikItem = true;
    [SerializeField] Transform indukTitik;          // cadangan bila tidak ada titik Item
    [SerializeField] int jumlah = 6;
    [SerializeField] string[] idProdi = { "dkv", "kimia" };
    [SerializeField] bool cekNavMesh = true;        // NFR-09: titik harus bisa dijangkau
    [SerializeField] float jarakCekNavMesh = 1.5f;
    [SerializeField] float jarakBebasItem = 1.5f;
    [SerializeField] string namaItem = "Baterai";

    void Start()
    {
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || System.Array.IndexOf(idProdi, prodi.id) < 0) return;

        if (prefabBaterai == null)
        {
            Debug.LogWarning("BateraiSpawner: Prefab Baterai belum diisi");
            return;
        }

        List<Transform> titik = TitikSpawn.Kumpulkan(pakaiSemuaTitikItem, indukTitik, cekNavMesh, jarakCekNavMesh, jarakBebasItem);
        if (titik.Count == 0)
        {
            Debug.LogWarning("BateraiSpawner: tidak ada titik kandidat");
            return;
        }

        int banyak = Mathf.Min(jumlah, titik.Count);
        int muncul = 0;
        for (int i = 0; i < banyak; i++)
        {
            GameObject go = Instantiate(prefabBaterai, titik[i].position, titik[i].rotation);
            var p = go.GetComponent<Pickup>();
            if (p == null)
            {
                Debug.LogError("Prefab Baterai tidak punya komponen Pickup");
                Destroy(go);
                return;
            }
            p.namaItem = namaItem;
            p.khusus = JenisKhusus.Tidak;
            muncul++;
        }
        Debug.Log("Baterai disebar: " + muncul + " dari " + titik.Count + " titik");
    }
}