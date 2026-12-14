using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Menempatkan NPC di salah satu titik anak dari indukTitik, acak tiap sesi.
public class SpawnerNpcAcak : MonoBehaviour
{
    [SerializeField] GameObject prefabNpc;
    [SerializeField] Transform indukTitik;       // anak = titik kandidat
    [SerializeField] int jumlah = 1;
    [SerializeField] bool cekNavMesh = true;
    [SerializeField] float jarakCekNavMesh = 2f;

    void Start()
    {
        if (prefabNpc == null || indukTitik == null)
        {
            Debug.LogWarning("SpawnerNpcAcak: Prefab Npc atau Induk Titik belum diisi");
            return;
        }

        var valid = new List<Transform>();
        foreach (Transform t in indukTitik)
            if (!cekNavMesh || NavMesh.SamplePosition(t.position, out NavMeshHit h, jarakCekNavMesh, NavMesh.AllAreas))
                valid.Add(t);

        if (valid.Count == 0)
        {
            Debug.LogWarning("SpawnerNpcAcak: tidak ada titik valid di " + indukTitik.name);
            return;
        }

        for (int i = 0; i < jumlah && valid.Count > 0; i++)
        {
            int k = Random.Range(0, valid.Count);
            Transform t = valid[k];
            valid.RemoveAt(k);
            Instantiate(prefabNpc, t.position, t.rotation);
            Debug.Log("[Npc] " + prefabNpc.name + " ditempatkan di " + t.name);
        }
    }
}