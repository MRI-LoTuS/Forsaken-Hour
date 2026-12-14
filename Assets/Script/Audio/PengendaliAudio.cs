using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menyambungkan suara ke game. Dibuat otomatis di scene gameplay dan menu.
public class PengendaliAudio : MonoBehaviour
{
    // ---------- Pembuatan otomatis ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= SaatSceneDimuat;
        SceneManager.sceneLoaded += SaatSceneDimuat;
    }

    static void SaatSceneDimuat(Scene s, LoadSceneMode m)
    {
        if (FindFirstObjectByType<TangkapManager>() != null)
        {
            new GameObject("PengendaliAudio").AddComponent<PengendaliAudio>();   // scene gameplay
        }
        else if (s.name.ToLower().Contains("menu"))
        {
            Suara.StopAmbience();
            Suara.MusikMenu();
        }
    }

    // ---------- Pengaturan ----------

    const float TinggiLantai = 4f;           // tinggi satu lantai gedung (meter)
    const float JarakWaspada = 25f;          // stalker dekat = musik waspada
    const float AmbangKrisisSanity = 30f;
    const float AmbangKrisisKontaminasi = 70f;
    const float TahanTingkat = 4f;           // detik sebelum musik boleh turun

    static readonly string[] Permukaan = { "tile", "concrete", "wood" };   // lantai 1, 2, 3

    // ---------- Isi ----------

    class DataStalker
    {
        public StalkerAI ai;
        public StalkerAI.State terakhir;
        public Vector3 posisiLangkah;
    }

    readonly List<DataStalker> daftar = new List<DataStalker>();
    playerMovement pemain;
    CharacterController cc;
    float yDasar;
    bool yDasarSiap;

    TingkatMusik tingkat = TingkatMusik.Aman;
    float timerTahan;
    float timerPantau;
    float timerLangkah;
    bool akhirDiputar;

    void Start()
    { 

        foreach (var ai in FindObjectsByType<StalkerAI>(FindObjectsSortMode.None))
        {
            daftar.Add(new DataStalker
            {
                ai = ai,
                terakhir = ai.Keadaan,
                posisiLangkah = ai.transform.position
            });
        }

        Suara.Ambience("ambience_building", 0.5f);
        Suara.SetTingkat(TingkatMusik.Aman);

        var jam = FindFirstObjectByType<ForsakenClock>();
        if (jam != null) Suara.PasangLoop3D(jam.gameObject, "clock_ticking_loop", 0.8f, 25f);
    }

    void OnDestroy()
    {
        Suara.StopAmbience();
    }

    void Update()
    {
        CekAkhir();
        if (akhirDiputar) return;

        timerPantau -= Time.unscaledDeltaTime;
        if (timerPantau <= 0f)
        {
            timerPantau = 0.25f;
            PantauMusik();
        }

        PantauStalker();
        LangkahPemain();
    }

    // ---------- Akhir permainan ----------

    void CekAkhir()
    {
        if (akhirDiputar) return;

        if (ForsakenClock.selesai)
        {
            akhirDiputar = true;
            Suara.Sting("music_victory_sting");
        }
        else if (TangkapManager.selesai)
        {
            akhirDiputar = true;
            Suara.Sting("music_gameover_sting");
        }
    }

    // ---------- Musik berlapis ----------

    void PantauMusik()
    {
        TingkatMusik baru = HitungTingkat();

        timerTahan -= 0.25f;
        if (baru > tingkat)
        {
            Atur(baru);   // naik: langsung
        }
        else if (baru < tingkat && timerTahan <= 0f)
        {
            Atur(baru);   // turun: setelah ditahan beberapa detik
        }
    }

    void Atur(TingkatMusik t)
    {
        tingkat = t;
        timerTahan = TahanTingkat;
        Suara.SetTingkat(t);
    }

    TingkatMusik HitungTingkat()
    {
        bool dikejar = false, curiga = false;
        float terdekat = float.MaxValue;
        Vector3 pos = pemain != null ? pemain.transform.position : Vector3.zero;

        foreach (var d in daftar)
        {
            if (d.ai == null || d.ai.Tertidur) continue;
            var k = d.ai.Keadaan;
            if (k == StalkerAI.State.Hunt || k == StalkerAI.State.Catch) dikejar = true;
            if (k == StalkerAI.State.Investigate || k == StalkerAI.State.LostTrack) curiga = true;
            float j = Vector3.Distance(pos, d.ai.transform.position);
            if (j < terdekat) terdekat = j;
        }

        if (dikejar) return TingkatMusik.Dikejar;

        var st = StatusPemain.Instance;
        if (st != null && (st.sanity < AmbangKrisisSanity || st.kontaminasi > AmbangKrisisKontaminasi))
            return TingkatMusik.Krisis;

        if (curiga || terdekat < JarakWaspada) return TingkatMusik.Waspada;
        return TingkatMusik.Aman;
    }

    // ---------- Suara Stalker ----------

    void PantauStalker()
    {
        foreach (var d in daftar)
        {
            if (d.ai == null) continue;
            Vector3 pos = d.ai.transform.position;
            var k = d.ai.Keadaan;

            // Suara saat state berubah
            if (k != d.terakhir)
            {
                switch (k)
                {
                    case StalkerAI.State.Hunt:
                        Suara.PutarAcak("stalker_hunt_roar_", pos, 1f, 40f);
                        break;
                    case StalkerAI.State.Investigate:
                        Suara.PutarAcak("stalker_investigate_sniff_", pos, 0.8f, 30f);
                        break;
                    case StalkerAI.State.LostTrack:
                        Suara.PutarAcak("stalker_lost_confused_", pos, 0.8f, 30f);
                        break;
                    case StalkerAI.State.Catch:
                        Suara.Putar("stalker_catch_jumpscare", 1f);
                        break;
                }
                d.terakhir = k;
            }

            // Langkah berdasarkan jarak tempuh
            if (d.ai.Tertidur || k == StalkerAI.State.Catch)
            {
                d.posisiLangkah = pos;
                continue;
            }

            bool kejar = k == StalkerAI.State.Hunt;
            float panjangLangkah = kejar ? 2.4f : 2.0f;
            if ((pos - d.posisiLangkah).magnitude >= panjangLangkah)
            {
                d.posisiLangkah = pos;
                Suara.PutarAcak(kejar ? "stalker_step_hunt_" : "stalker_step_patrol_", pos, kejar ? 1f : 0.8f, 30f);
            }
        }
    }
        float timerCariPemain;

    bool CariPemain()
    {
        if (cc != null) return true;

        timerCariPemain -= Time.unscaledDeltaTime;
        if (timerCariPemain > 0f) return false;
        timerCariPemain = 0.5f;

        pemain = FindFirstObjectByType<playerMovement>();
        if (pemain != null)
        {
            cc = pemain.GetComponent<CharacterController>();
            Debug.Log("[Audio] Pemain ditemukan untuk langkah kaki");
        }
        return cc != null;

        // ---------- Langkah pemain ----------
    }
    void LangkahPemain()
    {
        if (!CariPemain()) return;
        if (PemainSembunyi.Bersembunyi || TangkapManager.selesai) return;

        if (!yDasarSiap)
        {
            yDasar = cc.transform.position.y;
            yDasarSiap = true;
        }

        Vector3 v = cc.velocity;
        v.y = 0f;
        float kec = v.magnitude;
        if (!cc.isGrounded || kec < 0.5f) { timerLangkah = 0f; return; }

        timerLangkah -= Time.deltaTime;
        if (timerLangkah > 0f) return;

        string gerak;
        float jeda, vol;
        if (pemain != null && pemain.Jongkok) { gerak = "crouch"; jeda = 0.7f; vol = 0.3f; }
        else if (kec > 6.5f) { gerak = "run"; jeda = 0.35f; vol = 1.0f; }
        else { gerak = "walk"; jeda = 0.55f; vol = 0.6f; }

        timerLangkah = jeda;

        int lantai = Mathf.Clamp(Mathf.FloorToInt((cc.transform.position.y - yDasar + 0.5f) / TinggiLantai), 0, Permukaan.Length - 1);
        Suara.PutarAcak("footstep_" + Permukaan[lantai] + "_" + gerak + "_", vol);
    }
}