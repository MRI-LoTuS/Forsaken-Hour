using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Settings yang dibuka dari menu Pause. Tidak butuh objek di scene.
public class PengaturanDiGame : ISettingsHost
{
    static PengaturanDiGame aktif;
    public static bool Terbuka { get { return aktif != null; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { aktif = null; }

    bool kotor;
    Action saatTutup;
    GameObject fokusSebelumnya;

    public static void Buka(Action saatTutup = null)
    {
        if (aktif != null) return;
        aktif = new PengaturanDiGame();
        aktif.saatTutup = saatTutup;
        if (EventSystem.current != null)
            aktif.fokusSebelumnya = EventSystem.current.currentSelectedGameObject;
        SettingsUI.Tampil(aktif, 92);   // di atas Pause (90), di bawah Konfirmasi (95)
    }

    public static void Tutup()
    {
        if (aktif != null) aktif.Kembali();
    }

    public bool BolehResetProfil { get { return false; } }

    public void Tandai() { kotor = true; }

    public void ResetPengaturan()
    {
        KonfirmasiUI.Buka("Reset pengaturan?",
            "Volume, sensitivitas, grafis, dan aksesibilitas kembali ke bawaan.",
            "Reset", () =>
            {
                SettingsService.KembalikanBawaan(ProfileService.Current);
                kotor = false;
                ProfileService.Simpan();
                SettingsService.TerapkanSemua();
                SettingsUI.SegarkanSemua();
            }, "Batal");
    }

    public void ResetProfil() { }   // tidak tersedia di dalam game

    public void Kembali()
    {
        if (aktif != this) return;
        aktif = null;

        SettingsUI.Sembunyi();
        if (kotor) { kotor = false; ProfileService.Simpan(); }

        // Kembalikan fokus ke tombol Pause yang tadi terpilih
        if (EventSystem.current != null && fokusSebelumnya != null && fokusSebelumnya.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(fokusSebelumnya);

        if (saatTutup != null) saatTutup();
    }
}