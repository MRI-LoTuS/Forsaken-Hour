using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Dipasang di Player. Memasang ability sesuai prodi aktif dan meneruskan input klik kanan.
public class AbilityController : MonoBehaviour
{
    public static AbilityController Instance { get; private set; }

    [Header("Referensi")]
    [SerializeField] Camera kamera;
    [SerializeField] Inventory inventory;
    [SerializeField] InputActionReference abilityAction;   // Player/Ability (klik kanan)
    [SerializeField] TMP_Text teksHud;
    [SerializeField] Transform wadahAbility;                // kosong = objek ini

    public Camera Kamera { get { return kamera; } }
    public Inventory InventoryPemain { get { return inventory; } }
    public Transform Pemain { get { return transform; } }
    public AbilityBase Ability { get { return ability; } }
    public TMP_Text TeksHud { get { return teksHud; } }

    AbilityBase ability;
    bool terpasang;
    string pesan = "";
    float timerPesan;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        // Uji langsung dari Editor tanpa lewat menu
        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();
        var prodi = GameSession.ProdiAktif;

        if (prodi == null || prodi.abilityPrefab == null)
        {
            // Prodi tanpa prefab (mis. DKV memakai NightVision sendiri)
            if (teksHud != null) teksHud.gameObject.SetActive(false);
            return;
        }

        Transform induk = wadahAbility != null ? wadahAbility : transform;
        GameObject go = Instantiate(prodi.abilityPrefab, induk);
        ability = go.GetComponent<AbilityBase>();

        if (ability == null)
        {
            Debug.LogError("Ability Prefab " + prodi.abilityPrefab.name + " tidak punya komponen turunan AbilityBase");
            return;
        }

        ability.Inisialisasi(this);
        Pasang();
        Debug.Log("Ability aktif: " + ability.namaAbility + " (" + prodi.namaTampil + ")");
    }

    void OnEnable()
    {
        if (ability != null) Pasang();
    }

    void OnDisable()
    {
        Lepas();
    }

    void Pasang()
    {
        if (terpasang || abilityAction == null || abilityAction.action == null) return;
        abilityAction.action.Enable();
        abilityAction.action.performed += OnAbility;
        terpasang = true;
    }

    void Lepas()
    {
        if (!terpasang) return;
        abilityAction.action.performed -= OnAbility;
        terpasang = false;
    }

    void OnAbility(InputAction.CallbackContext context)
    {
        if (ability == null) return;
        if (PauseMenu.isPaused || Inventory.terbuka || TangkapManager.selesai
            || ForsakenClock.selesai || PemainSembunyi.Bersembunyi) return;

        ability.Pakai();
    }

    void Update()
    {
        if (timerPesan > 0f)
        {
            timerPesan -= Time.unscaledDeltaTime;
            if (timerPesan <= 0f) pesan = "";
        }

        if (teksHud == null || ability == null) return;

        string t = "[Klik Kanan] " + ability.namaAbility + ": " + ability.TeksStatus();
        if (pesan != "") t += "\n" + pesan;
        teksHud.text = t;
    }

    public void Pesan(string teks)
    {
        HudData.Notif(teks);
        pesan = teks;
        timerPesan = 2.5f;
    }
}