using System.Collections.Generic;
using UnityEngine;

// Satpam Labter. Memberi petunjuk cara keluar dari Forsaken Hour.
// Petunjuk selalu sama. Gaya bicara pertama kali berbeda dari kali berikutnya.
public class NpcSatpam : NpcBase
{
    const string KunciSimpan = "FH_SatpamPernahBicara";

    const string Inti =
        "Kumpulkan kunci yang tersebar di gedung ini. Kalau sudah lengkap, " +
        "pakai Forsaken Clock. Menyelesaikan permainan adalah satu-satunya jalan keluar dari Forsaken Hour.";

    const string Pertama =
        "Selamat malam. Maaf, Anda tidak seharusnya ada di sini. Gedung ini sudah ditutup, " +
        "dan malam ini tidak akan berakhir dengan sendirinya. Dengarkan baik-baik. " + Inti;

    const string Kembali =
        "Kau lagi. Ya, ya, aku ingat. Aku tidak punya kabar baru. " + Inti + " Sudah, jangan lama-lama di sini.";

    protected override void Mulai()
    {
        bool pernah = PlayerPrefs.GetInt(KunciSimpan, 0) == 1;
        PlayerPrefs.SetInt(KunciSimpan, 1);
        PlayerPrefs.Save();
        Tampilkan(pernah ? Kembali : Pertama);
    }

    void Tampilkan(string teks)
    {
        var p = new List<PilihanDialog>
        {
            new PilihanDialog("Ulangi petunjuknya", () => Tampilkan(teks)),
            new PilihanDialog("Aku mengerti", DialogUI.Tutup)
        };
        DialogUI.Tampil(namaNpc, teks, p);
    }
}