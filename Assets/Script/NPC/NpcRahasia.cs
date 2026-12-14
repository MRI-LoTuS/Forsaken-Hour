using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum JenisNpcRahasia { Hadiah, Jebakan }

public class NpcRahasia : NpcBase
{
    public JenisNpcRahasia jenis;

    [Header("Hadiah")]
    public string[] hadiah = { "Obat Penenang", "Pembersih", "Baterai" };

    [Header("Jebakan")]
    public float radiusKebisingan = 45f;
    public bool curiItem = true;
    public string suaraJebakan = "";     // nama klip di PustakaSuara. Kosong = tanpa suara
    public float waktuHilang = 1.2f;

    bool dipakai;

    void Reset() { namaNpc = "Orang Asing"; }

    protected override void Mulai()
    {
        if (dipakai) return;
        if (jenis == JenisNpcRahasia.Hadiah) BicaraHadiah(); else BicaraJebakan();
    }

    PilihanDialog P(string l, System.Action a) { return new PilihanDialog(l, a); }

    void Tampil(string teks, params PilihanDialog[] p)
    {
        DialogUI.Tampil(namaNpc, teks, new List<PilihanDialog>(p));
    }

    // ---------- Hadiah ----------
    void BicaraHadiah()
    {
        Tampil("Kau masih hidup? Hampir semua yang masuk malam ini tidak sampai sejauh ini. Ambil ini. Aku sudah tidak butuh.",
            P("Terima", BeriHadiah),
            P("Tolak", DialogUI.Tutup));
    }

    void BeriHadiah()
    {
        var inv = FindFirstObjectByType<Inventory>();
        string h = hadiah[Random.Range(0, hadiah.Length)];
        if (inv != null && inv.Tambah(h))
        {
            dipakai = true;
            Tampil("Satu lagi. Tempat yang sepi sering menyimpan lebih banyak daripada tempat yang ramai. Sekarang pergilah.",
                P("Terima kasih", () => { DialogUI.Tutup(); StartCoroutine(Hilang()); }));
        }
        else
        {
            Tampil("Tasmu penuh. Kosongkan dulu, lalu datang lagi.", P("Pergi", DialogUI.Tutup));
        }
    }

    // ---------- Jebakan ----------
    void BicaraJebakan()
    {
        Tampil("Sst. Kau yang mencari kunci, kan? Aku tahu di mana kunci berikutnya. Ikut aku, kutunjukkan.",
            P("Percaya dan ikut", Jebak),
            P("Abaikan", DialogUI.Tutup));
    }

    void Jebak()
    {
        Tampil("Bagus. Lewat sini... sedikit lagi...",
            P("Lanjut", Beraksi));
    }

    void Beraksi()
    {
        DialogUI.Tutup();
        dipakai = true;

        var inv = FindFirstObjectByType<Inventory>();
        if (curiItem && inv != null && inv.Isi.Count > 0)
        {
            string s = inv.Isi[Random.Range(0, inv.Isi.Count)];
            inv.Buang(s);
            HudData.Notif("Sesuatu hilang dari tasmu: " + s);
        }

        Vector3 pos = pemain != null ? pemain.position : transform.position;
        Kebisingan.Buat(pos, radiusKebisingan);
        if (!string.IsNullOrEmpty(suaraJebakan)) Suara.Putar(suaraJebakan, transform.position, 1f, 40f);
        HudData.Notif("Terdengar suara keras!");
        StartCoroutine(Hilang());
    }

    IEnumerator Hilang()
    {
        yield return new WaitForSeconds(waktuHilang);
        Destroy(gameObject);
    }
}