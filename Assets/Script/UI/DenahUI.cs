using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Overlay denah gedung (ability Arsitek) sesuai Figma "Arsitek - Overlay Denah".
// Dipanggil tiap frame oleh AbilityBlueprint selama denah aktif.
public class DenahUI : MonoBehaviour
{
    static DenahUI instance;
    static Sprite spriteSegitiga;

    class Tanda
    {
        public RectTransform rt;
        public GameObject bulat, kotak;
        public Image bulatIsi, kotakIsi;
        public TextMeshProUGUI label;
    }

    Canvas canvas;
    Transform panel;
    TextMeshProUGUI teksJudul, teksTimer, teksPetunjuk;
    RectTransform timerIsi, peta, tandaPemain, panah;
    RawImage gambar;
    GameObject grid;
    readonly List<Tanda> tanda = new List<Tanda>();
    readonly List<Image> kotakTab = new List<Image>();
    readonly List<TextMeshProUGUI> labelTab = new List<TextMeshProUGUI>();
    int jumlahTab = -1;

    // ---------- API statis ----------
    public static void Perbarui(AbilityController pemilik, float sisa, float durasi, float cooldown)
    {
        if (instance == null)
        {
            var go = new GameObject("DenahUI");
            instance = go.AddComponent<DenahUI>();
            instance.Bangun();
        }
        instance.Isi(pemilik, sisa, durasi, cooldown);
    }

    public static void Sembunyi()
    {
        if (instance != null) instance.canvas.enabled = false;
    }

    // ---------- Bangun ----------
    void Bangun()
    {
        RectTransform b;
        canvas = UiKit.BuatCanvas(gameObject, 35, out b);

        // Peredam: layar digelapkan 50%
        var red = new GameObject("Redam", typeof(RectTransform));
        var rrt = (RectTransform)red.transform;
        rrt.SetParent(canvas.transform, false);
        rrt.SetAsFirstSibling();
        Regang(rrt);
        var ri = red.AddComponent<Image>();
        ri.color = new Color(0f, 0f, 0f, 0.5f);
        ri.raycastTarget = false;

        var pn = UiKit.Kotak(b, "Panel Denah", 400, 90, 1120, 900,
            UiKit.Hex("#0F2238", 0.949f), UiKit.Hex("#5C8DC4"), 2f);
        panel = pn.transform;

        UiKit.Teks(panel, "BLUEPRINT", 40, 32, 400, 19, 16, UiKit.Hex("#7FA9D6"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 6f);
        teksJudul = UiKit.Teks(panel, "", 40, 58, 700, 41, 34, UiKit.Hex("#E2ECF7"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 3f);
        teksTimer = UiKit.Teks(panel, "", 760, 40, 320, 22, 18, UiKit.Hex("#E9DD9A"),
            Tebal.Semi, TextAlignmentOptions.TopRight, 3f);

        UiKit.Kotak(panel, "Timer Track", 760, 76, 320, 6,
            UiKit.Hex("#FFFFFF", 0.1333f), Color.clear, 0f, 3f);
        var ti = UiKit.Kotak(panel, "Timer Isi", 760, 76, 320, 6,
            UiKit.Hex("#E9DD9A"), Color.clear, 0f, 3f);
        timerIsi = (RectTransform)ti.transform;

        var area = UiKit.Kotak(panel, "Area Denah", 40, 130, 1040, 640,
            UiKit.Hex("#1D3A5C"), UiKit.Hex("#5C8DC4"), 1f, 2f);

        peta = UiKit.Anak(area.transform, "Peta", 24, 24, 992, 592);

        var gi = UiKit.Anak(peta, "Gambar", 0, 0, 10, 10);
        Regang(gi);
        gambar = gi.gameObject.AddComponent<RawImage>();
        gambar.raycastTarget = false;

        var gr = UiKit.Anak(peta, "Grid", 0, 0, 10, 10);
        Regang(gr);
        grid = gr.gameObject;
        for (int i = 0; i <= 10; i++)
        {
            Garis(gr, true, i / 10f);
            Garis(gr, false, i / 10f);
        }

        var akar = UiKit.Anak(peta, "Penanda", 0, 0, 10, 10);
        Regang(akar);
        akarTandaRt = akar;

        BangunPemain();

        teksPetunjuk = UiKit.Teks(panel, "", 440, 812, 640, 22, 18, UiKit.Hex("#7FA9D6"),
            Tebal.Biasa, TextAlignmentOptions.TopRight);
    }

    RectTransform akarTandaRt;

    void BangunPemain()
    {
        tandaPemain = UiKit.Anak(peta, "Pemain", 0, 0, 40, 40);
        tandaPemain.pivot = new Vector2(0.5f, 0.5f);

        UiKit.Bulat(tandaPemain, 0, 0, 40, UiKit.Hex("#E0707F"));
        UiKit.Bulat(tandaPemain, 2, 2, 36, UiKit.Hex("#352F4A"));

        panah = UiKit.Anak(tandaPemain, "Panah", 9, 7, 22, 26);
        var pi = panah.gameObject.AddComponent<Image>();
        pi.sprite = SegitigaSprite();
        pi.color = UiKit.Hex("#E0707F");
        pi.raycastTarget = false;
        PivotTengah(panah);

        UiKit.Teks(tandaPemain, "Kamu", -40, 45, 120, 22, 18, UiKit.Hex("#E0707F"),
            Tebal.Semi, TextAlignmentOptions.Top);
    }

    Tanda BuatTanda()
    {
        var t = new Tanda();
        t.rt = UiKit.Anak(akarTandaRt, "Tanda", 0, 0, 22, 22);
        t.rt.pivot = new Vector2(0.5f, 0.5f);

        var luar = UiKit.Bulat(t.rt, 0, 0, 22, Color.white);
        t.bulat = luar.gameObject;
        t.bulatIsi = UiKit.Bulat(luar.transform, 2, 2, 18, Color.white);

        t.kotakIsi = UiKit.Kotak(t.rt, "Kotak", 0, 0, 22, 22, Color.white, Color.white, 2f, 2f);
        t.kotak = t.kotakIsi.gameObject;

        t.label = UiKit.Teks(t.rt, "", -69, 28, 160, 22, 18, Color.white,
            Tebal.Biasa, TextAlignmentOptions.Top);
        return t;
    }

    void SiapkanTab(int n)
    {
        if (n == jumlahTab) return;
        foreach (var k in kotakTab) if (k != null) Destroy(k.gameObject);
        kotakTab.Clear();
        labelTab.Clear();

        for (int i = 0; i < n; i++)
        {
            var k = UiKit.Kotak(panel, "Tab Lt " + (i + 1), 40 + 112 * i, 800, 100, 48,
                Color.white, Color.white, 1f);
            var l = UiKit.Teks(k.transform, "Lt " + (i + 1), 0, 10, 100, 27, 22, Color.white,
                Tebal.Biasa, TextAlignmentOptions.Top);
            kotakTab.Add(k);
            labelTab.Add(l);
        }
        jumlahTab = n;
    }

    // ---------- Isi per frame ----------
    void Isi(AbilityController pemilik, float sisa, float durasi, float cooldown)
    {
        var denah = DenahGedung.Instance;
        if (denah == null || !denah.Valid || pemilik == null)
        {
            canvas.enabled = false;
            return;
        }
        canvas.enabled = true;

        Vector3 pos = pemilik.Pemain.position;
        DenahLantai lantai = denah.LantaiUntuk(pos.y);

        int idxLantai = -1;
        for (int i = 0; i < denah.JumlahLantai; i++)
            if (denah.LantaiKe(i) == lantai) { idxLantai = i; break; }

        // Judul, timer, petunjuk
        string namaLantai = lantai != null ? lantai.nama.ToUpperInvariant() : "-";
        teksJudul.text = denah.namaGedung.ToUpperInvariant() + "  ·  " + namaLantai;
        teksTimer.text = "MENGHILANG  " + Mathf.CeilToInt(sisa) + " DTK";
        timerIsi.sizeDelta = new Vector2(320f * Mathf.Clamp01(durasi <= 0f ? 0f : sisa / durasi), 6f);
        teksPetunjuk.text = "Denah hilang sendiri.  Klik kanan: pakai lagi setelah cooldown "
                            + Mathf.CeilToInt(cooldown) + " dtk";

        // Tab lantai
        SiapkanTab(denah.JumlahLantai);
        for (int i = 0; i < kotakTab.Count; i++)
        {
            bool aktif = i == idxLantai;
            kotakTab[i].color = aktif ? UiKit.Hex("#5C8DC4") : UiKit.Hex("#FFFFFF", 0.0392f);
            UiKit.UbahGaris(kotakTab[i], aktif ? UiKit.Hex("#E2ECF7") : UiKit.Hex("#5C8DC4", 0.3333f), 1f);
            labelTab[i].color = aktif ? Color.white : UiKit.Hex("#7FA9D6");
            labelTab[i].fontStyle = aktif ? FontStyles.Bold : FontStyles.Normal;
        }

        // Gambar denah, dipaskan ke area dengan aspek asli
        bool adaGambar = lantai != null && lantai.gambar != null;
        gambar.enabled = adaGambar;
        if (adaGambar) gambar.texture = lantai.gambar;
        grid.SetActive(!adaGambar);

        float aspek = Mathf.Max(denah.Aspek, 0.01f);
        float w = 992f, h = w / aspek;
        if (h > 592f) { h = 592f; w = h * aspek; }
        peta.anchoredPosition = new Vector2(24f + (992f - w) * 0.5f, -(24f + (592f - h) * 0.5f));
        peta.sizeDelta = new Vector2(w, h);

        // Penanda (tangga, pintu keluar, panel listrik, dll)
        int pakai = 0;
        foreach (var m in PenandaPeta.Semua)
        {
            if (m == null) continue;
            if (lantai != null && !lantai.Mencakup(m.transform.position.y)) continue;
            Vector2 uv;
            if (!denah.KeDenah(m.transform.position, out uv)) continue;

            if (pakai >= tanda.Count) tanda.Add(BuatTanda());
            var t = tanda[pakai++];
            t.rt.gameObject.SetActive(true);
            TaruhDiPeta(t.rt, uv);

            bool persegi = m.label != null && m.label.ToLowerInvariant().Contains("tangga");
            t.bulat.SetActive(!persegi);
            t.kotak.SetActive(persegi);
            t.bulatIsi.color = m.warna;
            t.kotakIsi.color = m.warna;
            t.label.text = m.label;
            t.label.color = m.warna;
        }
        for (int i = pakai; i < tanda.Count; i++) tanda[i].rt.gameObject.SetActive(false);

        // Pemain
        Vector2 uvP;
        if (denah.KeDenah(pos, out uvP))
        {
            tandaPemain.gameObject.SetActive(true);
            TaruhDiPeta(tandaPemain, uvP);
            float arah = pemilik.Kamera != null ? pemilik.Kamera.transform.eulerAngles.y
                                                : pemilik.Pemain.eulerAngles.y;
            panah.localRotation = Quaternion.Euler(0f, 0f, -arah);
        }
        else
        {
            tandaPemain.gameObject.SetActive(false);
        }
    }

    // ---------- Pembantu ----------
    static void TaruhDiPeta(RectTransform rt, Vector2 uv)
    {
        rt.anchorMin = uv;
        rt.anchorMax = uv;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
    }

    static void Regang(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Ubah pivot ke tengah tanpa menggeser posisi (supaya bisa diputar di tempat)
    static void PivotTengah(RectTransform rt)
    {
        var uk = rt.sizeDelta;
        var lama = rt.pivot;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition += new Vector2((0.5f - lama.x) * uk.x, (0.5f - lama.y) * uk.y);
    }

    static void Garis(Transform induk, bool tegak, float f)
    {
        var go = new GameObject("Garis", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(induk, false);
        if (tegak)
        {
            rt.anchorMin = new Vector2(f, 0f);
            rt.anchorMax = new Vector2(f, 1f);
            rt.sizeDelta = new Vector2(1f, 0f);
        }
        else
        {
            rt.anchorMin = new Vector2(0f, f);
            rt.anchorMax = new Vector2(1f, f);
            rt.sizeDelta = new Vector2(0f, 1f);
        }
        rt.anchoredPosition = Vector2.zero;
        var im = go.AddComponent<Image>();
        im.color = UiKit.Hex("#FFFFFF", 0.15f);
        im.raycastTarget = false;
    }

    // Segitiga putih dibuat saat jalan, supaya tidak butuh file gambar
    static Sprite SegitigaSprite()
    {
        if (spriteSegitiga != null) return spriteSegitiga;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int kena = 0;
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float px = x + 0.25f + 0.5f * sx;
                        float py = y + 0.25f + 0.5f * sy;
                        float setengah = (1f - py / n) * 0.5f * n;    // makin ke atas makin sempit
                        if (Mathf.Abs(px - n * 0.5f) <= setengah) kena++;
                    }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, kena / 4f));
            }
        tex.Apply();
        spriteSegitiga = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return spriteSegitiga;
    }
}