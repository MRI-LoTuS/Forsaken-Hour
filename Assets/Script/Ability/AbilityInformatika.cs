using UnityEngine;
using UnityEngine.InputSystem;

// Ability Informatika: klik kanan = buka atau tutup laptop CCTV.
// - Pemain berhenti sepenuhnya (gerak dan kamera) selama laptop dibuka.
// - Layar CCTV memenuhi layar game. Q/E atau panah kiri/kanan = ganti kamera.
// - Kamera yang bisa diakses diacak tiap run (FR-24). Membawa laptop memperlambat gerak (FR-25).
public class AbilityInformatika : AbilityBase
{
    enum Fase { Tutup, Membuka, Menonton, Menutup }

    [Header("Kecepatan (FR-25)")]
    [SerializeField, Range(0.3f, 1f)] float pengaliBawa = 0.85f;

    [Header("Layar")]
    [SerializeField] int lebarRT = 1280;
    [SerializeField] int tinggiRT = 720;

    [Header("Model 3D (opsional)")]
    [SerializeField] LaptopViewmodel prefabViewmodel;   // Assets/Laptop/LaptopViewmodel.prefab

    [Header("Suara (opsional)")]
    [SerializeField] AudioClip suaraKlik;     // ability_informatika_laptop_click_01..03
    [SerializeField] AudioClip suaraCctv;     // dipakai saat ganti kamera; kosong = suaraKlik

    Fase fase = Fase.Tutup;
    int indeks;
    RenderTexture rt;
    Texture2D derau, vignette;
    LaptopViewmodel viewmodel;
    float waktuGanti = -10f;
    GUIStyle gayaTeks;

    public bool Terbuka { get { return fase == Fase.Menonton; } }

    protected override void SaatInisialisasi()
    {
        namaAbility = "Laptop CCTV";
        cooldown = 0.4f;
        playerMovement.PengaliKecepatan = pengaliBawa;     // FR-25: laptop dibawa terus

        rt = new RenderTexture(lebarRT, tinggiRT, 16);
        derau = new Texture2D(96, 54, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        vignette = BuatVignette();

        if (prefabViewmodel != null && pemilik.Kamera != null)
        {
            viewmodel = Instantiate(prefabViewmodel, pemilik.Kamera.transform);
            viewmodel.transform.localPosition = Vector3.zero;
            viewmodel.transform.localRotation = Quaternion.identity;
            pemilik.Kamera.nearClipPlane = Mathf.Min(pemilik.Kamera.nearClipPlane, 0.05f);
        }
    }

    void OnDisable()
    {
        if (fase != Fase.Tutup) SelesaiTutup();
    }

    void OnDestroy()
    {
        playerMovement.PengaliKecepatan = 1f;
        if (rt != null) rt.Release();
    }

    protected override bool ResourceCukup(out string alasan)
    {
        alasan = "";
        if (fase == Fase.Membuka || fase == Fase.Menutup) { alasan = "Laptop sedang bergerak"; return false; }
        if (fase == Fase.Menonton) return true;
        if (CctvPengatur.Aktif.Count == 0)
        {
            alasan = "Tidak ada kamera CCTV yang bisa diakses";
            return false;
        }
        return true;
    }

    protected override bool Eksekusi()
    {
        if (fase == Fase.Tutup) Buka();
        else if (fase == Fase.Menonton) Tutup();
        return true;
    }

    // ---------- alur buka dan tutup ----------

    void Buka()
    {
        fase = Fase.Membuka;
        KunciPemain(true);                                   // berhenti sepenuhnya
        indeks = Mathf.Clamp(indeks, 0, CctvPengatur.Aktif.Count - 1);
        PilihKamera(indeks);                                 // kamera mulai merender ke RT
        Bunyi(suaraKlik);

        if (viewmodel != null) viewmodel.Buka(rt, SaatLayarHidup);
        else SaatLayarHidup();
    }

    void SaatLayarHidup()
    {
        fase = Fase.Menonton;
        waktuGanti = Time.unscaledTime;                      // derau sesaat saat layar penuh muncul
    }

    void Tutup()
    {
        fase = Fase.Menutup;
        foreach (var c in CctvPengatur.Aktif) c.Berhenti();
        Bunyi(suaraKlik);

        if (viewmodel != null) viewmodel.Tutup(SelesaiTutup);
        else SelesaiTutup();
    }

    void SelesaiTutup()
    {
        foreach (var c in CctvPengatur.Aktif) c.Berhenti();
        fase = Fase.Tutup;
        KunciPemain(false);
        playerMovement.PengaliKecepatan = pengaliBawa;
    }

    void KunciPemain(bool kunci)
    {
        // Memakai daftar yang sama dengan mini-game lampu: Inventory.scriptDimatikan (gerak dan kamera)
        var inv = pemilik.InventoryPemain;
        if (inv == null || inv.scriptDimatikan == null) return;
        foreach (var s in inv.scriptDimatikan)
            if (s != null) s.enabled = !kunci;
    }

    void PilihKamera(int i)
    {
        int n = CctvPengatur.Aktif.Count;
        if (n == 0) return;
        foreach (var c in CctvPengatur.Aktif) c.Berhenti();
        indeks = ((i % n) + n) % n;
        CctvPengatur.Aktif[indeks].Tonton(rt);
    }

    protected override void Update()
    {
        base.Update();
        if (fase != Fase.Menonton || PauseMenu.isPaused) return;

        var kb = Keyboard.current;
        if (kb == null) return;
        int arah = 0;
        if (kb.eKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) arah = 1;
        if (kb.qKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) arah = -1;
        if (arah != 0)
        {
            PilihKamera(indeks + arah);
            waktuGanti = Time.unscaledTime;                  // layar berpindah: derau sesaat
            Bunyi(suaraCctv != null ? suaraCctv : suaraKlik);
        }
    }

    void Bunyi(AudioClip c)
    {
        if (c != null) AudioSource.PlayClipAtPoint(c, pemilik.Kamera != null ? pemilik.Kamera.transform.position : transform.position);
    }

    public override string TeksStatus()
    {
        return (fase == Fase.Menonton ? "LAPTOP ON " : "laptop ") + CctvPengatur.Aktif.Count + " kamera";
    }

    // ---------- tampilan layar penuh (tanpa aset, lewat OnGUI) ----------

    void OnGUI()
    {
        if (fase != Fase.Menonton || CctvPengatur.Aktif.Count == 0) return;

        float W = Screen.width, H = Screen.height;
        var penuh = new Rect(0, 0, W, H);
        Color lama = GUI.color;

        if (gayaTeks == null)
            gayaTeks = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        int ukuran = Mathf.RoundToInt(H * 0.032f);
        gayaTeks.fontSize = ukuran;

        // gambar kamera, atau derau saat berpindah
        GUI.color = Color.white;
        if (Time.unscaledTime - waktuGanti < 0.25f) GambarDerau(penuh);
        else GUI.DrawTexture(penuh, rt, ScaleMode.ScaleAndCrop, false);

        // garis scan dan vignette
        GUI.color = new Color(0f, 0f, 0f, 0.16f);
        for (float y = 0; y < H; y += 4f)
            GUI.DrawTexture(new Rect(0, y, W, 1.5f), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, 0.85f);
        GUI.DrawTexture(penuh, vignette, ScaleMode.StretchToFill, true);

        // teks
        var c = CctvPengatur.Aktif[indeks];
        float m = H * 0.04f;
        GUI.color = new Color(0.85f, 1f, 0.9f);
        GUI.Label(new Rect(m, m, W * 0.6f, ukuran * 1.6f), "CAM " + (indeks + 1).ToString("00") + "   " + c.NamaLokasi.ToUpper(), gayaTeks);

        if (((int)(Time.unscaledTime * 1.5f) % 2) == 0)
        {
            GUI.color = new Color(1f, 0.2f, 0.2f);
            GUI.Label(new Rect(W - m - ukuran * 5f, m, ukuran * 5f, ukuran * 1.6f), "● REC", gayaTeks);
        }

        GUI.color = new Color(0.85f, 1f, 0.9f);
        int dtk = (int)Time.time;
        GUI.Label(new Rect(m, H - m - ukuran * 1.6f, W * 0.3f, ukuran * 1.6f),
                  (dtk / 3600).ToString("00") + ":" + (dtk / 60 % 60).ToString("00") + ":" + (dtk % 60).ToString("00"), gayaTeks);

        var tengah = new GUIStyle(gayaTeks) { alignment = TextAnchor.MiddleRight };
        GUI.Label(new Rect(W * 0.35f, H - m - ukuran * 1.6f, W * 0.65f - m, ukuran * 1.6f),
                  "Q / E  ganti kamera   (" + (indeks + 1) + "/" + CctvPengatur.Aktif.Count + ")      Klik kanan  tutup laptop", tengah);
        GUI.color = lama;
    }

    void GambarDerau(Rect r)
    {
        var px = derau.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            byte v = (byte)Random.Range(30, 200);
            px[i] = new Color32(v, v, v, 255);
        }
        derau.SetPixels32(px);
        derau.Apply();
        GUI.DrawTexture(r, derau, ScaleMode.StretchToFill, false);
    }

    static Texture2D BuatVignette()
    {
        const int w = 128, h = 72;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                float a = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.6f) / 0.9f);
                t.SetPixel(x, y, new Color(0f, 0f, 0f, a * 0.8f));
            }
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }
}