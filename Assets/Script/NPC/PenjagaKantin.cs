using System.Collections.Generic;
using UnityEngine;

public class PenjagaKantin : NpcBase
{
    [System.Serializable]
    public class Dagangan
    {
        public string nama;          // harus sama dengan nama yang dipakai Inventory.Gunakan
        [TextArea] public string penjelasan;
        public int harga;            // nilai minimal barang pemain
        public int stok = 2;
    }

    [System.Serializable]
    public class NilaiItem { public string nama; public int nilai; }

    public List<Dagangan> dagangan = new List<Dagangan>
    {
        new Dagangan { nama = "Baterai", harga = 2, stok = 2,
            penjelasan = "Mengisi ulang alat yang memakai baterai. Hanya berguna untuk prodi tertentu." },
        new Dagangan { nama = "Obat Penenang", harga = 3, stok = 2,
            penjelasan = "Memulihkan 40 sanity. Pakai saat penglihatanmu mulai aneh." },
        new Dagangan { nama = "Pembersih", harga = 3, stok = 2,
            penjelasan = "Mengurangi 50 kontaminasi. Pakai setelah kau menginjak genangan hijau." },
    };

    // Hanya barang di daftar ini yang boleh dijual. Nama harus sama dengan Pickup.namaItem.
    public List<NilaiItem> nilaiItem = new List<NilaiItem>
    {
        new NilaiItem { nama = "Baterai", nilai = 2 },
        new NilaiItem { nama = "Obat Penenang", nilai = 3 },
        new NilaiItem { nama = "Pembersih", nilai = 3 },
        new NilaiItem { nama = "Senter", nilai = 3 },
        new NilaiItem { nama = "Alat Suara", nilai = 3 },
        new NilaiItem { nama = "Permen Tablet", nilai = 2 },
        new NilaiItem { nama = "Kopi Kaleng", nilai = 2 },
        new NilaiItem { nama = "Kaleng Kosong", nilai = 1 },
        new NilaiItem { nama = "Batu", nilai = 1 },
    };

    bool sudahKenal;
    Inventory inv;

    void Reset() { namaNpc = "Penjaga Kantin"; }

    static string Norm(string s) { return s.ToLowerInvariant().Replace('_', ' ').Trim(); }

    int NilaiDari(string nama)
    {
        string n = Norm(nama);
        foreach (var v in nilaiItem) if (Norm(v.nama) == n) return v.nilai;
        return 0;
    }

    Inventory Inv()
    {
        if (inv == null) inv = FindFirstObjectByType<Inventory>();
        return inv;
    }

    protected override void Mulai()
    {
        if (Inv() == null) { Debug.LogWarning("[PenjagaKantin] Inventory tidak ketemu."); return; }
        if (!sudahKenal)
        {
            sudahKenal = true;
            Tampil("Eh, ada pengunjung malam-malam. Aku Penjaga Kantin. Kantin sudah lama tutup, tapi barang bagusku masih ada. Aku tidak mau uang. Aku mau barang.",
                P("Lanjut", () => Menu("Mau lihat dagangan?")));
        }
        else Menu("Kembali lagi? Mau tukar apa?");
    }

    // ---------- Alur dialog ----------
    void Menu(string teks)
    {
        var p = new List<PilihanDialog>();
        foreach (var d in dagangan)
        {
            var dd = d;
            if (dd.stok > 0) p.Add(P(dd.nama + "   (nilai " + dd.harga + ", sisa " + dd.stok + ")", () => Jelaskan(dd)));
        }
        if (p.Count == 0) teks = "Daganganku habis. Pulanglah, dan hati-hati.";
        else p.Add(P("Bagaimana cara tukarnya?", Aturan));
        p.Add(P("Pergi", DialogUI.Tutup));
        DialogUI.Tampil(namaNpc, teks, p);
    }

    void Aturan()
    {
        Tampil("Aku beri satu barang. Kau boleh membayar dengan beberapa barang, asalkan total nilainya cukup. Kelebihan nilai tidak kukembalikan, dan barang yang kau serahkan tidak bisa kembali. Pikirkan baik-baik.",
            P("Mengerti", () => Menu("Jadi, mau tukar apa?")));
    }

    void Jelaskan(Dagangan d)
    {
        var p = new List<PilihanDialog>
        {
            P("Tukar", () => MulaiTawar(d)),
            P("Kembali", () => Menu("Lihat yang lain?")),
        };
        DialogUI.Tampil(namaNpc, d.nama + ". " + d.penjelasan + "\nHarga: satu barang bernilai " + d.harga + " atau lebih.", p);
    }

    // ---------- Tawaran beberapa barang ----------
    readonly Dictionary<string, int> tawaran = new Dictionary<string, int>();

    int TotalTawaran()
    {
        int t = 0;
        foreach (var kv in tawaran) t += NilaiDari(kv.Key) * kv.Value;
        return t;
    }

    string Ringkas()
    {
        if (tawaran.Count == 0) return "belum ada";
        var bagian = new List<string>();
        foreach (var kv in tawaran) bagian.Add(kv.Key + " x" + kv.Value);
        return string.Join(", ", bagian);
    }

    void TambahTawaran(string nama)
    {
        int n;
        tawaran.TryGetValue(nama, out n);
        tawaran[nama] = n + 1;
    }

    void MulaiTawar(Dagangan d)
    {
        tawaran.Clear();
        Tawar(d);
    }

    void Tawar(Dagangan d)
    {
        var i = Inv();
        int total = TotalTawaran();
        var p = new List<PilihanDialog>();
        bool adaPilihan = false;

        if (total >= d.harga)
        {
            p.Add(P("Selesai, lanjut tukar", () => Konfirmasi(d)));
            adaPilihan = true;
        }
        else
        {
            var sudah = new HashSet<string>();
            foreach (var s in i.Isi)
            {
                if (!sudah.Add(s)) continue;
                int nilai = NilaiDari(s);
                if (nilai <= 0) continue;
                int ada = i.Jumlah(s);
                int dipakai;
                tawaran.TryGetValue(s, out dipakai);
                if (dipakai >= ada) continue;
                string nama = s;
                p.Add(P("Tambah " + nama + "   (nilai " + nilai + ", sisa " + (ada - dipakai) + ")",
                    () => { TambahTawaran(nama); Tawar(d); }));
                adaPilihan = true;
            }
        }

        if (tawaran.Count > 0)
            p.Add(P("Kosongkan tawaran", () => { tawaran.Clear(); Tawar(d); }));
        p.Add(P("Batal", () => { tawaran.Clear(); Menu("Ada lagi?"); }));

        string teks = d.nama + " butuh nilai " + d.harga + ".\nTawaranmu: " + Ringkas() + "  (total nilai " + total + ").";
        if (!adaPilihan) teks += "\nBarangmu tidak cukup berharga untuk itu.";
        DialogUI.Tampil(namaNpc, teks, p);
    }

    void Konfirmasi(Dagangan d)
    {
        var p = new List<PilihanDialog>
        {
            P("Ya, tukar", () => Tukar(d)),
            P("Ubah tawaran", () => Tawar(d)),
            P("Batal", () => { tawaran.Clear(); Menu("Baiklah. Ada lagi?"); }),
        };
        DialogUI.Tampil(namaNpc,
            "Tukar " + Ringkas() + " (total nilai " + TotalTawaran() + ") dengan satu " + d.nama + "? Barangmu tidak akan kembali.", p);
    }

    void Tukar(Dagangan d)
    {
        var i = Inv();

        // cek ulang: semua barang harus masih ada
        foreach (var kv in tawaran)
            if (i.Jumlah(kv.Key) < kv.Value) { tawaran.Clear(); Menu("Ada barangmu yang sudah tidak ada. Tukar dibatalkan."); return; }

        var diambil = new List<string>();
        foreach (var kv in tawaran)
            for (int k = 0; k < kv.Value; k++)
                if (i.Pakai(kv.Key)) diambil.Add(kv.Key);

        if (!i.Tambah(d.nama))
        {
            foreach (var s in diambil) i.Tambah(s);   // kembalikan
            tawaran.Clear();
            Menu("Ada yang salah dengan tasmu. Tukar dibatalkan.");
            return;
        }

        d.stok--;
        HudData.Notif("Menukar " + Ringkas() + " dengan " + d.nama);
        tawaran.Clear();
        Menu("Senang berdagang denganmu. Ada lagi?");
    }

    // ---------- Pembantu ----------
    PilihanDialog P(string label, System.Action aksi) { return new PilihanDialog(label, aksi); }

    void Tampil(string teks, PilihanDialog satu)
    {
        DialogUI.Tampil(namaNpc, teks, new List<PilihanDialog> { satu });
    }
}