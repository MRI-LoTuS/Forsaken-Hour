using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Menempatkan satu blueprint di titik acak gedung, hanya bila prodi aktif Arsitek.
public class BlueprintSpawner : MonoBehaviour
{
    [SerializeField] GameObject prefabBlueprint;
    [SerializeField] Transform indukTitik;          // induk semua titik kandidat
    [SerializeField] string idProdi = "arsitek";
    [SerializeField] bool cekNavMesh = true;        // NFR-09: titik harus bisa dijangkau
    [SerializeField] float jarakCekNavMesh = 1.5f;

    void Start()
    {
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || prodi.id != idProdi) return;

        if (prefabBlueprint == null || indukTitik == null)
        {
            Debug.LogWarning("BlueprintSpawner: Prefab Blueprint atau Induk Titik belum diisi");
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

        if (valid.Count == 0)
        {
            Debug.LogWarning("BlueprintSpawner: tidak ada titik di NavMesh, memakai semua titik");
            valid = semua;
        }
        if (valid.Count == 0)
        {
            Debug.LogWarning("BlueprintSpawner: tidak ada titik kandidat");
            return;
        }

        Transform pilih = valid[Random.Range(0, valid.Count)];
        GameObject go = Instantiate(prefabBlueprint, pilih.position, pilih.rotation);

        var p = go.GetComponent<Pickup>();
        if (p == null)
        {
            Debug.LogError("Prefab Blueprint tidak punya komponen Pickup");
            Destroy(go);
            return;
        }

        p.namaItem = "Blueprint";
        p.khusus = JenisKhusus.Blueprint;
        Debug.Log("Blueprint ditempatkan di: " + pilih.name);
    }
}