using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TangkapManager : MonoBehaviour
{
    public static TangkapManager Instance { get; private set; }
    public static bool selesai { get; private set; }
    public static string Alasan = "";

    [SerializeField] GameObject panelTertangkap;
    [SerializeField] TMP_Text teksHadiah;
    [SerializeField] MonoBehaviour[] scriptDimatikan;   // skrip gerak dan kamera
    [SerializeField] string menuScene = "MainMenu";

    void Awake()
    {
        Instance = this;
        selesai = false;
        Alasan = "";
        RunSelesai.Reset();
        if (panelTertangkap != null) panelTertangkap.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Tangkap()
    {
        Debug.Log("[Tangkap] dipanggil. selesai=" + selesai + ", clock=" + ForsakenClock.selesai);
        if (selesai || ForsakenClock.selesai) return;
        selesai = true;
        Debug.Log("[Tangkap] mulai proses");
        DirectorAI.CatatKekalahan();
        Debug.Log("[Tangkap] Director dicatat");

        var hasil = RunSelesai.Akhiri(false);

        VarianAkhir varian = VarianAkhir.Tertangkap;
        string deskripsi = "Stalker menemukanmu sebelum sempat bersembunyi.";
        if (Alasan.StartsWith("Sanity habis"))
        {
            varian = VarianAkhir.SanityHabis;
            deskripsi = "Pikiranmu runtuh dalam kegelapan.";
        }
        else if (Alasan.StartsWith("Contamination penuh"))
        {
            varian = VarianAkhir.Kontaminasi;
            deskripsi = "Racun sudah menguasai tubuhmu.";
        }

        foreach (var s in scriptDimatikan)
            if (s != null) s.enabled = false;

        if (panelTertangkap != null) panelTertangkap.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Panggil sebelum timeScale = 0, supaya waktu bertahan terbaca
        HasilRunUI.Munculkan(varian, hasil, deskripsi, Ulangi, KeMenuUtama);

        Time.timeScale = 0f;
    }

    // OnClick tombol Ulangi
    public void Ulangi()
    {
        Time.timeScale = 1f;
        RunProgress.Mulai();
        SceneManager.LoadScene(RunProgress.SceneAwal);
    }

    // OnClick tombol Menu Utama
    public void KeMenuUtama()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
    public void KalahKarena(string alasan)
    {
        Alasan = alasan;
        Tangkap();
    }
}