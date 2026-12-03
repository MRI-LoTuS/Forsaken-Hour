using UnityEngine;

public class ProfileDebug : MonoBehaviour
{
    void Start()
    {
        var p = ProfileService.Current;
        Debug.Log("Folder profil: " + Application.persistentDataPath);
        Debug.Log("Currency: " + p.currency
            + " | Prodi terbuka: " + string.Join(", ", p.prodiTerbuka)
            + " | Terpilih: " + p.prodiTerpilih);

        if (ProfileService.DataDiubahTerdeteksi)
            Debug.LogWarning("Terdeteksi file profil diubah manual, dipulihkan dari cadangan");
    }

    [ContextMenu("Tambah 100 currency")]
    void Tambah()
    {
        ProfileService.TambahCurrency(100);
        Debug.Log("Currency sekarang: " + ProfileService.Current.currency);
    }

    [ContextMenu("Reset profil")]
    void Reset()
    {
        ProfileService.ResetProfil();
        Debug.Log("Profil direset");
    }

    [ContextMenu("Buka semua prodi dan kosmetik (tes)")]
    void BukaSemua()
    {
        var db = GameDatabase.Instance;
        foreach (var p in db.semuaProdi)
            if (p != null && !ProfileService.ProdiTerbuka(p.id))
                ProfileService.Current.prodiTerbuka.Add(p.id);
        foreach (var k in db.semuaKosmetik)
            if (k != null && !ProfileService.MemilikiKosmetik(k.id))
                ProfileService.Current.kosmetikDimiliki.Add(k.id);
        ProfileService.Simpan();
        Debug.Log("Semua prodi dan kosmetik dibuka (tes)");
    }

    [ContextMenu("Tambah 300 EXP")]
    void TambahExp()
    {
        ProfileService.Current.exp += 300;
        ProfileService.Simpan();
        Debug.Log(Progresi.Ringkas());
    }
}