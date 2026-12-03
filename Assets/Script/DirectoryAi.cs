using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Sanity & Contamination Director AI (bagian 2).
// Menilai performa pemain, lalu menaikkan atau menurunkan tekanan. Membuat dirinya sendiri di scene gameplay.
public class DirectorAI : MonoBehaviour
{
    public enum Tingkat { Aman, Waspada, Dikejar, Krisis }

    public static DirectorAI Instance { get; private set; }
    public static Tingkat TingkatSekarang { get; private set; }
    public static event Action<Tingkat> OnTingkat;

    [Header("Ritme")]
    public float jedaKeputusan = 4f;

    [Header("Terlalu mudah")]
    public float ambangAman = 60f;         // detik tanpa tekanan
    public float sanityMudah = 60f;
    public float kontaminasiMudah = 30f;

    [Header("Terlalu sulit")]
    public float sanitySulit = 25f;
    public float kontaminasiSulit = 70f;

    [Header("Cooldown aksi (detik)")]
    public float cooldownSuara = 20f;
    public float cooldownObjek = 45f;
    public float cooldownDekat = 90f;
    public float cooldownAgresi = 60f;
    public float cooldownItem = 50f;

    [Header("Agresi Stalker")]
    public float agresiNaik = 1.15f;
    public float agresiTurun = 0.8f;
    public float durasiAgresi = 40f;

    [Header("Lainnya")]
    public int maksItemAktif = 2;
    public bool tampilDebug = true;        // hanya tampil di Editor

    // ---------- Ingatan antar run (hilang saat menang) ----------
    static readonly Dictionary<Vector2Int, int> kematian = new Dictionary<Vector2Int, int>();
    static int matiBerturut;
    static Vector3 terakhirMati;
    static bool adaTerakhir;
    const float UkuranSel = 20f;

    static Vector2Int Sel(Vector3 p)
    {
        return new Vector2Int(Mathf.FloorToInt(p.x / UkuranSel), Mathf.FloorToInt(p.z / UkuranSel));
    }

    public static void CatatKekalahan()
    {
        matiBerturut++;
        if (Instance != null && Instance.pemain != null)
        {
            terakhirMati = Instance.pemain.position;
            adaTerakhir = true;
            var sel = Sel(terakhirMati);
            int n;
            kematian.TryGetValue(sel, out n);
            kematian[sel] = n + 1;
        }
    }

    public static void CatatMenang()
    {
        matiBerturut = 0;
        adaTerakhir = false;
        kematian.Clear();
    }

    // ---------- Status ----------
    Transform pemain;
    Camera kamera;
    StalkerAI stalker;
    Inventory inventory;

    float tekanan;               // waktu terakhir pemain merasa tertekan
    float sanityLalu = 100f;
    float timerKeputusan;
    float timerTingkat;
    float jedaNaik;              // jeda antar aksi "naik"
    float tenangSampai;          // aksi "naik" ditahan sampai waktu ini

    float bisaSuara, bisaObjek, bisaDekat, bisaAgresi, bisaItem;

    float agresiDasar = 1f;
    float modAgresi = 1f;
    float akhirMod;

    readonly List<GameObject> itemAktif = new List<GameObject>();
    AudioClip[] klipSuara;
    string aksiTerakhir = "-";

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
        if (FindFirstObjectByType<TangkapManager>() == null) return;
        new GameObject("DirectorAI").AddComponent<DirectorAI>();
    }

    void Awake()
    {
        Instance = this;
        TingkatSekarang = Tingkat.Aman;
        SiapkanKlip();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        tekanan = Time.time;

        // Mati berulang di area yang sama: run berikutnya dibantu
        int bantuan = 0;
        if (adaTerakhir)
        {
            int n;
            kematian.TryGetValue(Sel(terakhirMati), out n);
            if (n >= 2) bantuan = Mathf.Min(3, n - 1);
        }

        agresiDasar = 1f - 0.07f * bantuan;
        if (bantuan > 0)
        {
            Catat("Bantuan awal level " + bantuan + " (mati berulang di area yang sama)");
            StartCoroutine(BantuanAwal(bantuan));
        }
    }

    IEnumerator BantuanAwal(int jumlah)
    {
        yield return new WaitForSeconds(2f);   // tunggu NavMesh siap
        for (int i = 0; i < jumlah; i++)
            MunculkanItem(i % 2 == 0 ? "Obat Penenang" : "Pembersih", terakhirMati, 3f, 12f, true);
    }

    // ---------- Loop ----------

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        if (TangkapManager.selesai || ForsakenClock.selesai) return;

        CariReferensi();
        var sp = StatusPemain.Instance;
        if (pemain == null || stalker == null || sp == null) return;

        if (stalker.StateSekarang == StalkerAI.State.Hunt) tekanan = Time.time;

        timerTingkat -= Time.deltaTime;
        if (timerTingkat <= 0f)
        {
            timerTingkat = 0.5f;
            UbahTingkat(HitungTingkat(sp));
        }

        timerKeputusan -= Time.deltaTime;
        if (timerKeputusan <= 0f)
        {
            timerKeputusan = jedaKeputusan;

            if (sp.sanity < sanityLalu - 3f) tekanan = Time.time;   // Sanity turun cepat
            sanityLalu = sp.sanity;

            TerapkanAgresi();
            Putuskan(sp);
        }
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
        if (inventory == null) inventory = FindFirstObjectByType<Inventory>();
    }

    // ---------- Tingkat ----------

    Tingkat HitungTingkat(StatusPemain sp)
    {
        if (sp.sanity < 25f || sp.kontaminasi > 75f) return Tingkat.Krisis;

        var s = stalker.StateSekarang;
        if (s == StalkerAI.State.Hunt || s == StalkerAI.State.Catch) return Tingkat.Dikejar;

        float jarak = Vector3.Distance(stalker.transform.position, pemain.position);
        if (s == StalkerAI.State.Investigate || s == StalkerAI.State.LostTrack || jarak < 25f || sp.sanity < 60f)
            return Tingkat.Waspada;

        return Tingkat.Aman;
    }

    void UbahTingkat(Tingkat baru)
    {
        if (baru == TingkatSekarang) return;
        TingkatSekarang = baru;
        if (OnTingkat != null) OnTingkat(baru);
    }

    // ---------- Keputusan ----------

    void Putuskan(StatusPemain sp)
    {
        float sekarang = Time.time;
        float waktuAman = sekarang - tekanan;

        bool sulit = sp.sanity < sanitySulit || sp.kontaminasi > kontaminasiSulit;
        bool mudah = waktuAman > ambangAman && sp.sanity > sanityMudah && sp.kontaminasi < kontaminasiMudah;

        if (sulit) { Turunkan(sp, sekarang); return; }
        if (mudah && sekarang >= jedaNaik && sekarang >= tenangSampai) Naikkan(waktuAman, sekarang);
    }

    void Turunkan(StatusPemain sp, float sekarang)
    {
        tenangSampai = sekarang + 30f;

        if (sekarang >= bisaAgresi)
        {
            modAgresi = agresiTurun;
            akhirMod = sekarang + durasiAgresi;
            bisaAgresi = sekarang + cooldownAgresi;
            TerapkanAgresi();
            Catat("Agresi Stalker turun ke " + agresiTurun);
        }

        if (sekarang >= bisaItem)
        {
            string item = null;
            if (sp.sanity < 40f && Jumlah("Obat Penenang") == 0) item = "Obat Penenang";
            else if (sp.kontaminasi > 50f && Jumlah("Pembersih") == 0) item = "Pembersih";

            if (item != null && MunculkanItem(item, pemain.position, 10f, 25f, false))
            {
                bisaItem = sekarang + cooldownItem;
                Catat("Item pemulihan muncul: " + item);
            }
        }
    }

    void Naikkan(float waktuAman, float sekarang)
    {
        var pilihan = new List<Func<bool>>();
        if (sekarang >= bisaSuara) pilihan.Add(SuaraAneh);
        if (sekarang >= bisaObjek && CariObjek() != null) pilihan.Add(JatuhkanObjek);
        if (sekarang >= bisaDekat && waktuAman > 90f && stalker.StateSekarang == StalkerAI.State.Patrol)
            pilihan.Add(StalkerDekat);
        if (sekarang >= bisaAgresi && akhirMod < sekarang) pilihan.Add(AgresiNaik);

        if (pilihan.Count == 0) return;

        if (pilihan[UnityEngine.Random.Range(0, pilihan.Count)]())
            jedaNaik = sekarang + 12f;
    }

    // ---------- Aksi: naik ----------

    bool SuaraAneh()
    {
        Vector3 p;
        if (!CariTitik(pemain.position, 8f, 16f, 0f, true, out p)) return false;

        var go = new GameObject("SuaraAneh");
        go.transform.position = p + Vector3.up;

        var a = go.AddComponent<AudioSource>();
        a.clip = klipSuara[UnityEngine.Random.Range(0, klipSuara.Length)];
        a.spatialBlend = 1f;
        a.minDistance = 3f;
        a.maxDistance = 30f;
        a.volume = 0.8f;
        a.pitch = UnityEngine.Random.Range(0.75f, 1.1f);
        a.Play();
        Subtitle.Tampil("[Suara aneh di kejauhan]");
        Destroy(go, a.clip.length / a.pitch + 0.5f);

        HudData.Notif("Suara aneh terdengar di dekatmu", 3f);
        bisaSuara = Time.time + cooldownSuara;
        Catat("Suara aneh");
        return true;
    }

    ObjekJatuh CariObjek()
    {
        var kandidat = new List<ObjekJatuh>();
        foreach (var o in ObjekJatuh.Semua)
        {
            if (o == null || !o.Siap) continue;
            float d = Vector3.Distance(o.transform.position, pemain.position);
            if (d < 5f || d > 18f) continue;
            if (Terlihat(o.transform.position)) continue;
            kandidat.Add(o);
        }
        return kandidat.Count == 0 ? null : kandidat[UnityEngine.Random.Range(0, kandidat.Count)];
    }

    bool JatuhkanObjek()
    {
        var o = CariObjek();
        if (o == null) return false;
        o.Jatuhkan();
        bisaObjek = Time.time + cooldownObjek;
        Catat("Benda jatuh: " + o.name);
        return true;
    }

    bool StalkerDekat()
    {
        Vector3 p;
        if (!CariTitik(pemain.position, 22f, 32f, 55f, true, out p)) return false;
        if (!stalker.PindahkanKe(p)) return false;

        bisaDekat = Time.time + cooldownDekat;
        Catat("Stalker dipindah lebih dekat");
        return true;
    }

    bool AgresiNaik()
    {
        modAgresi = agresiNaik;
        akhirMod = Time.time + durasiAgresi;
        bisaAgresi = Time.time + cooldownAgresi;
        TerapkanAgresi();
        Catat("Agresi Stalker naik ke " + agresiNaik);
        return true;
    }

    void TerapkanAgresi()
    {
        if (stalker == null) return;
        float mod = Time.time < akhirMod ? modAgresi : 1f;
        stalker.Agresi = Mathf.Clamp(agresiDasar * mod, 0.7f, 1.3f);
    }

    // ---------- Item ----------

    int Jumlah(string nama)
    {
        return inventory != null ? inventory.Jumlah(nama) : 0;
    }

    // Prefab opsional: Assets/Resources/Director/Pickup_ObatPenenang dan Pickup_Pembersih.
    // Tanpa prefab, Director membuat bola sementara.
    bool MunculkanItem(string nama, Vector3 pusat, float min, float maks, bool abaikanBatas)
    {
        itemAktif.RemoveAll(g => g == null);
        if (!abaikanBatas && itemAktif.Count >= maksItemAktif) return false;

        Vector3 p;
        if (!CariTitik(pusat, min, maks, 0f, !abaikanBatas, out p)) return false;
        p += Vector3.up * 0.4f;

        GameObject prefab = Resources.Load<GameObject>("Director/Pickup_" + nama.Replace(" ", ""));
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, p, Quaternion.identity);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = p;
            go.transform.localScale = Vector3.one * 0.3f;
            go.GetComponent<Renderer>().material.color =
                nama == "Obat Penenang" ? new Color(0.75f, 0.85f, 1f) : new Color(0.5f, 0.8f, 0.3f);
            go.AddComponent<Pickup>().namaItem = nama;
        }
        go.name = "Item_" + nama;
        itemAktif.Add(go);
        return true;
    }

    // ---------- Pencarian titik dan pandangan ----------

    bool CariTitik(Vector3 pusat, float min, float maks, float panjangJalurMaks, bool diLuarPandangan, out Vector3 hasil)
    {
        hasil = Vector3.zero;

        for (int i = 0; i < 12; i++)
        {
            float sudut = UnityEngine.Random.value * Mathf.PI * 2f;
            float jarak = UnityEngine.Random.Range(min, maks);
            Vector3 calon = pusat + new Vector3(Mathf.Cos(sudut), 0f, Mathf.Sin(sudut)) * jarak;

            NavMeshHit hit;
            if (!NavMesh.SamplePosition(calon, out hit, 4f, NavMesh.AllAreas)) continue;
            if (diLuarPandangan && Terlihat(hit.position)) continue;

            if (panjangJalurMaks > 0f)
            {
                var jalur = new NavMeshPath();
                if (!NavMesh.CalculatePath(pemain.position, hit.position, NavMesh.AllAreas, jalur)) continue;
                if (jalur.status != NavMeshPathStatus.PathComplete) continue;
                if (PanjangJalur(jalur) > panjangJalurMaks) continue;
            }

            hasil = hit.position;
            return true;
        }
        return false;
    }

    static float PanjangJalur(NavMeshPath j)
    {
        float t = 0f;
        for (int i = 1; i < j.corners.Length; i++) t += Vector3.Distance(j.corners[i - 1], j.corners[i]);
        return t;
    }

    // Terlihat = ada di layar dan tidak terhalang
    bool Terlihat(Vector3 p)
    {
        if (kamera == null) return false;

        Vector3 titik = p + Vector3.up;
        Vector3 vp = kamera.WorldToViewportPoint(titik);
        if (vp.z <= 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f) return false;

        Vector3 dari = kamera.transform.position;
        Vector3 arah = (titik - dari).normalized;
        return !Physics.Linecast(dari, titik - arah * 0.6f, ~0, QueryTriggerInteraction.Ignore);
    }

    // ---------- Suara cadangan ----------
    // Klip bebas di Assets/Resources/Director/Suara/. Jika kosong, dibuat dentum dan derit sederhana.

    void SiapkanKlip()
    {
        klipSuara = Resources.LoadAll<AudioClip>("Director/Suara");
        if (klipSuara != null && klipSuara.Length > 0) return;

        klipSuara = new AudioClip[3];
        for (int i = 0; i < klipSuara.Length; i++) klipSuara[i] = BuatKlip(i);
    }

    static AudioClip BuatKlip(int bibit)
    {
        const int hz = 22050;
        int n = (int)(hz * (0.7f + 0.25f * bibit));
        var data = new float[n];
        var acak = new System.Random(1234 + bibit * 77);
        float lp = 0f;
        float nada = 45f + 25f * bibit;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float amplop = Mathf.Exp(-4f * t) * Mathf.Min(1f, t * 40f);
            float derau = (float)(acak.NextDouble() * 2.0 - 1.0);
            lp += (derau - lp) * 0.08f;
            float nilai = lp * amplop * 2.5f + Mathf.Sin(2f * Mathf.PI * (nada + 20f * t) * i / hz) * amplop * 0.6f;
            data[i] = Mathf.Clamp(nilai, -1f, 1f);
        }

        var klip = AudioClip.Create("DirectorSuara" + bibit, n, 1, hz, false);
        klip.SetData(data, 0);
        return klip;
    }

    // ---------- Debug ----------

    void Catat(string aksi)
    {
        aksiTerakhir = aksi;
        Debug.Log("Director: " + aksi);
    }

    void OnGUI()
    {
        if (!tampilDebug || !Application.isEditor) return;
        var sp = StatusPemain.Instance;
        if (sp == null || stalker == null) return;

        string teks = "Director: " + TingkatSekarang
                    + "\nAman: " + Mathf.RoundToInt(Time.time - tekanan) + " dtk"
                    + "\nAgresi: " + stalker.Agresi.ToString("0.00")
                    + "\nMati berturut: " + matiBerturut
                    + "\nAksi: " + aksiTerakhir;
        GUI.color = Color.white;
        GUI.Label(new Rect(12, 12, 420, 110), teks);
    }

    [ContextMenu("Paksa: suara aneh")] void UjiSuara() { SuaraAneh(); }
    [ContextMenu("Paksa: benda jatuh")] void UjiObjek() { JatuhkanObjek(); }
    [ContextMenu("Paksa: Stalker dekat")] void UjiDekat() { StalkerDekat(); }
    [ContextMenu("Paksa: item pemulihan")] void UjiItem() { MunculkanItem("Obat Penenang", pemain.position, 6f, 12f, true); }
}