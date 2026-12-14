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
    [SerializeField] bool pakaiSemuaTitikItem = true;
    [SerializeField] Transform indukTitik;          // cadangan bila tidak ada titik Item
    [SerializeField] int jumlah = 8;
    [SerializeField] string idProdi = "mesin";
    [SerializeField] bool cekNavMesh = true;
    [SerializeField] float jarakCekNavMesh = 1.5f;
    [SerializeField] float jarakBebasItem = 1.5f;

    void Start()
    {
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || prodi.id != idProdi) return;

        if (jenis == null || jenis.Length == 0)
        {
            Debug.LogWarning("KomponenSpawner: Jenis belum diisi");
            return;
        }

        List<Transform> titik = TitikSpawn.Kumpulkan(pakaiSemuaTitikItem, indukTitik, cekNavMesh, jarakCekNavMesh, jarakBebasItem);
        if (titik.Count == 0)
        {
            Debug.LogWarning("KomponenSpawner: tidak ada titik kandidat");
            return;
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

        Debug.Log("Komponen disebar: " + muncul + " dari " + titik.Count + " titik");
    }
}