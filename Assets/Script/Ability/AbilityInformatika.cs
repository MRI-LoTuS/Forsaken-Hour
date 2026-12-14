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
    LaptopViewmodel viewmodel;
    float waktuGanti = -10f;
    StalkerAI stalker;
    Renderer[] stalkerRend;
    bool sudahCariStalker;

    public bool Terbuka { get { return fase == Fase.Menonton; } }

    protected override void SaatInisialisasi()
    {
        namaAbility = "Laptop CCTV";
        cooldown = 0.4f;
        playerMovement.PengaliKecepatan = pengaliBawa;     // FR-25: laptop dibawa terus

        rt = new RenderTexture(lebarRT, tinggiRT, 16);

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
        sudahCariStalker = false;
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
        CctvUI.Sembunyi();
        fase = Fase.Menutup;
        foreach (var c in CctvPengatur.Aktif) c.Berhenti();
        Bunyi(suaraKlik);

        if (viewmodel != null) viewmodel.Tutup(SelesaiTutup);
        else SelesaiTutup();
    }

    void SelesaiTutup()
    {
        CctvUI.Sembunyi();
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
        PerbaruiUi();
        if (fase != Fase.Menonton || PauseMenu.isPaused) return;

        var kb = Keyboard.current;
        if (kb == null) return;
        int arah = 0;
        if (kb.eKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) arah = 1;
        if (kb.qKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) arah = -1;
        if (arah != 0)
        {
            PilihKamera(indeks + arah);
            waktuGanti = Time.unscaledTime;
            Bunyi(suaraCctv != null ? suaraCctv : suaraKlik);
        }
    }

    void PerbaruiUi()
    {
        bool tampil = fase == Fase.Menonton && CctvPengatur.Aktif.Count > 0
                      && !TangkapManager.selesai && !ForsakenClock.selesai;
        if (!tampil) { CctvUI.Sembunyi(); return; }

        var c = CctvPengatur.Aktif[indeks];
        Rect kotak;
        bool deteksi = CariStalker(c, out kotak);
        CctvUI.Perbarui(c, rt, Time.unscaledTime - waktuGanti < 0.25f, deteksi, kotak);
    }

    // Stalker "terdeteksi" bila terlihat oleh kamera CCTV: di dalam frustum, dekat, dan tidak terhalang.
    bool CariStalker(CctvTitik c, out Rect vp)
    {
        vp = default(Rect);
        var cam = c.Kamera;
        if (cam == null) return false;

        if (!sudahCariStalker)
        {
            sudahCariStalker = true;
            stalker = FindFirstObjectByType<StalkerAI>();
            stalkerRend = stalker != null ? stalker.GetComponentsInChildren<Renderer>() : null;
        }
        if (stalker == null || stalkerRend == null || !stalker.gameObject.activeInHierarchy) return false;

        Bounds b = default(Bounds);
        bool ada = false;
        foreach (var r in stalkerRend)
        {
            if (r == null || !r.enabled) continue;
            if (!ada) { b = r.bounds; ada = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!ada) return false;

        Vector3 pos = cam.transform.position;
        if ((b.center - pos).sqrMagnitude > 40f * 40f) return false;

        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 sudut = b.center + Vector3.Scale(b.extents,
                new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            Vector3 v = cam.WorldToViewportPoint(sudut);
            if (v.z <= 0.1f) return false;
            x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x);
            y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
        }
        if (x1 < 0f || x0 > 1f || y1 < 0f || y0 > 1f) return false;

        RaycastHit hit;
        if (Physics.Linecast(pos, b.center, out hit) && !hit.transform.IsChildOf(stalker.transform)) return false;

        vp = new Rect(x0, y0, x1 - x0, y1 - y0);
        return true;
    }

    void Bunyi(AudioClip c)
    {
        if (c != null) AudioSource.PlayClipAtPoint(c, pemilik.Kamera != null ? pemilik.Kamera.transform.position : transform.position);
    }

    public override string TeksStatus()
    {
        return (fase == Fase.Menonton ? "LAPTOP ON " : "laptop ") + CctvPengatur.Aktif.Count + " kamera";
    }
}