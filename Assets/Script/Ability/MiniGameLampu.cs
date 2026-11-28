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

    GUIStyle gayaJudul, gayaTeks, gayaTombol;

    public void Atur(AbilityController p) { pemilik = p; }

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

    void Tekan(int i)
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

    void Batal()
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

    void OnGUI()
    {
        if (!Aktif) return;

        if (gayaJudul == null)
        {
            gayaJudul = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            gayaJudul.normal.textColor = new Color(0.92f, 0.9f, 0.82f);
            gayaTeks = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            gayaTeks.normal.textColor = new Color(0.8f, 0.85f, 0.85f);
            gayaTombol = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
        }

        Texture2D putih = Texture2D.whiteTexture;
        float lebar = 560f, tinggi = 400f;
        Rect kotak = new Rect((Screen.width - lebar) * 0.5f, (Screen.height - tinggi) * 0.5f, lebar, tinggi);

        bool baruSalah = Time.unscaledTime - kilatSalah < 0.3f;
        GUI.color = baruSalah ? new Color(0.3f, 0.05f, 0.08f, 0.96f) : new Color(0.04f, 0.06f, 0.08f, 0.96f);
        GUI.DrawTexture(kotak, putih);
        GUI.color = new Color(0.7f, 0.15f, 0.2f, 1f);
        GUI.DrawTexture(new Rect(kotak.x, kotak.y, kotak.width, 3f), putih);
        GUI.color = Color.white;

        GUI.Label(new Rect(kotak.x + 24f, kotak.y + 16f, lebar - 48f, 32f), "PANEL LAMPU", gayaJudul);

        string status = fase == Fase.Tampil
            ? "Hafalkan urutan sakelar..."
            : "Ulangi urutannya    " + Mathf.CeilToInt(sisaWaktu) + " dtk    Kesempatan " + (batasSalah - salah + 1);
        GUI.Label(new Rect(kotak.x + 24f, kotak.y + 56f, lebar - 48f, 28f), status, gayaTeks);

        float tinggiTombol = 84f, lebarTombol = 140f, celah = 20f;
        int kolom = 3;
        float xAwal = kotak.x + (lebar - (kolom * lebarTombol + (kolom - 1) * celah)) * 0.5f;
        float yAwal = kotak.y + 110f;

        GUI.enabled = fase == Fase.Input;
        for (int i = 0; i < jumlahSakelar; i++)
        {
            int baris = i / kolom, kol = i % kolom;
            Rect r = new Rect(xAwal + kol * (lebarTombol + celah), yAwal + baris * (tinggiTombol + celah), lebarTombol, tinggiTombol);

            bool nyalaDemo = fase == Fase.Tampil && sedangNyala
                             && urutan[Mathf.Min(indeksTampil, urutan.Length - 1)] == i;
            bool baruTekan = Time.unscaledTime - tekanWaktu < 0.15f && tekanIdx == i;
            bool nyala = nyalaDemo || baruTekan;

            GUI.backgroundColor = nyala ? new Color(0.95f, 0.9f, 0.55f) : new Color(0.35f, 0.4f, 0.42f);
            GUI.contentColor = nyala ? Color.black : Color.white;
            if (GUI.Button(r, (i + 1).ToString(), gayaTombol)) Tekan(i);
        }
        GUI.enabled = true;
        GUI.backgroundColor = Color.white;
        GUI.contentColor = Color.white;

        GUI.Label(new Rect(kotak.x + 24f, kotak.yMax - 52f, 320f, 28f), "Mouse atau tombol 1 - " + jumlahSakelar, gayaTeks);
        if (GUI.Button(new Rect(kotak.xMax - 24f - 120f, kotak.yMax - 52f, 120f, 36f), "Batal")) Batal();
    }
}