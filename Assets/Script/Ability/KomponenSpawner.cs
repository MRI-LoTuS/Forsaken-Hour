using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class JenisKomponen
{
    public string nama = "Komponen";
    public GameObject prefab;
}

// Menyebar komponen rakit di gedung, hanya bila prodi aktif Teknik Mesin.
public class KomponenSpawner : MonoBehaviour
{
    [SerializeField]
    JenisKomponen[] jenis =
    {
        new JenisKomponen { nama = "Roda Gigi" },
        new JenisKomponen { nama = "Pegas" },
        new JenisKomponen { nama = "Kabel" },
        new JenisKomponen { nama = "Speaker Kecil" }
    };
    [SerializeField] Transform indukTitik;          // induk semua titik kandidat
    [SerializeField] int jumlah = 8;
    [SerializeField] string idProdi = "mesin";

    void Start()
    {
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || prodi.id != idProdi) return;

        if (jenis == null || jenis.Length == 0 || indukTitik == null)
        {
            Debug.LogWarning("KomponenSpawner: Jenis atau Induk Titik belum diisi");
            return;
        }

        var titik = new List<Transform>();
        foreach (Transform t in indukTitik) titik.Add(t);

        for (int i = titik.Count - 1; i > 0; i--)   // acak urutan titik (Fisher-Yates)
        {
            int j = Random.Range(0, i + 1);
            Transform sementara = titik[i];
            titik[i] = titik[j];
            titik[j] = sementara;
        }

        int banyak = Mathf.Min(jumlah, titik.Count);
        if (banyak < jumlah)
            Debug.LogWarning("KomponenSpawner: titik kandidat kurang dari jumlah komponen");

        int muncul = 0;
        for (int i = 0; i < banyak; i++)
        {
            JenisKomponen k = jenis[i % jenis.Length];   // bergiliran, jadi tiap jenis rata
            if (k.prefab == null)
            {
                Debug.LogWarning("KomponenSpawner: prefab untuk '" + k.nama + "' belum diisi");
                continue;
            }

            GameObject go = Instantiate(k.prefab, titik[i].position, titik[i].rotation);
            var p = go.GetComponent<Pickup>();
            if (p == null)
            {
                Debug.LogError("Prefab '" + k.nama + "' tidak punya komponen Pickup");
                Destroy(go);
                continue;
            }

            p.namaItem = k.nama;
            p.khusus = JenisKhusus.Komponen;
            muncul++;
        }

        Debug.Log("Komponen disebar: " + muncul);
    }
}