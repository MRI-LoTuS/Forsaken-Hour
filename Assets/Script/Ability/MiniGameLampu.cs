using UnityEngine;
using UnityEngine.InputSystem;

// Mini-game panel lampu (FR-21): hafalkan urutan sakelar yang menyala, lalu ulangi.
public class MiniGameLampu : MonoBehaviour
{
    public static bool Aktif { get; private set; }

    [Header("Aturan")]
    [SerializeField] int panjangUrutan = 4;
    [SerializeField] int jumlahSakelar = 6;
    [SerializeField] int batasSalah = 2;        // gagal bila salah lebih dari ini
    [SerializeField] float batasWaktu = 20f;    // detik, hanya saat giliran pemain
    [SerializeField] float lamaNyala = 0.55f;
    [SerializeField] float jedaNyala = 0.25f;

    enum Fase { Tampil, Input }

    AbilityController pemilik;
    PanelLampu panel;
    int[] urutan;
    Fase fase;
    int indeksTampil;
    float timerTampil;
    bool sedangNyala;
    int indeksInput;
    int salah;
    float sisaWaktu;
    float kilatSalah = -10f;
    float tekanWaktu = -10f;
    int tekanIdx = -1;

    public void Atur(AbilityController p) { pemilik = p; }
    // ---- data baca-saja untuk UI ----
    public bool Menampilkan { get { return fase == Fase.Tampil; } }
    public bool SedangNyala { get { return sedangNyala; } }
    public int IndeksTampil { get { return indeksTampil; } }
    public int IndeksInput { get { return indeksInput; } }
    public int Salah { get { return salah; } }
    public int BatasSalah { get { return batasSalah; } }
    public int JumlahSakelar { get { return jumlahSakelar; } }
    public int PanjangUrutan { get { return urutan != null ? urutan.Length : panjangUrutan; } }
    public float SisaWaktu { get { return sisaWaktu; } }
    public float BatasWaktu { get { return batasWaktu; } }
    public float KilatSalah { get { return kilatSalah; } }
    public float TekanWaktu { get { return tekanWaktu; } }
    public int TekanIdx { get { return tekanIdx; } }
    public PanelLampu Panel { get { return panel; } }
    public int NilaiUrutan(int i) { return (urutan != null && i >= 0 && i < urutan.Length) ? urutan[i] : 0; }

    void LateUpdate()
    {
        if (Aktif) MiniGameLampuUI.Perbarui(this);
        else MiniGameLampuUI.Sembunyi();
    }

    void Awake() { Aktif = false; }
    void OnDestroy() { Aktif = false; }

    public void Buka(PanelLampu p)
    {
        if (Aktif) return;

        panel = p;
        urutan = new int[panjangUrutan];
        for (int i = 0; i < urutan.Length; i++) urutan[i] = Random.Range(0, jumlahSakelar);

        salah = 0;
        sisaWaktu = batasWaktu;
        MulaiTampil();

        Aktif = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetPlayer(false);
    }

    void MulaiTampil()
    {
        fase = Fase.Tampil;
        indeksTampil = 0;
        indeksInput = 0;
        sedangNyala = false;
        timerTampil = 0.8f;
    }

    void Update()
    {
        if (!Aktif) return;

        // PauseMenu yang mengatur kursor dan skrip pemain saat dijeda, jadi di sini cukup menutup
        if (PauseMenu.isPaused || TangkapManager.selesai || ForsakenClock.selesai)
        {
            Bersihkan(false);
            return;
        }

        if (fase == Fase.Tampil)
        {
            timerTampil -= Time.deltaTime;
            if (timerTampil > 0f) return;

            if (sedangNyala)
            {
                sedangNyala = false;
                timerTampil = jedaNyala;
                indeksTampil++;
                if (indeksTampil >= urutan.Length)
                {
                    fase = Fase.Input;
                    indeksInput = 0;
                }
            }
            else
            {
                sedangNyala = true;
                timerTampil = lamaNyala;
            }
            return;
        }

        sisaWaktu -= Time.deltaTime;
        if (sisaWaktu <= 0f)
        {
            Selesai(false, "Waktu habis, panel korslet");
            return;
        }

        var kb = Keyboard.current;
        if (kb != null)
        {
            for (int i = 0; i < jumlahSakelar && i < 9; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Tekan(i);
        }
    }

    public void Tekan(int i)
    {
        if (!Aktif || fase != Fase.Input) return;

        tekanIdx = i;
        tekanWaktu = Time.unscaledTime;

        if (urutan[indeksInput] == i)
        {
            indeksInput++;
            if (indeksInput >= urutan.Length) Selesai(true, "");
        }
        else
        {
            salah++;
            kilatSalah = Time.unscaledTime;
            if (salah > batasSalah)
            {
                Selesai(false, "Terlalu banyak salah, panel korslet");
                return;
            }
            MulaiTampil();   // putar ulang urutan yang sama
        }
    }

    public void Batal()
    {
        Bersihkan(true);
    }

    void Selesai(bool menang, string alasan)
    {
        PanelLampu p = panel;
        Bersihkan(true);
        if (p == null) return;

        if (menang) p.Nyalakan();
        else p.Gagal(alasan);
    }

    void Bersihkan(bool pulihkanKontrol)
    {
        Aktif = false;
        panel = null;
        MiniGameLampuUI.Sembunyi();

        if (pulihkanKontrol)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SetPlayer(true);
        }
    }

    void SetPlayer(bool aktif)
    {
        var inv = pemilik != null ? pemilik.InventoryPemain : null;
        if (inv == null || inv.scriptDimatikan == null) return;
        foreach (var s in inv.scriptDimatikan)
            if (s != null) s.enabled = aktif;
    }

    
}