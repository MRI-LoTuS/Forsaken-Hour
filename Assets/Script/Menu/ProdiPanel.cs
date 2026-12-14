using UnityEngine;
using UnityEngine.SceneManagement;

public class ProdiPanel : MenuPanel
{
    [SerializeField] string namaSceneGame = "gedung";

    [Header("Tujuan")]
    [SerializeField] MenuPanel panelShop;
    [SerializeField] MenuPanel panelTampilan;

    public bool AdaPanelTampilan { get { return panelTampilan != null; } }

    void OnEnable()
    {
        SembunyikanUILama();
        ProfileService.OnBerubah += Segarkan;
        ProdiUI.Tampil(this);
    }

    void OnDisable()
    {
        ProfileService.OnBerubah -= Segarkan;
        ProdiUI.Sembunyi();
    }

    void Segarkan() { ProdiUI.Segarkan(); }

    void SembunyikanUILama()
    {
        foreach (Transform anak in transform)
        {
            if (anak.GetComponentInChildren<ConfirmDialog>(true) != null) continue;
            anak.gameObject.SetActive(false);
        }
    }

    // Klik atau Enter pada kartu
    public void PilihKartu(ProdiData d)
    {
        if (d == null) return;

        if (ProfileService.ProdiTerbuka(d.id))
        {
            ProfileService.PilihProdi(d.id);     // memicu Segarkan lewat OnBerubah
        }
        else if (MenuNavigator.Instance != null && panelShop != null)
        {
            MenuNavigator.Instance.Buka(panelShop);
        }
        else
        {
            KonfirmasiUI.Buka("Prodi terkunci",
                "Buka prodi ini di Shop dengan " + d.hargaUnlock + " currency.", "OK", null, null);
        }
    }

    public void BukaTampilan()
    {
        if (MenuNavigator.Instance != null && panelTampilan != null)
            MenuNavigator.Instance.Buka(panelTampilan);
    }

    public void Kembali()
    {
        if (MenuNavigator.Instance != null) MenuNavigator.Instance.Kembali();
    }

    public void Mulai()
    {
        GameSession.MulaiRun();

        if (GameSession.ProdiAktif == null)
        {
            KonfirmasiUI.Buka("Belum ada prodi",
                "Pilih prodi yang terbuka dulu.", "OK", null, null);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(RunProgress.SceneSekarang);
    }
}