using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BarisUnlock
{
    public string jenis, nama, info;
    public BarisUnlock(string jenis, string nama, string info)
    {
        this.jenis = jenis; this.nama = nama; this.info = info;
    }
}

// Kartu "Prodi Baru Terbuka" di main menu. Dibangun lewat kode, tanpa Inspector.
public class UnlockUI : MonoBehaviour
{
    static UnlockUI inst;

    public static bool Terbuka { get { return inst != null && inst.akar != null && inst.akar.activeSelf; } }

    const int Urutan = 96;   // di atas Konfirmasi (95), di bawah Hasil Run (100)
    const int MaksBaris = 5;

    static readonly Color Emas = Hex("E9DD9A");
    static readonly Color Gelap = Hex("0B0F12");
    static Font font;

    GameObject akar;
    RectTransform kartu;
    Action saatKeShop;
    int pilihan;          // 0 = Ke Shop, 1 = Nanti
    float bukaWaktu;
    Kotak[] tombol = new Kotak[2];

    class Kotak
    {
        public Image isi;
        public Image[] tepi = new Image[4];
        public RectTransform[] tepiRt = new RectTransform[4];
        public Text teks;
    }

    // ---------- API ----------
    public static void Tampil(List<BarisUnlock> daftar, Action keShop)
    {
        if (daftar == null || daftar.Count == 0) return;
        if (inst == null)
        {
            var go = new GameObject("UnlockUI");
            inst = go.AddComponent<UnlockUI>();
            inst.Bangun();
        }
        inst.Isi(daftar, keShop);
    }

    public static void Tutup()
    {
        if (inst != null && inst.akar != null) inst.akar.SetActive(false);
    }

    // ---------- Bangun ----------
    void Bangun()
    {
        DontDestroyOnLoad(gameObject);

        var cv = gameObject.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = Urutan;
        var cs = gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        akar = new GameObject("Bingkai", typeof(RectTransform));
        akar.transform.SetParent(transform, false);
        var rt = (RectTransform)akar.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1920, 1080);

        // redam: menangkap klik di luar kartu
        var redam = Anak(rt, "Redam", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
        redam.color = new Color(0, 0, 0, 0.72f);

        kartu = Anak(rt, "Kartu", 580, 300, 760, 480);
        akar.SetActive(false);
    }

    // ---------- Isi ----------
    void Isi(List<BarisUnlock> daftar, Action keShop)
    {
        saatKeShop = keShop;
        pilihan = 0;
        bukaWaktu = Time.unscaledTime;

        for (int i = kartu.childCount - 1; i >= 0; i--) Destroy(kartu.GetChild(i).gameObject);
        for (int i = kartu.GetComponents<Image>().Length - 1; i >= 0; i--) Destroy(kartu.GetComponents<Image>()[i]);

        int n = Mathf.Min(daftar.Count, MaksBaris);
        bool adaLebih = daftar.Count > MaksBaris;
        float tinggi = 250f + n * 64f + (adaLebih ? 30f : 0f);
        kartu.sizeDelta = new Vector2(760, tinggi);
        kartu.anchoredPosition = new Vector2(580, -(1080f - tinggi) * 0.5f);

        var bg = kartu.gameObject.AddComponent<Image>();
        bg.color = new Color(Gelap.r, Gelap.g, Gelap.b, 0.96f);
        Tepi(kartu, 760, tinggi, 1, Emas);

        bool adaProdi = daftar.Exists(b => b.jenis == "PRODI");
        bool hanyaLevel = daftar.TrueForAll(b => b.jenis == "LEVEL");
        Tulis(kartu, "TERBUKA", 40, 32, 400, 19, 16, Hex("8FA39F"), TextAnchor.UpperLeft, false);
        Tulis(kartu, adaProdi ? "PRODI BARU TERBUKA" : (hanyaLevel ? "LEVEL NAIK" : "ADA YANG BARU"),
              40, 56, 680, 44, 36, Emas, TextAnchor.UpperLeft, true);

        for (int i = 0; i < n; i++)
        {
            var b = daftar[i];
            var baris = Anak(kartu, "Baris" + i, 40, 124 + i * 64, 680, 56);
            var bi = baris.gameObject.AddComponent<Image>();
            bi.color = new Color(1, 1, 1, 0.04f);
            Tepi(baris, 680, 56, 1, new Color(1, 1, 1, 0.13f));
            Tulis(baris, b.jenis, 20, 18, 150, 20, 16, Emas, TextAnchor.UpperLeft, true);
            Tulis(baris, b.nama, 170, 14, 380, 28, 24, Hex("EBE6D2"), TextAnchor.UpperLeft, true);
            Tulis(baris, b.info, 540, 16, 120, 24, 20, Hex("CFD8DA"), TextAnchor.UpperRight, false);
        }
        if (adaLebih)
            Tulis(kartu, "+" + (daftar.Count - MaksBaris) + " lainnya di Shop", 40, 124 + n * 64 + 4, 680, 22, 18,
                  Hex("8FA39F"), TextAnchor.UpperLeft, false);

        Tulis(kartu, "Bisa dibuka di Shop.", 40, tinggi - 134, 680, 22, 18, Hex("8FA39F"), TextAnchor.UpperLeft, false);

        tombol[0] = BuatTombol(kartu, "Ke Shop", 40, tinggi - 96, 260, 56, true, () => Pilih(0));
        tombol[1] = BuatTombol(kartu, "Nanti", 320, tinggi - 96, 200, 56, false, () => Pilih(1));
        Tulis(kartu, "[Enter] pilih   [Esc] nanti", 520, tinggi - 84, 200, 20, 16, Hex("6F7F82"), TextAnchor.UpperRight, false);
        Warnai();

        akar.SetActive(true);
    }

    Kotak BuatTombol(RectTransform induk, string label, float x, float y, float w, float h, bool utama, Action klik)
    {
        var rt = Anak(induk, "Tombol", x, y, w, h);
        var k = new Kotak();
        k.isi = rt.gameObject.AddComponent<Image>();
        for (int i = 0; i < 4; i++)
        {
            k.tepiRt[i] = Anak(rt, "Tepi", 0, 0, 1, 1);
            k.tepi[i] = k.tepiRt[i].gameObject.AddComponent<Image>();
            k.tepi[i].raycastTarget = false;
        }
        k.teks = Tulis(rt, label, 0, 13, w, 29, 24, utama ? Gelap : Hex("CFD8DA"), TextAnchor.UpperCenter, utama);

        var bt = rt.gameObject.AddComponent<Button>();
        bt.targetGraphic = k.isi;
        bt.transition = Selectable.Transition.None;
        bt.navigation = new Navigation { mode = Navigation.Mode.None };
        bt.onClick.AddListener(() => klik());
        return k;
    }

    void Warnai()
    {
        for (int i = 0; i < 2; i++)
        {
            var k = tombol[i];
            if (k == null) continue;
            bool aktif = i == pilihan;
            float t = aktif ? 3f : 1f;
            float w = k.isi.rectTransform.sizeDelta.x, h = k.isi.rectTransform.sizeDelta.y;
            Garis(k.tepiRt[0], 0, 0, w, t);
            Garis(k.tepiRt[1], 0, h - t, w, t);
            Garis(k.tepiRt[2], 0, 0, t, h);
            Garis(k.tepiRt[3], w - t, 0, t, h);

            if (i == 0)
            {
                k.isi.color = aktif ? Emas : new Color(Emas.r, Emas.g, Emas.b, 0.75f);
                foreach (var g in k.tepi) g.color = Emas;
            }
            else
            {
                k.isi.color = new Color(1, 1, 1, aktif ? 0.10f : 0.04f);
                foreach (var g in k.tepi) g.color = aktif ? Emas : new Color(1, 1, 1, 0.13f);
            }
        }
    }

    static void Garis(RectTransform r, float x, float y, float w, float h)
    {
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
    }

    // ---------- Input ----------
    void Update()
    {
        if (!Terbuka) return;
        var kb = Keyboard.current;
        if (kb == null || Time.unscaledTime - bukaWaktu < 0.3f) return;

        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) { pilihan = 0; Warnai(); }
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) { pilihan = 1; Warnai(); }
        if (kb.tabKey.wasPressedThisFrame) { pilihan = 1 - pilihan; Warnai(); }

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            Pilih(pilihan);
        else if (kb.escapeKey.wasPressedThisFrame)
            Pilih(1);
    }

    void Pilih(int i)
    {
        var aksi = i == 0 ? saatKeShop : null;
        Tutup();
        if (aksi != null) aksi();
    }

    // ---------- Pembantu ----------
    static RectTransform Anak(Transform induk, string nama, float x, float y, float w, float h)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    static void Tepi(RectTransform induk, float w, float h, float t, Color c)
    {
        Sisi(induk, 0, 0, w, t, c);
        Sisi(induk, 0, h - t, w, t, c);
        Sisi(induk, 0, 0, t, h, c);
        Sisi(induk, w - t, 0, t, h, c);
    }

    static void Sisi(RectTransform induk, float x, float y, float w, float h, Color c)
    {
        var im = Anak(induk, "Tepi", x, y, w, h).gameObject.AddComponent<Image>();
        im.color = c;
        im.raycastTarget = false;
    }

    static Text Tulis(Transform induk, string isi, float x, float y, float w, float h,
                      int ukuran, Color warna, TextAnchor rata, bool tebal)
    {
        var rt = Anak(induk, "Teks", x, y, w, h);
        var t = rt.gameObject.AddComponent<Text>();
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.font = font;
        t.text = isi;
        t.fontSize = ukuran;
        t.fontStyle = tebal ? FontStyle.Bold : FontStyle.Normal;
        t.color = warna;
        t.alignment = rata;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + h, out c);
        return c;
    }
}