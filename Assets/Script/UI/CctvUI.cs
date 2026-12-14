using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Layar CCTV laptop Informatika. Dibangun lewat kode, tanpa Inspector.
public class CctvUI : MonoBehaviour
{
    static CctvUI inst;

    const int Urutan = 50;               // di atas HUD, di bawah Pause (90)
    const float FeedW = 1300f, FeedH = 760f;
    const int MaksBaris = 5;

    static readonly Color Hijau = Hex("7FE08C");
    static readonly Color HijauTerang = Hex("9FF0AA");
    static readonly Color Merah = Hex("E04759");
    static Font font;

    class Kotak
    {
        public Image isi;
        public RectTransform[] tepi = new RectTransform[4];
        public Image[] gambar = new Image[4];

        public static Kotak Buat(RectTransform host, bool adaIsi)
        {
            var k = new Kotak();
            if (adaIsi) { k.isi = host.gameObject.AddComponent<Image>(); k.isi.raycastTarget = false; }
            for (int i = 0; i < 4; i++)
            {
                var rt = Anak(host, "Tepi", 0, 0, 1, 1);
                var im = rt.gameObject.AddComponent<Image>();
                im.raycastTarget = false;
                k.tepi[i] = rt; k.gambar[i] = im;
            }
            return k;
        }

        public void Atur(float w, float h, float t, Color fill, Color garis)
        {
            if (isi != null) isi.color = fill;
            Set(tepi[0], 0, 0, w, t);
            Set(tepi[1], 0, h - t, w, t);
            Set(tepi[2], 0, 0, t, h);
            Set(tepi[3], w - t, 0, t, h);
            foreach (var g in gambar) g.color = garis;
        }

        static void Set(RectTransform r, float x, float y, float w, float h)
        {
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }
    }

    class Baris { public RectTransform rt; public Kotak kotak; public Text nama, status; }

    GameObject akar;
    RawImage gambarKamera, gambarDerau;
    Image titikRec;
    Text teksRec, teksWaktu, teksDeteksi;
    readonly Image[] sinyal = new Image[4];
    RectTransform kotakDeteksiRt;
    Kotak kotakDeteksi;
    readonly Baris[] baris = new Baris[MaksBaris];

    Texture2D texDerau;
    Color32[] pxDerau;
    float derauBerikut;
    CctvTitik terakhir;
    int jumlahTerakhir = -1;

    // ---------- API ----------
    // vp = kotak stalker di viewport kamera CCTV (0..1, titik asal kiri-bawah)
    public static void Perbarui(CctvTitik sekarang, RenderTexture rt, bool derau, bool deteksi, Rect vp)
    {
        if (inst == null)
        {
            var go = new GameObject("CctvUI");
            inst = go.AddComponent<CctvUI>();
            inst.Bangun();
        }
        if (!inst.akar.activeSelf) inst.akar.SetActive(true);
        inst.Isi(sekarang, rt, derau, deteksi, vp);
    }

    public static void Sembunyi()
    {
        if (inst != null && inst.akar.activeSelf) inst.akar.SetActive(false);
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

        akar = new GameObject("Bingkai", typeof(RectTransform));
        akar.transform.SetParent(transform, false);
        var rt = (RectTransform)akar.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1920, 1080);

        // latar penuh (gradasi gelap)
        var latar = Anak(rt, "Latar", 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>();
        latar.texture = Gradasi(Hex("0B1210"), Hex("040706"));
        latar.raycastTarget = false;

        Tulis(rt, "SISTEM CCTV  ·  AKSES LAPTOP", 80, 56, 900, 24, 20, Hijau, TextAnchor.UpperLeft, false);

        // ----- feed kamera -----
        var feed = Anak(rt, "Feed", 80, 120, FeedW, FeedH);
        feed.gameObject.AddComponent<RectMask2D>();
        var fl = feed.gameObject.AddComponent<Image>();
        fl.color = new Color(0.04f, 0.06f, 0.06f, 1f);
        fl.raycastTarget = false;

        gambarKamera = Anak(feed, "Kamera", 0, 0, FeedW, FeedH).gameObject.AddComponent<RawImage>();
        gambarKamera.raycastTarget = false;

        gambarDerau = Anak(feed, "Derau", 0, 0, FeedW, FeedH).gameObject.AddComponent<RawImage>();
        gambarDerau.raycastTarget = false;
        texDerau = new Texture2D(96, 54, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        pxDerau = new Color32[96 * 54];
        gambarDerau.texture = texDerau;
        gambarDerau.gameObject.SetActive(false);

        var garis = Anak(feed, "GarisScan", 0, 0, FeedW, FeedH).gameObject.AddComponent<RawImage>();
        garis.texture = TexGaris();
        garis.uvRect = new Rect(0, 0, 1, FeedH / 4f);
        garis.raycastTarget = false;

        var vin = Anak(feed, "Vinyet", 0, 0, FeedW, FeedH).gameObject.AddComponent<RawImage>();
        vin.texture = TexVinyet();
        vin.color = new Color(1, 1, 1, 0.85f);
        vin.raycastTarget = false;

        // kotak deteksi stalker
        kotakDeteksiRt = Anak(feed, "Deteksi", 0, 0, 170, 300);
        kotakDeteksi = Kotak.Buat(kotakDeteksiRt, false);
        teksDeteksi = Tulis(kotakDeteksiRt, "TERDETEKSI", 0, -30, 300, 22, 18, Merah, TextAnchor.UpperLeft, true);
        kotakDeteksiRt.gameObject.SetActive(false);

        // teks pojok
        var dot = Anak(feed, "TitikRec", 36, 38, 16, 16);
        titikRec = dot.gameObject.AddComponent<Image>();
        titikRec.sprite = Bulat(8); titikRec.type = Image.Type.Sliced;
        titikRec.color = Merah; titikRec.raycastTarget = false;

        teksRec = Tulis(feed, "", 62, 30, 800, 27, 22, HijauTerang, TextAnchor.UpperLeft, true);
        teksWaktu = Tulis(feed, "", 900, 30, 364, 31, 26, HijauTerang, TextAnchor.UpperRight, true);

        Tulis(feed, "SINYAL", 36, 700, 120, 22, 18, HijauTerang, TextAnchor.UpperLeft, false);
        for (int i = 0; i < 4; i++)
        {
            var s = Anak(feed, "Sinyal" + i, 126 + 16 * i, 706, 10, 10);
            sinyal[i] = s.gameObject.AddComponent<Image>();
            sinyal[i].raycastTarget = false;
        }

        // bingkai feed (paling atas di feed)
        var bf = Kotak.Buat(Anak(feed, "Bingkai", 0, 0, FeedW, FeedH), false);
        bf.Atur(FeedW, FeedH, 2, Color.clear, new Color(Hijau.r, Hijau.g, Hijau.b, 0.4f));

        // ----- daftar kamera -----
        var panel = Anak(rt, "DaftarKamera", 1420, 120, 420, 760);
        var pi = panel.gameObject.AddComponent<Image>();
        pi.color = new Color(1, 1, 1, 0.031f);
        pi.raycastTarget = false;
        var pk = Kotak.Buat(Anak(panel, "Bingkai", 0, 0, 420, 760), false);
        pk.Atur(420, 760, 1, Color.clear, new Color(Hijau.r, Hijau.g, Hijau.b, 0.27f));

        Tulis(panel, "KAMERA", 28, 28, 300, 19, 16, Hijau, TextAnchor.UpperLeft, false);
        for (int i = 0; i < MaksBaris; i++)
        {
            var b = new Baris();
            b.rt = Anak(panel, "Baris" + i, 20, 72 + 100 * i, 380, 84);
            b.kotak = Kotak.Buat(b.rt, true);
            b.nama = Tulis(b.rt, "", 20, 14, 340, 27, 22, Color.white, TextAnchor.UpperLeft, true);
            b.status = Tulis(b.rt, "", 20, 48, 340, 18, 15, Hijau, TextAnchor.UpperLeft, false);
            baris[i] = b;
        }

        var cat = Tulis(panel, "Akses kamera berubah tiap run. Laptop memperlambat langkahmu selama dipakai.",
                        28, 600, 364, 56, 18, Hex("8FA39F"), TextAnchor.UpperLeft, false);
        cat.horizontalOverflow = HorizontalWrapMode.Wrap;

        Tulis(rt, "[A] / [D]  ganti kamera      [Klik kanan]  tutup laptop", 80, 940, 1300, 24, 20, Hijau, TextAnchor.UpperLeft, false);

        akar.SetActive(false);
    }

    // ---------- Isi tiap frame ----------
    void Isi(CctvTitik sekarang, RenderTexture rt, bool derau, bool deteksi, Rect vp)
    {
        if (sekarang != terakhir || CctvPengatur.Aktif.Count != jumlahTerakhir) IsiBaris(sekarang);

        // gambar kamera, dipangkas agar mengisi feed tanpa melar
        Rect uv = new Rect(0, 0, 1, 1);
        if (rt != null)
        {
            gambarKamera.texture = rt;
            float aRt = (float)rt.width / rt.height, aFeed = FeedW / FeedH;
            if (aRt > aFeed) { float f = aFeed / aRt; uv = new Rect((1 - f) * 0.5f, 0, f, 1); }
            else { float f = aRt / aFeed; uv = new Rect(0, (1 - f) * 0.5f, 1, f); }
            gambarKamera.uvRect = uv;
        }

        teksRec.text = "REC  CAM " + Nomor(sekarang).ToString("00") + "  ·  " + sekarang.NamaLokasi.ToUpperInvariant();
        titikRec.enabled = ((int)(Time.unscaledTime * 1.5f) % 2) == 0;

        int dtk = (23 * 3600 + 47 * 60 + 12 + (int)Time.time) % 86400;
        teksWaktu.text = (dtk / 3600).ToString("00") + ":" + (dtk / 60 % 60).ToString("00") + ":" + (dtk % 60).ToString("00");

        // derau saat ganti kamera
        gambarDerau.gameObject.SetActive(derau);
        if (derau && Time.unscaledTime >= derauBerikut)
        {
            derauBerikut = Time.unscaledTime + 0.05f;
            for (int i = 0; i < pxDerau.Length; i++)
            {
                byte v = (byte)Random.Range(30, 200);
                pxDerau[i] = new Color32(v, v, v, 255);
            }
            texDerau.SetPixels32(pxDerau);
            texDerau.Apply();
        }

        int kuat = derau ? 1 : 3;
        for (int i = 0; i < 4; i++)
            sinyal[i].color = i < kuat ? HijauTerang : new Color(HijauTerang.r, HijauTerang.g, HijauTerang.b, 0.25f);

        // kotak deteksi
        kotakDeteksiRt.gameObject.SetActive(deteksi && !derau && rt != null);
        if (deteksi && !derau && rt != null)
        {
            float x0 = (vp.xMin - uv.x) / uv.width;
            float x1 = (vp.xMax - uv.x) / uv.width;
            float y0 = (vp.yMin - uv.y) / uv.height;
            float y1 = (vp.yMax - uv.y) / uv.height;
            float w = Mathf.Max(40f, (x1 - x0) * FeedW);
            float h = Mathf.Max(60f, (y1 - y0) * FeedH);
            kotakDeteksiRt.anchoredPosition = new Vector2(x0 * FeedW, -(1f - y1) * FeedH);
            kotakDeteksiRt.sizeDelta = new Vector2(w, h);
            kotakDeteksi.Atur(w, h, 2, Color.clear, Merah);
            teksDeteksi.color = ((int)(Time.unscaledTime * 3f) % 2) == 0 ? Merah : new Color(Merah.r, Merah.g, Merah.b, 0.5f);
        }
    }

    void IsiBaris(CctvTitik sekarang)
    {
        terakhir = sekarang;
        jumlahTerakhir = CctvPengatur.Aktif.Count;

        var daftar = new List<CctvTitik>();
        foreach (var c in CctvPengatur.Aktif) if (daftar.Count < MaksBaris) daftar.Add(c);
        foreach (var c in CctvPengatur.Semua)
        {
            if (daftar.Count >= MaksBaris) break;
            if (!daftar.Contains(c)) daftar.Add(c);
        }
        daftar.Sort((a, b) => Nomor(a).CompareTo(Nomor(b)));

        for (int i = 0; i < MaksBaris; i++)
        {
            var b = baris[i];
            b.rt.gameObject.SetActive(i < daftar.Count);
            if (i >= daftar.Count) continue;

            var c = daftar[i];
            b.nama.text = "CAM " + Nomor(c).ToString("00") + "  ·  " + c.NamaLokasi;

            if (c == sekarang)
            {
                b.kotak.Atur(380, 84, 2, new Color(Hijau.r, Hijau.g, Hijau.b, 0.10f), Hijau);
                b.nama.color = Color.white;
                b.status.text = "MENONTON";
                b.status.color = HijauTerang;
            }
            else if (CctvPengatur.Aktif.Contains(c))
            {
                b.kotak.Atur(380, 84, 1, new Color(1, 1, 1, 0.031f), new Color(Hijau.r, Hijau.g, Hijau.b, 0.27f));
                b.nama.color = Hex("CFE9D3");
                b.status.text = "TERSAMBUNG";
                b.status.color = Hijau;
            }
            else
            {
                b.kotak.Atur(380, 84, 1, new Color(1, 1, 1, 0.02f), new Color(1, 1, 1, 0.10f));
                b.nama.color = Hex("56636A");
                b.status.text = "AKSES DITOLAK";
                b.status.color = Hex("B07A82");
            }
        }
    }

    static int Nomor(CctvTitik c)
    {
        int i = CctvPengatur.Semua.IndexOf(c);
        if (i < 0) i = CctvPengatur.Aktif.IndexOf(c);
        return i + 1;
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

    static Sprite Bulat(int r)
    {
        int s = r * 2 + 4;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r + 2, s - r - 2);
                float cy = Mathf.Clamp(y + 0.5f, r + 2, s - r - 2);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r + 0.5f - d) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
    }

    static Texture2D Gradasi(Color atas, Color bawah)
    {
        var t = new Texture2D(1, 64, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++) t.SetPixel(0, y, Color.Lerp(bawah, atas, y / 63f));
        t.Apply();
        return t;
    }

    static Texture2D TexGaris()
    {
        var t = new Texture2D(1, 4, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Repeat;
        t.SetPixel(0, 0, new Color(0, 0, 0, 0.16f));
        for (int y = 1; y < 4; y++) t.SetPixel(0, y, Color.clear);
        t.Apply();
        return t;
    }

    static Texture2D TexVinyet()
    {
        const int w = 128, h = 72;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                float a = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.6f) / 0.9f);
                t.SetPixel(x, y, new Color(0, 0, 0, a * 0.8f));
            }
        t.Apply();
        return t;
    }

    static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + h, out c);
        return c;
    }
}