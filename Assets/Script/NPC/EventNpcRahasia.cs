using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EventNpcRahasia : MonoBehaviour
{
    public GameObject prefabNpc;         // model karakter, misalnya Satpam
    public Transform indukTitik;         // opsional. Kosong = titik acak di NavMesh

    [Range(0f, 1f)] public float peluangMuncul = 0.7f;    // peluang event ada di run ini
    [Range(0f, 1f)] public float peluangJebakan = 0.4f;   // sisanya Hadiah

    [Header("Syarat")]
    public int kunciMinimal = 2;
    public float waktuMinimal = 120f;      // detik sejak scene mulai
    public float sanityMaksimal = 100f;    // 100 = tanpa syarat sanity

    public float jarakMinDariPemain = 20f;
    [Header("Uji")]
    public bool modeUji = false;
    public float jarakUji = 6f;

    [Header("Penempatan")]
    public float skalaNpc = 3f;
    public float maksBedaTinggi = 8f;     // beda tinggi lantai dengan pemain
    public float maksJarakJalan = 80f;    // panjang jalur jalan kaki

    bool akanMuncul, sudah;
    JenisNpcRahasia jenis;
    float timer;

    void Start()
    {
        akanMuncul = prefabNpc != null && Random.value < peluangMuncul;
        jenis = Random.value < peluangJebakan ? JenisNpcRahasia.Jebakan : JenisNpcRahasia.Hadiah;
    }

    void Update()
    {
        if (!akanMuncul || sudah) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = 1f;
        if (Syarat()) Muncul();
    }

    bool Syarat()
    {
        var km = KeyManager.Instance;
        if (km == null || km.Terkumpul < kunciMinimal) return false;
        if (Time.timeSinceLevelLoad < waktuMinimal) return false;
        var st = StatusPemain.Instance;
        if (st != null && st.sanity > sanityMaksimal) return false;
        return true;
    }

    void Muncul()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 pos;
        if (!CariTitik(cam.transform.position, out pos))
        {
            if (modeUji) Debug.LogWarning("[EventNpc] Tidak ada titik untuk NPC.");
            return;
        }

        var go = Instantiate(prefabNpc, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
        var n = go.GetComponent<NpcRahasia>();
        if (n == null) n = go.AddComponent<NpcRahasia>();
        n.jenis = jenis;
        n.namaNpc = "Orang Asing";
        go.transform.localScale = Vector3.one * skalaNpc;
        n.jarak = 5f;
        n.sudutHadap = 90f;
        sudah = true;

        int jarak = Mathf.RoundToInt(Vector3.Distance(cam.transform.position, pos));
        Debug.Log("[EventNpc] " + jenis + " muncul di " + pos + ", jarak " + jarak + " m", go);
        HudData.Notif("Ada seseorang di gedung ini... (" + jarak + " m)");

        if (modeUji) Tandai(go);
    }

    void Tandai(GameObject go)
    {
        var lampu = new GameObject("PenandaUji", typeof(Light));
        lampu.transform.SetParent(go.transform, false);
        lampu.transform.localPosition = Vector3.up * 2f;
        var l = lampu.GetComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.6f, 0.2f);
        l.range = 8f;
        l.intensity = 6f;

#if UNITY_EDITOR
        UnityEditor.Selection.activeGameObject = go;
#endif
    }

    bool CariTitik(Vector3 dari, out Vector3 hasil)
    {
        hasil = Vector3.zero;

        if (modeUji)
        {
            var kam = Camera.main.transform;
            Vector3 depan = kam.forward;
            depan.y = 0;
            depan.Normalize();
            Vector3 titik = dari + depan * jarakUji;
            RaycastHit rh;
            if (Physics.Raycast(titik, Vector3.down, out rh, 10f, ~0, QueryTriggerInteraction.Ignore))
                hasil = rh.point;
            else
                hasil = new Vector3(titik.x, dari.y - 1.5f, titik.z);
            return true;
        }

        float min2 = jarakMinDariPemain * jarakMinDariPemain;

        if (indukTitik != null && indukTitik.childCount > 0)
        {
            var l = new List<Transform>();
            foreach (Transform t in indukTitik)
                if ((t.position - dari).sqrMagnitude >= min2 && BisaDijangkau(dari, t.position)) l.Add(t);
            if (l.Count > 0) { hasil = l[Random.Range(0, l.Count)].position; return true; }
        }

        var tri = NavMesh.CalculateTriangulation();
        if (tri.vertices.Length == 0) return false;
        for (int i = 0; i < 60; i++)
        {
            var v = tri.vertices[Random.Range(0, tri.vertices.Length)];
            if ((v - dari).sqrMagnitude < min2) continue;
            NavMeshHit h;
            if (!NavMesh.SamplePosition(v, out h, 2f, NavMesh.AllAreas)) continue;
            if (!BisaDijangkau(dari, h.position)) continue;
            hasil = h.position;
            return true;
        }
        return false;
    }

    bool BisaDijangkau(Vector3 dari, Vector3 ke)
    {
        // dari = posisi kamera pemain. Lantai pemain sekitar 1,6 m di bawahnya.
        if (Mathf.Abs(ke.y - (dari.y - 1.6f)) > maksBedaTinggi) return false;

        NavMeshHit a, b;
        if (!NavMesh.SamplePosition(dari, out a, 4f, NavMesh.AllAreas)) return false;
        if (!NavMesh.SamplePosition(ke, out b, 2f, NavMesh.AllAreas)) return false;

        var jalur = new NavMeshPath();
        if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, jalur)) return false;
        if (jalur.status != NavMeshPathStatus.PathComplete) return false;

        float panjang = 0f;
        for (int i = 1; i < jalur.corners.Length; i++)
            panjang += Vector3.Distance(jalur.corners[i - 1], jalur.corners[i]);
        return panjang <= maksJarakJalan;
    }
}