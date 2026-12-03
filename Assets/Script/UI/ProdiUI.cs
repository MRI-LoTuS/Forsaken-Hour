using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Layar "New Run - Pilih Prodi" sesuai Figma.
public class ProdiUI : MonoBehaviour
{
    static ProdiUI instance;
    static readonly CultureInfo Id = new CultureInfo("id-ID");

    class Kartu
    {
        public ProdiData data;
        public Image kotak, ikonKotak, ikon;
        public TextMeshProUGUI nama, ability, status;
        public TombolFokus fokus;
    }

    ProdiPanel panel;
    Canvas canvas;
    RectTransform bingkai;
    readonly List<Kartu> kartu = new List<Kartu>();
    ProdiData dilihat;
    bool tampil, terbangunKartu;

    TextMeshProUGUI teksCurrency, dTag, dNama, dDeskProdi, dNamaAbility, dInfoAbility, dDeskAbility;
    TextMeshProUGUI nPanggung, sPanggung;
    Image dIkon;
    readonly RectTransform[] isiStat = new RectTransform[4];
    Button tombolKembali, tombolStart, tombolTampilan;
    RawImage gambarKarakter;

    // ---------- API statis ----------
    public static void Tampil(ProdiPanel p)
    {
        if (instance == null)
        {
            var go = new GameObject("ProdiUI");
            instance = go.AddComponent<ProdiUI>();
            instance.Bangun();
        }
        instance.panel = p;
        instance.tampil = true;
        instance.canvas.enabled = true;
        instance.BangunKartu();

        var db = GameDatabase.Instance;
        instance.dilihat = db != null ? db.CariProdi(ProfileService.Current.prodiTerpilih) : null;
        if (instance.dilihat == null && instance.kartu.Count > 0) instance.dilihat = instance.kartu[0].data;

        instance.Segarkan_();
        instance.PilihAwal();
    }

    public static void Sembunyi()
    {
        if (instance == null) return;
        instance.tampil = false;
        instance.canvas.enabled = false;
    }

    public static void Segarkan()
    {
        if (instance != null && instance.tampil) instance.Segarkan_();
    }

    // ---------- Bangun ----------
    void Bangun()
    {
        canvas = UiKit.BuatCanvas(gameObject, 10, out bingkai);
        UiKit.Latar(canvas.transform, "Menu/LatarProdi");
        var b = bingkai;

        UiKit.Teks(b, "NEW RUN  ·  KAMPUS ITK  ·  MALAM HARI", 100, 56, 800, 24, 20, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Teks(b, "PILIH PRODI", 96, 88, 700, 77, 64, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Persegi(b, 100, 170, 140, 4, UiKit.Hex("#B3263A"));

        var krt = UiKit.Anak(b, "Karakter", 780, 250, 360, 600);
        gambarKarakter = krt.gameObject.AddComponent<RawImage>();
        gambarKarakter.raycastTarget = false;
        gambarKarakter.enabled = false;

        // Chip currency
        var chip = UiKit.Kotak(b, "Chip Currency", 1560, 64, 264, 56,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f).transform;
        UiKit.Teks(chip, "CURRENCY", 22, 15, 120, 19, 16, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
        teksCurrency = UiKit.Teks(chip, "0", 140, 11, 102, 34, 28, UiKit.Hex("#E9DD9A"),
            Tebal.Semi, TextAlignmentOptions.TopRight);

        // Panggung
        nPanggung = UiKit.Teks(b, "", 740, 868, 440, 44, 36, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.Top, 4f);
        sPanggung = UiKit.Teks(b, "", 740, 916, 440, 22, 18, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.Top);

        BangunDetail(b);

        // Tombol bawah
        tombolKembali = BuatTombol(b, "‹  Kembali", 96, 944, 240, 64, 26, Tebal.Biasa, false,
            () => panel.Kembali());
        tombolStart = BuatTombol(b, "Start Game  ›", 1494, 944, 330, 64, 28, Tebal.Semi, true,
            () => panel.Mulai());
        tombolTampilan = BuatTombol(b, "Ubah Tampilan", 820, 960, 280, 52, 22, Tebal.Biasa, false,
            () => panel.BukaTampilan());

        UiKit.Teks(b, "Panah: pilih      Enter: pilih / mulai      Esc: kembali", 560, 1030, 800, 22, 18,
            UiKit.Hex("#6F7F82"), Tebal.Biasa, TextAlignmentOptions.Top, 1f);
    }

    Button BuatTombol(Transform b, string label, float x, float y, float w, float h, float ukuran,
                      Tebal tebal, bool utama, UnityEngine.Events.UnityAction klik)
    {
        Color isiN = utama ? UiKit.Hex("#8F1F31", 0.949f) : UiKit.Hex("#FFFFFF", 0.0392f);
        Color garisN = utama ? UiKit.Hex("#E0707F") : UiKit.Hex("#FFFFFF", 0.1333f);
        var isi = UiKit.Kotak(b, "Tombol " + label, x, y, w, h, isiN, garisN, 1f);
        isi.raycastTarget = true;
        var btn = isi.gameObject.AddComponent<Button>();
        btn.targetGraphic = isi;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(klik);

        var t = UiKit.Teks(isi.transform, label, 0, 0, w, h, ukuran,
            utama ? Color.white : UiKit.Hex("#CFD8DA"), tebal, TextAlignmentOptions.Center);

        if (utama)
            TombolFokus.Pasang(isi, isiN, isiN, garisN, UiKit.Hex("#E9DD9A"), 1f, 2f);
        else
            TombolFokus.Pasang(isi, isiN, UiKit.Hex("#8F1F31", 0.949f), garisN, UiKit.Hex("#E0707F"), 1f, 1f,
                t, UiKit.Hex("#CFD8DA"), Color.white);
        return btn;
    }

    void BangunDetail(Transform b)
    {
        var d = UiKit.Kotak(b, "Panel Detail", 1200, 200, 624, 688,
            UiKit.Hex("#FFFFFF", 0.0314f), UiKit.Hex("#FFFFFF", 0.1216f), 1f).transform;

        dTag = UiKit.Teks(d, "", 36, 32, 400, 19, 16, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 4f);
        dNama = UiKit.Teks(d, "", 36, 58, 552, 53, 44, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 2f);
        dDeskProdi = UiKit.Teks(d, "", 36, 118, 552, 27, 22, UiKit.Hex("#CFD8DA"));
        UiKit.Persegi(d, 36, 168, 552, 1, UiKit.Hex("#FFFFFF", 0.1333f));

        var kotakIkon = UiKit.Kotak(d, "Ikon Ability", 36, 192, 72, 72,
            UiKit.Hex("#8F1F31", 0.251f), UiKit.Hex("#B3263A"), 2f, 6f);
        var irt = UiKit.Anak(kotakIkon.transform, "Ikon", 14, 14, 44, 44);
        dIkon = irt.gameObject.AddComponent<Image>();
        dIkon.preserveAspect = true;
        dIkon.color = UiKit.Hex("#E9DD9A");
        dIkon.raycastTarget = false;

        dNamaAbility = UiKit.Teks(d, "", 128, 194, 460, 31, 26, UiKit.Hex("#EBE6D2"), Tebal.Semi);
        dInfoAbility = UiKit.Teks(d, "", 128, 236, 460, 19, 16, UiKit.Hex("#E0707F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 2f);
        dDeskAbility = UiKit.Teks(d, "", 36, 292, 552, 120, 22, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);

        UiKit.Teks(d, "KARAKTERISTIK", 36, 440, 400, 19, 16, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 4f);

        string[] nama = { "Kontrol Stalker", "Utilitas", "Stealth", "Kerumitan" };
        for (int i = 0; i < 4; i++)
        {
            float y = 480 + 48 * i;
            UiKit.Teks(d, nama[i], 36, y, 180, 24, 20, UiKit.Hex("#CFD8DA"));
            UiKit.Kotak(d, "Track" + i, 220, y + 10, 368, 8, UiKit.Hex("#FFFFFF", 0.102f), Color.clear, 0f);
            var isi = UiKit.Kotak(d, "Isi" + i, 220, y + 10, 368, 8,
                i == 3 ? UiKit.Hex("#B3263A") : UiKit.Hex("#E9DD9A"), Color.clear, 0f);
            isiStat[i] = (RectTransform)isi.transform;
        }
    }

    void BangunKartu()
    {
        if (terbangunKartu) return;
        var db = GameDatabase.Instance;
        if (db == null) { Debug.LogWarning("ProdiUI: GameDatabase tidak ada."); return; }

        int n = 0;
        foreach (var prodi in db.semuaProdi)
        {
            if (prodi == null) continue;
            if (n >= 6) { Debug.LogWarning("ProdiUI: hanya 6 kartu yang muat."); break; }

            float x = 96 + 330 * (n % 2);
            float y = 200 + 236 * (n / 2);
            var k = new Kartu { data = prodi };

            k.kotak = UiKit.Kotak(bingkai, "Kartu " + prodi.namaTampil, x, y, 310, 216,
                UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
            k.kotak.raycastTarget = true;
            var btn = k.kotak.gameObject.AddComponent<Button>();
            btn.targetGraphic = k.kotak;
            btn.transition = Selectable.Transition.None;
            var kk = k;
            btn.onClick.AddListener(() => panel.PilihKartu(kk.data));

            k.ikonKotak = UiKit.Kotak(k.kotak.transform, "Ikon", 24, 24, 64, 64,
                UiKit.Hex("#FFFFFF", 0.0588f), UiKit.Hex("#E9DD9A"), 2f);
            var irt = UiKit.Anak(k.ikonKotak.transform, "Ikon Ability", 12, 12, 40, 40);
            k.ikon = irt.gameObject.AddComponent<Image>();
            k.ikon.preserveAspect = true;
            k.ikon.color = UiKit.Hex("#E9DD9A");
            k.ikon.raycastTarget = false;
            k.ikon.sprite = IkonAbility(prodi);
            k.ikon.enabled = k.ikon.sprite != null;

            k.nama = UiKit.Teks(k.kotak.transform, prodi.namaTampil, 24, 108, 262, 34, 28,
                UiKit.Hex("#EBE6D2"), Tebal.Semi);
            k.ability = UiKit.Teks(k.kotak.transform, prodi.namaAbility, 24, 146, 262, 22, 18,
                UiKit.Hex("#8FA39F"));
            k.status = UiKit.Teks(k.kotak.transform, "", 24, 178, 262, 19, 16, UiKit.Hex("#E9DD9A"),
                Tebal.Semi, TextAlignmentOptions.TopLeft, 2f);

            k.fokus = TombolFokus.Pasang(k.kotak,
                UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#8F1F31", 0.2f),
                UiKit.Hex("#FFFFFF", 0.1333f), UiKit.Hex("#B3263A"), 1f, 3f);
            k.fokus.saatFokus = () => { dilihat = kk.data; TampilDetail(); };

            kartu.Add(k);
            n++;
        }
        terbangunKartu = true;
    }

    static Sprite IkonAbility(ProdiData p)
    {
        string s = ((p.id ?? "") + " " + (p.namaTampil ?? "")).ToLowerInvariant();
        string f = null;
        if (s.Contains("elektro")) f = "Ability_Elektro";
        else if (s.Contains("arsitek")) f = "Ability_Arsitek";
        else if (s.Contains("informatika")) f = "Ability_Informatika";
        else if (s.Contains("kimia")) f = "Ability_Kimia";
        else if (s.Contains("mesin")) f = "Ability_Mesin";
        else if (s.Contains("dkv") || s.Contains("desain")) f = "Ability_DKV";
        return f == null ? null : Resources.Load<Sprite>("HUD/Ikon/" + f);
    }

    // ---------- Data ----------
    void Segarkan_()
    {
        var p = ProfileService.Current;
        int level = Progresi.Level(p.exp);
        teksCurrency.text = p.currency.ToString("N0", Id);

        foreach (var k in kartu)
        {
            bool buka = ProfileService.ProdiTerbuka(k.data.id);
            bool pilih = k.data.id == p.prodiTerpilih;

            if (pilih) { k.status.text = "TERPILIH"; k.status.color = UiKit.Hex("#E0707F"); }
            else if (buka) { k.status.text = "TERBUKA"; k.status.color = UiKit.Hex("#E9DD9A"); }
            else if (level < k.data.levelSyarat)
            { k.status.text = "BUTUH LV " + k.data.levelSyarat; k.status.color = UiKit.Hex("#6F7F82"); }
            else
            { k.status.text = "TERKUNCI  ·  " + k.data.hargaUnlock.ToString("N0", Id); k.status.color = UiKit.Hex("#6F7F82"); }

            k.fokus.isiNormal = pilih ? UiKit.Hex("#8F1F31", 0.1f)
                              : buka ? UiKit.Hex("#FFFFFF", 0.0392f) : UiKit.Hex("#FFFFFF", 0.0196f);
            k.fokus.garisNormal = pilih ? UiKit.Hex("#B3263A")
                                : buka ? UiKit.Hex("#FFFFFF", 0.1333f) : UiKit.Hex("#FFFFFF", 0.0784f);

            float a = buka ? 1f : 0.45f;
            var c = UiKit.Hex("#E9DD9A"); c.a = a; k.ikon.color = c;
            k.nama.color = buka ? UiKit.Hex("#EBE6D2") : UiKit.Hex("#8FA39F");

            bool fokus = EventSystem.current != null
                      && EventSystem.current.currentSelectedGameObject == k.kotak.gameObject;
            k.fokus.Terapkan(fokus);
        }
        TampilDetail();
    }

    void TampilDetail()
    {
        if (dilihat == null) return;
        var p = ProfileService.Current;
        bool buka = ProfileService.ProdiTerbuka(dilihat.id);
        bool pilih = dilihat.id == p.prodiTerpilih;

        dTag.text = pilih ? "PRODI TERPILIH" : (buka ? "PRODI TERBUKA" : "PRODI TERKUNCI");
        dNama.text = dilihat.namaTampil.ToUpperInvariant();
        dDeskProdi.text = dilihat.deskripsi;
        dNamaAbility.text = dilihat.namaAbility;
        dInfoAbility.text = dilihat.infoAbility;
        dDeskAbility.text = dilihat.deskripsiAbility;

        var ik = IkonAbility(dilihat);
        dIkon.sprite = ik;
        dIkon.enabled = ik != null;

        SetStat(0, dilihat.statKontrol);
        SetStat(1, dilihat.statUtilitas);
        SetStat(2, dilihat.statStealth);
        SetStat(3, dilihat.statKerumitan);

        TampilKarakter(dilihat);
        nPanggung.text = dilihat.namaTampil.ToUpperInvariant();
        sPanggung.text = string.IsNullOrEmpty(dilihat.ruangAwal) ? "" : "Starting room: " + dilihat.ruangAwal;

        tombolTampilan.gameObject.SetActive(pilih && panel != null && panel.AdaPanelTampilan);
    }

    void SetStat(int i, float v)
    {
        var rt = isiStat[i];
        rt.sizeDelta = new Vector2(368f * Mathf.Clamp01(v), 8f);
    }

    // ---------- Fokus ----------
    void PilihAwal()
    {
        if (EventSystem.current == null) return;
        var target = kartu.Find(k => k.data == dilihat);
        var go = target != null ? target.kotak.gameObject : tombolStart.gameObject;
        EventSystem.current.SetSelectedGameObject(go);
    }

    void Update()
    {
        if (!tampil || EventSystem.current == null || KonfirmasiUI.Tampil) return;

        var sel = EventSystem.current.currentSelectedGameObject;
        bool dikenal = sel == tombolKembali.gameObject || sel == tombolStart.gameObject
                    || sel == tombolTampilan.gameObject;
        foreach (var k in kartu) if (sel == k.kotak.gameObject) dikenal = true;
        if (!dikenal) PilihAwal();
    }

    static string NamaBerkas(ProdiData p)
    {
        string s = ((p.id ?? "") + " " + (p.namaTampil ?? "")).ToLowerInvariant();
        if (s.Contains("elektro")) return "Karakter_Elektro";
        if (s.Contains("arsitek")) return "Karakter_Arsitek";
        if (s.Contains("mesin")) return "Karakter_Mesin";
        if (s.Contains("informatika")) return "Karakter_Informatika";
        if (s.Contains("kimia")) return "Karakter_Kimia";
        if (s.Contains("dkv") || s.Contains("desain")) return "Karakter_DKV";
        return null;
    }

    readonly Dictionary<string, Texture2D> cacheKarakter = new Dictionary<string, Texture2D>();

    void TampilKarakter(ProdiData p)
    {
        if (gambarKarakter == null) return;
        string nama = NamaBerkas(p);
        if (nama == null) { gambarKarakter.enabled = false; return; }

        Texture2D tex;
        if (!cacheKarakter.TryGetValue(nama, out tex))
        {
            tex = Resources.Load<Texture2D>("Menu/Prodi/" + nama);
            cacheKarakter[nama] = tex;
            if (tex == null) Debug.LogWarning("Karakter tidak ditemukan: Resources/Menu/Prodi/" + nama);
        }
        gambarKarakter.texture = tex;
        gambarKarakter.enabled = tex != null;

        // Prodi terkunci: karakter gelap dan pudar
        bool buka = ProfileService.ProdiTerbuka(p.id);
        gambarKarakter.color = buka ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.75f);
    }
}