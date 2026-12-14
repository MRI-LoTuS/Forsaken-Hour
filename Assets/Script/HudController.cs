using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// HUD gameplay. Dibangun lewat kode dari desain Figcraft (halaman "HUD Gameplay", 1920x1080).
// Nama objek sama dengan nama layer di Figcraft.
public class HudController : MonoBehaviour
{
    enum Jangkar { KiriAtas, TengahAtas, KananAtas, Tengah, KiriBawah, TengahBawah, KananBawah }

    public static HudController Instance { get; private set; }

    const float LebarSanity = 280f, LebarKontam = 220f, LebarBaterai = 240f, TinggiBar = 10f;

    // ---------- Warna dari Figcraft ----------
    static Color W(int r, int g, int b, float a = 1f) { return new Color(r / 255f, g / 255f, b / 255f, a); }
    static readonly Color Krem = W(0xEB, 0xE6, 0xD2);
    static readonly Color AbuHijau = W(0x8F, 0xA3, 0x9F);
    static readonly Color TeksObjektif = W(0xCF, 0xD8, 0xDA);
    static readonly Color Emas = W(0xE9, 0xDD, 0x9A);
    static readonly Color WarnaKontam = W(0x7F, 0x8F, 0x2A);
    static readonly Color BateraiHijau = W(0x9E, 0xE6, 0x8C);
    static readonly Color Merah = W(0xB3, 0x26, 0x3A);
    static readonly Color Kaca = W(0, 0, 0, 0.451f);
    static readonly Color GarisKaca = W(255, 255, 255, 0.133f);
    static readonly Color Jalur = W(255, 255, 255, 0.102f);
    static readonly Color DasarCincin = W(0x0D, 0x12, 0x16, 0.85f);

    // ---------- Elemen ----------
    CanvasGroup grup;
    RectTransform akar;
    TMP_FontAsset fontBiasa, fontTebal;

    TMP_Text tLokasi, tLevel, tObjektif, tNotif, tCurrency, tJam, tPrompt, tSlot, tCadangan, tHint;
    RectTransform panelNotif, panelJam, panelSlot, grupBaterai;
    Image iSanityIsi, iSanityIkon, iKontamIsi, iBateraiIsi, iSlotIkon, iRingIsi, iAbilityIkon;
    readonly Image[] tepi = new Image[4];   // kiri, kanan, atas, bawah

    float sisaNotif, edge;

    // ---------- Referensi ----------
    NightVision nightVision;
    Inventory inventory;

    static readonly Dictionary<string, Sprite> cacheSprite = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, Sprite> cacheIkon = new Dictionary<string, Sprite>();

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
        new GameObject("HudController").AddComponent<HudController>();
    }

    void Awake()
    {
        Instance = this;
        HudData.Reset();
        HudData.OnNotif += TampilkanNotif;

        fontBiasa = Resources.Load<TMP_FontAsset>("HUD/Inter-Regular SDF");   // opsional
        fontTebal = Resources.Load<TMP_FontAsset>("HUD/Inter-SemiBold SDF");   // opsional

        Bangun();
    }

    void Start()
    {
        SembunyikanHudLama();
    }

    void OnDestroy()
    {
        HudData.OnNotif -= TampilkanNotif;
        if (Instance == this) Instance = null;
    }

    // ---------- Membangun HUD ----------

    void Bangun()
    {
        var go = new GameObject("HUD", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;

        var cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;

        grup = go.AddComponent<CanvasGroup>();
        grup.interactable = false;
        grup.blocksRaycasts = false;

        akar = (RectTransform)go.transform;

        BangunPeringatanTepi();

        // kiri atas
        tLokasi = Teks(Tempat(akar, "Lokasi", Jangkar.KiriAtas, 64, 52, 700, 27), "", 22, Krem, true, TextAlignmentOptions.TopLeft, 0f);
        tLevel = Teks(Tempat(akar, "Level", Jangkar.KiriAtas, 64, 90, 300, 19), "", 16, AbuHijau, false, TextAlignmentOptions.TopLeft, 3f);
        tObjektif = Teks(Tempat(akar, "Objektif", Jangkar.KiriAtas, 64, 116, 900, 24), "", 20, TeksObjektif, false, TextAlignmentOptions.TopLeft, 0f);

        // notifikasi (tengah atas)
        panelNotif = Panel(akar, "Notifikasi", Jangkar.KiriAtas, 0, 0, 440, 48, 4f, Kaca, 1f, GarisKaca);
        panelNotif.pivot = new Vector2(0f, 1f);
        panelNotif.anchorMin = panelNotif.anchorMax = new Vector2(0.5f, 1f);
        tNotif = Teks(Tempat(panelNotif, "Teks", Jangkar.KiriAtas, 0, 11, 440, 27), "", 22, Krem, false, TextAlignmentOptions.Center, 0f);
        panelNotif.gameObject.SetActive(false);

        // kanan atas
        var cur = Panel(akar, "Currency Run", Jangkar.KananAtas, 1632, 52, 224, 48, 4f, Kaca, 1f, GarisKaca);
        Teks(Tempat(cur, "Label", Jangkar.KiriAtas, 18, 16, 60, 17), "RUN", 14, AbuHijau, false, TextAlignmentOptions.TopLeft, 2f);
        tCurrency = Teks(Tempat(cur, "Nilai", Jangkar.KiriAtas, 80, 9, 126, 31), "0", 26, Emas, true, TextAlignmentOptions.TopRight, 0f);

        panelJam = Panel(akar, "Jam Forsaken", Jangkar.KananAtas, 1632, 108, 224, 48, 4f, Kaca, 1f, GarisKaca);
        Teks(Tempat(panelJam, "Label", Jangkar.KiriAtas, 18, 16, 60, 17), "JAM", 14, AbuHijau, false, TextAlignmentOptions.TopLeft, 2f);
        tJam = Teks(Tempat(panelJam, "Nilai", Jangkar.KiriAtas, 80, 9, 126, 31), "23:00", 26, Krem, true, TextAlignmentOptions.TopRight, 0f);

        // tengah
        var cross = Tempat(akar, "Crosshair", Jangkar.Tengah, 957, 537, 6, 6);
        Gambar(cross, Lingkaran(false, 0f), W(255, 255, 255, 0.349f), 0f);
        tPrompt = Teks(Tempat(akar, "Prompt Interaksi", Jangkar.Tengah, 610, 584, 700, 31), "", 26, Krem, false, TextAlignmentOptions.Top, 0f);

        // kiri bawah: sanity dan kontaminasi
        iSanityIkon = Gambar(Tempat(akar, "Ikon Status / Sanity", Jangkar.KiriBawah, 64, 934, 22, 22), Ikon("Status_Sanity"), Emas, 0f);
        Teks(Tempat(akar, "Sanity Label", Jangkar.KiriBawah, 94, 938, 200, 17), "SANITY", 14, AbuHijau, false, TextAlignmentOptions.TopLeft, 3f);
        iSanityIsi = Bar(akar, "Sanity", Jangkar.KiriBawah, 64, 964, LebarSanity, Emas);

        Gambar(Tempat(akar, "Ikon Status / Kontaminasi", Jangkar.KiriBawah, 384, 934, 22, 22), Ikon("Status_Kontaminasi"), Emas, 0f);
        Teks(Tempat(akar, "Kontaminasi Label", Jangkar.KiriBawah, 414, 938, 220, 17), "KONTAMINASI", 14, AbuHijau, false, TextAlignmentOptions.TopLeft, 3f);
        iKontamIsi = Bar(akar, "Kontaminasi", Jangkar.KiriBawah, 384, 964, LebarKontam, WarnaKontam);

        // tengah bawah: slot item cepat
        panelSlot = Panel(akar, "Slot Item Cepat", Jangkar.TengahBawah, 924, 940, 72, 72, 4f, Kaca, 2f, Emas);
        iSlotIkon = Gambar(Tempat(panelSlot, "Ikon Item", Jangkar.KiriAtas, 16, 16, 40, 40), null, Emas, 0f);
        tSlot = Teks(Tempat(akar, "Slot Label", Jangkar.TengahBawah, 820, 1022, 280, 19), "", 16, AbuHijau, false, TextAlignmentOptions.Top, 0f);

        // kanan bawah: baterai
        var gb = new GameObject("Baterai", typeof(RectTransform));
        gb.transform.SetParent(akar, false);
        grupBaterai = (RectTransform)gb.transform;
        grupBaterai.anchorMin = Vector2.zero;
        grupBaterai.anchorMax = Vector2.one;
        grupBaterai.offsetMin = Vector2.zero;
        grupBaterai.offsetMax = Vector2.zero;

        Gambar(Tempat(grupBaterai, "Ikon Item / Baterai", Jangkar.KananBawah, 1380, 934, 22, 22), Ikon("Item_Baterai"), Emas, 0f);
        Teks(Tempat(grupBaterai, "Baterai Label", Jangkar.KananBawah, 1410, 938, 200, 17), "BATERAI", 14, AbuHijau, false, TextAlignmentOptions.TopLeft, 3f);
        iBateraiIsi = Bar(grupBaterai, "Baterai", Jangkar.KananBawah, 1380, 964, LebarBaterai, BateraiHijau);
        tCadangan = Teks(Tempat(grupBaterai, "Baterai Cadangan", Jangkar.KananBawah, 1380, 982, 240, 19), "", 16, AbuHijau, false, TextAlignmentOptions.TopLeft, 0f);

        // kanan bawah: ability
        var ab = Tempat(akar, "Ability Cooldown", Jangkar.KananBawah, 1744, 912, 112, 112);
        Gambar(Tempat(ab, "Cincin Dasar", Jangkar.KiriAtas, 4, 4, 104, 104), Lingkaran(false, 0f), DasarCincin, 0f);
        var ringLatar = Gambar(Tempat(ab, "Cincin Latar", Jangkar.KiriAtas, 4, 4, 104, 104), Lingkaran(true, 3f / 104f), W(0xE9, 0xDD, 0x9A, 0.25f), 0f);
        ringLatar.raycastTarget = false;
        iRingIsi = Gambar(Tempat(ab, "Cincin Isi", Jangkar.KiriAtas, 4, 4, 104, 104), Lingkaran(true, 3f / 104f), Emas, 0f);
        iRingIsi.type = Image.Type.Filled;
        iRingIsi.fillMethod = Image.FillMethod.Radial360;
        iRingIsi.fillOrigin = (int)Image.Origin360.Top;
        iRingIsi.fillClockwise = true;
        iAbilityIkon = Gambar(Tempat(ab, "Ikon Ability", Jangkar.KiriAtas, 28, 28, 56, 56), null, Emas, 0f);
        tHint = Teks(Tempat(akar, "Hint", Jangkar.KananBawah, 1704, 1032, 152, 17), "KLIK KANAN", 14, AbuHijau, false, TextAlignmentOptions.TopRight, 3f);
    }

    void BangunPeringatanTepi()
    {
        // 0 kiri, 1 kanan, 2 atas, 3 bawah (Peringatan di Figcraft)
        string[] nama = { "Peringatan Kiri", "Peringatan Kanan", "Peringatan Atas", "Peringatan Bawah" };
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject(nama[i], typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(akar, false);

            switch (i)
            {
                case 0: rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f); rt.sizeDelta = new Vector2(420, 0); break;
                case 1: rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f); rt.sizeDelta = new Vector2(420, 0); break;
                case 2: rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1); rt.sizeDelta = new Vector2(0, 260); break;
                default: rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0); rt.sizeDelta = new Vector2(0, 260); break;
            }
            rt.anchoredPosition = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.sprite = Gradasi(i);
            img.raycastTarget = false;
            img.color = new Color(Merah.r, Merah.g, Merah.b, 0f);
            tepi[i] = img;
        }
    }

    // ---------- Loop ----------

    void Update()
    {
        bool sembunyi = TangkapManager.selesai || ForsakenClock.selesai;
        grup.alpha = sembunyi ? 0f : 1f;
        if (sembunyi) return;

        CariReferensi();
        var sp = StatusPemain.Instance;

        // teks atas
        Atur(tLokasi, HudData.Lokasi + (HudData.Lantai > 0 ? "  ·  LANTAI " + HudData.Lantai : ""));
        Atur(tLevel, "LEVEL " + RunSelesai.GedungSaatIni);
        Atur(tObjektif, Objektif());
        Atur(tPrompt, string.IsNullOrEmpty(HudData.PromptNpc) ? HudData.Prompt : HudData.PromptNpc);

        var km = KeyManager.Instance;
        int kunci = km != null ? km.Terkumpul : 0;
        Atur(tCurrency, (kunci * RunSelesai.PerKunci + HudData.CurrencyTambahan).ToString());

        panelJam.gameObject.SetActive(HudData.JamTampil);
        if (HudData.JamTampil) Atur(tJam, Jam());

        // sanity dan kontaminasi
        if (sp != null)
        {
            Color cs = Color.Lerp(Emas, Merah, Mathf.InverseLerp(40f, 25f, sp.sanity));
            iSanityIsi.color = cs;
            iSanityIkon.color = cs;
            iSanityIsi.rectTransform.sizeDelta = new Vector2(LebarSanity * sp.SanityPersen, TinggiBar);
            iKontamIsi.rectTransform.sizeDelta = new Vector2(LebarKontam * sp.KontaminasiPersen, TinggiBar);
        }

        UpdateSlot();
        UpdateBaterai();
        UpdateAbility();
        UpdateNotif();
        UpdateTepi();
    }

    void CariReferensi()
    {
        if (nightVision == null) nightVision = FindFirstObjectByType<NightVision>();
        if (inventory == null) inventory = FindFirstObjectByType<Inventory>();
    }

    string Objektif()
    {
        if (!string.IsNullOrEmpty(HudData.ObjektifPaksa)) return HudData.ObjektifPaksa;
        var km = KeyManager.Instance;
        if (km != null && !km.Lengkap)
            return "Kumpulkan kunci  (" + km.Terkumpul + "/" + km.totalKunci + ")";
        return "Matikan Forsaken Clock";
    }

    // Jam dalam game, murni visual: mulai 23:00, maju sesuai HudData.MenitPerDetik
    static string Jam()
    {
        float menit = 23f * 60f + Time.timeSinceLevelLoad * HudData.MenitPerDetik;
        int m = ((int)menit) % 1440;
        return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
    }

    void UpdateSlot()
    {
        string nama; int jumlah;
        bool ada = inventory != null && inventory.ItemUtama(out nama, out jumlah);
        panelSlot.gameObject.SetActive(ada);
        tSlot.gameObject.SetActive(ada);
        if (!ada) return;

        inventory.ItemUtama(out nama, out jumlah);
        var ikon = Ikon(NamaIkonItem(nama));
        iSlotIkon.sprite = ikon;
        iSlotIkon.enabled = ikon != null;
        Atur(tSlot, nama + "  ×" + jumlah);
    }

    void UpdateBaterai()
    {
        string id = GameSession.ProdiAktif != null ? GameSession.ProdiAktif.id : "";
        bool pakai = id == "dkv" || id == "kimia";
        grupBaterai.gameObject.SetActive(pakai);
        if (!pakai) return;

        float pecahan = 0f;
        var sb = SumberBaterai.Instance;
        if (sb != null) pecahan = sb.Pecahan;
        else if (nightVision != null && nightVision.energiMaks > 0f) pecahan = nightVision.energi / nightVision.energiMaks;

        iBateraiIsi.rectTransform.sizeDelta = new Vector2(LebarBaterai * Mathf.Clamp01(pecahan), TinggiBar);
        iBateraiIsi.color = pecahan < 0.2f ? Merah : BateraiHijau;

        int cadangan = inventory != null ? inventory.Jumlah("Baterai") : 0;
        Atur(tCadangan, "Cadangan ×" + cadangan + "  [R]");
    }

    void UpdateAbility()
    {
        string id = GameSession.ProdiAktif != null ? GameSession.ProdiAktif.id : "";
        var ikon = Ikon("Ability_" + NamaIkonProdi(id));
        iAbilityIkon.sprite = ikon;
        iAbilityIkon.enabled = ikon != null;

        float isi = 1f;
        var ac = AbilityController.Instance;
        AbilityBase ab = ac != null ? ac.Ability : null;
        if (ab != null && ab.cooldown > 0f) isi = 1f - ab.SisaCooldown / ab.cooldown;

        iRingIsi.fillAmount = Mathf.Clamp01(isi);
        bool siap = isi >= 0.999f;
        iAbilityIkon.color = siap ? Emas : W(0xE9, 0xDD, 0x9A, 0.5f);
    }

    void UpdateNotif()
    {
        if (sisaNotif <= 0f) { panelNotif.gameObject.SetActive(false); return; }

        sisaNotif -= Time.unscaledDeltaTime;
        if (sisaNotif <= 0f) { panelNotif.gameObject.SetActive(false); return; }

        var cg = panelNotif.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = Mathf.Clamp01(sisaNotif / 0.4f);
    }

    void UpdateTepi()
    {
        bool dikejar = DirectorAI.TingkatSekarang == DirectorAI.Tingkat.Dikejar;
        edge = Mathf.MoveTowards(edge, dikejar ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
        float denyut = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);

        float[] alfa = { 0.333f, 0.333f, 0.267f, 0.267f };   // 0.667 dan 0.533 dari Figcraft, dikali opacity layer 0.5
        for (int i = 0; i < 4; i++)
            tepi[i].color = new Color(Merah.r, Merah.g, Merah.b, alfa[i] * edge * denyut);
    }

    void TampilkanNotif(string teks, float durasi)
    {
        if (tNotif == null) return;

        tNotif.text = teks;
        float lebar = Mathf.Max(440f, tNotif.GetPreferredValues(teks).x + 48f);

        panelNotif.sizeDelta = new Vector2(lebar, 48f);
        panelNotif.anchoredPosition = new Vector2(-lebar * 0.5f, -52f);
        ((RectTransform)tNotif.transform).sizeDelta = new Vector2(lebar, 27f);

        var cg = panelNotif.GetComponent<CanvasGroup>();
        if (cg == null) cg = panelNotif.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 1f;

        panelNotif.gameObject.SetActive(true);
        sisaNotif = durasi;
    }

    static string NamaIkonProdi(string id)
    {
        switch (id)
        {
            case "elektro": return "Elektro";
            case "arsitek": return "Arsitek";
            case "mesin": return "Mesin";
            case "informatika": return "Informatika";
            case "kimia": return "Kimia";
            default: return "DKV";
        }
    }

    static string NamaIkonItem(string nama)
    {
        string n = nama.ToLowerInvariant();
        if (n.Contains("baterai")) return "Item_Baterai";
        if (n.Contains("kunci")) return "Item_Kunci";
        if (n.Contains("kabel")) return "Item_Kabel";
        if (n.Contains("snack")) return "Item_Snack";
        if (n.Contains("obat") || n.Contains("pembersih")) return "Item_Obat";
        return "";
    }

    // ---------- HUD lama ----------

    static void Matikan(TMP_Text t)
    {
        if (t != null) t.gameObject.SetActive(false);
    }

    void SembunyikanHudLama()
    {
        var it = FindFirstObjectByType<Interactor>();
        if (it != null) Matikan(it.teksPrompt);

        var inv = FindFirstObjectByType<Inventory>();
        if (inv != null) { Matikan(inv.teksInventory); Matikan(inv.teksPesan); }

        var nv = FindFirstObjectByType<NightVision>();
        if (nv != null) { Matikan(nv.teksBaterai); Matikan(nv.teksStatus); }

        if (KeyManager.Instance != null) Matikan(KeyManager.Instance.teksKunci);
        if (AbilityController.Instance != null) Matikan(AbilityController.Instance.TeksHud);

        var jam = FindFirstObjectByType<ForsakenClock>();
        if (jam != null) Matikan(jam.teksPesan);
    }

    // ---------- Pembantu UI ----------

    static void Atur(TMP_Text t, string s)
    {
        if (t != null && t.text != s) t.text = s;
    }

    static Sprite Ikon(string nama)
    {
        if (string.IsNullOrEmpty(nama)) return null;
        Sprite s;
        if (!cacheIkon.TryGetValue(nama, out s))
        {
            s = Resources.Load<Sprite>("HUD/Ikon/" + nama);
            cacheIkon[nama] = s;
        }
        return s;
    }

    // x dan y = posisi kiri atas di bingkai Figcraft 1920x1080
    RectTransform Tempat(Transform induk, string nama, Jangkar j, float x, float y, float w, float h)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(induk, false);

        Vector2 a, pos;
        switch (j)
        {
            case Jangkar.KiriAtas: a = new Vector2(0f, 1f); pos = new Vector2(x, -y); break;
            case Jangkar.TengahAtas: a = new Vector2(0.5f, 1f); pos = new Vector2(x - 960f, -y); break;
            case Jangkar.KananAtas: a = new Vector2(1f, 1f); pos = new Vector2(x - 1920f, -y); break;
            case Jangkar.Tengah: a = new Vector2(0.5f, 0.5f); pos = new Vector2(x - 960f, 540f - y); break;
            case Jangkar.KiriBawah: a = new Vector2(0f, 0f); pos = new Vector2(x, 1080f - y); break;
            case Jangkar.TengahBawah: a = new Vector2(0.5f, 0f); pos = new Vector2(x - 960f, 1080f - y); break;
            default: a = new Vector2(1f, 0f); pos = new Vector2(x - 1920f, 1080f - y); break;
        }

        rt.anchorMin = a;
        rt.anchorMax = a;
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    TMP_Text Teks(RectTransform rt, string isi, float ukuran, Color warna, bool tebal, TextAlignmentOptions rata, float spasi)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = isi;
        t.fontSize = ukuran;
        t.color = warna;
        t.alignment = rata;
        t.characterSpacing = spasi;
        t.raycastTarget = false;
        t.overflowMode = TextOverflowModes.Overflow;

        if (tebal)
        {
            if (fontTebal != null) t.font = fontTebal;
            else { if (fontBiasa != null) t.font = fontBiasa; t.fontStyle = FontStyles.Bold; }
        }
        else if (fontBiasa != null) t.font = fontBiasa;

        return t;
    }

    // Gambar polos atau bersudut bulat (radius > 0 memakai sprite 9-slice)
    Image Gambar(RectTransform rt, Sprite sprite, Color warna, float radius)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = warna;

        if (radius > 0f)
        {
            img.sprite = KotakBulat();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 16f / radius;
        }
        else
        {
            img.sprite = sprite;
            img.enabled = sprite != null || warna.a > 0f;
        }
        return img;
    }

    RectTransform Panel(Transform induk, string nama, Jangkar j, float x, float y, float w, float h,
                        float radius, Color isi, float tebalGaris, Color warnaGaris)
    {
        var rt = Tempat(induk, nama, j, x, y, w, h);
        Gambar(rt, null, isi, radius);

        if (tebalGaris > 0f)
        {
            var g = new GameObject("Garis", typeof(RectTransform));
            var grt = (RectTransform)g.transform;
            grt.SetParent(rt, false);
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;

            var img = g.AddComponent<Image>();
            img.raycastTarget = false;
            img.sprite = GarisBulat(tebalGaris * 16f / radius);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 16f / radius;
            img.color = warnaGaris;
        }
        return rt;
    }

    Image Bar(Transform induk, string nama, Jangkar j, float x, float y, float lebar, Color warna)
    {
        Gambar(Tempat(induk, nama + " Track", j, x, y, lebar, TinggiBar), null, Jalur, 5f);
        return Gambar(Tempat(induk, nama + " Isi", j, x, y, lebar, TinggiBar), null, warna, 5f);
    }

    // ---------- Sprite buatan ----------

    static Sprite KotakBulat()
    {
        return BuatKotak("kotak", 0f);
    }

    static Sprite GarisBulat(float tebalTexel)
    {
        return BuatKotak("garis" + tebalTexel.ToString("0.0"), tebalTexel);
    }

    // Persegi bersudut bulat 64x64, radius 16 texel. tebal = 0 untuk isi penuh, > 0 untuk garis tepi.
    static Sprite BuatKotak(string kunci, float tebal)
    {
        Sprite s;
        if (cacheSprite.TryGetValue(kunci, out s)) return s;

        const int n = 64;
        const float R = 16f;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - n * 0.5f) - (n * 0.5f - R);
                float qy = Mathf.Abs(y + 0.5f - n * 0.5f) - (n * 0.5f - R);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                        + Mathf.Min(Mathf.Max(qx, qy), 0f) - R;

                float a = Mathf.Clamp01(0.5f - d);
                if (tebal > 0f) a *= Mathf.Clamp01(d + tebal + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();

        s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                          SpriteMeshType.FullRect, new Vector4(R, R, R, R));
        cacheSprite[kunci] = s;
        return s;
    }

    // Lingkaran penuh, atau cincin dengan tebal = rasio terhadap diameter
    static Sprite Lingkaran(bool cincin, float tebalRasio)
    {
        string kunci = cincin ? "cincin" + tebalRasio.ToString("0.000") : "bulat";
        Sprite s;
        if (cacheSprite.TryGetValue(kunci, out s)) return s;

        const int n = 256;
        float R = n * 0.5f;
        float tebal = tebalRasio * n;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - R, dy = y + 0.5f - R;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(R - d + 0.5f);
                if (cincin) a *= Mathf.Clamp01(d - (R - tebal) + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();

        s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        cacheSprite[kunci] = s;
        return s;
    }

    // Gradasi satu arah: 0 kiri, 1 kanan, 2 atas, 3 bawah. Bagian pekat ada di tepi layar.
    static Sprite Gradasi(int arah)
    {
        string kunci = "grad" + arah;
        Sprite s;
        if (cacheSprite.TryGetValue(kunci, out s)) return s;

        const int n = 64;
        bool datar = arah < 2;
        var tex = datar ? new Texture2D(n, 1, TextureFormat.RGBA32, false)
                        : new Texture2D(1, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f);
            float a;
            switch (arah)
            {
                case 0: a = 1f - t; break;   // pekat di kiri
                case 1: a = t; break;        // pekat di kanan
                case 2: a = t; break;        // pekat di atas (y besar)
                default: a = 1f - t; break;  // pekat di bawah
            }
            if (datar) tex.SetPixel(i, 0, new Color(1f, 1f, 1f, a));
            else tex.SetPixel(0, i, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();

        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        cacheSprite[kunci] = s;
        return s;
    }
}