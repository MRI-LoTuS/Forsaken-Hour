using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// FR-26: menyebar baterai di gedung untuk prodi yang memakai daya (DKV dan Teknik Kimia).
public class BateraiSpawner : MonoBehaviour
{
    [SerializeField] GameObject prefabBaterai;      // harus punya Pickup
    [SerializeField] Transform indukTitik;          // induk semua titik kandidat
    [SerializeField] int jumlah = 6;
    [SerializeField] string[] idProdi = { "dkv", "kimia" };
    [SerializeField] bool cekNavMesh = true;        // NFR-09: titik harus bisa dijangkau
    [SerializeField] float jarakCekNavMesh = 1.5f;
    [SerializeField] string namaItem = "Baterai";

    void Start()
    {
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || System.Array.IndexOf(idProdi, prodi.id) < 0) return;

        if (prefabBaterai == null || indukTitik == null)
        {
            Debug.LogWarning("BateraiSpawner: Prefab Baterai atau Induk Titik belum diisi");
            return;
        }

        var semua = new List<Transform>();
        var valid = new List<Transform>();
        foreach (Transform t in indukTitik)
        {
            semua.Add(t);
            if (!cekNavMesh || NavMesh.SamplePosition(t.position, out NavMeshHit hit, jarakCekNavMesh, NavMesh.AllAreas))
                valid.Add(t);
        }
        if (valid.Count == 0) valid = semua;
        if (valid.Count == 0)
        {
            Debug.LogWarning("BateraiSpawner: tidak ada titik kandidat");
            return;
        }

        for (int i = valid.Count - 1; i > 0; i--)   // acak urutan (Fisher-Yates)
        {
            int j = Random.Range(0, i + 1);
            Transform s = valid[i];
            valid[i] = valid[j];
            valid[j] = s;
        }

        int banyak = Mathf.Min(jumlah, valid.Count);
        int muncul = 0;
        for (int i = 0; i < banyak; i++)
        {
            GameObject go = Instantiate(prefabBaterai, valid[i].position, valid[i].rotation);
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
        Debug.Log("Baterai disebar: " + muncul);
    }
}