using System.Collections.Generic;
using UnityEngine;

// Satpam Labter. Memberi petunjuk cara keluar dari Forsaken Hour.
// Petunjuk selalu sama. Gaya bicara pertama kali berbeda dari kali berikutnya.
public class NpcSatpam : NpcBase
{
    const string KunciSimpan = "FH_SatpamPernahBicara";

    const string Inti =
        "Kumpulkan kunci yang tersebar di gedung ini. Kalau sudah lengkap, " +
        "pakai Forsaken Clock. Jam itu akan membawamu ke gedung berikutnya. " +
        "Ada empat gedung: Laboratorium ini, lalu Gedung E, F, dan G. " +
        "Selesaikan semuanya. Hanya itu jalan keluar dari Forsaken Hour.";

    const string Pertama =
        "Selamat malam. Maaf, Anda tidak seharusnya ada di sini. Gedung ini sudah ditutup, " +
        "dan malam ini tidak akan berakhir dengan sendirinya. Dengarkan baik-baik. " + Inti +
        " Barang yang kau bawa ikut ke gedung berikutnya. Tapi makhluk di sana akan lebih cepat dan lebih peka.";

    const string Kembali =
        "Kau lagi. Ya, ya, aku ingat. Aku tidak punya kabar baru. " + Inti +
        " Sudah, jangan lama-lama di sini.";

    const string SoalGelap =
        "Gedung ini gelap. Lampunya mati semua. Panel lampu ada di tiap lantai. " +
        "Menyalakannya tidak mudah, dan tidak semua orang bisa. Cahaya tidak bertahan lama. " +
        "Kalau panel sudah padam, lampu ikut padam.";

    const string SoalSanity =
        "Pikiranmu akan goyah kalau terlalu lama di gelap. Lama-lama kau tidak bisa membedakan " +
        "nyata dan bukan. Kalau sanity-mu habis, kau selesai. Berdirilah di bawah lampu yang menyala " +
        "untuk pulih. Obat penenang juga membantu. Cari di tempat orang biasa menyimpan barang.";

    const string SoalKontaminasi =
        "Ada udara busuk yang keluar dari makhluk itu. Dan dari tempat tertentu di gedung ini. " +
        "Kalau kau menghirupnya terlalu lama, tubuhmu tidak akan tahan. Jauhi mereka. " +
        "Cairan pembersih bisa mengurangi racunnya. Simpan satu kalau kau menemukannya.";

    string pembuka;

    protected override void Mulai()
    {
        bool pernah = PlayerPrefs.GetInt(KunciSimpan, 0) == 1;
        PlayerPrefs.SetInt(KunciSimpan, 1);
        PlayerPrefs.Save();

        pembuka = pernah ? Kembali : Pertama;
        Menu();
    }

    void Menu()
    {
        var p = new List<PilihanDialog>
        {
            new PilihanDialog("Soal gelap",       () => Topik(SoalGelap)),
            new PilihanDialog("Soal sanity",      () => Topik(SoalSanity)),
            new PilihanDialog("Soal kontaminasi", () => Topik(SoalKontaminasi)),
            new PilihanDialog("Aku mengerti",     DialogUI.Tutup)
        };
        DialogUI.Tampil(namaNpc, pembuka, p);
    }

    void Topik(string teks)
    {
        var p = new List<PilihanDialog>
        {
            new PilihanDialog("Kembali",      Menu),
            new PilihanDialog("Aku mengerti", DialogUI.Tutup)
        };
        DialogUI.Tampil(namaNpc, teks, p);
    }
}