using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Menerapkan setting ke gameplay: sensitivitas, invert Y, kecerahan, buta warna.
// Juga memberi nilai akses cepat untuk skrip lain.
public class PengaturanGameplay : MonoBehaviour
{
    // ---------- API untuk skrip lain ----------
    public static bool KurangiKedip { get { return ProfileService.Current.kurangiKedip; } }
    public static bool KurangiGetar { get { return ProfileService.Current.kurangiGetar; } }

    // Pengali untuk efek getar kamera. Kalikan kekuatan getar dengan nilai ini.
    public static float FaktorGetar { get { return KurangiGetar ? 0.2f : 1f; } }

    // 1.0 pada nilai bawaan (70%). Kalikan alpha vinyet dengan nilai ini.
    public static float FaktorVinyet { get { return ProfileService.Current.intensitasVinyet / 0.7f; } }

    // ---------- Isi ----------
    static PengaturanGameplay instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Mulai()
    {
        if (instance != null) return;
        var go = new GameObject("PengaturanGameplay");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PengaturanGameplay>();
    }

    // kamera
    CinemachineInputAxisController pengendali;
    float[] dasar;
    float sensTerapan;
    bool invTerapan, kameraTerapan;

    // post-processing
    VolumeProfile profil;
    ColorAdjustments warna;
    ChannelMixer mixer;
    float kecerahanTerapan = float.NaN;
    int modeTerapan = -1;

    void Awake()
    {
        profil = ScriptableObject.CreateInstance<VolumeProfile>();
        profil.name = "Profil Pengaturan (runtime)";
        warna = profil.Add<ColorAdjustments>(false);
        mixer = profil.Add<ChannelMixer>(false);
        mixer.active = false;

        var v = gameObject.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = -10;          // di bawah Night Vision DKV
        v.sharedProfile = profil;
    }

    void OnDestroy()
    {
        if (profil != null) Destroy(profil);
    }

    void Update()
    {
        var p = ProfileService.Current;
        if (p == null) return;
        TerapkanKamera(p);
        TerapkanLayar(p);
    }

    // ---------- Kamera ----------
    void TerapkanKamera(PlayerProfile p)
    {
        if (pengendali == null)
        {
            pengendali = FindFirstObjectByType<CinemachineInputAxisController>();
            dasar = null;
            kameraTerapan = false;
            if (pengendali == null) return;
        }

        var daftar = pengendali.Controllers;
        if (daftar == null || daftar.Count == 0) return;

        if (dasar == null)
        {
            dasar = new float[daftar.Count];
            for (int i = 0; i < daftar.Count; i++) dasar[i] = Mathf.Abs(daftar[i].Input.Gain);
        }

        if (kameraTerapan && Mathf.Approximately(sensTerapan, p.sensitivitas) && invTerapan == p.invertY)
            return;

        for (int i = 0; i < daftar.Count && i < dasar.Length; i++)
        {
            var c = daftar[i];
            bool sumbuY = c.Name != null && (c.Name.Contains("Tilt") || c.Name.Contains(" Y"));
            float tanda = sumbuY ? (p.invertY ? 1f : -1f) : 1f;

            var masuk = c.Input;
            masuk.Gain = tanda * dasar[i] * p.sensitivitas;
            c.Input = masuk;
            daftar[i] = c;
        }

        sensTerapan = p.sensitivitas;
        invTerapan = p.invertY;
        kameraTerapan = true;
    }

    // ---------- Kecerahan dan buta warna ----------
    void TerapkanLayar(PlayerProfile p)
    {
        if (!Mathf.Approximately(p.kecerahan, kecerahanTerapan))
        {
            // 0.5 = tidak berubah. Rentang -1.5 sampai +1.5 EV.
            warna.postExposure.Override((p.kecerahan - 0.5f) * 3f);
            kecerahanTerapan = p.kecerahan;
        }

        int mode = Mathf.Clamp(p.modeButaWarna, 0, 3);
        if (mode != modeTerapan)
        {
            modeTerapan = mode;
            mixer.active = mode > 0;
            if (mode > 0) AturMixer(Koreksi(mode));
        }
    }

    void AturMixer(float[,] t)
    {
        mixer.redOutRedIn.Override(t[0, 0] * 100f);
        mixer.redOutGreenIn.Override(t[0, 1] * 100f);
        mixer.redOutBlueIn.Override(t[0, 2] * 100f);
        mixer.greenOutRedIn.Override(t[1, 0] * 100f);
        mixer.greenOutGreenIn.Override(t[1, 1] * 100f);
        mixer.greenOutBlueIn.Override(t[1, 2] * 100f);
        mixer.blueOutRedIn.Override(t[2, 0] * 100f);
        mixer.blueOutGreenIn.Override(t[2, 1] * 100f);
        mixer.blueOutBlueIn.Override(t[2, 2] * 100f);
    }

    // Koreksi warna (daltonisasi): T = I + M * (I - S)
    // S = matriks simulasi (Machado). M = geser warna yang hilang ke kanal lain.
    static float[,] Koreksi(int mode)
    {
        float[,] s, m;
        if (mode == 1)        // Protanopia
        {
            s = new float[,] { { 0.152286f, 1.052583f, -0.204868f },
                               { 0.114503f, 0.786281f,  0.099216f },
                               { -0.003882f, -0.048116f, 1.051998f } };
            m = new float[,] { { 0, 0, 0 }, { 0.7f, 1, 0 }, { 0.7f, 0, 1 } };
        }
        else if (mode == 2)   // Deuteranopia
        {
            s = new float[,] { { 0.367322f, 0.860646f, -0.227968f },
                               { 0.280085f, 0.672501f,  0.047413f },
                               { -0.011820f, 0.042940f, 0.968881f } };
            m = new float[,] { { 0, 0, 0 }, { 0.7f, 1, 0 }, { 0.7f, 0, 1 } };
        }
        else                  // Tritanopia
        {
            s = new float[,] { { 1.255528f, -0.076749f, -0.178779f },
                               { -0.078411f, 0.930809f,  0.147602f },
                               { 0.004733f, 0.691367f,  0.303900f } };
            m = new float[,] { { 0, 0, 0.7f }, { 0, 0, 0.7f }, { 0, 0, 0 } };
        }

        var t = new float[3, 3];
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
            {
                float me = 0f;
                for (int k = 0; k < 3; k++)
                    me += m[r, k] * ((k == c ? 1f : 0f) - s[k, c]);
                t[r, c] = Mathf.Clamp((r == c ? 1f : 0f) + me, -2f, 2f);
            }
        return t;
    }
}