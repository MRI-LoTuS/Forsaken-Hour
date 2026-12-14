using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public enum Tebal { Biasa, Semi, Tebal }

// Alat bantu untuk membangun UI lewat kode.
// Koordinat sama dengan Figma: (x, y) dari kiri atas induk.
public static class UiKit
{
    static readonly Dictionary<int, Sprite> cacheKotak = new Dictionary<int, Sprite>();
    static Sprite spriteRadial;
    static Sprite spriteBulat;

    static readonly Dictionary<string, TMP_FontAsset> cacheFont = new Dictionary<string, TMP_FontAsset>();

    public static Color Hex(string hex, float a = 1f)
    {
        Color c;
        ColorUtility.TryParseHtmlString(hex, out c);
        c.a = a;
        return c;
    }

    // ---------- Canvas ----------
    public static Canvas BuatCanvas(GameObject go, int urutan, out RectTransform bingkai)
    {
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = urutan;

        var cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();

        var b = new GameObject("Bingkai", typeof(RectTransform));
        bingkai = (RectTransform)b.transform;
        bingkai.SetParent(go.transform, false);
        bingkai.anchorMin = bingkai.anchorMax = bingkai.pivot = new Vector2(0.5f, 0.5f);
        bingkai.sizeDelta = new Vector2(1920f, 1080f);
        bingkai.anchoredPosition = Vector2.zero;

        PastikanEventSystem();
        return canvas;
    }

    public static void PastikanEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        var modul = go.AddComponent<InputSystemUIInputModule>();
        modul.AssignDefaultActions();
    }

    // ---------- Tata letak ----------
    public static RectTransform Anak(Transform induk, string nama, float x, float y, float w, float h)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(induk, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    // Gambar yang memenuhi seluruh layar
    public static Image Penuh(Transform induk, Color warna, Sprite sprite = null)
    {
        var go = new GameObject("Penuh", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(induk, false);
        rt.SetAsFirstSibling();   // <-- tambahan: latar harus di belakang Bingkai
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = warna;
        img.raycastTarget = false;
        return img;
    }

    public static Image Persegi(Transform induk, float x, float y, float w, float h, Color warna)
    {
        var rt = Anak(induk, "Persegi", x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = warna;
        img.raycastTarget = false;
        return img;
    }

    // Kotak bersudut bulat (radius 4) dengan isi dan garis tepi
    public static Image Kotak(Transform induk, string nama, float x, float y, float w, float h,
                          Color isi, Color garis, float tebalGaris, float radius = 4f)
    {
        var rt = Anak(induk, nama, x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteKotak(0);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 16f / radius;
        img.color = isi;
        img.raycastTarget = false;

        var g = new GameObject("Garis", typeof(RectTransform));
        var grt = (RectTransform)g.transform;
        grt.SetParent(rt, false);
        grt.anchorMin = Vector2.zero;
        grt.anchorMax = Vector2.one;
        grt.offsetMin = grt.offsetMax = Vector2.zero;
        var gi = g.AddComponent<Image>();
        gi.type = Image.Type.Sliced;
        gi.raycastTarget = false;

        UbahGaris(img, garis, tebalGaris);
        return img;
    }

    public static void UbahGaris(Image kotak, Color warna, float tebal)
    {
        var t = kotak.transform.Find("Garis");
        if (t == null) return;
        var g = t.GetComponent<Image>();
        float m = kotak.pixelsPerUnitMultiplier;
        g.pixelsPerUnitMultiplier = m;
        g.sprite = SpriteKotak(Mathf.RoundToInt(tebal * m));
        g.color = warna;
        g.enabled = tebal > 0f && warna.a > 0f;
    }

    public static void Latar(Transform canvas, string namaResource)
    {
        var go = new GameObject("Latar", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var ri = go.AddComponent<RawImage>();
        ri.raycastTarget = false;

        var tex = Resources.Load<Texture2D>(namaResource);
        if (tex != null)
        {
            ri.texture = tex;
            var f = go.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = 1920f / 1080f;
        }
        else
        {
            ri.color = Hex("#0B0F12");
            Debug.LogWarning("Latar tidak ditemukan: Resources/" + namaResource);
        }
    }

    // Lingkaran redup untuk tint penyebab
    public static Image Radial(Transform induk, float x, float y, float w, float h, Color warna)
    {
        var rt = Anak(induk, "Tint", x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteRadial();
        img.color = warna;
        img.raycastTarget = false;
        return img;
    }

    public static Sprite Gradien(Color atas, Color bawah)
    {
        const int N = 64;
        var tex = new Texture2D(1, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < N; y++)
            tex.SetPixel(0, y, Color.Lerp(bawah, atas, y / (float)(N - 1)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, N), new Vector2(0.5f, 0.5f), 100f);
    }

    // ---------- Teks ----------
    public static TextMeshProUGUI Teks(Transform induk, string isi, float x, float y, float w, float h,
                                       float ukuran, Color warna, Tebal tebal = Tebal.Biasa,
                                       TextAlignmentOptions rata = TextAlignmentOptions.TopLeft,
                                       float jarakPx = 0f, bool bungkus = false)
    {
        var rt = Anak(induk, "Teks", x, y, w, h);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();

        var font = AmbilFont(tebal);
        if (font != null) t.font = font;

        t.text = isi;
        t.fontSize = ukuran;
        t.color = warna;
        t.alignment = rata;
        t.characterSpacing = jarakPx / ukuran * 100f;
        t.textWrappingMode = bungkus ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;

        bool butuhBold = tebal == Tebal.Tebal || (tebal == Tebal.Semi && !cacheFont.ContainsKey("Inter-SemiBold SDF"));
        t.fontStyle = butuhBold ? FontStyles.Bold : FontStyles.Normal;
        return t;
    }

    static TMP_FontAsset AmbilFont(Tebal tebal)
    {
        string nama = tebal == Tebal.Semi ? "Inter-SemiBold SDF" : "Inter-Regular SDF";
        TMP_FontAsset f;
        if (cacheFont.TryGetValue(nama, out f)) return f;
        f = Resources.Load<TMP_FontAsset>("HUD/" + nama);
        if (f != null) cacheFont[nama] = f;
        return f;
    }

    // ---------- Tombol ----------
    public static Button Tombol(Transform induk, string label, float x, float y, float w, float h,
                                Color isi, Color garis, Color warnaTeks, float ukuran, Tebal tebal,
                                UnityAction klik)
    {
        var img = Kotak(induk, "Tombol " + label, x, y, w, h, isi, garis, 1f);
        img.raycastTarget = true;

        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var c = b.colors;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        c.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        c.selectedColor = Color.white;
        b.colors = c;
        if (klik != null) b.onClick.AddListener(klik);
        string suaraKlik = (label == "Batal" || label == "Kembali" || label == "Tutup") ? "ui_cancel" : "ui_confirm";
        b.onClick.AddListener(() => Suara.Putar(suaraKlik));

        Teks(img.transform, label, 0f, 0f, w, h, ukuran, warnaTeks, tebal, TextAlignmentOptions.Center);
        return b;
    }

    // ---------- Sprite buatan kode ----------
    static Sprite SpriteKotak(int tebalTexel)
    {
        Sprite s;
        if (cacheKotak.TryGetValue(tebalTexel, out s)) return s;

        const int N = 64;
        const float R = 16f;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[N * N];

        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float a = Cakupan(x + 0.5f, y + 0.5f, 0f, R);
                if (tebalTexel > 0)
                    a = Mathf.Clamp01(a - Cakupan(x + 0.5f, y + 0.5f, tebalTexel, Mathf.Max(R - tebalTexel, 0.01f)));
                px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }

        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0,
                          SpriteMeshType.FullRect, new Vector4(R, R, R, R));
        cacheKotak[tebalTexel] = s;
        return s;
    }

    static float Cakupan(float px, float py, float inset, float r)
    {
        float setengah = 32f - inset;
        float qx = Mathf.Abs(px - 32f) - (setengah - r);
        float qy = Mathf.Abs(py - 32f) - (setengah - r);
        float luar = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
        float d = luar + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        return Mathf.Clamp01(0.5f - d);
    }

    static Sprite SpriteRadial()
    {
        if (spriteRadial != null) return spriteRadial;
        const int N = 128;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f - N / 2f) / (N / 2f);
                float dy = (y + 0.5f - N / 2f) / (N / 2f);
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        spriteRadial = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return spriteRadial;
    }

    public static Image Bulat(Transform induk, float x, float y, float d, Color warna)
    {
        var rt = Anak(induk, "Bulat", x, y, d, d);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteBulat();
        img.color = warna;
        img.raycastTarget = false;
        return img;
    }

    static Sprite SpriteBulat()
    {
        if (spriteBulat != null) return spriteBulat;
        const int N = 128;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x + 0.5f - N / 2f;
                float dy = y + 0.5f - N / 2f;
                float a = Mathf.Clamp01(N / 2f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        spriteBulat = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return spriteBulat;
    }


}

// Mengatur tampilan tombol saat dipilih (panah, Enter, atau mouse)
public class TombolFokus : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    public Image isi;
    public Color isiNormal, isiFokus, garisNormal, garisFokus;
    public float tebalNormal = 1f, tebalFokus = 1f;
    public TextMeshProUGUI label;
    public Color labelNormal, labelFokus;
    public GameObject panah;
    public System.Action saatFokus;

    public static TombolFokus Pasang(Image isi,
        Color isiNormal, Color isiFokus, Color garisNormal, Color garisFokus,
        float tebalNormal, float tebalFokus,
        TextMeshProUGUI label = null, Color labelNormal = default(Color), Color labelFokus = default(Color),
        GameObject panah = null)
    {
        var f = isi.gameObject.AddComponent<TombolFokus>();
        f.isi = isi;
        f.isiNormal = isiNormal; f.isiFokus = isiFokus;
        f.garisNormal = garisNormal; f.garisFokus = garisFokus;
        f.tebalNormal = tebalNormal; f.tebalFokus = tebalFokus;
        f.label = label; f.labelNormal = labelNormal; f.labelFokus = labelFokus;
        f.panah = panah;
        f.Terapkan(false);
        return f;
    }

    public void Terapkan(bool fokus)
    {
        isi.color = fokus ? isiFokus : isiNormal;
        UiKit.UbahGaris(isi, fokus ? garisFokus : garisNormal, fokus ? tebalFokus : tebalNormal);
        if (label != null) label.color = fokus ? labelFokus : labelNormal;
        if (panah != null) panah.SetActive(fokus);
    }

    public void OnSelect(BaseEventData e)
    {
        Terapkan(true);
        Suara.Putar("ui_navigate", 0.5f);
        if (saatFokus != null) saatFokus();
    }
    public void OnDeselect(BaseEventData e) { Terapkan(false); }

    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }
}