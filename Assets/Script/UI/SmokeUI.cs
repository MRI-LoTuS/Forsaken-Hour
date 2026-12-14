using UnityEngine;
using UnityEngine.UI;

public struct DataSmoke
{
    public bool asapAktif;
    public float sisaAsap;
    public float sisaTidur, durasiTidur;
    public int persenBaterai, cadangan;
    public float sisaCooldown;
}

// UI efek smoke Teknik Kimia. Dibangun lewat kode, tanpa Inspector.
public class SmokeUI : MonoBehaviour
{
    static SmokeUI inst;

    const int Urutan = 30;   // di bawah Subtitle (40), di atas HUD

    static readonly Color Emas = Hex("E9DD9A");
    static readonly Color Biru = Hex("9FB0E8");
    static readonly Color Merah = Hex("E0707F");
    static Font font;

    CanvasGroup grup;
    float target;

    Text banner, detikTidur, zzz, labelIkon, infoBaterai, hurufIkon;
    GameObject grupTidur;
    RectTransform isiTidur, isiBaterai;
    Image isiBateraiGbr, cincin;
    RawImage ikon;

    // ---------- API ----------
    public static void Perbarui(DataSmoke d)
    {
        bool tampil = (d.asapAktif || d.sisaTidur > 0f)
                      && !PauseMenu.isPaused && !TangkapManager.selesai && !ForsakenClock.selesai;

        if (inst == null)
        {
            if (!tampil) return;
            var go = new GameObject("SmokeUI");
            inst = go.AddComponent<SmokeUI>();
            inst.Bangun();
        }

        inst.target = tampil ? 1f : 0f;
        if (tampil) inst.Isi(d);
    }

    public static void Sembunyi()
    {
        if (inst != null) inst.target = 0f;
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

        // ----- banner atas -----
        var ban = Anak(rt, "Banner", 660, 64, 600, 56);
        Warna(ban, new Color(0.043f, 0.059f, 0.071f, 0.92f));
        Tepi(ban, 600, 56, 1, Emas);
        banner = Tulis(ban, "", 0, 13, 600, 30, 24, Hex("EBE6D2"), TextAnchor.UpperCenter, true);

        // ----- penanda stalker tertidur -----
        var gt = Anak(rt, "Tidur", 760, 144, 400, 120);
        grupTidur = gt.gameObject;
        Tulis(gt, "TERTIDUR", 0, 0, 250, 19, 16, Biru, TextAnchor.UpperLeft, true);
        detikTidur = Tulis(gt, "", 250, 0, 150, 19, 16, Biru, TextAnchor.UpperRight, true);
        var track = Anak(gt, "Track", 0, 30, 400, 8);
        Warna(track, new Color(1, 1, 1, 0.10f));
        isiTidur = Anak(gt, "Isi", 0, 30, 400, 8);
        Warna(isiTidur, Biru);
        zzz = Tulis(gt, "Z z z", 0, 52, 400, 60, 44, Biru, TextAnchor.UpperCenter, true);

        // ----- panel alat smoke (kanan bawah) -----
        var p = Anak(rt, "Alat", 1380, 880, 500, 150);
        Warna(p, new Color(0.043f, 0.059f, 0.071f, 0.92f));
        Tepi(p, 500, 150, 1, new Color(Emas.r, Emas.g, Emas.b, 0.6f));

        var luar = Anak(p, "Cincin", 24, 18, 96, 96);
        cincin = luar.gameObject.AddComponent<Image>();
        cincin.sprite = Bulat(48); cincin.type = Image.Type.Sliced; cincin.color = Emas;
        var dalam = Anak(p, "CincinDalam", 27, 21, 90, 90);
        var di = dalam.gameObject.AddComponent<Image>();
        di.sprite = Bulat(45); di.type = Image.Type.Sliced; di.color = new Color(0.06f, 0.08f, 0.09f, 1f);

        var tex = Resources.Load<Texture2D>("HUD/Ikon/Ability_Kimia");
        ikon = Anak(p, "Ikon", 44, 38, 56, 56).gameObject.AddComponent<RawImage>();
        ikon.texture = tex;
        ikon.color = Emas;
        ikon.gameObject.SetActive(tex != null);
        hurufIkon = Tulis(p, "S", 24, 38, 96, 56, 40, Emas, TextAnchor.MiddleCenter, true);
        hurufIkon.gameObject.SetActive(tex == null);

        labelIkon = Tulis(p, "", 4, 122, 136, 18, 14, Hex("8FA39F"), TextAnchor.UpperCenter, false);

        Tulis(p, "ALAT SMOKE", 150, 26, 330, 19, 16, Emas, TextAnchor.UpperLeft, true);
        var tb = Anak(p, "BarTrack", 150, 62, 330, 10);
        Warna(tb, new Color(1, 1, 1, 0.10f));
        isiBaterai = Anak(p, "BarIsi", 150, 62, 330, 10);
        isiBateraiGbr = isiBaterai.gameObject.AddComponent<Image>();
        isiBateraiGbr.color = Emas;
        infoBaterai = Tulis(p, "", 150, 88, 335, 22, 18, Hex("CFD8DA"), TextAnchor.UpperLeft, false);
    }

    void Update()
    {
        if (grup == null) return;
        grup.alpha = Mathf.MoveTowards(grup.alpha, target, 4f * Time.unscaledDeltaTime);
    }

    // ---------- Isi ----------
    void Isi(DataSmoke d)
    {
        bool tidur = d.sisaTidur > 0f;

        if (tidur && d.asapAktif) banner.text = "Smoke dilepas  ·  Stalker tertidur";
        else if (tidur) banner.text = "Stalker tertidur";
        else banner.text = "Smoke dilepas  ·  sisa " + Mathf.CeilToInt(d.sisaAsap) + " dtk";

        grupTidur.SetActive(tidur);
        if (tidur)
        {
            float rasio = d.durasiTidur > 0f ? Mathf.Clamp01(d.sisaTidur / d.durasiTidur) : 0f;
            isiTidur.sizeDelta = new Vector2(400f * rasio, 8f);
            detikTidur.text = Mathf.CeilToInt(d.sisaTidur) + " dtk";
            var c = Biru;
            c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f));
            zzz.color = c;
        }

        float pecahan = Mathf.Clamp01(d.persenBaterai / 100f);
        isiBaterai.sizeDelta = new Vector2(330f * pecahan, 10f);
        isiBateraiGbr.color = pecahan <= 0.2f ? Merah : Emas;
        infoBaterai.text = "Baterai " + d.persenBaterai + "%  ·  Cadangan ×" + d.cadangan + "  [R]";

        bool siap = d.sisaCooldown <= 0f && !d.asapAktif;
        labelIkon.text = d.asapAktif ? "AKTIF" : (siap ? "KLIK KANAN" : Mathf.CeilToInt(d.sisaCooldown) + " DTK");
        var warnaIkon = siap || d.asapAktif ? Emas : new Color(Emas.r, Emas.g, Emas.b, 0.4f);
        cincin.color = warnaIkon;
        ikon.color = warnaIkon;
        hurufIkon.color = warnaIkon;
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

    static void Warna(RectTransform rt, Color c)
    {
        var im = rt.gameObject.AddComponent<Image>();
        im.color = c;
        im.raycastTarget = false;
    }

    static void Tepi(RectTransform induk, float w, float h, float t, Color c)
    {
        Garis(induk, 0, 0, w, t, c);
        Garis(induk, 0, h - t, w, t, c);
        Garis(induk, 0, 0, t, h, c);
        Garis(induk, w - t, 0, t, h, c);
    }

    static void Garis(RectTransform induk, float x, float y, float w, float h, Color c)
    {
        Warna(Anak(induk, "Tepi", x, y, w, h), c);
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

    static Color Hex(string h)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + h, out c);
        return c;
    }
}