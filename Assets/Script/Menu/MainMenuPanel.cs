using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuPanel : MenuPanel
{
    [SerializeField] string namaSceneGame = "gedung";

    [Header("Tujuan tombol (seret panel dari Hierarchy)")]
    [SerializeField] MenuPanel panelNewRun;     // Study Program / Pilih Prodi
    [SerializeField] MenuPanel panelShop;
    [SerializeField] MenuPanel panelSettings;
    [SerializeField] MenuPanel panelCredits;    // boleh kosong dulu

    [Header("UI lama (tidak dipakai lagi, boleh dikosongkan)")]
    [SerializeField] TMP_Text teksCurrency;
    [SerializeField] TMP_Text teksProdi;
    [SerializeField] TMP_Text teksLevel;

    public override void SaatDibuka()
    {
        PemberitahuUnlock.Periksa(panelShop);
    }

    void OnEnable()
    {
        SembunyikanUILama();
        ProfileService.OnBerubah += Segarkan;
        MainMenuUI.Tampil(this);
        Segarkan();
    }

    void OnDisable()
    {
        ProfileService.OnBerubah -= Segarkan;
        MainMenuUI.Sembunyi();
    }

    // Anak panel lama disembunyikan. ConfirmDialog tidak disentuh.
    void SembunyikanUILama()
    {
        foreach (Transform anak in transform)
        {
            if (anak.GetComponentInChildren<ConfirmDialog>(true) != null) continue;
            anak.gameObject.SetActive(false);
        }
    }

    void Segarkan()
    {
        MainMenuUI.Segarkan();
    }

    // ---------- Aksi tombol ----------
    public void BukaNewRun()
    {
        // Kalau panel New Run belum dihubungkan, langsung mulai
        if (panelNewRun == null) { Mulai(); return; }
        BukaPanel(panelNewRun, "New Run");
    }

    public void BukaShop() { BukaPanel(panelShop, "Shop"); }
    public void BukaSettings() { BukaPanel(panelSettings, "Settings"); }
    public void BukaCredits() { BukaPanel(panelCredits, "Credits"); }

    void BukaPanel(MenuPanel tujuan, string nama)
    {
        if (tujuan == null || MenuNavigator.Instance == null)
        {
            MainMenuUI.Pesan(nama + " belum dihubungkan di Inspector.");
            return;
        }
        MenuNavigator.Instance.Buka(tujuan);
    }

    public void Mulai()
    {
        GameSession.MulaiRun();

        if (GameSession.ProdiAktif == null)
        {
            KonfirmasiUI.Buka("Belum ada prodi",
                "Pilih prodi dulu di menu New Run.", "OK", null, null);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(namaSceneGame);
    }

    public void Keluar()
    {
        KonfirmasiUI.Buka("Keluar dari game?",
            "Progres sudah tersimpan otomatis.",
            "Keluar", KeluarGame.Keluar, "Batal");
    }
}