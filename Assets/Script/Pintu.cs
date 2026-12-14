using UnityEngine;

public class Pintu : MonoBehaviour
{
    public Transform engsel;
    public float sudutBuka = 95f;
    public float waktuGerak = 0.25f;
    public bool terkunci;
    public float tutupOtomatis = 0f;     // detik. 0 = tidak menutup sendiri
    public float jarakStalker = 2.5f;    // Stalker membuka pintu saat dekat
    public Pintu pasangan;               // daun lain pada pintu ganda

    [Header("Suara (daftar klip ada di SuaraPintu.cs)")]
    [Range(0f, 1f)] public float peluangBerderit = 0.25f;
    [Range(0f, 1f)] public float volume = 0.8f;
    public float jarakDengar = 30f;

    [Header("Kebisingan untuk Stalker (radius, 0 = senyap)")]
    public float radiusBukaPemain = 8f;
    public float radiusBerderit = 14f;
    public float radiusTutupPemain = 12f;
    public float radiusTerkunci = 6f;

    public bool Terbuka { get; private set; }

    Quaternion awal;
    Vector3 pusatLokal;
    Vector3 pusatRuang;
    bool adaRuang;
    float sudut, target, kecepatan, timerTutup, timerCek;
    bool berderitTerakhir;

    static StalkerAI[] stalker = new StalkerAI[0];
    static float cekDaftar = -10f;

    void Awake()
    {
        if (engsel == null) engsel = transform;
        awal = engsel.localRotation;

        var rs = engsel.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            pusatLokal = Quaternion.Inverse(engsel.rotation) * (b.center - engsel.position);
            pusatLokal.y = 0f;
        }
        CariRuang();
    }

    // Cari ruang kelas terdekat. Pintu berayun ke dalam ruang itu.
    void CariRuang()
    {
        float terbaik = 4f;
        foreach (var u in FindObjectsByType<UkuranRuang>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Vector3 c = u.transform.position;
            if (Mathf.Abs(c.y - engsel.position.y) > 6f) continue;

            float dx = Mathf.Max(Mathf.Abs(engsel.position.x - c.x) - u.lebar / 2f, 0f);
            float dz = Mathf.Max(Mathf.Abs(engsel.position.z - c.z) - u.panjang / 2f, 0f);
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d < terbaik)
            {
                terbaik = d;
                pusatRuang = c;
                adaRuang = true;
            }
        }
    }

    public string TeksPrompt()
    {
        if (terkunci) return "Pintu terkunci";
        return Terbuka ? "[F] Tutup pintu" : "[F] Buka pintu";
    }

    // Dipanggil oleh pemain.
    public void Interaksi(Vector3 dariPosisi)
    {
        if (terkunci)
        {
            Bunyi(Pilih(SuaraPintu.Terkunci));
            if (radiusTerkunci > 0f) Kebisingan.Buat(engsel.position, radiusTerkunci);
            return;
        }

        if (Terbuka)
        {
            Tutup();
            if (radiusTutupPemain > 0f) Kebisingan.Buat(engsel.position, radiusTutupPemain);
        }
        else
        {
            Buka(dariPosisi);
            float r = berderitTerakhir ? radiusBerderit : radiusBukaPemain;
            if (r > 0f) Kebisingan.Buat(engsel.position, r);
        }
    }

    public void Buka(Vector3 dariPosisi, bool dariPasangan = false, bool olehStalker = false)
    {
        if (Terbuka) return;
        if (!dariPasangan && pasangan != null) pasangan.Buka(dariPosisi, true, olehStalker);

        Terbuka = true;
        timerTutup = tutupOtomatis;

        Quaternion dasar = (engsel.parent != null ? engsel.parent.rotation : Quaternion.identity) * awal;
        float terbaik = float.NegativeInfinity, arah = 1f;
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 p = engsel.position + dasar * Quaternion.Euler(0f, s * sudutBuka, 0f) * pusatLokal;
            // Pintu ruang kelas: ayun ke dalam ruang. Pintu lain: ayun menjauhi pembuka.
            Vector3 dv = adaRuang ? (pusatRuang - p) : (p - dariPosisi);
            dv.y = 0f;
            float skor = adaRuang ? -dv.sqrMagnitude : dv.sqrMagnitude;
            if (skor > terbaik) { terbaik = skor; arah = s; }
        }
        target = arah * sudutBuka;

        if (dariPasangan) return;   // hanya satu daun yang berbunyi

        berderitTerakhir = false;
        if (olehStalker) Bunyi(Pilih(SuaraPintu.Stalker));
        else if (pasangan != null) Bunyi(Pilih(SuaraPintu.GandaBuka));
        else
        {
            berderitTerakhir = Random.value < peluangBerderit;
            Bunyi(Pilih(berderitTerakhir ? SuaraPintu.Berderit : SuaraPintu.Buka));
        }
    }

    public void Tutup(bool dariPasangan = false)
    {
        if (!Terbuka) return;
        if (!dariPasangan && pasangan != null) pasangan.Tutup(true);

        Terbuka = false;
        target = 0f;
        if (!dariPasangan) Bunyi(Pilih(pasangan != null ? SuaraPintu.GandaTutup : SuaraPintu.Tutup));
    }

    void Update()
    {
        if (Mathf.Abs(sudut - target) > 0.02f || Mathf.Abs(kecepatan) > 0.02f)
        {
            sudut = Mathf.SmoothDampAngle(sudut, target, ref kecepatan, waktuGerak);
            engsel.localRotation = awal * Quaternion.Euler(0f, sudut, 0f);
        }

        if (Terbuka && tutupOtomatis > 0f)
        {
            timerTutup -= Time.deltaTime;
            if (timerTutup <= 0f) Tutup();
        }

        timerCek -= Time.deltaTime;
        if (timerCek <= 0f)
        {
            timerCek = 0.25f;
            CekStalker();
        }
    }

    void CekStalker()
    {
        if (Time.time - cekDaftar > 2f)
        {
            cekDaftar = Time.time;
            stalker = FindObjectsByType<StalkerAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }
        for (int i = 0; i < stalker.Length; i++)
        {
            if (stalker[i] == null) continue;
            Vector3 d = stalker[i].transform.position - engsel.position;
            d.y = 0f;
            if (d.sqrMagnitude > jarakStalker * jarakStalker) continue;
            if (!Terbuka) Buka(stalker[i].transform.position - d.normalized * 2f, false, true);
            timerTutup = Mathf.Max(timerTutup, 2f);
            return;
        }
    }

    static string Pilih(string[] daftar)
    {
        if (daftar == null || daftar.Length == 0) return null;
        return daftar[Random.Range(0, daftar.Length)];
    }

    void Bunyi(string nama)
    {
        if (string.IsNullOrEmpty(nama)) return;
        Suara.Putar(nama, engsel.position, volume, jarakDengar);
    }
}