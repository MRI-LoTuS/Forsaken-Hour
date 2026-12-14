using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public enum TingkatMusik { Aman, Waspada, Dikejar, Krisis }

// Pemutar suara. Dibuat otomatis saat pertama dipanggil.
public class Suara : MonoBehaviour
{
    static Suara inst;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { inst = null; }

    static Suara Ada()
    {
        if (inst == null)
        {
            var go = new GameObject("Suara");
            DontDestroyOnLoad(go);
            go.AddComponent<Suara>();   // Awake mengisi inst
        }
        return inst;
    }

    // ---------- API ----------

    // Musik berlapis untuk gameplay.
    public static void SetTingkat(TingkatMusik t) { Ada().AturTingkat(t); }

    // Satu lagu penuh (menu, safe room, area akhir).
    public static void MusikTunggal(string nama) { Ada().MainkanTunggal(nama); }
    public static void MusikMenu() { MusikTunggal("music_menu_theme"); }
    public static void StopMusik() { Ada().HentikanMusik(); }

    // Sting satu kali: "music_gameover_sting", "music_victory_sting".
    public static void Sting(string nama, bool hentikanMusik = true)
    {
        var s = Ada();
        if (hentikanMusik) s.HentikanMusik();
        var k = s.Klip(nama, false);
        if (k != null) s.sting.PlayOneShot(k);
    }

    // Efek 2D (UI, napas, jantung).
    public static void Putar(string nama, float vol = 1f)
    {
        var s = Ada();
        var k = s.Klip(nama, false);
        if (k != null) s.sfx2D.PlayOneShot(k, vol);
    }

    // Efek 3D di satu titik (langkah, pintu, stalker).
    public static void Putar(string nama, Vector3 posisi, float vol = 1f, float maksJarak = 25f)
    {
        var s = Ada();
        var k = s.Klip(nama, false);
        if (k != null) s.Main3D(k, posisi, vol, maksJarak);
    }

    // Pilih variasi acak: PutarAcak("stalker_step_patrol_", posisi).
    public static void PutarAcak(string awalan, float vol = 1f)
    {
        var s = Ada();
        var k = s.Klip(awalan, true);
        if (k != null) s.sfx2D.PlayOneShot(k, vol);
    }
    public static void PutarAcak(string awalan, Vector3 posisi, float vol = 1f, float maksJarak = 25f)
    {
        var s = Ada();
        var k = s.Klip(awalan, true);
        if (k != null) s.Main3D(k, posisi, vol, maksJarak);
    }

    // Ambience gedung (loop).
    public static void Ambience(string nama, float vol = 0.6f) { Ada().MainkanAmbience(nama, vol); }
    public static void StopAmbience() { Ada().ambience.Stop(); }

    // Pasang suara loop 3D pada satu objek (jam, mesin, dan lain-lain).
    public static AudioSource PasangLoop3D(GameObject objek, string nama, float vol = 1f, float maksJarak = 20f)
    {
        var s = Ada();
        var k = s.Klip(nama, false);
        if (k == null || objek == null) return null;

        var a = objek.AddComponent<AudioSource>();
        a.clip = k;
        a.loop = true;
        a.volume = vol;
        a.spatialBlend = 1f;
        a.minDistance = 1f;
        a.maxDistance = maksJarak;
        a.rolloffMode = AudioRolloffMode.Logarithmic;
        a.outputAudioMixerGroup = s.gSfx;
        a.Play();
        return a;
    }

    // ---------- Isi ----------

    PustakaSuara pustaka;
    AudioMixerGroup gMusik, gSfx, gAmbience;

    readonly string[] namaLapis = { "music_ambient_base", "music_tension_layer", "music_chase_layer", "music_crisis_layer" };
    AudioSource[] lapis = new AudioSource[4];
    float[] vol = new float[4];
    float[] target = new float[4];
    bool lapisJalan;

    AudioSource tunggal, sting, sfx2D, ambience;
    float volTunggal, targetTunggal;
    string namaTunggal;

    float duck = 1f, targetDuck = 1f;
    const float WaktuFade = 2f;

    List<AudioSource> kolam = new List<AudioSource>();
    int idxKolam;

    void Awake()
    {
        inst = this;

        pustaka = Resources.Load<PustakaSuara>("PustakaSuara");
        if (pustaka == null)
            Debug.LogWarning("[Suara] PustakaSuara tidak ada. Jalankan menu Forsaken Hour/Audio/Bangun Pustaka Suara.");

        var mixer = Resources.Load<AudioMixer>("MainMixer");
        gMusik = Grup(mixer, "Music", "Musik");
        gSfx = Grup(mixer, "SFX", "Sfx");
        gAmbience = Grup(mixer, "Ambience");
        if (gAmbience == null) gAmbience = gSfx;

        for (int i = 0; i < lapis.Length; i++)
            lapis[i] = BuatSumber("Lapis" + i, gMusik, true, 0f);
        tunggal = BuatSumber("MusikTunggal", gMusik, true, 0f);
        sting = BuatSumber("Sting", gMusik, false, 0f);
        sfx2D = BuatSumber("Sfx2D", gSfx, false, 0f);
        ambience = BuatSumber("Ambience", gAmbience, true, 0f);
        for (int i = 0; i < 16; i++)
            kolam.Add(BuatSumber("Sfx3D_" + i, gSfx, false, 1f));
    }

    static AudioMixerGroup Grup(AudioMixer mixer, params string[] nama)
    {
        if (mixer == null) return null;
        foreach (var g in mixer.FindMatchingGroups(string.Empty))
            foreach (var n in nama)
                if (string.Equals(g.name, n, System.StringComparison.OrdinalIgnoreCase)) return g;
        return null;
    }

    AudioSource BuatSumber(string nama, AudioMixerGroup grup, bool loop, float blend)
    {
        var go = new GameObject(nama);
        go.transform.SetParent(transform, false);
        var a = go.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.loop = loop;
        a.spatialBlend = blend;
        a.outputAudioMixerGroup = grup;
        if (blend > 0f)
        {
            a.minDistance = 1f;
            a.maxDistance = 25f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
        }
        return a;
    }

    AudioClip Klip(string nama, bool acak)
    {
        if (pustaka == null) return null;
        var k = acak ? pustaka.AmbilAcak(nama) : pustaka.Ambil(nama);
        if (k == null) Debug.LogWarning("[Suara] Klip tidak ditemukan: " + nama);
        return k;
    }

    void Main3D(AudioClip k, Vector3 pos, float v, float maks)
    {
        AudioSource a = null;
        for (int i = 0; i < kolam.Count; i++)
        {
            var c = kolam[(idxKolam + i) % kolam.Count];
            if (!c.isPlaying) { a = c; idxKolam = (idxKolam + i + 1) % kolam.Count; break; }
        }
        if (a == null) { a = kolam[idxKolam]; idxKolam = (idxKolam + 1) % kolam.Count; }

        a.transform.position = pos;
        a.maxDistance = maks;
        a.clip = k;
        a.volume = v;
        a.Play();
    }

    void MulaiLapis()
    {
        if (lapisJalan) return;
        double mulai = AudioSettings.dspTime + 0.2;   // semua lapis mulai bersamaan
        for (int i = 0; i < lapis.Length; i++)
        {
            var k = Klip(namaLapis[i], false);
            if (k == null) continue;
            lapis[i].clip = k;
            lapis[i].volume = 0f;
            lapis[i].PlayScheduled(mulai);
        }
        lapisJalan = true;
    }

    void AturTingkat(TingkatMusik t)
    {
        MulaiLapis();
        target[0] = 1f;
        target[1] = t == TingkatMusik.Aman ? 0f : 1f;
        target[2] = t == TingkatMusik.Dikejar ? 1f : 0f;
        target[3] = t == TingkatMusik.Krisis ? 1f : 0f;
        targetDuck = t == TingkatMusik.Dikejar ? 0.4f : 1f;   // turun 6 dB saat dikejar
        targetTunggal = 0f;
    }

    void MainkanTunggal(string nama)
    {
        if (namaTunggal != nama || !tunggal.isPlaying)
        {
            var k = Klip(nama, false);
            if (k == null) return;
            tunggal.clip = k;
            tunggal.Play();
            volTunggal = 0f;
            namaTunggal = nama;
        }
        targetTunggal = 1f;
        for (int i = 0; i < target.Length; i++) target[i] = 0f;
        targetDuck = 1f;
    }

    void HentikanMusik()
    {
        for (int i = 0; i < target.Length; i++) target[i] = 0f;
        targetTunggal = 0f;
        targetDuck = 1f;
    }

    void MainkanAmbience(string nama, float v)
    {
        var k = Klip(nama, false);
        if (k == null) return;
        if (ambience.clip != k || !ambience.isPlaying)
        {
            ambience.clip = k;
            ambience.Play();
        }
        ambience.volume = v;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;   // tetap jalan saat pause
        float langkah = dt / WaktuFade;

        duck = Mathf.MoveTowards(duck, targetDuck, dt / (targetDuck < duck ? 0.3f : 1.5f));

        for (int i = 0; i < lapis.Length; i++)
        {
            vol[i] = Mathf.MoveTowards(vol[i], target[i], langkah);
            lapis[i].volume = vol[i] * (i < 2 ? duck : 1f);   // chase dan crisis tidak diredam
        }

        volTunggal = Mathf.MoveTowards(volTunggal, targetTunggal, langkah);
        tunggal.volume = volTunggal;
        if (volTunggal <= 0f && targetTunggal <= 0f && tunggal.isPlaying) tunggal.Stop();
    }
}