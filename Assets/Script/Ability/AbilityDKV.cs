using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Ability DKV: klik kanan = nyalakan atau matikan kamera.
// Night vision HANYA aktif saat kamera menyala: ambient teal + lampu di kamera + tint UI.
// Memakai daya dari SumberBaterai (FR-27, FR-28).
public class AbilityDKV : AbilityBase
{
    [Header("Baterai")]
    [SerializeField] float pengurangPerDetik = 5f;     // FR-28

    [Header("Efek Night Vision")]
    [Tooltip("Warna ambient scene saat kamera menyala. Naikkan bila masih gelap.")]
    [SerializeField] Color warnaAmbient = new Color(0.20f, 0.65f, 0.60f);
    [SerializeField] Color warnaCahaya = new Color(0.50f, 1f, 0.90f);
    [SerializeField] float jangkauanCahaya = 25f;
    [SerializeField] float intensitasCahaya = 1.5f;
    [SerializeField] float kecepatanFade = 5f;

    SumberBaterai baterai;
    KameraDKVUI ui;
    Light cahaya;
    bool aktif;

    // Efek night vision: 0 = mati, 1 = penuh
    float kekuatan;
    bool efekTerpasang;
    AmbientMode modeAsli;
    Color ambientAsli;

    public bool Aktif { get { return aktif; } }

    protected override void SaatInisialisasi()
    {
        namaAbility = "Kamera Night Vision";
        cooldown = 0.4f;   // hanya penahan agar tidak di-spam

        baterai = SumberBaterai.Dapatkan(pemilik.gameObject);
        ui = Object.FindFirstObjectByType<KameraDKVUI>(FindObjectsInactive.Include);
        if (ui == null)
            Debug.LogWarning("AbilityDKV: KameraDKVUI tidak ada di scene. Jalankan Tools > Buat UI Kamera DKV.");

        // Lampu menempel di kamera pemain, mati sampai kamera dinyalakan
        var go = new GameObject("Cahaya Night Vision");
        go.transform.SetParent(pemilik.Kamera != null ? pemilik.Kamera.transform : pemilik.transform, false);
        cahaya = go.AddComponent<Light>();
        cahaya.type = LightType.Point;
        cahaya.color = warnaCahaya;
        cahaya.range = jangkauanCahaya;
        cahaya.intensity = 0f;
        cahaya.shadows = LightShadows.None;
        cahaya.enabled = false;
    }

    void OnDisable()
    {
        if (aktif) SetAktif(false);
        kekuatan = 0f;
        TerapkanEfek();
    }

    void OnDestroy()
    {
        kekuatan = 0f;
        TerapkanEfek();
        if (cahaya != null) Destroy(cahaya.gameObject);
    }

    // Tidak bisa dinyalakan bila baterai habis (FR-27). Mematikan selalu boleh.
    protected override bool ResourceCukup(out string alasan)
    {
        alasan = "";
        if (aktif) return true;
        if (baterai.Habis)
        {
            alasan = "Baterai habis, tekan R untuk isi ulang";
            return false;
        }
        return true;
    }

    protected override bool Eksekusi()
    {
        SetAktif(!aktif);
        return true;
    }

    protected override void Update()
    {
        base.Update();

        if (aktif)
        {
            baterai.Kurangi(pengurangPerDetik * Time.deltaTime);
            if (baterai.Habis)
            {
                SetAktif(false);
                pemilik.Pesan("Baterai habis");
            }
        }

        // Isi ulang dengan R
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame
            && !PauseMenu.isPaused && !Inventory.terbuka)
        {
            string pesan;
            baterai.IsiUlang(pemilik.InventoryPemain, out pesan);
            pemilik.Pesan(pesan);
        }

        // Fade efek masuk dan keluar
        kekuatan = Mathf.MoveTowards(kekuatan, aktif ? 1f : 0f, kecepatanFade * Time.unscaledDeltaTime);
        TerapkanEfek();

        if (ui != null)
        {
            int cadangan = pemilik.InventoryPemain != null ? pemilik.InventoryPemain.Jumlah(baterai.NamaItem) : 0;
            ui.Perbarui(baterai.Pecahan, baterai.Persen, cadangan);
        }
    }

    // Ambient dan lampu dihitung dari 'kekuatan'. Pada 0, semua kembali seperti semula.
    void TerapkanEfek()
    {
        if (kekuatan > 0f)
        {
            if (!efekTerpasang)
            {
                efekTerpasang = true;
                modeAsli = RenderSettings.ambientMode;
                ambientAsli = RenderSettings.ambientLight;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(ambientAsli, warnaAmbient, kekuatan);
            if (cahaya != null)
            {
                cahaya.enabled = true;
                cahaya.intensity = intensitasCahaya * kekuatan;
            }
        }
        else if (efekTerpasang)
        {
            efekTerpasang = false;
            RenderSettings.ambientMode = modeAsli;
            RenderSettings.ambientLight = ambientAsli;
            if (cahaya != null) cahaya.enabled = false;
        }
    }

    void SetAktif(bool nilai)
    {
        aktif = nilai;
        if (ui != null) ui.Tampil(nilai);   // animasi kamera menyusul di sprint berikutnya
    }

    public override string TeksStatus()
    {
        return (aktif ? "ON " : "OFF ") + baterai.Persen + "%";
    }
}