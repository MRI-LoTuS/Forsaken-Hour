using UnityEngine;

public struct HasilRun
{
    public bool menang;
    public int kunci;
    public int dasar;
    public int bonusKunci;
    public int bonusMenang;
    public int total;
    public int saldo;

    public int exp;
    public int levelLama;
    public int levelBaru;

    public bool NaikLevel { get { return levelBaru > levelLama; } }

    public string Ringkasan()
    {
        return "Currency didapat: +" + total + "\n"
             + "Dasar: " + dasar + "\n"
             + "Kunci (" + kunci + "): " + bonusKunci + "\n"
             + (menang ? "Bonus menang: " + bonusMenang + "\n" : "")
             + "Saldo: " + saldo + "\n\n"
             + "EXP didapat: +" + exp + "\n"
             + (NaikLevel ? "LEVEL NAIK! " + levelLama + " > " + levelBaru + "\n" : "")
             + Progresi.Ringkas();
    }
}

// Satu-satunya tempat yang menghitung dan memberi hadiah akhir run (FR-13).
public static class RunSelesai
{
    public const int Dasar = 50;
    public const int PerKunci = 25;
    public const int BonusMenang = 150;

    public const int ExpDasar = 30;
    public const int ExpPerKunci = 20;
    public const int ExpMenang = 120;
    public const int ExpGedungBaru = 50;

    public static int GedungSaatIni { get { return RunProgress.Level; } }   // naik saat gedung lain dibuat

    static bool sudah;
    static HasilRun hasil;

    public static void Reset()
    {
        sudah = false;
        hasil = default(HasilRun);
    }

    // Aman dipanggil berkali-kali: hadiah hanya diberikan sekali per run
    public static HasilRun Akhiri(bool menang)
    {
        if (sudah) return hasil;
        sudah = true;

        int kunci = RunProgress.KunciSebelumnya
          + (KeyManager.Instance != null ? KeyManager.Instance.Terkumpul : 0);
        var profil = ProfileService.Current;

        bool gedungBaru = GedungSaatIni > profil.gedungTerjauh;

        hasil = new HasilRun
        {
            menang = menang,
            kunci = kunci,
            dasar = Dasar,
            bonusKunci = kunci * PerKunci,
            bonusMenang = menang ? BonusMenang : 0,
            levelLama = Progresi.Level(profil.exp)
        };
        hasil.total = hasil.dasar + hasil.bonusKunci + hasil.bonusMenang;
        hasil.exp = ExpDasar + kunci * ExpPerKunci
                  + (menang ? ExpMenang : 0)
                  + (gedungBaru ? ExpGedungBaru : 0);

        profil.gedungTerjauh = Mathf.Max(profil.gedungTerjauh, GedungSaatIni);
        profil.currency += hasil.total;
        profil.exp += hasil.exp;
        ProfileService.Simpan();                      // satu kali simpan ke JSON

        hasil.saldo = profil.currency;
        hasil.levelBaru = Progresi.Level(profil.exp);
        return hasil;
    }
}