using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Mengumpulkan titik spawn acak untuk item skill.
// Sumber: semua TitikAcak jenis Item di scene, dengan cadangan induk titik manual.
public static class TitikSpawn
{
    public static List<Transform> Kumpulkan(bool semuaTitikItem, Transform induk,
                                            bool cekNavMesh, float jarakNav, float jarakBebasItem)
    {
        Physics.SyncTransforms();

        var kandidat = new List<Transform>();
        if (semuaTitikItem)
            foreach (var t in Object.FindObjectsByType<TitikAcak>(FindObjectsSortMode.None))
                if (t.jenis == JenisTitik.Item) kandidat.Add(t.transform);

        if (kandidat.Count == 0 && induk != null)
            foreach (Transform t in induk) kandidat.Add(t);

        var valid = new List<Transform>();
        foreach (var t in kandidat)
        {
            if (cekNavMesh && !NavMesh.SamplePosition(t.position, out NavMeshHit h, jarakNav, NavMesh.AllAreas)) continue;
            if (jarakBebasItem > 0f && ItemDekat(t.position, jarakBebasItem)) continue;
            valid.Add(t);
        }

        if (valid.Count == 0 && kandidat.Count > 0)
        {
            Debug.LogWarning("TitikSpawn: semua " + kandidat.Count + " titik sudah terpakai atau di luar NavMesh. Memakai semua titik.");
            valid = kandidat;
        }

        for (int i = valid.Count - 1; i > 0; i--)   // acak urutan (Fisher-Yates)
        {
            int j = Random.Range(0, i + 1);
            Transform s = valid[i]; valid[i] = valid[j]; valid[j] = s;
        }
        return valid;
    }

    static bool ItemDekat(Vector3 pos, float radius)
    {
        foreach (var c in Physics.OverlapSphere(pos, radius))
            if (c.GetComponentInParent<Pickup>() != null) return true;
        return false;
    }
}