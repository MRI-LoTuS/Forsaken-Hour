using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Layar utama sesuai Figma "C - Gabungan (A + B)".
public class MainMenuUI : MonoBehaviour
{
    static MainMenuUI instance;

    MainMenuPanel panel;
    Canvas canvas;
    TextMeshProUGUI teksCurrency, teksProdi, teksLevel, teksPesan;
    Button[] tombol = new Button[5];
    float timerPesan;
    bool tampil;

    // ---------- API statis ----------
    public static void Tampil(MainMenuPanel p)
    {
        if (instance == null)
        {
            var go = new GameObject("MainMenuUI");
            instance = go.AddComponent<MainMenuUI>();
            instance.Bangun();
        }
        instance.panel = p;
        instance.tampil = true;
        instance.canvas.enabled = true;
        instance.IsiData();
        instance.Pilih(instance.tombol[0]);
    }

    public static void Sembunyi()
    {
        if (instance == null) return;
        instance.tampil = false;
        instance.canvas.enabled = false;
    }

    public static void Segarkan()
    {
        if (instance != null && instance.tampil) instance.IsiData();
    }

    public static void Pesan(string teks)
    {
        if (instance == null) return;
        instance.teksPesan.text = teks;
        instance.timerPesan = 3f;
    }

    // ---------- Bangun ----------
    void Bangun()
    {
        RectTransform b;
        canvas = UiKit.BuatCanvas(gameObject, 10, out b);

        BuatLatar();

        // Judul
        UiKit.Teks(b, "KAMPUS ITK  ·  MALAM HARI", 164, 150, 600, 27, 22,
            UiKit.Hex("#8FA39F"), Tebal.Biasa, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Teks(b, "FORSAKEN HOUR", 160, 190, 1100, 126, 104,
            UiKit.Hex("#EBE6D2"), Tebal.Tebal, TextAlignmentOptions.TopLeft, 6f);
        UiKit.Persegi(b, 164, 330, 140, 4, UiKit.Hex("#B3263A"));

        // Daftar menu
        tombol[0] = Menu(b, "New Run", 392, () => panel.BukaNewRun());
        tombol[1] = Menu(b, "Shop", 472, () => panel.BukaShop());
        tombol[2] = Menu(b, "Settings", 552, () => panel.BukaSettings());
        tombol[3] = Menu(b, "Credits", 632, () => panel.BukaCredits());
        tombol[4] = Menu(b, "Exit", 712, () => panel.Keluar());

        // Chip info pemain
        BuatChipCurrency(b);
        BuatChipProdi(b);
        teksLevel = UiKit.Teks(b, "", 1456, 118, 400, 22, 16, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopRight, 2f);

        teksPesan = UiKit.Teks(b, "", 164, 950, 900, 26, 20, UiKit.Hex("#E0707F"));
        UiKit.Teks(b, "Panah: pilih      Enter: konfirmasi      Esc: kembali", 164, 1004, 800, 24, 20,
            UiKit.Hex("#6F7F82"), Tebal.Biasa, TextAlignmentOptions.TopLeft, 1f);
    }

    void BuatLatar()
    {
        var go = new GameObject("Latar", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var ri = go.AddComponent<RawImage>();
        ri.raycastTarget = false;

        var tex = Resources.Load<Texture2D>("Menu/Latar");
        if (tex != null)
        {
            ri.texture = tex;
            var f = go.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = 1920f / 1080f;
        }
        else
        {
            ri.color = UiKit.Hex("#0B0F12");
            Debug.LogWarning("MainMenuUI: Resources/Menu/Latar.png tidak ditemukan.");
        }
    }

    Button Menu(Transform induk, string label, float y, UnityAction klik)
    {
        var isi = UiKit.Kotak(induk, "Tombol " + label, 160, y, 500, 68,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        isi.raycastTarget = true;

        var btn = isi.gameObject.AddComponent<Button>();
        btn.targetGraphic = isi;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(klik);

        var t = UiKit.Teks(isi.transform, label, 29, 17, 400, 34, 28, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 1f);
        var panah = UiKit.Teks(isi.transform, "›", 457, 13.5f, 30, 41, 34, Color.white).gameObject;

        TombolFokus.Pasang(isi,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#8F1F31", 0.949f),
            UiKit.Hex("#FFFFFF", 0.1333f), UiKit.Hex("#E0707F"), 1f, 1f,
            t, UiKit.Hex("#CFD8DA"), Color.white, panah);
        return btn;
    }

    void BuatChipCurrency(Transform b)
    {
        var chip = UiKit.Kotak(b, "Chip Currency", 1166, 52, 253, 56,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f).transform;
        UiKit.Bulat(chip, 23, 18, 20, UiKit.Hex("#E9DD9A"));
        teksCurrency = UiKit.Teks(chip, "0", 57, 11, 66, 34, 28, UiKit.Hex("#F2ECC8"), Tebal.Semi);
        teksCurrency.enableAutoSizing = true;
        teksCurrency.fontSizeMin = 16;
        teksCurrency.fontSizeMax = 28;
        UiKit.Teks(chip, "CURRENCY", 126, 19, 104, 18, 15, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
    }

    void BuatChipProdi(Transform b)
    {
        var chip = UiKit.Kotak(b, "Chip Prodi", 1439, 52, 417, 56,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f).transform;
        UiKit.Teks(chip, "PRODI", 23, 19, 70, 18, 15, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
        teksProdi = UiKit.Teks(chip, "-", 95, 13.5f, 305, 29, 24, UiKit.Hex("#E8E4D4"), Tebal.Semi);
        teksProdi.enableAutoSizing = true;
        teksProdi.fontSizeMin = 14;
        teksProdi.fontSizeMax = 24;
    }

    // ---------- Data ----------
    void IsiData()
    {
        var p = ProfileService.Current;
        var db = GameDatabase.Instance;

        teksCurrency.text = p.currency.ToString();
        teksLevel.text = Progresi.Ringkas();

        var prodi = db != null ? db.CariProdi(p.prodiTerpilih) : null;
        teksProdi.text = prodi != null ? prodi.namaTampil : "-";
    }

    void Pilih(Button b)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }

    void Update()
    {
        if (!tampil) return;

        if (timerPesan > 0f)
        {
            timerPesan -= Time.unscaledDeltaTime;
            if (timerPesan <= 0f) teksPesan.text = "";
        }

        if (KonfirmasiUI.Tampil || EventSystem.current == null) return;
        var sel = EventSystem.current.currentSelectedGameObject;
        foreach (var t in tombol)
            if (t != null && sel == t.gameObject) return;
        Pilih(tombol[0]);
    }
}