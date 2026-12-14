using UnityEngine;
using UnityEngine.AI;

// Sprint 3: state machine Patrol, Investigate, Hunt, Lost Track, Catch.
// Parameter bawaan mengikuti Level 1 (The Searcher): lambat dan radius kecil.
[RequireComponent(typeof(NavMeshAgent))]
public class StalkerAI : MonoBehaviour
{
    public enum State { Patrol, Investigate, Hunt, LostTrack, Catch }

    [Header("Patrol")]
    [SerializeField] Transform[] titikPatroli;
    [SerializeField] float kecepatanPatroli = 3f;
    [SerializeField] float jedaDiTitik = 2f;
    [SerializeField] float jarakSampai = 2f;

    [Header("Penglihatan")]
    [SerializeField] Transform pemain;
    [SerializeField] float tinggiMata = 2f;
    [SerializeField] float jarakLihat = 20f;
    [SerializeField] float sudutLihat = 110f;
    [SerializeField] LayerMask penghalang = ~0;

    [Header("Pendengaran")]
    [SerializeField] float pengaliPendengaran = 1f;

    [Header("Investigate")]
    [SerializeField] float kecepatanSelidik = 4f;
    [SerializeField] float waktuSelidik = 4f;
    [SerializeField] float kecepatanPutar = 60f;
    [SerializeField] float waktuMaksJalan = 12f;
    float agresi = 1f;

    [Header("Hunt")]
    [SerializeField] float kecepatanKejar = 5.5f;
    [SerializeField] float waktuLupa = 2f;
    [SerializeField] float jarakTangkap = 4.5f;
    [SerializeField] float toleransiTinggi = 6f;

    [Header("Lost Track")]
    [SerializeField] float kecepatanLostTrack = 2.5f;
    [SerializeField] float waktuLostTrack = 6f;

    [Header("Debug")]
    [SerializeField] Renderer visual;
    [SerializeField] bool catatState = true;

    NavMeshAgent agent;
    Collider kolPemain;

    State state;
    int indeks;
    float jedaSisa;
    float mulaiState;
    float timerSelidik;
    bool sudahSampai;
    float terakhirLihat;
    Vector3 titikTujuan;
    Vector3 posisiTerakhir;
    float akhirTerpaku;
    bool terpaku;
    float akhirTidur;
    float kebalSampai;
    bool tidur;
    Color warnaAsli;
    float jedaTujuan;
    public bool Tertidur { get { return tidur; } }
    public float SisaTidur { get { return tidur ? Mathf.Max(0f, akhirTidur - Time.time) : 0f; } }
    public State Keadaan { get { return state; } }

    public State StateSekarang { get { return state; } }

    public float Agresi                     // <-- blok baru (langkah 2)
    {
        get { return agresi; }
        set
        {
            value = Mathf.Max(0.1f, value);
            if (Mathf.Approximately(value, agresi)) return;
            float rasio = value / agresi;
            agresi = value;
            if (agent != null) agent.speed *= rasio;
        }
    }

    // Dipakai Director AI: hanya saat patroli, supaya tidak mengganggu kejaran.
    public bool PindahkanKe(Vector3 posisi)
    {
        if (state != State.Patrol) return false;
        if (!NavMesh.SamplePosition(posisi, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return false;

        agent.Warp(hit.position);
        Ganti(State.Patrol);
        return true;
    }

    // Dipanggil sekali oleh LevelStalker saat scene mulai.
    public void TerapkanLevel(float kecepatan, float lihat, float dengar)
    {
        kecepatanPatroli *= kecepatan;
        kecepatanSelidik *= kecepatan;
        kecepatanKejar *= kecepatan;
        kecepatanLostTrack *= kecepatan;
        jarakLihat *= lihat;
        pengaliPendengaran *= dengar;
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (pemain != null) kolPemain = pemain.GetComponent<Collider>();
    }

    void OnEnable()
    {
        Kebisingan.OnSuara += DengarSuara;
    }

    void OnDisable()
    {
        Kebisingan.OnSuara -= DengarSuara;
    }

    void Start()
    {
        Ganti(State.Patrol);
    }

    // ---------- Loop utama ----------

    void Update()
    {
        if (TangkapManager.selesai || ForsakenClock.selesai)
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            return;
        }

        if (tidur)
        {
            if (Time.time < akhirTidur)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                return;
            }
            Bangun();
        }

        if (terpaku)
        {
            if (Time.time < akhirTerpaku)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                return;
            }
            terpaku = false;
            if (agent.isOnNavMesh) agent.isStopped = false;
        }

        if (state == State.Catch) return;

        bool lihat = BisaMelihatPemain();
        if (lihat) posisiTerakhir = pemain.position;

        switch (state)
        {
            case State.Patrol:
                if (lihat) { Ganti(State.Hunt); break; }
                UpdatePatrol();
                break;

            case State.Investigate:
                if (lihat) { Ganti(State.Hunt); break; }
                UpdateSelidik(waktuSelidik);
                break;

            case State.Hunt:
                UpdateHunt(lihat);
                break;

            case State.LostTrack:
                if (lihat) { Ganti(State.Hunt); break; }
                UpdateSelidik(waktuLostTrack);
                break;
        }
    }

    // ---------- Perpindahan state ----------

    void Ganti(State baru)
    {
        if (catatState && baru != state)
            Debug.Log("Stalker: " + state + " -> " + baru);

        if (baru == State.Hunt && state != State.Hunt)
        {
            StatusPemain.Kejut(8f);
            HudData.Notif("Stalker mengejar!  Bersembunyi", 3f);
        }
        state = baru;
        mulaiState = Time.time;
        sudahSampai = false;
        timerSelidik = 0f;
        agent.isStopped = false;

        switch (baru)
        {
            case State.Patrol:
                agent.speed = kecepatanPatroli * agresi;
                jedaSisa = jedaDiTitik;
                indeks = IndeksTerdekat();
                if (titikPatroli != null && titikPatroli.Length > 0 && titikPatroli[indeks] != null)
                    agent.SetDestination(titikPatroli[indeks].position);
                else
                    agent.SetDestination(TitikAcakNavMesh());
                break;

            case State.Investigate:
                agent.speed = kecepatanSelidik * agresi;
                agent.SetDestination(titikTujuan);
                break;

            case State.Hunt:
                agent.speed = kecepatanKejar * agresi;
                terakhirLihat = Time.time;
                break;

            case State.LostTrack:
                agent.speed = kecepatanLostTrack * agresi;
                {
                    Vector3 t = posisiTerakhir;
                    if (NavMesh.SamplePosition(t, out NavMeshHit h2, 8f, NavMesh.AllAreas)) t = h2.position;
                    agent.SetDestination(t);
                }
                break;

            case State.Catch:
                agent.isStopped = true;
                if (TangkapManager.Instance != null)
                    TangkapManager.Instance.Tangkap();
                else
                    Debug.LogWarning("TangkapManager tidak ada di scene (cek GameManager)");
                break;
        }

        WarnaiVisual(baru);
    }

    // ---------- Patrol ----------

    void UpdatePatrol()
    {
        if (agent.pathPending) return;

        bool adaTitik = titikPatroli != null && titikPatroli.Length > 0 && titikPatroli[indeks] != null;

        if (agent.remainingDistance <= jarakSampai)
        {
            jedaSisa -= Time.deltaTime;
            if (jedaSisa <= 0f)
            {
                if (adaTitik)
                {
                    indeks = (indeks + 1) % titikPatroli.Length;
                    agent.SetDestination(titikPatroli[indeks].position);
                }
                else
                {
                    agent.SetDestination(TitikAcakNavMesh());
                }
                jedaSisa = jedaDiTitik;
            }
        }
    }

    Vector3[] simpulNavMesh;

    Vector3 TitikAcakNavMesh()
    {
        if (simpulNavMesh == null)
            simpulNavMesh = NavMesh.CalculateTriangulation().vertices;
        if (simpulNavMesh.Length == 0) return transform.position;

        for (int i = 0; i < 10; i++)
        {
            var v = simpulNavMesh[Random.Range(0, simpulNavMesh.Length)];
            if (NavMesh.SamplePosition(v, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                return hit.position;
        }
        return transform.position;
    }

    int IndeksTerdekat()
    {
        if (titikPatroli == null || titikPatroli.Length == 0) return 0;

        int terdekat = 0;
        float jarakMin = float.MaxValue;

        for (int i = 0; i < titikPatroli.Length; i++)
        {
            if (titikPatroli[i] == null) continue;
            float j = (titikPatroli[i].position - transform.position).sqrMagnitude;
            if (j < jarakMin) { jarakMin = j; terdekat = i; }
        }
        return terdekat;
    }

    // ---------- Investigate dan Lost Track ----------

    void UpdateSelidik(float waktuTunggu)
    {
        if (!sudahSampai)
        {
            if (Time.time - mulaiState > waktuMaksJalan) { Ganti(State.Patrol); return; }
            if (agent.pathPending) return;

            if (agent.remainingDistance <= jarakSampai)
            {
                sudahSampai = true;
                timerSelidik = 0f;
                agent.isStopped = true;
            }
            return;
        }

        // Sampai di titik: berdiri sambil menoleh ke sekitar
        timerSelidik += Time.deltaTime;
        transform.Rotate(0f, kecepatanPutar * Time.deltaTime, 0f);

        if (timerSelidik >= waktuTunggu) Ganti(State.Patrol);
    }

    // ---------- Hunt ----------

    void UpdateHunt(bool lihat)
    {
        if (lihat) terakhirLihat = Time.time;
        else if (Time.time - terakhirLihat > waktuLupa)
        {
            Ganti(State.LostTrack);
            return;
        }

        jedaTujuan -= Time.deltaTime;
        if (jedaTujuan <= 0f)
        {
            jedaTujuan = 0.25f;
            Vector3 tujuan = lihat ? pemain.position : posisiTerakhir;
            if (NavMesh.SamplePosition(tujuan, out NavMeshHit hitTujuan, 8f, NavMesh.AllAreas))
                tujuan = hitTujuan.position;
            agent.SetDestination(tujuan);
        }

        if (SudahDekat()) Ganti(State.Catch);
    }

    bool SudahDekat()
    {
        if (PemainSembunyi.Bersembunyi) return false;

        float selisihY = Mathf.Abs(pemain.position.y - transform.position.y);
        return selisihY <= toleransiTinggi && JarakDatar(pemain.position) <= jarakTangkap;
    }

    // Dipanggil flash Teknik Elektro: Stalker berhenti, lalu mencari-cari di sekitarnya.
    public void Terpaku(float durasi)
    {
        if (tidur) return;
        if (state == State.Catch || TangkapManager.selesai || ForsakenClock.selesai) return;

        akhirTerpaku = Time.time + durasi;
        terpaku = true;
        posisiTerakhir = transform.position;
        Ganti(State.LostTrack);
        agent.isStopped = true;
    }

    // Dipanggil asap Teknik Kimia. Stalker tidur, tidak bisa menangkap, lalu bangun dan mencari-cari.
    public void Tidur(float durasi, float kebal = 4f)
    {
        if (tidur || state == State.Catch || TangkapManager.selesai || ForsakenClock.selesai)
        {
            Debug.Log("[Stalker] Tidur ditolak: tidur=" + tidur + " state=" + state);
            return;
        }
        if (Time.time < kebalSampai)
        {
            Debug.Log("[Stalker] Tidur ditolak: masih kebal " + (kebalSampai - Time.time).ToString("F1") + " dtk");
            return;
        }
        Debug.Log("[Stalker] Tidur dimulai, durasi " + durasi);

        tidur = true;
        terpaku = false;
        akhirTidur = Time.time + durasi;
        kebalSampai = akhirTidur + kebal;
        if (agent.isOnNavMesh) agent.isStopped = true;
        WarnaTidur(true);
    }

    void Bangun()
    {
        tidur = false;
        WarnaTidur(false);
        posisiTerakhir = transform.position;
        Ganti(State.LostTrack);
    }

    void WarnaTidur(bool nilai)
    {
        if (visual == null) return;
        if (nilai) { warnaAsli = visual.material.color; visual.material.color = new Color(0.25f, 0.3f, 0.6f); }
        else visual.material.color = warnaAsli;
    }

    // ---------- Pendengaran ----------

    void DengarSuara(Vector3 posisi, float radius)
    {
        if (tidur) return;
        if (state == State.Hunt || state == State.Catch) return;
        if (TangkapManager.selesai) return;

        if (Mathf.Abs(posisi.y - transform.position.y) > toleransiTinggi) return;
        if (Vector3.Distance(transform.position, posisi) > radius * pengaliPendengaran) return;

        if (!NavMesh.SamplePosition(posisi, out NavMeshHit hit, 8f, NavMesh.AllAreas)) return;

        titikTujuan = hit.position;
        Ganti(State.Investigate);
    }

    // ---------- Penglihatan ----------

    bool BisaMelihatPemain()
    {
        if (pemain == null || PemainSembunyi.Bersembunyi) return false;

        Vector3 mata = transform.position + Vector3.up * tinggiMata;
        Vector3 target = kolPemain != null ? kolPemain.bounds.center : pemain.position + Vector3.up;
        Vector3 arah = target - mata;
        float jarak = arah.magnitude;

        if (jarak > jarakLihat) return false;
        if (Vector3.Angle(transform.forward, arah) > sudutLihat * 0.5f) return false;

        var hits = Physics.RaycastAll(mata, arah / jarak, jarak, penghalang,
                                      QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var h in hits)
        {
            if (h.transform == transform || h.transform.IsChildOf(transform)) continue;
            return h.transform == pemain || h.transform.IsChildOf(pemain);
        }
        return true;
    }

    float JarakDatar(Vector3 titik)
    {
        Vector3 d = titik - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    // ---------- Visual dan gizmo ----------

    void WarnaiVisual(State s)
    {
        if (visual == null) return;

        Color c;
        switch (s)
        {
            case State.Investigate: c = new Color(1f, 0.9f, 0.2f); break;   // kuning
            case State.Hunt: c = new Color(0.9f, 0.1f, 0.1f); break; // merah
            case State.LostTrack: c = new Color(1f, 0.5f, 0.1f); break;   // oranye
            case State.Catch: c = new Color(0.4f, 0f, 0f); break;     // merah tua
            default: c = new Color(0.7f, 0.7f, 0.75f); break; // abu
        }
        visual.material.color = c;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * tinggiMata, jarakLihat);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, jarakTangkap);
    }
}