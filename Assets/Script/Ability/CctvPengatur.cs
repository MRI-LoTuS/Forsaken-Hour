using System.Collections.Generic;
using UnityEngine;

// FR-24: mengacak kamera CCTV yang bisa diakses pada setiap playthrough (hanya untuk Informatika).
// NFR-09 (adil): kamera terpilih dijaga saling berjauhan supaya tidak menumpuk di satu area.
public class CctvPengatur : MonoBehaviour
{
    public static readonly List<CctvTitik> Aktif = new List<CctvTitik>();
    public static readonly List<CctvTitik> Semua = new List<CctvTitik>();   // semua kandidat, untuk daftar di layar

    [SerializeField] Transform indukTitik;       // induk semua CctvTitik kandidat
    [SerializeField] int jumlah = 4;
    [SerializeField] float jarakMinimum = 10f;   // jarak antar kamera terpilih
    [SerializeField] string idProdi = "informatika";

    void Start()
    {
        Aktif.Clear();
        Semua.Clear();

        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;
        if (prodi == null || prodi.id != idProdi) return;

        if (indukTitik == null)
        {
            Debug.LogWarning("CctvPengatur: Induk Titik belum diisi");
            return;
        }

        var kandidat = new List<CctvTitik>(indukTitik.GetComponentsInChildren<CctvTitik>(true));
        Debug.Log("CctvPengatur: induk=" + indukTitik.name + ", kandidat=" + kandidat.Count);
        Semua.AddRange(kandidat);

        for (int i = kandidat.Count - 1; i > 0; i--)   // acak urutan (Fisher-Yates)
        {
            int j = Random.Range(0, i + 1);
            var s = kandidat[i]; kandidat[i] = kandidat[j]; kandidat[j] = s;
        }

        // tahap 1: pilih yang saling berjauhan
        foreach (var k in kandidat)
        {
            if (Aktif.Count >= jumlah) break;
            bool dekat = false;
            foreach (var a in Aktif)
                if (Vector3.Distance(a.transform.position, k.transform.position) < jarakMinimum) { dekat = true; break; }
            if (!dekat) Aktif.Add(k);
        }

        // tahap 2: bila kurang, isi dari sisa kandidat
        foreach (var k in kandidat)
        {
            if (Aktif.Count >= jumlah) break;
            if (!Aktif.Contains(k)) Aktif.Add(k);
        }

        foreach (var k in Aktif) k.Aktifkan();

        if (Aktif.Count < jumlah)
            Debug.LogWarning("CctvPengatur: kandidat kurang (" + Aktif.Count + " dari " + jumlah + ")");
        Debug.Log("CCTV aktif: " + Aktif.Count);
    }

    void OnDestroy()
    {
        Aktif.Clear();
        Semua.Clear();
    }
}