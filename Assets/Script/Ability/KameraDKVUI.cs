using UnityEngine;
using UnityEngine.UI;

// HUD viewfinder kamera DKV. Dibangun lewat kode, tanpa prefab atau Inspector.
// Dibuat otomatis lewat KameraDKVUI.Dapatkan(). AbilityDKV memanggil Tampil() dan Perbarui().
public class KameraDKVUI : MonoBehaviour
{
    static KameraDKVUI inst;

    const int Urutan = 25;   // di atas HUD, di bawah Subtitle (40) dan Pause (90)

    static readonly Color Hijau = Hex("9FF0AA");
    static readonly Color HijauGelap = Hex("7FE08C");
    static readonly Color Merah = Hex("E04759");
    static Font font;

    CanvasGroup grup;
    bool tampil;
    float waktuRec;

    Image titikRec, titikTengah;
    Text teksRec, teksBatt, teksSpare;
    RectTransform isiBaterai;
    Image isiBateraiGbr;
    float pecahan = 1f;

    public static KameraDKVUI Dapatkan()
    {
        if (inst == null)
        {
            var go = new GameObject("KameraDKVUI");
            inst = go.AddComponent<KameraDKVUI>();
            inst.Bangun();
        }
        return inst;
    }

    public void Tampil(bool nilai)
    {
        if (tampil == nilai) return;
        tampil = nilai;
        if (nilai) waktuRec = 0f;
    }

    // Dipanggil dari AbilityDKV.Update
    public void Perbarui(float pecahanBaru, int persen, int cadangan)
    {
        pecahan = Mathf.Clamp01(pecahanBaru);
        isiBaterai.sizeDelta = new Vector2(160f * pecahan, 12f);
        teksBatt.text = "BATT " + persen + "%";
        teksSpare.text = "SPARE ×" + cadangan;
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

        var akar = new GameObject("Bingkai", typeof(RectTransform), typeof(CanvasGroup));
        akar.transform.SetParent(transform, false);
        var rt = (RectTransform)akar.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1920, 1080);
        grup = akar.GetComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.interactable = false;
        grup.blocksRaycasts = false;

        // tint hijau tipis dan vinyet
        Warna(Anak(rt, "Tint", 0, 0, 1920, 1080), new Color(0.5f, 1f, 0.7f, 0.05f));
        var vin = Anak(rt, "Vinyet", 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>();
        vin.texture = TexVinyet();
        vin.raycastTarget = false;

        // pita atas dan bawah (letterbox)
        Warna(Anak(rt, "PitaAtas", 0, 0, 1920, 84), new Color(0, 0, 0, 0.85f));
        Warna(Anak(rt, "PitaBawah", 0, 996, 1920, 84), new Color(0, 0, 0, 0.85f));

        // REC
        var dot = Anak(rt, "TitikRec", 72, 32, 20, 20);
        titikRec = dot.gameObject.AddComponent<Image>();
        titikRec.sprite = Bulat(10); titikRec.type = Image.Type.Sliced;
        titikRec.color = Merah; titikRec.raycastTarget = false;
        teksRec = Tulis(rt, "REC  00:00", 106, 26, 320, 32, 28, Hijau, TextAnchor.UpperLeft, true);

        // baterai
        teksBatt = Tulis(rt, "BATT 100%", 1240, 28, 200, 28, 24, Hijau, TextAnchor.UpperRight, true);
        Warna(Anak(rt, "BarTrack", 1460, 37, 160, 12), new Color(1, 1, 1, 0.15f));
        isiBaterai = Anak(rt, "BarIsi", 1460, 37, 160, 12);
        isiBateraiGbr = isiBaterai.gameObject.AddComponent<Image>();
        isiBateraiGbr.color = Hijau;
        isiBateraiGbr.raycastTarget = false;
        teksSpare = Tulis(rt, "SPARE ×0", 1650, 28, 200, 28, 24, HijauGelap, TextAnchor.UpperRight, true);

        // siku sudut
        Siku(rt, 120, 120, 1, 1);
        Siku(rt, 1800, 120, -1, 1);
        Siku(rt, 120, 960, 1, -1);
        Siku(rt, 1800, 960, -1, -1);

        // crosshair
        var gar = new Color(Hijau.r, Hijau.g, Hijau.b, 0.9f);
        Warna(Anak(rt, "CrossKiri", 900, 539, 40, 2), gar);
        Warna(Anak(rt, "CrossKanan", 980, 539, 40, 2), gar);
        Warna(Anak(rt, "CrossAtas", 959, 480, 2, 40), gar);
        Warna(Anak(rt, "CrossBawah", 959, 580, 2, 40), gar);
        var pusat = Anak(rt, "CrossTitik", 955, 535, 10, 10);
        titikTengah = pusat.gameObject.AddComponent<Image>();
        titikTengah.sprite = Bulat(5); titikTengah.type = Image.Type.Sliced;
        titikTengah.color = Merah; titikTengah.raycastTarget = false;

        // petunjuk
        Tulis(rt, "[Klik kanan]  tutup kamera        [R]  ganti baterai", 0, 1030, 1920, 24, 20, HijauGelap, TextAnchor.UpperCenter, false);
    }

    void Update()
    {
        bool boleh = tampil && !PauseMenu.isPaused && !TangkapManager.selesai && !ForsakenClock.selesai;
        grup.alpha = Mathf.MoveTowards(grup.alpha, boleh ? 1f : 0f, 5f * Time.unscaledDeltaTime);
        if (grup.alpha <= 0f) return;

        if (tampil) waktuRec += Time.unscaledDeltaTime;
        int total = (int)waktuRec;
        teksRec.text = "REC  " + (total / 60).ToString("00") + ":" + (total % 60).ToString("00");

        titikRec.enabled = Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f) > -0.3f;

        bool rendah = pecahan <= 0.2f;
        bool kedip = !rendah || ((int)(Time.unscaledTime * 3f) % 2) == 0;
        isiBateraiGbr.color = rendah ? (kedip ? Merah : new Color(Merah.r, Merah.g, Merah.b, 0.4f)) : Hijau;
        teksBatt.color = rendah ? Merah : Hijau;
    }

    // ---------- Pembantu ----------
    void Siku(RectTransform induk, float cx, float cy, int sx, int sy)
    {
        const float p = 72f, t = 4f;
        var c = new Color(Hijau.r, Hijau.g, Hijau.b, 0.9f);
        Warna(Anak(induk, "SikuH", sx > 0 ? cx : cx - p, sy > 0 ? cy : cy - t, p, t), c);
        Warna(Anak(induk, "SikuV", sx > 0 ? cx : cx - t, sy > 0 ? cy : cy - p, t, p), c);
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

    static void Warna(RectTransform rt, Color c)
    {
        var im = rt.gameObject.AddComponent<Image>();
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
                t.SetPixel(x, y, new Color(0, 0, 0, a * 0.7f));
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