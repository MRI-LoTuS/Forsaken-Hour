using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Ability DKV: klik kanan = nyalakan atau matikan kamera.
// Night vision HANYA aktif saat kamera menyala. Efeknya: Volume post-processing (bobot 0..1)
// + ambient + lampu sorot di kamera. Memakai daya dari SumberBaterai (FR-27, FR-28).
public class AbilityDKV : AbilityBase
{
    [Header("Baterai")]
    [SerializeField] float pengurangPerDetik = 5f;     // FR-28

    [Header("Volume Night Vision (URP)")]
    [Tooltip("Kosongkan untuk memakai profil bawaan dari kode. Isi bila ingin profil buatan sendiri.")]
    [SerializeField] VolumeProfile profilKustom;
    [SerializeField] bool nyalakanPostProcessingSaatAktif = true;
    [SerializeField] Color warnaFilter = new Color(0.55f, 1f, 0.72f);
    [SerializeField] float eksposur = 1.0f;
    [SerializeField] float kontras = 15f;
    [Range(-100f, 0f)][SerializeField] float saturasi = -70f;
    [Range(0f, 1f)][SerializeField] float vignetteIntensitas = 0.45f;
    [Range(0f, 3f)][SerializeField] float bloomIntensitas = 0.8f;

    [Header("Ambient")]
    [SerializeField] Color warnaAmbient = new Color(0.16f, 0.26f, 0.24f);

    [Header("Lampu Sorot")]
    [SerializeField] Color warnaCahaya = new Color(0.55f, 1f, 0.80f);
    [SerializeField] float intensitasCahaya = 3f;
    [SerializeField] float jangkauanCahaya = 28f;
    [SerializeField] float sudutLuar = 85f;
    [SerializeField] float sudutDalam = 35f;

    [SerializeField] float kecepatanFade = 5f;

    SumberBaterai baterai;
    KameraDKVUI ui;
    Light cahaya;
    Volume volume;
    VolumeProfile profilRuntime;
    UniversalAdditionalCameraData dataKamera;
    bool aktif;

    // Efek night vision: 0 = mati, 1 = penuh
    float kekuatan;
    bool efekTerpasang;
    AmbientMode modeAsli;
    Color ambientAsli;
    bool postProcessingAsli;

    public bool Aktif { get { return aktif; } }

    protected override void SaatInisialisasi()
    {
        namaAbility = "Kamera Night Vision";
        cooldown = 0.4f;   // hanya penahan agar tidak di-spam

        baterai = SumberBaterai.Dapatkan(pemilik.gameObject);
        ui = Object.FindFirstObjectByType<KameraDKVUI>(FindObjectsInactive.Include);
        if (ui == null)
            Debug.LogWarning("AbilityDKV: KameraDKVUI tidak ada di scene. Jalankan Tools > Buat UI Kamera DKV.");

        if (pemilik.Kamera != null)
            dataKamera = pemilik.Kamera.GetUniversalAdditionalCameraData();

        BuatVolume();
        BuatLampu();
    }

    void BuatVolume()
    {
        VolumeProfile profil = profilKustom;
        if (profil == null)
        {
            profilRuntime = ScriptableObject.CreateInstance<VolumeProfile>();
            profilRuntime.name = "Profil Night Vision (runtime)";

            var warna = profilRuntime.Add<ColorAdjustments>(false);
            warna.postExposure.Override(eksposur);
            warna.contrast.Override(kontras);
            warna.saturation.Override(saturasi);
            warna.colorFilter.Override(warnaFilter);

            var vignette = profilRuntime.Add<Vignette>(false);
            vignette.color.Override(Color.black);
            vignette.intensity.Override(vignetteIntensitas);
            vignette.smoothness.Override(0.6f);

            var bloom = profilRuntime.Add<Bloom>(false);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(bloomIntensitas);

            profil = profilRuntime;
        }

        var go = new GameObject("Volume Night Vision");
        go.transform.SetParent(transform, false);
        volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100f;
        volume.weight = 0f;
        volume.sharedProfile = profil;
    }

    void BuatLampu()
    {
        // Lampu sorot menempel di kamera pemain, menyorot ke arah pandang. Mati sampai kamera dinyalakan.
        var go = new GameObject("Cahaya Night Vision");
        go.transform.SetParent(pemilik.Kamera != null ? pemilik.Kamera.transform : pemilik.transform, false);
        cahaya = go.AddComponent<Light>();
        cahaya.type = LightType.Spot;
        cahaya.color = warnaCahaya;
        cahaya.range = jangkauanCahaya;
        cahaya.spotAngle = sudutLuar;
        cahaya.innerSpotAngle = sudutDalam;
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
        if (profilRuntime != null) Destroy(profilRuntime);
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

    // Volume, ambient, dan lampu dihitung dari 'kekuatan'. Pada 0, semua kembali seperti semula.
    void TerapkanEfek()
    {
        if (kekuatan > 0f)
        {
            if (!efekTerpasang)
            {
                efekTerpasang = true;
                modeAsli = RenderSettings.ambientMode;
                ambientAsli = RenderSettings.ambientLight;
                if (dataKamera != null)
                {
                    postProcessingAsli = dataKamera.renderPostProcessing;
                    if (nyalakanPostProcessingSaatAktif) dataKamera.renderPostProcessing = true;
                }
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(ambientAsli, warnaAmbient, kekuatan);
            if (volume != null) volume.weight = kekuatan;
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
            if (volume != null) volume.weight = 0f;
            if (cahaya != null) cahaya.enabled = false;
            if (dataKamera != null && nyalakanPostProcessingSaatAktif)
                dataKamera.renderPostProcessing = postProcessingAsli;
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