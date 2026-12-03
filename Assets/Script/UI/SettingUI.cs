using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Layar Settings (4 tab) sesuai Figma "Settings - *".
public class SettingsUI : MonoBehaviour
{
    static SettingsUI instance;

    enum Tipe { Slider, Toggle, Pemilih, Tombol }

    class Baris
    {
        public Tipe tipe;
        public string nama, deskripsi, rentang, bawaan, bawaanOverride, teksTombol;
        public float min, max, langkah;
        public Func<PlayerProfile, float> ambilF;
        public Action<PlayerProfile, float> setelF;
        public Func<PlayerProfile, bool> ambilB;
        public Action<PlayerProfile, bool> setelB;
        public Func<string[]> opsi;
        public Func<PlayerProfile, int> ambilI;
        public Action<PlayerProfile, int> setelI;
        public Action<PlayerProfile> terap;

        public Image latar, isiSlider, knobDalam, kotakToggle, knobToggle;
        public TextMeshProUGUI teksNama, teksNilai;
        public Slider slider;
    }

    class Tab
    {
        public string nama;
        public List<Baris> baris = new List<Baris>();
        public Image kotak;
        public TextMeshProUGUI label;
        public GameObject panah, wadah;
    }

    ISettingsHost panel;
    GameObject wadahResetProfil;
    Canvas canvas;
    readonly List<Tab> tabs = new List<Tab>();
    TextMeshProUGUI dJudul, dIsi, dBawaan, dRentang;
    int tabAktif, idx;
    bool fokusBaris, tampil, menyegarkan;

    // ---------- API statis ----------
    public static void Tampil(ISettingsHost p, int urutan = 10)
    {
        if (instance == null)
        {
            var go = new GameObject("SettingsUI");
            instance = go.AddComponent<SettingsUI>();
            instance.Bangun();
        }
        instance.panel = p;
        instance.tampil = true;
        instance.canvas.sortingOrder = urutan;
        instance.canvas.enabled = true;
        instance.wadahResetProfil.SetActive(p.BolehResetProfil);
        instance.SegarkanSemua_();
        instance.PilihTab(0);
    }

    public static void Sembunyi()
    {
        if (instance == null) return;
        instance.tampil = false;
        instance.canvas.enabled = false;
    }

    public static void SegarkanSemua()
    {
        if (instance != null && instance.tampil) instance.SegarkanSemua_();
    }

    // ---------- Data baris ----------
    static PlayerProfile Bawaan()
    {
        var d = new PlayerProfile();
        SettingsService.KembalikanBawaan(d);
        return d;
    }

    static string Persen(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }

    static Baris SliderBaris(string nama, string desk, float min, float max, float langkah,
        Func<PlayerProfile, float> ambil, Action<PlayerProfile, float> setel, Action<PlayerProfile> terap = null)
    {
        return new Baris
        {
            tipe = Tipe.Slider,
            nama = nama,
            deskripsi = desk,
            min = min,
            max = max,
            langkah = langkah,
            ambilF = ambil,
            setelF = setel,
            terap = terap,
            rentang = Persen(min) + " – " + Persen(max)
        };
    }

    static Baris ToggleBaris(string nama, string desk,
        Func<PlayerProfile, bool> ambil, Action<PlayerProfile, bool> setel, Action<PlayerProfile> terap = null)
    {
        return new Baris
        {
            tipe = Tipe.Toggle,
            nama = nama,
            deskripsi = desk,
            ambilB = ambil,
            setelB = setel,
            terap = terap,
            rentang = "ON / OFF"
        };
    }

    static Baris PemilihBaris(string nama, string desk, Func<string[]> opsi,
        Func<PlayerProfile, int> ambil, Action<PlayerProfile, int> setel,
        Action<PlayerProfile> terap = null, string bawaanOverride = null)
    {
        return new Baris
        {
            tipe = Tipe.Pemilih,
            nama = nama,
            deskripsi = desk,
            opsi = opsi,
            ambilI = ambil,
            setelI = setel,
            terap = terap,
            bawaanOverride = bawaanOverride
        };
    }

    static Baris TombolBaris(string nama, string desk, string teks)
    {
        return new Baris
        {
            tipe = Tipe.Tombol,
            nama = nama,
            deskripsi = desk,
            teksTombol = teks,
            rentang = "Tetap"
        };
    }

    static string[] DaftarRes()
    {
        var l = SettingsService.DaftarResolusi();
        var s = new string[l.Count];
        for (int i = 0; i < l.Count; i++) s[i] = l[i].width + " × " + l[i].height;
        return s;
    }

    static int IndexRes(PlayerProfile p)
    {
        var l = SettingsService.DaftarResolusi();
        if (l.Count == 0) return 0;
        if (p.resolusiIndex >= 0 && p.resolusiIndex < l.Count) return p.resolusiIndex;
        for (int i = 0; i < l.Count; i++)
            if (l[i].width == Screen.width && l[i].height == Screen.height) return i;
        return l.Count - 1;
    }

    void SiapkanTab()
    {
        var a = new Tab { nama = "Audio" };
        a.baris.Add(SliderBaris("Master Volume", "Mengatur volume seluruh suara dalam game.",
            0f, 1f, 0.05f, p => p.volumeMaster, (p, v) => p.volumeMaster = v, SettingsService.TerapkanAudio));
        a.baris.Add(SliderBaris("Music", "Mengatur volume musik latar. Musik yang lebih pelan membuat langkah dan napas Stalker lebih mudah terdengar.",
            0f, 1f, 0.05f, p => p.volumeMusik, (p, v) => p.volumeMusik = v, SettingsService.TerapkanAudio));
        a.baris.Add(SliderBaris("Sound Effects", "Mengatur volume langkah, pintu, dan suara benda. Naikkan agar petunjuk suara lebih jelas.",
            0f, 1f, 0.05f, p => p.volumeSfx, (p, v) => p.volumeSfx = v, SettingsService.TerapkanAudio));
        a.baris.Add(SliderBaris("Ambience", "Mengatur volume suara latar ruangan, seperti dengung lampu dan angin.",
            0f, 1f, 0.05f, p => p.volumeAmbience, (p, v) => p.volumeAmbience = v));
        a.baris.Add(SliderBaris("NPC Voice", "Mengatur volume suara dialog NPC.",
            0f, 1f, 0.05f, p => p.volumeSuaraNpc, (p, v) => p.volumeSuaraNpc = v));
        tabs.Add(a);

        var c = new Tab { nama = "Controls" };
        c.baris.Add(SliderBaris("Mouse Sensitivity", "Kecepatan kamera mengikuti gerakan mouse. Turunkan bila sulit membidik saat Stalker sedang mengejar.",
            0.1f, 1f, 0.05f, p => p.sensitivitas / 2f, (p, v) => p.sensitivitas = v * 2f));
        c.baris.Add(ToggleBaris("Invert Y-Axis", "Membalik arah kamera atas dan bawah.",
            p => p.invertY, (p, v) => p.invertY = v));
        c.baris.Add(TombolBaris("Sprint", "Tahan untuk berlari. Berlari menimbulkan suara yang menarik perhatian Stalker. Tombol belum bisa diganti.", "Left Shift"));
        c.baris.Add(TombolBaris("Interact / Take", "Mengambil item, membuka pintu, dan berinteraksi. Tombol belum bisa diganti.", "F"));
        c.baris.Add(TombolBaris("Ability", "Memakai kemampuan prodi. Tombol belum bisa diganti.", "Right Mouse"));
        tabs.Add(c);

        var g = new Tab { nama = "Graphics" };
        g.baris.Add(PemilihBaris("Quality Preset", "Mengatur kualitas visual secara keseluruhan. Turunkan ke Low bila frame rate jatuh di area dengan banyak lampu dan bayangan.",
            () => new[] { "Low", "Medium", "High" }, p => Mathf.Clamp(p.kualitas, 0, 2), (p, i) => p.kualitas = i,
            SettingsService.TerapkanGrafis));
        g.baris.Add(PemilihBaris("Resolution", "Ukuran gambar dalam piksel. Resolusi lebih rendah menaikkan frame rate.",
            DaftarRes, IndexRes, (p, i) => p.resolusiIndex = i, SettingsService.TerapkanLayar, "Sesuai monitor"));
        g.baris.Add(PemilihBaris("Window Mode", "Fullscreen memenuhi layar. Windowed tampil dalam jendela.",
            () => new[] { "Fullscreen", "Windowed" }, p => p.layarPenuh ? 0 : 1, (p, i) => p.layarPenuh = (i == 0),
            SettingsService.TerapkanLayar));
        g.baris.Add(ToggleBaris("VSync", "Menyamakan frame dengan layar agar gambar tidak robek. Matikan bila input terasa lambat.",
            p => p.vsync, (p, v) => p.vsync = v, SettingsService.TerapkanGrafis));
        g.baris.Add(SliderBaris("Brightness", "Mengatur kecerahan gambar. Naikkan bila lorong terlalu gelap.",
            0f, 1f, 0.05f, p => p.kecerahan, (p, v) => p.kecerahan = v));
        tabs.Add(g);

        var k = new Tab { nama = "Accessibility" };
        k.baris.Add(ToggleBaris("Reduce Screen Shake", "Mengurangi getar layar saat Stalker mendekat atau menangkap. Peringatan tetap muncul lewat vignette merah.",
            p => p.kurangiGetar, (p, v) => p.kurangiGetar = v));
        k.baris.Add(ToggleBaris("Reduce Flicker", "Mengurangi kedipan lampu dan efek strobo.",
            p => p.kurangiKedip, (p, v) => p.kurangiKedip = v));
        k.baris.Add(PemilihBaris("Colorblind Mode", "Menyesuaikan warna penting agar lebih mudah dibedakan.",
            () => new[] { "Off", "Protanopia", "Deuteranopia", "Tritanopia" },
            p => Mathf.Clamp(p.modeButaWarna, 0, 3), (p, i) => p.modeButaWarna = i));
        k.baris.Add(ToggleBaris("Subtitles", "Menampilkan teks untuk dialog NPC dan suara penting.",
            p => p.subtitle, (p, v) => p.subtitle = v));
        k.baris.Add(SliderBaris("Vignette Intensity", "Mengatur kekuatan vinyet merah saat Sanity rendah.",
            0f, 1f, 0.05f, p => p.intensitasVinyet, (p, v) => p.intensitasVinyet = v));
        tabs.Add(k);
    }

    void HitungBawaan()
    {
        var d = Bawaan();
        foreach (var t in tabs)
            foreach (var r in t.baris)
            {
                switch (r.tipe)
                {
                    case Tipe.Slider: r.bawaan = Persen(r.ambilF(d)); break;
                    case Tipe.Toggle: r.bawaan = r.ambilB(d) ? "ON" : "OFF"; break;
                    case Tipe.Tombol: r.bawaan = r.teksTombol; break;
                    case Tipe.Pemilih:
                        var o = r.opsi();
                        if (r.bawaanOverride != null) { r.bawaan = r.bawaanOverride; r.rentang = "Daftar monitor"; }
                        else
                        {
                            r.bawaan = o.Length > 0 ? o[Mathf.Clamp(r.ambilI(d), 0, o.Length - 1)] : "-";
                            r.rentang = string.Join(" / ", o);
                        }
                        break;
                }
            }
    }

    // ---------- Bangun UI ----------
    void Bangun()
    {
        RectTransform b;
        canvas = UiKit.BuatCanvas(gameObject, 10, out b);
        UiKit.Latar(canvas.transform, "Menu/LatarSettings");
        var bl = new GameObject("Blokir", typeof(RectTransform));
        var brt = (RectTransform)bl.transform;
        brt.SetParent(canvas.transform, false);
        brt.SetAsFirstSibling();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = brt.offsetMax = Vector2.zero;
        var bi = bl.AddComponent<Image>();
        bi.color = new Color(0f, 0f, 0f, 0f);
        bi.raycastTarget = true;


        UiKit.Teks(b, "FORSAKEN HOUR  ·  PENGATURAN", 164, 72, 800, 27, 22, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Teks(b, "SETTINGS", 160, 100, 900, 106, 88, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 6f);
        UiKit.Persegi(b, 164, 224, 140, 4, UiKit.Hex("#B3263A"));

        var pn = UiKit.Kotak(b, "Panel Pengaturan", 600, 290, 1160, 572,
            UiKit.Hex("#0B1014", 0.82f), UiKit.Hex("#FFFFFF", 0.1333f), 1f).transform;

        SiapkanTab();
        for (int t = 0; t < tabs.Count; t++)
        {
            var tab = tabs[t];
            var w = UiKit.Anak(pn, "Tab " + tab.nama, 0, 0, 1160, 572);
            tab.wadah = w.gameObject;
            for (int i = 0; i < tab.baris.Count; i++) BuatBaris(w, tab.baris[i], i, t);
            BuatTombolTab(b, tab, t);
        }
        HitungBawaan();

        // Kolom deskripsi
        UiKit.Persegi(pn, 768, 32, 1, 508, UiKit.Hex("#FFFFFF", 0.102f));
        var kd = UiKit.Anak(pn, "Kolom Deskripsi", 792, 32, 336, 508);
        UiKit.Teks(kd, "DESKRIPSI", 0, 0, 300, 18, 15, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
        dJudul = UiKit.Teks(kd, "", 0, 32, 336, 39, 32, UiKit.Hex("#EBE6D2"), Tebal.Semi);
        dIsi = UiKit.Teks(kd, "", 0, 85, 336, 132, 22, UiKit.Hex("#D9CF8E"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);
        UiKit.Persegi(kd, 0, 231, 336, 1, UiKit.Hex("#FFFFFF", 0.102f));
        UiKit.Teks(kd, "DEFAULT", 0, 251, 150, 18, 15, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
        dBawaan = UiKit.Teks(kd, "", 100, 246.5f, 236, 27, 22, UiKit.Hex("#E8E4D4"),
            Tebal.Semi, TextAlignmentOptions.TopRight);
        UiKit.Teks(kd, "RENTANG", 0, 293, 150, 18, 15, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
        dRentang = UiKit.Teks(kd, "", 100, 288.5f, 236, 27, 22, UiKit.Hex("#E8E4D4"),
            Tebal.Semi, TextAlignmentOptions.TopRight);

        // Footer
        UiKit.Tombol(b, "Restore Defaults", 1244, 972, 300, 56,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), UiKit.Hex("#CFD8DA"),
            24, Tebal.Biasa, () => panel.ResetPengaturan());

        var back = UiKit.Kotak(b, "Tombol Back", 1560, 972, 200, 56,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        back.raycastTarget = true;
        var bb = back.gameObject.AddComponent<Button>();
        bb.targetGraphic = back;
        bb.transition = Selectable.Transition.None;
        bb.navigation = new Navigation { mode = Navigation.Mode.None };
        bb.onClick.AddListener(() => panel.Kembali());
        UiKit.Teks(back.transform, "Back", 25, 13.5f, 100, 29, 24, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 1f);
        UiKit.Teks(back.transform, "ESC", 139, 19, 50, 18, 15, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);

        // Tambahan: reset profil (ada di UI lama)
        // Reset profil: disembunyikan bila dibuka dari menu Pause
        var wr = UiKit.Anak(b, "Wadah Reset Profil", 0, 0, 1920, 1080);
        wadahResetProfil = wr.gameObject;
        UiKit.Tombol(wr, "Reset Profil", 160, 640, 380, 56,
            UiKit.Hex("#FFFFFF", 0.0196f), UiKit.Hex("#FFFFFF", 0.078f), UiKit.Hex("#E0707F"),
            22, Tebal.Biasa, () => panel.ResetProfil());

        UiKit.Teks(b, "Panah: pilih      Kiri / Kanan: ubah nilai      Tab: ke daftar tab      Esc: kembali",
            164, 988, 800, 24, 20, UiKit.Hex("#6F7F82"), Tebal.Biasa, TextAlignmentOptions.TopLeft, 1f);
    }

    void BuatTombolTab(Transform b, Tab tab, int i)
    {
        tab.kotak = UiKit.Kotak(b, "Tab " + tab.nama, 160, 290 + 80 * i, 380, 68,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        tab.kotak.raycastTarget = true;
        var btn = tab.kotak.gameObject.AddComponent<Button>();
        btn.targetGraphic = tab.kotak;
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        int idxTab = i;
        btn.onClick.AddListener(() => { fokusBaris = false; PilihTab(idxTab); });

        tab.label = UiKit.Teks(tab.kotak.transform, tab.nama, 29, 17, 300, 34, 28, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 1f);
        tab.panah = UiKit.Teks(tab.kotak.transform, "›", 337, 13.5f, 30, 41, 34, Color.white).gameObject;
    }

    void Pusatkan(RectTransform rt, float d)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(d, d);
        rt.anchoredPosition = Vector2.zero;
    }

    Button Area(Transform induk, float x, float y, float w, float h, UnityAction klik)
    {
        var rt = UiKit.Anak(induk, "Area", x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(klik);
        return b;
    }

    void BuatBaris(Transform wadah, Baris r, int i, int t)
    {
        r.latar = UiKit.Kotak(wadah, "Baris " + r.nama, 32, 32 + 104 * i, 720, 92,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        r.latar.raycastTarget = true;
        var bl = r.latar.gameObject.AddComponent<Button>();
        bl.targetGraphic = r.latar;
        bl.transition = Selectable.Transition.None;
        bl.navigation = new Navigation { mode = Navigation.Mode.None };
        bl.onClick.AddListener(() => FokusKe(t, i));

        var tr = r.latar.transform;
        r.teksNama = UiKit.Teks(tr, r.nama, 29, 30.5f, 320, 31, 26, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 1f);

        switch (r.tipe)
        {
            case Tipe.Slider:
                {
                    var kontrol = UiKit.Anak(tr, "Kontrol Slider", 291, 31, 400, 30);
                    var hit = UiKit.Anak(kontrol, "SliderHit", 0, 0, 300, 30);
                    var hi = hit.gameObject.AddComponent<Image>();
                    hi.color = new Color(0f, 0f, 0f, 0f);
                    hi.raycastTarget = true;

                    UiKit.Kotak(hit, "Track", 0, 11, 300, 8, UiKit.Hex("#FFFFFF", 0.1216f), Color.clear, 0f);

                    var fa = UiKit.Anak(hit, "AreaIsi", 0, 11, 300, 8);
                    r.isiSlider = UiKit.Kotak(fa, "Isi", 0, 0, 300, 8, UiKit.Hex("#B3263A"), Color.clear, 0f);
                    var isiRt = (RectTransform)r.isiSlider.transform;
                    isiRt.anchorMin = Vector2.zero;
                    isiRt.anchorMax = Vector2.one;
                    isiRt.offsetMin = isiRt.offsetMax = Vector2.zero;

                    var ha = UiKit.Anak(hit, "AreaKnob", 0, 0, 300, 30);
                    ha.anchorMin = Vector2.zero;
                    ha.anchorMax = Vector2.one;
                    ha.offsetMin = ha.offsetMax = Vector2.zero;
                    var knob = UiKit.Bulat(ha, 0, 0, 22, UiKit.Hex("#07090B"));
                    Pusatkan((RectTransform)knob.transform, 22);
                    r.knobDalam = UiKit.Bulat(knob.transform, 0, 0, 16, UiKit.Hex("#E9DD9A"));
                    Pusatkan((RectTransform)r.knobDalam.transform, 16);

                    r.slider = hit.gameObject.AddComponent<Slider>();
                    r.slider.fillRect = isiRt;
                    r.slider.handleRect = (RectTransform)knob.transform;
                    r.slider.direction = Slider.Direction.LeftToRight;
                    r.slider.minValue = r.min;
                    r.slider.maxValue = r.max;
                    r.slider.transition = Selectable.Transition.None;
                    r.slider.navigation = new Navigation { mode = Navigation.Mode.None };
                    r.slider.onValueChanged.AddListener(v => SaatSlider(r, t, i, v));

                    r.teksNilai = UiKit.Teks(kontrol, "", 320, -0.5f, 72, 31, 26, UiKit.Hex("#F2ECC8"),
                        Tebal.Semi, TextAlignmentOptions.TopRight);
                    break;
                }
            case Tipe.Toggle:
                {
                    var kontrol = UiKit.Anak(tr, "Kontrol Toggle", 351, 29, 340, 34);
                    r.kotakToggle = UiKit.Kotak(kontrol, "Toggle", 204, 1, 64, 32,
                        UiKit.Hex("#FFFFFF", 0.1216f), UiKit.Hex("#FFFFFF", 0.2f), 1f, 16f);
                    r.knobToggle = UiKit.Bulat(r.kotakToggle.transform, 4, 4, 24, UiKit.Hex("#8FA39F"));
                    r.teksNilai = UiKit.Teks(kontrol, "", 284, 1.5f, 56, 31, 26, UiKit.Hex("#8FA39F"),
                        Tebal.Semi, TextAlignmentOptions.TopRight);
                    Area(kontrol, 190, -4, 150, 42, () => { FokusKe(t, i); Ubah(r, 1); });
                    break;
                }
            case Tipe.Pemilih:
                {
                    var kontrol = UiKit.Anak(tr, "Kontrol Pemilih", 299, 28, 392, 36);
                    UiKit.Teks(kontrol, "‹", 0, -4, 24, 44, 36, UiKit.Hex("#E9DD9A"),
                        Tebal.Biasa, TextAlignmentOptions.Top);
                    r.teksNilai = UiKit.Teks(kontrol, "", 36, 2.5f, 320, 31, 26, Color.white,
                        Tebal.Semi, TextAlignmentOptions.Top);
                    UiKit.Teks(kontrol, "›", 368, -4, 24, 44, 36, UiKit.Hex("#E9DD9A"),
                        Tebal.Biasa, TextAlignmentOptions.Top);
                    Area(kontrol, -10, -4, 50, 44, () => { FokusKe(t, i); Ubah(r, -1); });
                    Area(kontrol, 352, -4, 50, 44, () => { FokusKe(t, i); Ubah(r, 1); });
                    break;
                }
            case Tipe.Tombol:
                {
                    var tmp = UiKit.Teks(tr, r.teksTombol, 0, 0, 300, 29, 24, UiKit.Hex("#F2ECC8"), Tebal.Semi);
                    float lebar = Mathf.Max(147f, tmp.GetPreferredValues(r.teksTombol).x + 42f);
                    Destroy(tmp.gameObject);

                    var kotak = UiKit.Kotak(tr, "Tombol Kunci", 691 - lebar, 22, lebar, 48,
                        UiKit.Hex("#FFFFFF", 0.0784f), UiKit.Hex("#FFFFFF", 0.2f), 1f);
                    UiKit.Teks(kotak.transform, r.teksTombol, 0, 9.5f, lebar, 29, 24, UiKit.Hex("#F2ECC8"),
                        Tebal.Semi, TextAlignmentOptions.Top);
                    break;
                }
        }
    }

    // ---------- Tampilan ----------
    void SegarkanSemua_()
    {
        foreach (var t in tabs) foreach (var r in t.baris) Segarkan(r);
        HitungBawaan();
    }

    void Segarkan(Baris r)
    {
        var p = ProfileService.Current;
        menyegarkan = true;
        switch (r.tipe)
        {
            case Tipe.Slider:
                float v = r.ambilF(p);
                r.slider.SetValueWithoutNotify(v);
                r.teksNilai.text = Persen(v);
                break;
            case Tipe.Toggle:
                bool on = r.ambilB(p);
                r.teksNilai.text = on ? "ON" : "OFF";
                r.teksNilai.color = on ? UiKit.Hex("#F2ECC8") : UiKit.Hex("#8FA39F");
                r.kotakToggle.color = on ? UiKit.Hex("#8F1F31") : UiKit.Hex("#FFFFFF", 0.1216f);
                UiKit.UbahGaris(r.kotakToggle, on ? UiKit.Hex("#E0707F") : UiKit.Hex("#FFFFFF", 0.2f), 1f);
                r.knobToggle.color = on ? UiKit.Hex("#E9DD9A") : UiKit.Hex("#8FA39F");
                ((RectTransform)r.knobToggle.transform).anchoredPosition = new Vector2(on ? 35f : 4f, -4f);
                break;
            case Tipe.Pemilih:
                var o = r.opsi();
                int i = Mathf.Clamp(r.ambilI(p), 0, Mathf.Max(o.Length - 1, 0));
                r.teksNilai.text = o.Length > 0 ? o[i] : "-";
                break;
        }
        menyegarkan = false;
    }

    void StyleBaris(Baris r, bool fokus)
    {
        r.latar.color = fokus ? UiKit.Hex("#8F1F31", 0.2196f) : UiKit.Hex("#FFFFFF", 0.0392f);
        UiKit.UbahGaris(r.latar, fokus ? UiKit.Hex("#B3263A") : UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        r.teksNama.color = fokus ? Color.white : UiKit.Hex("#CFD8DA");
        r.teksNama.fontStyle = fokus ? FontStyles.Bold : FontStyles.Normal;
        if (r.tipe == Tipe.Slider)
        {
            r.isiSlider.color = fokus ? UiKit.Hex("#D4485B") : UiKit.Hex("#B3263A");
            r.knobDalam.color = fokus ? UiKit.Hex("#F2ECC8") : UiKit.Hex("#E9DD9A");
            r.teksNilai.color = fokus ? Color.white : UiKit.Hex("#F2ECC8");
        }
        else if (r.tipe == Tipe.Pemilih)
        {
            r.teksNilai.color = Color.white;
        }
    }

    void StyleTab(Tab t, bool aktif)
    {
        t.kotak.color = aktif ? UiKit.Hex("#8F1F31", 0.949f) : UiKit.Hex("#FFFFFF", 0.0392f);
        UiKit.UbahGaris(t.kotak, aktif ? UiKit.Hex("#E0707F") : UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        t.label.color = aktif ? Color.white : UiKit.Hex("#CFD8DA");
        t.label.fontStyle = aktif ? FontStyles.Bold : FontStyles.Normal;
        t.panah.SetActive(aktif);
    }

    void PilihTab(int i)
    {
        tabAktif = Mathf.Clamp(i, 0, tabs.Count - 1);
        idx = 0;
        for (int t = 0; t < tabs.Count; t++) tabs[t].wadah.SetActive(t == tabAktif);
        TampilFokus();
    }

    void FokusKe(int t, int i)
    {
        if (t != tabAktif) PilihTab(t);
        fokusBaris = true;
        idx = i;
        TampilFokus();
    }

    void TampilFokus()
    {
        var tab = tabs[tabAktif];
        for (int t = 0; t < tabs.Count; t++) StyleTab(tabs[t], t == tabAktif);
        for (int i = 0; i < tab.baris.Count; i++) StyleBaris(tab.baris[i], fokusBaris && i == idx);

        if (tab.baris.Count == 0) return;
        var r = tab.baris[fokusBaris ? idx : 0];
        dJudul.text = r.nama;
        dIsi.text = r.deskripsi;
        dBawaan.text = r.bawaan;
        dRentang.text = r.rentang;
    }

    // ---------- Ubah nilai ----------
    void SaatSlider(Baris r, int t, int i, float v)
    {
        if (menyegarkan) return;
        var p = ProfileService.Current;
        r.setelF(p, v);
        r.teksNilai.text = Persen(v);
        if (r.terap != null) r.terap(p);
        panel.Tandai();
        FokusKe(t, i);
    }

    void Ubah(Baris r, int arah)
    {
        var p = ProfileService.Current;
        switch (r.tipe)
        {
            case Tipe.Slider:
                r.setelF(p, Mathf.Clamp(r.ambilF(p) + arah * r.langkah, r.min, r.max));
                break;
            case Tipe.Toggle:
                r.setelB(p, !r.ambilB(p));
                break;
            case Tipe.Pemilih:
                int n = r.opsi().Length;
                if (n == 0) return;
                r.setelI(p, (r.ambilI(p) + arah + n) % n);
                break;
            default:
                return;
        }
        Segarkan(r);
        if (r.terap != null) r.terap(p);
        panel.Tandai();
    }

    // ---------- Input ----------
    void Update()
    {
        if (!tampil) return;

        // Pilihan EventSystem dikosongkan. Navigasi di sini memakai kode sendiri.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (KonfirmasiUI.Tampil) return;
        var k = Keyboard.current;
        if (k == null) return;

        var tab = tabs[tabAktif];
        bool atas = k.upArrowKey.wasPressedThisFrame;
        bool bawah = k.downArrowKey.wasPressedThisFrame;
        bool kiri = k.leftArrowKey.wasPressedThisFrame;
        bool kanan = k.rightArrowKey.wasPressedThisFrame;
        bool ok = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
               || k.spaceKey.wasPressedThisFrame;

        if (fokusBaris)
        {
            if (atas) { if (idx > 0) idx--; else fokusBaris = false; }
            else if (bawah) idx = Mathf.Min(idx + 1, tab.baris.Count - 1);
            else if (kiri) Ubah(tab.baris[idx], -1);
            else if (kanan) Ubah(tab.baris[idx], 1);
            else if (ok && tab.baris[idx].tipe == Tipe.Toggle) Ubah(tab.baris[idx], 1);
            else if (k.tabKey.wasPressedThisFrame) fokusBaris = false;
            else return;
            TampilFokus();
        }
        else
        {
            if (atas) PilihTab(tabAktif - 1);
            else if (bawah) PilihTab(tabAktif + 1);
            else if ((kanan || ok) && tab.baris.Count > 0) { fokusBaris = true; idx = 0; TampilFokus(); }
        }
    }
}
public interface ISettingsHost
{
    bool BolehResetProfil { get; }
    void Tandai();
    void ResetPengaturan();
    void ResetProfil();
    void Kembali();
}