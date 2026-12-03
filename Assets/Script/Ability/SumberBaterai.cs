using UnityEngine;

// Baterai bersama untuk ability yang memakai daya (DKV dan Teknik Kimia).
// Dipasang otomatis di Player oleh ability yang butuh. Satu sumber untuk semua (FR-27, FR-28).
public class SumberBaterai : MonoBehaviour
{
    public static SumberBaterai Instance { get; private set; }

    [SerializeField] float energiMaks = 100f;
    [SerializeField] float energi = 100f;
    [SerializeField] string namaItemBaterai = "Baterai";

    public float Maks { get { return energiMaks; } }
    public float Energi { get { return energi; } }
    public float Pecahan { get { return energiMaks <= 0f ? 0f : energi / energiMaks; } }
    public int Persen { get { return Mathf.CeilToInt(Pecahan * 100f); } }
    public bool Habis { get { return energi <= 0f; } }
    public string NamaItem { get { return namaItemBaterai; } }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Ambil atau pasang di objek pemain
    public static SumberBaterai Dapatkan(GameObject pemilik)
    {
        if (Instance != null) return Instance;
        var ada = pemilik.GetComponent<SumberBaterai>();
        if (ada != null) { Instance = ada; return ada; }
        return pemilik.AddComponent<SumberBaterai>();
    }

    // FR-28: dipanggil tiap frame oleh ability yang sedang aktif
    public void Kurangi(float jumlah)
    {
        energi = Mathf.Max(0f, energi - jumlah);
    }

    // Isi penuh memakai satu baterai dari inventory. Kembalikan pesan untuk pemain.
    public bool IsiUlang(Inventory inv, out string pesan)
    {
        if (energi >= energiMaks)
        {
            pesan = "Baterai masih penuh";
            return false;
        }
        if (inv == null || !inv.Pakai(namaItemBaterai))
        {
            pesan = "Tidak ada baterai di inventory";
            return false;
        }
        energi = energiMaks;
        pesan = "Baterai diisi ulang";
        return true;
    }
}