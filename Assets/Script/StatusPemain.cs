using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sanity dan Contamination pemain. Membuat dirinya sendiri di scene yang punya TangkapManager.
public class StatusPemain : MonoBehaviour
{
    public static StatusPemain Instance { get; private set; }

    [Header("Nilai (0-100)")]
    public float sanity = 100f;
    public float kontaminasi = 0f;

    [Header("Sanity turun")]
    public float turunGelap = 0.6f;          // per detik, setelah jedaGelap
    public float jedaGelap = 4f;
    public float turunLihatStalker = 4f;     // per detik
    public float jarakLihatStalker = 18f;
    public float pengaliSembunyi = 0.5f;     // turun lebih lambat saat bersembunyi

    [Header("Sanity pulih")]
    public float pulihTerang = 1.5f;         // per detik
    public float ambangTerang = 0.3f;        // intensitas lampu minimal
    public bool hanyaZona = true;   // sanity pulih hanya di dalam ZonaTerang yang menyala

    [Header("Contamination")]
    public float naikDekatStalker = 3f;      // per detik, maksimal di jarak 0
    public float jarakMiasma = 6f;
    public float peluruhan = 0.15f;

    Transform pemain;
    Camera kamera;
    StalkerAI stalker;
    Light[] lampu = new Light[0];
    float timerCariLampu;
    float timerGelap;
    float kilat;
    bool kalah;

    // OnGUI
    Texture2D teksVinyet;
    Texture2D teksPutih;
    GUIStyle gayaLabel;
    float jedaKilatan;
    float sisaKilatan;

    // audio opsional (Resources/Sanity/...)
    AudioSource sumberLoop, sumberSekali;
    AudioClip klipJantung, klipBisikan, klipLangkah;
    float timerBisikan, timerLangkah;

    public float SanityPersen { get { return sanity / 100f; } }
    public float KontaminasiPersen { get { return kontaminasi / 100f; } }

    // ---------- Pembuatan otomatis ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= SaatSceneDimuat;
        SceneManager.sceneLoaded += SaatSceneDimuat;
    }

    static void SaatSceneDimuat(Scene s, LoadSceneMode m)
    {
        if (Instance != null) return;
        if (FindFirstObjectByType<TangkapManager>() == null) return;   // hanya scene gameplay
        new GameObject("StatusPemain").AddComponent<StatusPemain>();
    }

    void Awake()
    {
        Instance = this;
        BuatTekstur();
        SiapkanAudio();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- API untuk skrip lain ----------

    public static void Kejut(float jumlah)
    {
        if (Instance != null) Instance.KurangiSanity(jumlah);
    }

    public void KurangiSanity(float j)
    {
        sanity = Mathf.Max(0f, sanity - j);
        kilat = 1f;
    }

    public void PulihkanSanity(float j)
    {
        sanity = Mathf.Min(100f, sanity + j);
    }

    public void TambahKontaminasi(float j)
    {
        kontaminasi = Mathf.Min(100f, kontaminasi + j);
    }

    public void BersihkanKontaminasi(float j)
    {
        kontaminasi = Mathf.Max(0f, kontaminasi - j);
    }

    // ---------- Loop ----------

    void Update()
    {
        if (Time.deltaTime <= 0f) return;                       // jeda
        if (kalah || TangkapManager.selesai || ForsakenClock.selesai) { Senyap(); return; }

        float dt = Time.deltaTime;
        CariReferensi();

        // --- Sanity ---
        if (DiTerang(dt))
        {
            sanity = Mathf.Min(100f, sanity + pulihTerang * dt);
            timerGelap = 0f;
        }
        else
        {
            timerGelap += dt;
            if (timerGelap > jedaGelap)
                sanity -= turunGelap * dt * (PemainSembunyi.Bersembunyi ? pengaliSembunyi : 1f);
        }

        if (MelihatStalker()) sanity -= turunLihatStalker * dt;
        sanity = Mathf.Clamp(sanity, 0f, 100f);

        // --- Contamination ---
        float naik = 0f;
        if (pemain != null)
        {
            foreach (var z in ZonaKontaminasi.Semua)
                if (z != null && z.Berisi(pemain.position + Vector3.up)) naik += z.lajuPerDetik;

            if (stalker != null)
            {
                Vector3 d = stalker.transform.position - pemain.position;
                d.y = 0f;
                float j = d.magnitude;
                if (j < jarakMiasma) naik += naikDekatStalker * (1f - j / jarakMiasma);
            }
        }
        if (naik > 0f) kontaminasi += naik * dt;
        else kontaminasi -= peluruhan * dt;
        kontaminasi = Mathf.Clamp(kontaminasi, 0f, 100f);

        kilat = Mathf.MoveTowards(kilat, 0f, dt * 2f);

        UpdateKilatan(dt);
        UpdateAudio(dt);
        CekKalah();
    }

    void CekKalah()
    {
        if (kalah) return;

        string alasan = null;
        if (sanity <= 0f) alasan = "Sanity habis. Kamu tidak bisa membedakan nyata dan tidak.";
        else if (kontaminasi >= 100f) alasan = "Contamination penuh. Tubuhmu tidak tahan lagi.";
        if (alasan == null) return;

        kalah = true;
        Senyap();
        if (TangkapManager.Instance != null) TangkapManager.Instance.KalahKarena(alasan);
    }

    void CariReferensi()
    {
        if (pemain == null)
        {
            var pm = FindFirstObjectByType<playerMovement>();
            if (pm != null) pemain = pm.transform;
        }
        if (kamera == null) kamera = Camera.main;
        if (stalker == null) stalker = FindFirstObjectByType<StalkerAI>();
    }

    // ---------- Cahaya ----------

    bool DiTerang(float dt)
    {
        if (pemain == null) return true;

        Vector3 p = pemain.position + Vector3.up;
        foreach (var z in ZonaTerang.Semua)
            if (z != null && z.Berisi(p)) return true;

        if (hanyaZona) return false;

        timerCariLampu -= dt;
        if (timerCariLampu <= 0f)
        {
            timerCariLampu = 1f;
            lampu = FindObjectsByType<Light>(FindObjectsSortMode.None);
        }

        foreach (var l in lampu)
        {
            if (l == null || !l.enabled || !l.gameObject.activeInHierarchy) continue;
            if (l.type == LightType.Directional) continue;
            if (l.intensity < ambangTerang) continue;
            if (l.transform.IsChildOf(pemain)) continue;
            if (kamera != null && l.transform.IsChildOf(kamera.transform)) continue;
            if (Vector3.Distance(l.transform.position, p) <= l.range * 0.8f) return true;
        }
        return false;
    }

    bool MelihatStalker()
    {
        if (stalker == null || kamera == null) return false;

        Vector3 target = stalker.transform.position + Vector3.up * 1.5f;
        Vector3 vp = kamera.WorldToViewportPoint(target);
        if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return false;

        Vector3 dari = kamera.transform.position;
        Vector3 arah = target - dari;
        float jarak = arah.magnitude;
        if (jarak > jarakLihatStalker || jarak < 0.01f) return false;

        if (Physics.Raycast(dari, arah / jarak, out RaycastHit hit, jarak, ~0, QueryTriggerInteraction.Ignore))
            return hit.transform == stalker.transform || hit.transform.IsChildOf(stalker.transform);
        return true;
    }

    // ---------- Audio (opsional) ----------
    // Taruh klip di Assets/Resources/Sanity/ dengan nama: detak_jantung, bisikan, langkah_palsu.
    // Jika klip tidak ada, bagian ini diam saja.

    void SiapkanAudio()
    {
        klipJantung = Resources.Load<AudioClip>("Sanity/detak_jantung");
        klipBisikan = Resources.Load<AudioClip>("Sanity/bisikan");
        klipLangkah = Resources.Load<AudioClip>("Sanity/langkah_palsu");

        sumberLoop = gameObject.AddComponent<AudioSource>();
        sumberLoop.loop = true;
        sumberLoop.playOnAwake = false;
        sumberLoop.spatialBlend = 0f;
        sumberLoop.clip = klipJantung;

        sumberSekali = gameObject.AddComponent<AudioSource>();
        sumberSekali.playOnAwake = false;
        sumberSekali.spatialBlend = 0f;

        timerBisikan = Random.Range(6f, 14f);
        timerLangkah = Random.Range(10f, 25f);
    }

    void UpdateAudio(float dt)
    {
        float s = Mathf.Clamp01((50f - sanity) / 50f);   // 0 di sanity 50, 1 di sanity 0

        if (klipJantung != null)
        {
            if (s > 0f && !sumberLoop.isPlaying) sumberLoop.Play();
            sumberLoop.volume = s * 0.8f;
            sumberLoop.pitch = 1f + s * 0.4f;
            if (s <= 0f && sumberLoop.isPlaying) sumberLoop.Stop();
        }

        if (sanity < 30f && klipBisikan != null)
        {
            timerBisikan -= dt;
            if (timerBisikan <= 0f)
            {
                sumberSekali.panStereo = Random.Range(-0.8f, 0.8f);
                sumberSekali.PlayOneShot(klipBisikan, 0.5f);
                Subtitle.Tampil("[Bisikan]");
                timerBisikan = Random.Range(6f, 14f);
            }
        }

        if (sanity < 40f && klipLangkah != null)
        {
            timerLangkah -= dt;
            if (timerLangkah <= 0f)
            {
                sumberSekali.panStereo = Random.Range(-1f, 1f);
                sumberSekali.PlayOneShot(klipLangkah, 0.6f);   // suara palsu: Stalker tidak mendengarnya
                Subtitle.Tampil("[Langkah kaki]");
                timerLangkah = Random.Range(10f, 25f);
            }
        }
    }

    void Senyap()
    {
        if (sumberLoop != null && sumberLoop.isPlaying) sumberLoop.Stop();
    }

    // ---------- Efek layar dan HUD sementara ----------

    void UpdateKilatan(float dt)
    {
        if (sanity >= 30f) { sisaKilatan = 0f; return; }

        if (sisaKilatan > 0f) { sisaKilatan -= dt; return; }

        jedaKilatan -= dt;
        if (jedaKilatan <= 0f)
        {
            sisaKilatan = 0.15f;
            jedaKilatan = Random.Range(3f, 8f);
        }
    }

    void BuatTekstur()
    {
        teksPutih = Texture2D.whiteTexture;

        const int n = 128;
        teksVinyet = new Texture2D(n, n, TextureFormat.RGBA32, false);
        teksVinyet.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x / (n - 1f) - 0.5f) * 2f;
                float dy = (y / (n - 1f) - 0.5f) * 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0.45f, 1.15f, d);   // tengah bening, tepi gelap
                teksVinyet.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        teksVinyet.Apply();
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (teksVinyet == null) return;
        if (TangkapManager.selesai || ForsakenClock.selesai) return;

        GUI.depth = 10;
        var layar = new Rect(0, 0, Screen.width, Screen.height);

        // Sanity rendah: vinyet ungu, berdenyut
        // Sanity rendah: vinyet merah, berdenyut
        // Sanity rendah: vinyet merah, berdenyut
        // Sanity rendah: vinyet, berdenyut
        float s = Mathf.Clamp01((60f - sanity) / 60f);
        if (s > 0f)
        {
            float amp = PengaturanGameplay.KurangiKedip ? 0.03f : 0.15f;
            float denyut = 1f + amp * Mathf.Sin(Time.unscaledTime * (2f + 5f * s));
            GUI.color = new Color(0.35f, 0f, 0f,        // ganti angka bila warna lama ungu
                Mathf.Clamp01(s * 0.9f * denyut * PengaturanGameplay.FaktorVinyet));
            GUI.DrawTexture(layar, teksVinyet);
        }

        // Sanity sangat rendah: kilatan gelap di tepi kiri dan kanan.
        // Dimatikan bila Reduce Flicker aktif.
        if (sisaKilatan > 0f && !PengaturanGameplay.KurangiKedip)
        {
            float lebar = Screen.width * 0.12f;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(0, 0, lebar, Screen.height), teksPutih);
            GUI.DrawTexture(new Rect(Screen.width - lebar, 0, lebar, Screen.height), teksPutih);
        }

        // Kejut: kilat merah singkat
        if (kilat > 0f)
        {
            GUI.color = new Color(0.5f, 0f, 0f, kilat * (PengaturanGameplay.KurangiKedip ? 0.15f : 0.5f));
            GUI.DrawTexture(layar, teksPutih);
        }

        // Sanity sangat rendah: kilatan gelap di tepi kiri dan kanan (di bawah sepertiga layar)
        if (sisaKilatan > 0f)
        {
            float lebar = Screen.width * 0.12f;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(0, 0, lebar, Screen.height), teksPutih);
            GUI.DrawTexture(new Rect(Screen.width - lebar, 0, lebar, Screen.height), teksPutih);
        }

        // Kejut: kilat merah singkat
        if (kilat > 0f)
        {
            GUI.color = new Color(0.5f, 0f, 0f, kilat * 0.5f);
            GUI.DrawTexture(layar, teksPutih);
        }

        // Contamination: tint hijau kekuningan menuju ungu gelap
        float k = KontaminasiPersen;
        if (k > 0.05f)
        {
            Color c = Color.Lerp(new Color(0.35f, 0.4f, 0.05f), new Color(0.25f, 0.05f, 0.35f), k);
            c.a = Mathf.Clamp01(k * 0.8f);
            GUI.color = c;
            GUI.DrawTexture(layar, teksVinyet);
        }

        GUI.color = Color.white;
    }

    // HUD sementara. Diganti HUD sungguhan di tahap HUD.
    void GambarHud()
    {
        if (gayaLabel == null)
        {
            gayaLabel = new GUIStyle(GUI.skin.label);
            gayaLabel.fontSize = 14;
            gayaLabel.normal.textColor = Color.white;
        }

        float x = 24f, y = Screen.height - 84f, w = 220f, h = 14f;

        Bar(x, y, w, h, SanityPersen, new Color(0.9f, 0.85f, 0.6f), "Sanity");
        Bar(x, y + 32f, w, h, KontaminasiPersen, new Color(0.45f, 0.55f, 0.1f), "Contamination");
    }

    void Bar(float x, float y, float w, float h, float isi, Color warna, string nama)
    {
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y - 20f, w, 20f), nama, gayaLabel);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x, y, w, h), teksPutih);
        GUI.color = warna;
        GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(isi), h), teksPutih);
    }

    // ---------- Alat uji (klik kanan di komponen) ----------

    [ContextMenu("Sanity jadi 25")] void UjiSanityRendah() { sanity = 25f; }
    [ContextMenu("Kontaminasi jadi 70")] void UjiKontaminasi() { kontaminasi = 70f; }
    [ContextMenu("Kejut 20")] void UjiKejut() { KurangiSanity(20f); }
}