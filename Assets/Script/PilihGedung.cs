using UnityEngine;
using UnityEngine.SceneManagement;

// Memilih satu gedung acak untuk satu run.
public static class PemilihGedung
{
    static readonly string[] Daftar = { "Labter", "GedungE", "GedungF", "GedungG" };

    public static string Terakhir { get; private set; }

    public static void Muat()
    {
        string pilih = Daftar[Random.Range(0, Daftar.Length)];

        // Jangan pilih gedung yang sama dua kali berturut-turut.
        if (pilih == Terakhir)
            pilih = Daftar[(System.Array.IndexOf(Daftar, pilih) + 1) % Daftar.Length];

        Terakhir = pilih;
        SceneManager.LoadScene(pilih);
    }
}