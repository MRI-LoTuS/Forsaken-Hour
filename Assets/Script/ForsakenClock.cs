using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForsakenClock : MonoBehaviour
{
    public static bool selesai { get; private set; }

    public TMP_Text teksPesan;
    public GameObject panelMenang;
    [SerializeField] TMP_Text teksHadiah;
    public MonoBehaviour[] scriptDimatikan;
    public string menuScene = "MainMenu";
    public Renderer visual;
    public Color warnaMati = Color.gray;

    float timerPesan;

    void Start()
    {
        selesai = false;
        if (panelMenang != null) panelMenang.SetActive(false);
    }

    void Update()
    {
        if (timerPesan > 0f)
        {
            timerPesan -= Time.unscaledDeltaTime;
            if (timerPesan <= 0f && teksPesan != null) teksPesan.text = "";
        }
    }

    public string TeksPrompt()
    {
        KeyManager km = KeyManager.Instance;
        if (km == null || km.Lengkap) return "[F] Matikan Forsaken Clock";
        return "Forsaken Clock (terkunci " + km.Terkumpul + "/" + km.totalKunci + ")";
    }

    public void Interaksi()
    {
        if (selesai) return;

        KeyManager km = KeyManager.Instance;
        if (km != null && !km.Lengkap)
        {
            Pesan("Butuh " + (km.totalKunci - km.Terkumpul) + " kunci lagi");
            return;
        }

        Menang();
    }

    void Menang()
    {
        selesai = true;
        if (!RunProgress.Terakhir)
        {
            // Pindah ke gedung berikutnya. Hadiah baru diberikan di akhir run.
            int kunciIni = KeyManager.Instance != null ? KeyManager.Instance.Terkumpul : 0;
            RunProgress.Lanjut(kunciIni);
            Time.timeScale = 1f;
            SceneManager.LoadScene(RunProgress.SceneSekarang);
            return;
        }
        DirectorAI.CatatMenang();

        var hasil = RunSelesai.Akhiri(true);

        // Efek visual hanya untuk objek di scene, bukan aset prefab
        if (visual != null && visual.gameObject.scene.IsValid())
            visual.material.color = warnaMati;

        if (panelMenang != null) panelMenang.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        foreach (var s in scriptDimatikan)
            if (s != null) s.enabled = false;

        HasilRunUI.Munculkan(VarianAkhir.Menang, hasil,
            "Cahaya pertama menyentuh gerbang kampus ITK.",
            () =>
            {
                Time.timeScale = 1f;
                selesai = false;
                RunProgress.Mulai();
                SceneManager.LoadScene(RunProgress.SceneAwal);
            },
            KeMenuUtama);

        Time.timeScale = 0f;
    }

    public void KeMenuUtama()
    {
        Time.timeScale = 1f;
        selesai = false;
        SceneManager.LoadScene(menuScene);
    }

    void Pesan(string teks)
    {
        HudData.Notif(teks);
        if (teksPesan == null) return;
        teksPesan.text = teks;
        timerPesan = 2f;
    }
}