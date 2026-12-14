using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Menempatkan satu blueprint di titik acak gedung, hanya bila prodi aktif Arsitek.
public class BlueprintSpawner : MonoBehaviour
{
    [SerializeField] GameObject prefabBlueprint;
    [SerializeField] bool pakaiSemuaTitikItem = true;   // acak dari semua TitikAcak jenis Item
    [SerializeField] Transform indukTitik;              // cadangan bila titik Item tidak ada
    [SerializeField] string idProdi = "arsitek";
    [SerializeField] bool cekNavMesh = true;            // NFR-09: titik harus bisa dijangkau
    [SerializeField] float jarakCekNavMesh = 1.5f;
    [SerializeField] float jarakBebasItem = 1.5f;       // lewati titik yang sudah ada item di dekatnya

    void Start()
    {
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || prodi.id != idProdi) return;

        if (prefabBlueprint == null)
        {
            Debug.LogWarning("BlueprintSpawner: Prefab Blueprint belum diisi");
            return;
        }

        if (indukTitik == null)
        {
            var g = GameObject.Find("TitikBlueprint");
            if (g != null) indukTitik = g.transform;
        }

        Physics.SyncTransforms();

        var kandidat = new List<Transform>();
        if (pakaiSemuaTitikItem)
            foreach (var t in FindObjectsByType<TitikAcak>(FindObjectsSortMode.None))
                if (t.jenis == JenisTitik.Item) kandidat.Add(t.transform);

        if (kandidat.Count == 0 && indukTitik != null)
            foreach (Transform t in indukTitik) kandidat.Add(t);

        var valid = new List<Transform>();
        foreach (var t in kandidat)
        {
            if (cekNavMesh && !NavMesh.SamplePosition(t.position, out NavMeshHit h, jarakCekNavMesh, NavMesh.AllAreas)) continue;
            if (ItemDekat(t.position)) continue;
            valid.Add(t);
        }

        if (valid.Count == 0)
        {
            Debug.LogWarning("BlueprintSpawner: tidak ada titik valid (" + kandidat.Count + " kandidat). Memakai kandidat apa adanya.");
            valid = kandidat;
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
        Debug.Log("Blueprint ditempatkan di: " + pilih.name + " " + pilih.position.ToString("F1")
                  + " (dari " + valid.Count + " titik valid)");
    }

    bool ItemDekat(Vector3 pos)
    {
        foreach (var c in Physics.OverlapSphere(pos, jarakBebasItem))
            if (c.GetComponentInParent<Pickup>() != null) return true;
        return false;
    }
}