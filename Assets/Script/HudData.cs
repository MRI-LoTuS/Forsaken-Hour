using System;

// Data yang ditampilkan HUD. Sistem lain mengisi, HUD membaca.
public static class HudData
{
    public static string Prompt = "";            // diisi Interactor
    public static string PromptNpc = "";         // diisi NpcBase
    public static string Lokasi = "GEDUNG A";
    public static int Lantai = 1;                // 0 = sembunyikan teks lantai
    public static int CurrencyTambahan;          // currency kecil yang dikumpulkan di dalam gedung
    public static string ObjektifPaksa = "";     // kosong = otomatis dari KeyManager
    public static bool JamTampil = true;
    public static float MenitPerDetik = 1f / 6f; // jam dalam game: 1 menit tiap 6 detik

    public static event Action<string, float> OnNotif;

    public static void Notif(string teks, float durasi = 2.5f)
    {
        if (OnNotif != null) OnNotif(teks, durasi);
    }

    public static void Reset()
    {
        Prompt = "";
        PromptNpc = "";
        CurrencyTambahan = 0;
        ObjektifPaksa = "";
    }
}