using UnityEngine;

// Menyesuaikan Stalker dengan gedung ke-berapa dalam run.
[RequireComponent(typeof(StalkerAI))]
public class LevelStalker : MonoBehaviour
{
    [System.Serializable]
    public struct Tingkat
    {
        public string nama;
        public float kecepatan;
        public float lihat;
        public float dengar;
    }

    public Tingkat[] tingkat =
    {
        new Tingkat { nama = "The Searcher", kecepatan = 1.00f, lihat = 1.00f, dengar = 1.00f },
        new Tingkat { nama = "The Seeker",   kecepatan = 1.10f, lihat = 1.25f, dengar = 1.20f },
        new Tingkat { nama = "The Seeker",   kecepatan = 1.20f, lihat = 1.35f, dengar = 1.30f },
        new Tingkat { nama = "The Harold",   kecepatan = 1.35f, lihat = 1.50f, dengar = 1.50f },
    };

    void Awake()
    {
        int i = Mathf.Clamp(RunProgress.Indeks, 0, tingkat.Length - 1);
        Tingkat t = tingkat[i];
        GetComponent<StalkerAI>().TerapkanLevel(t.kecepatan, t.lihat, t.dengar);
        Debug.Log("[Level] " + t.nama + " x" + t.kecepatan + " lihat x" + t.lihat + " dengar x" + t.dengar);
    }
}