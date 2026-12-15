using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Layar Shop (3 tab: Prodi, Kosmetik, Top-up) sesuai Figma "Shop - *".
public class ShopUI : MonoBehaviour
{
    static ShopUI instance;
    static readonly CultureInfo Id = new CultureInfo("id-ID");

    enum Tab { Prodi = 0, Kosmetik = 1, TopUp = 2 }
    enum Status { Dimiliki, Beli, SaldoKurang, Terkunci }

    class Paket { public string nama; public int jumlah; public int rupiah; public string tag; }

    // Sesuai Figma. Top-up hanya simulasi.
    static readonly Paket[] DaftarPaket =
    {
        new Paket { nama = "PAKET KECIL",  jumlah = 500,  rupiah = 10000, tag = "" },
        new Paket { nama = "PAKET SEDANG", jumlah = 1200, rupiah = 20000, tag = "HEMAT 10%" },
        new Paket { nama = "PAKET BESAR",  jumlah = 2800, rupiah = 45000, tag = "HEMAT 15%" },
        new Paket { nama = "PAKET MAKSI",  jumlah = 6000, rupiah = 90000, tag = "HEMAT 25%" },
    };

    ShopPanel panel;
    Canvas canvas;
    RectTransform bingkai, gulir, isi;
    TextMeshProUGUI teksSaldo;
    readonly Image[] kotakTab = new Image[3];
    readonly TextMeshProUGUI[] labelTab = new TextMeshProUGUI[3];
    Button tombolKembali;

    Tab tab = Tab.Prodi;
    int fokusIdx;
    GameObject terakhir;
    bool tampil;
    readonly List<GameObject> kartu = new List<GameObject>();

    // ---------- API statis ----------
    public static void Tampil(ShopPanel p)
    {
        if (instance == null)
        {
            var go = new GameObject("ShopUI");
            instance = go.AddComponent<ShopUI>();
            instance.Bangun();
        }
        instance.panel = p;
        instance.tampil = true;
        instance.canvas.enabled = true;
        instance.tab = Tab.Prodi;
        instance.fokusIdx = 0;
        instance.terakhir = null;

        ProfileService.OnBerubah -= instance.Segarkan;
        ProfileService.OnBerubah += instance.Segarkan;
        instance.Segarkan();
    }

    public static void Sembunyi()
    {
        if (instance == null) return;
        ProfileService.OnBerubah -= instance.Segarkan;
        instance.tampil = false;
        instance.canvas.enabled = false;
    }

    static string N(int v) { return v.ToString("N0", Id); }

    // ---------- Bangun kerangka ----------
    void Bangun()
    {
        canvas = UiKit.BuatCanvas(gameObject, 10, out bingkai);
        UiKit.Latar(canvas.transform, "Menu/LatarShop");
        var b = bingkai;

        UiKit.Teks(b, "KANTIN  ·  PENJAGA KANTIN", 100, 56, 800, 24, 20, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Teks(b, "SHOP", 96, 88, 700, 77, 64, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Persegi(b, 100, 170, 140, 4, UiKit.Hex("#B3263A"));

        // Chip saldo
        var chip = UiKit.Kotak(b, "Chip Saldo", 1560, 64, 264, 56,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f).transform;
        UiKit.Teks(chip, "SALDO", 22, 15, 120, 19, 16, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
        teksSaldo = UiKit.Teks(chip, "0", 120, 11, 122, 34, 28, UiKit.Hex("#E9DD9A"),
            Tebal.Semi, TextAlignmentOptions.TopRight);

        // Tab
        string[] namaTab = { "Prodi", "Kosmetik", "Top-up" };
        for (int i = 0; i < 3; i++)
        {
            var kt = UiKit.Kotak(b, "Tab " + namaTab[i], 96 + 212 * i, 210, 200, 56,
                UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
            kt.raycastTarget = true;
            var btn = kt.gameObject.AddComponent<Button>();
            btn.targetGraphic = kt;
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var tujuan = (Tab)i;
            btn.onClick.AddListener(() => GantiTab(tujuan));
            kotakTab[i] = kt;
            labelTab[i] = UiKit.Teks(kt.transform, namaTab[i], 0, 0, 200, 56, 24, UiKit.Hex("#CFD8DA"),
                Tebal.Biasa, TextAlignmentOptions.Center);
        }

        // Area gulir
        gulir = UiKit.Anak(b, "Gulir", 80, 290, 1760, 630);
        var alas = gulir.gameObject.AddComponent<Image>();
        alas.color = new Color(0f, 0f, 0f, 0f);
        alas.raycastTarget = true;
        gulir.gameObject.AddComponent<RectMask2D>();
        isi = UiKit.Anak(gulir, "Isi", 0, 0, 1760, 630);
        var sr = gulir.gameObject.AddComponent<ScrollRect>();
        sr.viewport = gulir;
        sr.content = isi;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 40f;

        // Tombol Kembali
        Color isiN = UiKit.Hex("#FFFFFF", 0.0392f);
        Color garisN = UiKit.Hex("#FFFFFF", 0.1333f);
        var kb = UiKit.Kotak(b, "Tombol Kembali", 96, 944, 240, 64, isiN, garisN, 1f);
        kb.raycastTarget = true;
        tombolKembali = kb.gameObject.AddComponent<Button>();
        tombolKembali.targetGraphic = kb;
        tombolKembali.transition = Selectable.Transition.None;
        tombolKembali.onClick.AddListener(() => panel.Kembali());
        var lk = UiKit.Teks(kb.transform, "‹  Kembali", 0, 0, 240, 64, 26, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.Center);
        TombolFokus.Pasang(kb, isiN, UiKit.Hex("#8F1F31", 0.949f), garisN, UiKit.Hex("#E0707F"),
            1f, 1f, lk, UiKit.Hex("#CFD8DA"), Color.white);

        UiKit.Teks(b, "Panah: pilih      Enter: beli      Tab: ganti tab      Esc: kembali",
            560, 962, 800, 22, 18, UiKit.Hex("#6F7F82"), Tebal.Biasa, TextAlignmentOptions.Top, 1f);
    }

    // ---------- Isi ----------
    void GantiTab(Tab t)
    {
        tab = t;
        fokusIdx = 0;
        terakhir = null;
        isi.anchoredPosition = Vector2.zero;
        Segarkan();
    }

    void Segarkan()
    {
        if (!tampil) return;
        var p = ProfileService.Current;
        teksSaldo.text = N(p.currency);

        for (int i = 0; i < 3; i++)
        {
            bool aktif = (int)tab == i;
            kotakTab[i].color = aktif ? UiKit.Hex("#8F1F31", 0.949f) : UiKit.Hex("#FFFFFF", 0.0392f);
            UiKit.UbahGaris(kotakTab[i], aktif ? UiKit.Hex("#E0707F") : UiKit.Hex("#FFFFFF", 0.1333f), 1f);
            labelTab[i].color = aktif ? Color.white : UiKit.Hex("#CFD8DA");
            labelTab[i].fontStyle = aktif ? FontStyles.Bold : FontStyles.Normal;
        }

        // Kosongkan isi lama
        kartu.Clear();
        for (int i = isi.childCount - 1; i >= 0; i--)
        {
            var c = isi.GetChild(i).gameObject;
            c.SetActive(false);
            Destroy(c);
        }

        float tinggi = 630f;
        switch (tab)
        {
            case Tab.Prodi: tinggi = IsiProdi(); break;
            case Tab.Kosmetik: tinggi = IsiKosmetik(); break;
            default: IsiTopUp(); break;
        }
        isi.sizeDelta = new Vector2(1760f, Mathf.Max(tinggi, 630f));
        PilihKartu();
    }

    void PilihKartu()
    {
        if (EventSystem.current == null) return;
        if (kartu.Count == 0)
        {
            EventSystem.current.SetSelectedGameObject(tombolKembali.gameObject);
            return;
        }
        fokusIdx = Mathf.Clamp(fokusIdx, 0, kartu.Count - 1);
        terakhir = kartu[fokusIdx];
        EventSystem.current.SetSelectedGameObject(terakhir);
        PastikanTerlihat(terakhir);
    }

    // ---------- Tab Prodi ----------
    float IsiProdi()
    {
        var db = GameDatabase.Instance;
        if (db == null) return 630f;

        var p = ProfileService.Current;
        int level = Progresi.Level();
        int n = 0;

        foreach (var d0 in db.semuaProdi)
        {
            if (d0 == null) continue;
            var d = d0;

            Status st; string label;
            if (ProfileService.ProdiTerbuka(d.id)) { st = Status.Dimiliki; label = "DIMILIKI"; }
            else if (level < d.levelSyarat) { st = Status.Terkunci; label = "BUTUH LV " + d.levelSyarat; }
            else if (p.currency < d.hargaUnlock) { st = Status.SaldoKurang; label = "SALDO KURANG  ·  " + N(d.hargaUnlock); }
            else { st = Status.Beli; label = "BELI  ·  " + N(d.hargaUnlock); }

            var k = BuatKotak(n, "Kartu " + d.namaTampil, st, () => KlikProdi(d, st));
            bool redup = st == Status.SaldoKurang || st == Status.Terkunci;

            // Ikon bulat
            UiKit.Bulat(k.transform, 28, 28, 72, UiKit.Hex("#E9DD9A"));
            UiKit.Bulat(k.transform, 30, 30, 68, UiKit.Hex("#1B2227"));
            var ir = UiKit.Anak(k.transform, "Ikon Ability", 42, 42, 44, 44);
            var gi = ir.gameObject.AddComponent<Image>();
            gi.preserveAspect = true;
            gi.raycastTarget = false;
            bool warnaAsli;
            gi.sprite = IkonProdi(d, out warnaAsli);
            gi.enabled = gi.sprite != null;
            var wi = warnaAsli ? Color.white : UiKit.Hex("#E9DD9A");
            wi.a = redup ? 0.55f : 1f;
            gi.color = wi;

            UiKit.Teks(k.transform, d.namaTampil, 120, 32, 412, 36, 30, UiKit.Hex("#EBE6D2"), Tebal.Semi);
            UiKit.Teks(k.transform, d.namaAbility, 120, 76, 412, 24, 20, UiKit.Hex("#E0707F"));

            string desk = string.IsNullOrEmpty(d.deskripsiAbility) ? d.deskripsi : d.deskripsiAbility;
            var td = UiKit.Teks(k.transform, desk, 28, 128, 504, 56, 20, UiKit.Hex("#8FA39F"),
                Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);
            td.lineSpacing = 20f;
            td.overflowMode = TextOverflowModes.Ellipsis;

            BarStatus(k.transform, 214, 52, st, label, st == Status.Beli ? 24f : 22f, st == Status.Dimiliki ? 3f : 2f);
            n++;
        }
        return Baris(n) * 314f + 10f;
    }

    void KlikProdi(ProdiData d, Status st)
    {
        switch (st)
        {
            case Status.Dimiliki:
                return;
            case Status.Terkunci:
                KonfirmasiUI.Buka("Belum terbuka", "Butuh level " + d.levelSyarat + ".", "OK", null, null);
                return;
            case Status.SaldoKurang:
                SaldoKurang(d.hargaUnlock);
                return;
            default:
                KonfirmasiUI.Buka("Buka " + d.namaTampil + "?",
                    "Harga: " + N(d.hargaUnlock) + " currency.", "Beli",
                    () => Suara.Putar(ProfileService.BukaProdi(d) ? "shop_success" : "shop_fail"), "Batal");
                return;
        }
    }

    // ---------- Tab Kosmetik ----------
    float IsiKosmetik()
    {
        var db = GameDatabase.Instance;
        if (db == null) return 630f;

        var p = ProfileService.Current;
        int level = Progresi.Level();
        int n = 0;

        foreach (var c0 in db.semuaKosmetik)
        {
            if (c0 == null) continue;
            var c = c0;

            Status st; string label;
            if (ProfileService.MemilikiKosmetik(c.id)) { st = Status.Dimiliki; label = "DIMILIKI"; }
            else if (level < c.levelSyarat) { st = Status.Terkunci; label = "BUTUH LV " + c.levelSyarat; }
            else if (p.currency < c.harga) { st = Status.SaldoKurang; label = "SALDO KURANG  ·  " + N(c.harga); }
            else { st = Status.Beli; label = "BELI  ·  " + N(c.harga); }

            var k = BuatKotak(n, "Kosmetik " + c.namaTampil, st, () => KlikKosmetik(c, st));
            bool redup = st == Status.SaldoKurang || st == Status.Terkunci;

            UiKit.Kotak(k.transform, "Pratinjau", 28, 28, 504, 110,
                UiKit.Hex("#FFFFFF", 0.0314f), Color.clear, 0f);

            var ir = UiKit.Anak(k.transform, "Ikon", 252, 43, 80, 80);
            var gi = ir.gameObject.AddComponent<Image>();
            gi.preserveAspect = true;
            gi.raycastTarget = false;
            bool warnaAsli; bool merah;
            gi.sprite = IkonKosmetik(c, out warnaAsli, out merah);
            gi.enabled = gi.sprite != null;
            var wi = warnaAsli ? Color.white : (merah ? UiKit.Hex("#E0707F") : UiKit.Hex("#E9DD9A"));
            wi.a = redup ? 0.55f : 1f;
            gi.color = wi;

            UiKit.Teks(k.transform, c.namaTampil, 28, 152, 504, 34, 28, UiKit.Hex("#EBE6D2"), Tebal.Semi);

            string kat = NamaTipe(c.tipe) + "  ·  HANYA VISUAL";
            if (c.prodiKhusus != null) kat += "  ·  " + c.prodiKhusus.namaTampil.ToUpperInvariant();
            UiKit.Teks(k.transform, kat, 28, 188, 504, 19, 16, UiKit.Hex("#8FA39F"),
                Tebal.Biasa, TextAlignmentOptions.TopLeft, 2f);

            BarStatus(k.transform, 222, 44, st, label, 22f, 2f);
            n++;
        }
        return Baris(n) * 314f + 10f;
    }

    void KlikKosmetik(CosmeticData c, Status st)
    {
        switch (st)
        {
            case Status.Dimiliki:
                return;
            case Status.Terkunci:
                KonfirmasiUI.Buka("Belum terbuka", "Butuh level " + c.levelSyarat + ".", "OK", null, null);
                return;
            case Status.SaldoKurang:
                SaldoKurang(c.harga);
                return;
            default:
                KonfirmasiUI.Buka("Beli " + c.namaTampil + "?",
                    "Harga: " + N(c.harga) + " currency.", "Beli",
                    () => Suara.Putar(ProfileService.BeliKosmetik(c) ? "shop_success" : "shop_fail"), "Batal");
                return;
        }
    }

    static string NamaTipe(TipeKosmetik t)
    {
        switch (t)
        {
            case TipeKosmetik.Aksesori: return "AKSESORI";
            case TipeKosmetik.SkinTangan: return "SKIN TANGAN";
            default: return "TAMPILAN SENTER";
        }
    }

    // ---------- Tab Top-up ----------
    void IsiTopUp()
    {
        var banner = UiKit.Kotak(isi, "Banner Simulasi", 16, 10, 1728, 64,
            UiKit.Hex("#E9DD9A", 0.0784f), UiKit.Hex("#E9DD9A", 0.3333f), 1f);
        UiKit.Teks(banner.transform,
            "Top-up berjalan sebagai simulasi. Tidak ada pembayaran uang asli di versi ini.",
            28, 18, 1672, 27, 22, UiKit.Hex("#E9DD9A"));

        for (int i = 0; i < DaftarPaket.Length; i++)
        {
            var pk = DaftarPaket[i];
            bool unggulan = i == 2;

            var k = UiKit.Kotak(isi, "Paket " + pk.nama, 16 + 438 * i, 106, 414, 484,
                UiKit.Hex("#FFFFFF", 0.0392f),
                unggulan ? UiKit.Hex("#B3263A") : UiKit.Hex("#FFFFFF", 0.1333f),
                unggulan ? 2f : 1f);
            var kt = k.transform;

            UiKit.Teks(kt, pk.nama, 0, 36, 414, 24, 20, UiKit.Hex("#8FA39F"),
                Tebal.Biasa, TextAlignmentOptions.Top, 5f);

            // Koin: lingkaran emas dengan berlian di tengah
            UiKit.Bulat(kt, 157, 92, 100, UiKit.Hex("#E9DD9A"));
            UiKit.Bulat(kt, 160, 95, 94, UiKit.Hex("#23261F"));
            var luar = UiKit.Kotak(kt, "Berlian", 187, 122, 40, 40,
                Color.clear, UiKit.Hex("#E9DD9A"), 3f);
            PutarTengah((RectTransform)luar.transform, 45f);
            var dalam = UiKit.Kotak(kt, "Berlian Dalam", 197, 132, 20, 20,
                UiKit.Hex("#E9DD9A"), Color.clear, 0f);
            PutarTengah((RectTransform)dalam.transform, 45f);

            UiKit.Teks(kt, N(pk.jumlah), 0, 220, 414, 77, 64, UiKit.Hex("#EBE6D2"),
                Tebal.Tebal, TextAlignmentOptions.Top);
            UiKit.Teks(kt, "CURRENCY", 0, 300, 414, 19, 16, UiKit.Hex("#8FA39F"),
                Tebal.Biasa, TextAlignmentOptions.Top, 4f);
            if (!string.IsNullOrEmpty(pk.tag))
                UiKit.Teks(kt, pk.tag, 0, 340, 414, 22, 18, UiKit.Hex("#9EE68C"),
                    Tebal.Semi, TextAlignmentOptions.Top, 3f);

            Color isiN = UiKit.Hex("#8F1F31", 0.949f);
            Color garisN = UiKit.Hex("#E0707F");
            var tb = UiKit.Kotak(kt, "Tombol Beli", 32, 396, 350, 56, isiN, garisN, 1f);
            tb.raycastTarget = true;
            var btn = tb.gameObject.AddComponent<Button>();
            btn.targetGraphic = tb;
            btn.transition = Selectable.Transition.None;
            var paket = pk;
            btn.onClick.AddListener(() => KlikTopUp(paket));
            UiKit.Teks(tb.transform, "Rp " + N(pk.rupiah), 0, 0, 350, 56, 26, Color.white,
                Tebal.Semi, TextAlignmentOptions.Center);
            TombolFokus.Pasang(tb, isiN, isiN, garisN, UiKit.Hex("#E9DD9A"), 1f, 2f);
            kartu.Add(tb.gameObject);
        }
    }

    void KlikTopUp(Paket pk)
    {
        KonfirmasiUI.Buka("Beli " + pk.nama + "?",
            "+" + N(pk.jumlah) + " currency seharga Rp " + N(pk.rupiah) + ".\n"
            + "Ini simulasi. Tidak ada pembayaran uang asli.",
            "Bayar", () => ProsesTopUp(pk), "Batal");
    }

    void ProsesTopUp(Paket pk)
    {
        string id = ProfileService.TopUp(pk.nama, pk.jumlah, pk.rupiah);
        Suara.Putar("shop_success");

        KonfirmasiUI.Buka("Pembelian berhasil",
            "+" + N(pk.jumlah) + " currency.\n"
            + "Saldo: " + N(ProfileService.Current.currency) + "\n"
            + "No. transaksi: " + id,
            "OK", null, null);
    }

    void SaldoKurang(int harga)
    {
        int kurang = harga - ProfileService.Current.currency;
        KonfirmasiUI.Buka("Saldo kurang", "Butuh " + N(Mathf.Max(kurang, 0)) + " currency lagi.",
            "Ke Top-up", () => GantiTab(Tab.TopUp), "Tutup");
        Suara.Putar("shop_fail");
    }

    // ---------- Pembantu kartu ----------
    static int Baris(int n) { return (n + 2) / 3; }

    Image BuatKotak(int n, string nama, Status st, System.Action klik)
    {
        float x = 16f + 584f * (n % 3);
        float y = 10f + 314f * (n / 3);
        bool redup = st == Status.SaldoKurang || st == Status.Terkunci;

        Color isiN = UiKit.Hex("#FFFFFF", redup ? 0.0196f : 0.0392f);
        Color garisN = UiKit.Hex("#FFFFFF", 0.1333f);
        var k = UiKit.Kotak(isi, nama, x, y, 560, 290, isiN, garisN, 1f);
        k.raycastTarget = true;

        var btn = k.gameObject.AddComponent<Button>();
        btn.targetGraphic = k;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => klik());

        TombolFokus.Pasang(k, isiN, UiKit.Hex("#8F1F31", 0.2f), garisN, UiKit.Hex("#B3263A"), 1f, 3f);
        kartu.Add(k.gameObject);
        return k;
    }

    void BarStatus(Transform induk, float y, float tinggi, Status st, string label, float ukuran, float jarak)
    {
        Color warnaIsi, warnaGaris, warnaTeks;
        switch (st)
        {
            case Status.Dimiliki:
                warnaIsi = UiKit.Hex("#9EE68C", 0.102f);
                warnaGaris = UiKit.Hex("#9EE68C", 0.3333f);
                warnaTeks = UiKit.Hex("#9EE68C");
                break;
            case Status.Beli:
                warnaIsi = UiKit.Hex("#8F1F31", 0.949f);
                warnaGaris = UiKit.Hex("#E0707F");
                warnaTeks = Color.white;
                break;
            default:
                warnaIsi = UiKit.Hex("#FFFFFF", 0.0314f);
                warnaGaris = UiKit.Hex("#FFFFFF", 0.102f);
                warnaTeks = UiKit.Hex("#B07A82");
                break;
        }
        var bar = UiKit.Kotak(induk, "Status", 28, y, 504, tinggi, warnaIsi, warnaGaris, 1f);
        UiKit.Teks(bar.transform, label, 0, 0, 504, tinggi, ukuran, warnaTeks,
            Tebal.Semi, TextAlignmentOptions.Center, jarak);
    }

    // Putar di titik tengahnya sendiri (Anak memakai pivot kiri-atas)
    static void PutarTengah(RectTransform rt, float derajat)
    {
        var uk = rt.sizeDelta;
        var lama = rt.pivot;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition += new Vector2((0.5f - lama.x) * uk.x, (0.5f - lama.y) * uk.y);
        rt.localRotation = Quaternion.Euler(0f, 0f, derajat);
    }

    // ---------- Ikon ----------
    static Sprite IkonProdi(ProdiData p, out bool warnaAsli)
    {
        if (p.ikon != null) { warnaAsli = true; return p.ikon; }
        warnaAsli = false;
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

    static Sprite IkonKosmetik(CosmeticData c, out bool warnaAsli, out bool merah)
    {
        merah = false;
        if (c.ikon != null) { warnaAsli = true; return c.ikon; }
        warnaAsli = false;

        string s = ((c.id ?? "") + " " + (c.namaTampil ?? "")).ToLowerInvariant();
        merah = s.Contains("merah");

        string f;
        if (s.Contains("gelang")) f = "Gelang";
        else if (s.Contains("lanyard")) f = "Lanyard";
        else if (s.Contains("montir")) f = "SarungTanganMontir";
        else if (s.Contains("sarung")) f = "SarungTangan";
        else if (s.Contains("senter")) f = "Senter";
        else if (c.tipe == TipeKosmetik.Aksesori) f = "Gelang";
        else if (c.tipe == TipeKosmetik.SkinTangan) f = "SarungTangan";
        else f = "Senter";

        return Resources.Load<Sprite>("HUD/Ikon/Kosmetik_" + f);
    }

    // ---------- Input dan fokus ----------
    void Update()
    {
        if (!tampil || EventSystem.current == null || KonfirmasiUI.Tampil) return;

        // Tab: ganti tab. Shift+Tab: mundur.
        var kb = Keyboard.current;
        if (kb != null && kb.tabKey.wasPressedThisFrame)
        {
            int arah = kb.shiftKey.isPressed ? -1 : 1;
            GantiTab((Tab)(((int)tab + arah + 3) % 3));
            return;
        }

        var sel = EventSystem.current.currentSelectedGameObject;
        int idx = kartu.IndexOf(sel);

        if (idx >= 0)
        {
            if (sel != terakhir)
            {
                terakhir = sel;
                fokusIdx = idx;
                PastikanTerlihat(sel);
            }
        }
        else if (sel != tombolKembali.gameObject)
        {
            PilihKartu();   // pilihan hilang atau jatuh ke tombol tab
        }
    }

    // Geser area gulir supaya kartu terfokus tetap terlihat
    void PastikanTerlihat(GameObject kartuGo)
    {
        if (tab == Tab.TopUp || kartuGo == null) return;
        var rt = kartuGo.transform as RectTransform;
        if (rt == null) return;

        float atas = -rt.anchoredPosition.y;
        float bawah = atas + rt.sizeDelta.y;
        float tinggiPandang = gulir.rect.height;
        float geser = isi.anchoredPosition.y;

        if (atas - 10f < geser) geser = atas - 10f;
        else if (bawah + 10f > geser + tinggiPandang) geser = bawah + 10f - tinggiPandang;

        geser = Mathf.Clamp(geser, 0f, Mathf.Max(0f, isi.sizeDelta.y - tinggiPandang));
        isi.anchoredPosition = new Vector2(isi.anchoredPosition.x, geser);
    }
}