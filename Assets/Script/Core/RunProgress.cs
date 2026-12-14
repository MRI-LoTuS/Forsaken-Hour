// Urutan gedung dalam satu run: Labter, lalu Gedung E, F, G.
public static class RunProgress
{
    public static readonly string[] Urutan = { "Labter", "GedungE", "GedungF", "GedungG" };

    public static int Indeks { get; private set; }
    public static int Level { get { return Indeks + 1; } }
    public static bool Terakhir { get { return Indeks >= Urutan.Length - 1; } }
    public static string SceneSekarang { get { return Urutan[Indeks]; } }
    public static string SceneAwal { get { return Urutan[0]; } }

    // Kunci dari gedung yang sudah selesai. Dipakai untuk hadiah akhir run.
    public static int KunciSebelumnya { get; private set; }

    public static void Mulai()
    {
        Indeks = 0;
        KunciSebelumnya = 0;
        Inventory.Kosongkan();
    }

    public static void Lanjut(int kunciGedungIni)
    {
        KunciSebelumnya += kunciGedungIni;
        if (Indeks < Urutan.Length - 1) Indeks++;
    }
}