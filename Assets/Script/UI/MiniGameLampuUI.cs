using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// UI mini-game panel lampu (Elektro). Dibangun lewat kode, tanpa Inspector.
public class MiniGameLampuUI : MonoBehaviour
{
    static MiniGameLampuUI inst;

    const int Urutan = 70;   // di atas HUD, di bawah Pause (90)

    static readonly Color Emas = Hex("E9DD9A");
    static readonly Color Merah = Hex("B3263A");
    static readonly Color MerahMuda = Hex("E0707F");
    static readonly Color WarnaTeks = Hex("EBE6D2");
    static readonly Color Abu = Hex("8FA39F");
    static readonly Color AbuGelap = Hex("56636A");
    static readonly Color Terang = Hex("CFD8DA");

    

    static Font font;
    static readonly Dictionary<int, Sprite> bulat = new Dictionary<int, Sprite>();

    GameObject akar;
    MiniGameLampu mg;

    Image bgPanel;
    Text labelTag, judul, waktuLabel, salahLabel, urutanLabel, petunjuk;
    RectTransform waktuIsi;
    Image waktuIsiGambar;
    readonly List<Image> titikSalah = new List<Image>();
    readonly List<Image> titikSalahGaris = new List<Image>();
    readonly List<Slot> slot = new List<Slot>();
    readonly List<Saklar> saklar = new List<Saklar>();

    class Kotak
    {
        public Image isi;
        public Image[] tepi = new Image[4];
        public void Warna(Color fill, Color garis)
        {
            isi.color = fill;
            foreach (var t in tepi) t.color = garis;
        }
    }

    class Slot { public Kotak kotak; public Text angka; public RectTransform rt; }

    class Saklar
    {
        public RectTransform rt;
        public Kotak kotak;
        public Text angka;
        public Image jalur, tuas;
        public RectTransform tuasRt;
        public Button tombol;
        public float y = 28f;
    }

    // ---------- API ----------
    public static void Perbarui(MiniGameLampu m)
    {
        if (inst == null)
        {
            var go = new GameObject("MiniGameLampuUI");
            inst = go.AddComponent<MiniGameLampuUI>();
            inst.Bangun();
        }
        if (!inst.akar.activeSelf) inst.akar.SetActive(true);
        inst.mg = m;
        inst.Isi(m);
    }

    public static void Sembunyi()
    {
        if (inst != null && inst.akar.activeSelf) inst.akar.SetActive(false);
    }

    // ---------- Bangun ----------
    void Bangun()
    {
        DontDestroyOnLoad(gameObject);
        PastikanEventSystem();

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

        // Redam (menangkap klik di luar panel)
        var redam = Anak(rt, "Redam", 0, 0, 1920, 1080);
        var ri = redam.gameObject.AddComponent<Image>();
        ri.color = new Color(0, 0, 0, 0.65f);

        // Panel 800x840 di (560,150)
        var p = Anak(rt, "Panel", 560, 150, 800, 840);
        bgPanel = p.gameObject.AddComponent<Image>();
        bgPanel.color = Warna("0B0F12", 0.95f);
        Tepi(p, 800, 840, 1, Emas);

        labelTag = Teks(p, "", 40, 32, 700, 19, 16, Abu, TextAnchor.UpperLeft, false);
        judul = Teks(p, "", 40, 58, 700, 44, 36, WarnaTeks, TextAnchor.UpperLeft, true);

        waktuLabel = Teks(p, "", 40, 128, 400, 19, 16, Emas, TextAnchor.UpperLeft, true);
        var track = Anak(p, "WaktuTrack", 40, 158, 440, 8);
        track.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.10f);
        waktuIsi = Anak(p, "WaktuIsi", 40, 158, 440, 8);
        waktuIsiGambar = waktuIsi.gameObject.AddComponent<Image>();
        waktuIsiGambar.color = Emas;

        salahLabel = Teks(p, "", 560, 128, 200, 19, 16, MerahMuda, TextAnchor.UpperRight, true);
        for (int i = 0; i < 4; i++)
        {
            var d = Anak(p, "Salah" + i, 0, 156, 24, 24);
            var garis = d.gameObject.AddComponent<Image>();
            garis.sprite = Bulat(12); garis.type = Image.Type.Sliced;
            var dalam = Anak(d, "Dalam", 2, 2, 20, 20);
            var gi = dalam.gameObject.AddComponent<Image>();
            gi.sprite = Bulat(10); gi.type = Image.Type.Sliced;
            titikSalahGaris.Add(garis);
            titikSalah.Add(gi);
        }

        urutanLabel = Teks(p, "", 40, 212, 400, 19, 16, Abu, TextAnchor.UpperLeft, false);
        for (int i = 0; i < 6; i++)
        {
            var s = new Slot();
            s.rt = Anak(p, "Urutan" + i, 40 + 104 * i, 244, 88, 88);
            s.kotak = BuatKotak(s.rt, 88, 88, 2);
            s.angka = Teks(s.rt, "?", 0, 20, 88, 53, 44, Emas, TextAnchor.UpperCenter, true);
            slot.Add(s);
        }

        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            var s = new Saklar();
            int kol = i % 3, baris = i / 3;
            s.rt = Anak(p, "Saklar" + (i + 1), 40 + 248 * kol, 372 + 174 * baris, 224, 150);
            s.kotak = BuatKotak(s.rt, 224, 150, 1);
            s.angka = Teks(s.rt, (i + 1).ToString(), 16, 12, 60, 29, 24, Abu, TextAnchor.UpperLeft, true);

            var jalur = Anak(s.rt, "Jalur", 94, 24, 36, 100);
            s.jalur = jalur.gameObject.AddComponent<Image>();
            s.jalur.sprite = Bulat(18); s.jalur.type = Image.Type.Sliced;
            s.jalur.color = AbuGelap;
            var dalam = Anak(s.rt, "JalurDalam", 96, 26, 32, 96);
            var di = dalam.gameObject.AddComponent<Image>();
            di.sprite = Bulat(16); di.type = Image.Type.Sliced;
            di.color = new Color(0.10f, 0.12f, 0.14f, 1f);
            di.raycastTarget = false;

            s.tuasRt = Anak(s.rt, "Tuas", 98, 28, 28, 28);
            s.tuas = s.tuasRt.gameObject.AddComponent<Image>();
            s.tuas.sprite = Bulat(14); s.tuas.type = Image.Type.Sliced;
            s.tuas.raycastTarget = false;

            s.tombol = s.rt.gameObject.AddComponent<Button>();
            s.tombol.targetGraphic = s.kotak.isi;
            s.tombol.transition = Selectable.Transition.None;
            s.tombol.navigation = new Navigation { mode = Navigation.Mode.None };
            s.tombol.onClick.AddListener(() => { if (mg != null) mg.Tekan(idx); });
            saklar.Add(s);
        }

        // Tombol Batal (40,736) 200x56
        var batal = Anak(p, "Batal", 40, 736, 200, 56);
        var bk = BuatKotak(batal, 200, 56, 1);
        bk.Warna(new Color(1, 1, 1, 0.04f), new Color(1, 1, 1, 0.13f));
        Teks(batal, "Batal", 0, 13, 200, 29, 24, Terang, TextAnchor.UpperCenter, false);
        var bt = batal.gameObject.AddComponent<Button>();
        bt.targetGraphic = bk.isi;
        bt.navigation = new Navigation { mode = Navigation.Mode.None };
        var cb = bt.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.95f, 0.75f, 1f);
        cb.pressedColor = new Color(0.8f, 0.75f, 0.5f, 1f);
        bt.colors = cb;
        bt.onClick.AddListener(() => { if (mg != null) mg.Batal(); });

        petunjuk = Teks(p, "", 280, 750, 480, 22, 18, Hex("6F7F82"), TextAnchor.UpperRight, false);

        akar.SetActive(false);
    }

    // ---------- Isi tiap frame ----------
    void Isi(MiniGameLampu m)
    {
        bool input = !m.Menampilkan;
        float t = Time.unscaledTime;

        bool baruSalah = t - m.KilatSalah < 0.3f;
        bgPanel.color = baruSalah ? new Color(0.30f, 0.05f, 0.08f, 0.96f) : Warna("0B0F12", 0.95f);

        string lokasi = m.Panel != null ? m.Panel.NamaLokasi : "";
        labelTag.text = "PANEL LAMPU" + (string.IsNullOrEmpty(lokasi) ? "" : "  ·  " + lokasi.ToUpperInvariant());
        judul.text = input ? "ULANGI URUTAN SAKLAR" : "HAFALKAN URUTAN SAKLAR";

        float rasio = input ? Mathf.Clamp01(m.SisaWaktu / m.BatasWaktu) : 1f;
        waktuLabel.text = input ? "WAKTU  " + Mathf.CeilToInt(m.SisaWaktu) + " DTK" : "WAKTU  SIAP";
        waktuIsi.sizeDelta = new Vector2(440f * rasio, 8f);
        waktuIsiGambar.color = (input && rasio < 0.25f) ? MerahMuda : Emas;

        int batas = Mathf.Min(m.BatasSalah, titikSalah.Count);
        int salah = Mathf.Min(m.Salah, m.BatasSalah);
        salahLabel.text = "SALAH  " + salah + " / " + m.BatasSalah;
        for (int i = 0; i < titikSalah.Count; i++)
        {
            bool ada = i < batas;
            titikSalah[i].gameObject.SetActive(ada);
            titikSalahGaris[i].gameObject.SetActive(ada);
            if (!ada) continue;
            var rt = (RectTransform)titikSalahGaris[i].transform;
            rt.anchoredPosition = new Vector2(736f - 36f * (batas - 1 - i), -156f);
            bool isi = i < salah;
            titikSalahGaris[i].color = isi ? Hex("E04759") : new Color(MerahMuda.r, MerahMuda.g, MerahMuda.b, 0.33f);
            titikSalah[i].color = isi ? Hex("E04759") : Warna("0B0F12", 1f);
        }

        int n = Mathf.Min(m.PanjangUrutan, slot.Count);
        int terisi = input ? m.IndeksInput : 0;
        urutanLabel.text = "URUTAN  (" + terisi + " / " + m.PanjangUrutan + ")";
        for (int i = 0; i < slot.Count; i++)
        {
            var s = slot[i];
            s.rt.gameObject.SetActive(i < n);
            if (i >= n) continue;

            if (input && i < m.IndeksInput)          // benar
            {
                s.kotak.Warna(new Color(Emas.r, Emas.g, Emas.b, 0.15f), Emas);
                s.angka.text = (m.NilaiUrutan(i) + 1).ToString();
                s.angka.color = Emas;
            }
            else if (input && i == m.IndeksInput)    // aktif
            {
                s.kotak.Warna(new Color(0.56f, 0.12f, 0.19f, 0.2f), Merah);
                s.angka.text = "?";
                s.angka.color = MerahMuda;
            }
            else                                     // menunggu
            {
                s.kotak.Warna(new Color(1, 1, 1, 0.03f), new Color(1, 1, 1, 0.13f));
                s.angka.text = "?";
                s.angka.color = AbuGelap;
            }
        }

        int nSak = Mathf.Min(m.JumlahSakelar, saklar.Count);
        int demo = m.Menampilkan && m.SedangNyala
            ? m.NilaiUrutan(Mathf.Min(m.IndeksTampil, m.PanjangUrutan - 1)) : -1;

        for (int i = 0; i < saklar.Count; i++)
        {
            var s = saklar[i];
            s.rt.gameObject.SetActive(i < nSak);
            if (i >= nSak) continue;

            bool nyala = demo == i || (t - m.TekanWaktu < 0.15f && m.TekanIdx == i);
            s.tombol.interactable = input;

            float a = input ? 1f : 0.85f;
            if (nyala)
                s.kotak.Warna(new Color(Emas.r, Emas.g, Emas.b, 0.10f), Emas);
            else
                s.kotak.Warna(new Color(1, 1, 1, 0.04f * a), new Color(1, 1, 1, 0.13f * a));

            s.tuas.color = nyala ? Emas : Terang;
            s.angka.color = nyala ? Emas : Abu;

            float target = nyala ? 92f : 28f;
            s.y = Mathf.MoveTowards(s.y, target, 600f * Time.unscaledDeltaTime);
            s.tuasRt.anchoredPosition = new Vector2(98f, -s.y);
        }

        petunjuk.text = "Klik saklar atau tekan 1 sampai " + nSak;
    }

    // ---------- Pembantu ----------
    static void PastikanEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        DontDestroyOnLoad(go);
    }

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

    static Kotak BuatKotak(RectTransform induk, float w, float h, float tebal)
    {
        var k = new Kotak();
        k.isi = induk.gameObject.AddComponent<Image>();
        k.tepi = TepiBuat(induk, w, h, tebal);
        return k;
    }

    static void Tepi(RectTransform induk, float w, float h, float tebal, Color c)
    {
        foreach (var im in TepiBuat(induk, w, h, tebal)) im.color = c;
    }

    static Image[] TepiBuat(RectTransform induk, float w, float h, float t)
    {
        var r = new Image[4];
        r[0] = Garis(induk, 0, 0, w, t);
        r[1] = Garis(induk, 0, h - t, w, t);
        r[2] = Garis(induk, 0, 0, t, h);
        r[3] = Garis(induk, w - t, 0, t, h);
        return r;
    }

    static Image Garis(RectTransform induk, float x, float y, float w, float h)
    {
        var rt = Anak(induk, "Tepi", x, y, w, h);
        var im = rt.gameObject.AddComponent<Image>();
        im.raycastTarget = false;
        return im;
    }

    static Text Teks(Transform induk, string isi, float x, float y, float w, float h,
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

    static Sprite Bulat(int r)
    {
        Sprite sp;
        if (bulat.TryGetValue(r, out sp)) return sp;

        int s = r * 2 + 4;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r + 2, s - r - 2);
                float cy = Mathf.Clamp(y + 0.5f, r + 2, s - r - 2);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(r + 0.5f - d) * 255f);
                px[y * s + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                           SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
        bulat[r] = sp;
        return sp;
    }

    static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + h, out c);
        return c;
    }

    static Color Warna(string h, float a)
    {
        var c = Hex(h);
        c.a = a;
        return c;
    }
}