using UnityEngine;

public class SettingsPanel : MenuPanel, ISettingsHost
{
    public bool BolehResetProfil { get { return true; } }

    public void Kembali()
    {
        if (MenuNavigator.Instance != null) MenuNavigator.Instance.Kembali();
    }

    bool kotor;

    void OnEnable()
    {
        SembunyikanUILama();
        SettingsUI.Tampil(this);
    }

    void OnDisable()
    {
        SettingsUI.Sembunyi();
        SimpanKalauBerubah();
    }

    // Dipanggil SettingsUI saat ada nilai berubah
    public void Tandai() { kotor = true; }

    void SimpanKalauBerubah()
    {
        if (!kotor) return;
        kotor = false;
        ProfileService.Simpan();
    }

    void SembunyikanUILama()
    {
        foreach (Transform anak in transform)
        {
            if (anak.GetComponentInChildren<ConfirmDialog>(true) != null) continue;
            anak.gameObject.SetActive(false);
        }
    }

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

    public void ResetProfil()
    {
        KonfirmasiUI.Buka("Reset seluruh profil?",
            "Currency, prodi, dan kosmetik akan hilang. Tindakan ini tidak bisa dibatalkan.",
            "Reset", () =>
            {
                kotor = false;
                ProfileService.ResetProfil();
                SettingsService.TerapkanSemua();
                if (MenuNavigator.Instance != null) MenuNavigator.Instance.KeUtama();
            }, "Batal");
    }
}