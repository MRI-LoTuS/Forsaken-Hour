using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Layar peringatan konten saat game pertama kali dibuka.
public class PeringatanUI : MonoBehaviour
{
    static PeringatanUI instance;

    ContentWarningPanel panel;
    Canvas canvas;
    Button tombolLanjut, tombolKeluar;
    TextMeshProUGUI labelLanjut;
    CanvasGroup grupLanjut;
    float sisa;
    bool tampil, siap;

    const string Isi =
        "Forsaken Hour adalah game horor. Game ini memuat hal yang dapat membuat sebagian pemain tidak nyaman:\n\n" +
        "•  Ketegangan, suasana gelap, dan makhluk yang mengejar pemain\n" +
        "•  Suara keras dan efek kejut yang muncul tiba-tiba\n" +
        "•  Cahaya berkedip dan getaran layar\n" +
        "•  Tekanan kejiwaan (sanity) dan kontaminasi";

    const string Catatan =
        "Kamu bisa mengurangi kedip dan getar layar di menu Settings. " +
        "Semua tokoh dan peristiwa dalam game adalah fiksi. " +
        "Kalau terasa tidak nyaman, berhentilah dan beristirahat.";

    // ---------- API statis ----------
    public static void Tampil(ContentWarningPanel p, float jeda)
    {
        if (instance == null)
        {
            var go = new GameObject("PeringatanUI");
            instance = go.AddComponent<PeringatanUI>();
            instance.Bangun();
        }
        instance.panel = p;
        instance.tampil = true;
        instance.siap = false;
        instance.sisa = Mathf.Max(0f, jeda);
        instance.canvas.enabled = true;

        instance.tombolLanjut.interactable = false;
        instance.grupLanjut.alpha = 0.4f;
        instance.labelLanjut.text = "Saya Mengerti (" + Mathf.CeilToInt(instance.sisa) + ")";

        // Jangan pilih tombol apa pun saat hitung mundur, supaya Enter tidak menekan Keluar.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public static void Sembunyi()
    {
        if (instance == null) return;
        instance.tampil = false;
        instance.canvas.enabled = false;
    }

    // ---------- Bangun ----------
    void Bangun()
    {
        RectTransform b;
        canvas = UiKit.BuatCanvas(gameObject, 20, out b);
        UiKit.Penuh(canvas.transform, UiKit.Hex("#06090C"));

        UiKit.Teks(b, "FORSAKEN HOUR", 100, 56, 500, 24, 20, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Teks(b, "PERINGATAN KONTEN", 96, 88, 1200, 77, 64, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Persegi(b, 100, 170, 140, 4, UiKit.Hex("#B3263A"));

        var kotak = UiKit.Kotak(b, "Kotak Peringatan", 96, 230, 1728, 560,
            UiKit.Hex("#FFFFFF", 0.0314f), UiKit.Hex("#FFFFFF", 0.1216f), 1f).transform;

        UiKit.Teks(kotak, Isi, 56, 48, 1616, 300, 30, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);

        UiKit.Persegi(kotak, 56, 396, 1616, 1, UiKit.Hex("#FFFFFF", 0.1333f));

        UiKit.Teks(kotak, Catatan, 56, 424, 1616, 110, 24, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);

        tombolLanjut = BuatTombol(b, "Saya Mengerti", 96, 860, 400, 64, true,
            () => { if (siap && panel != null) panel.Lanjut(); }, out labelLanjut);
        grupLanjut = tombolLanjut.gameObject.AddComponent<CanvasGroup>();

        TextMeshProUGUI labelKeluar;
        tombolKeluar = BuatTombol(b, "Keluar", 530, 860, 240, 64, false,
            () => { if (panel != null) panel.Keluar(); }, out labelKeluar);

        UiKit.Teks(b, "Panah: pilih      Enter: pilih", 560, 1030, 800, 22, 18,
            UiKit.Hex("#6F7F82"), Tebal.Biasa, TextAlignmentOptions.Top, 1f);
    }

    Button BuatTombol(Transform b, string label, float x, float y, float w, float h, bool utama,
                      UnityEngine.Events.UnityAction klik, out TextMeshProUGUI teks)
    {
        Color isiN = utama ? UiKit.Hex("#8F1F31", 0.949f) : UiKit.Hex("#FFFFFF", 0.0392f);
        Color isiF = utama ? UiKit.Hex("#B3263A") : UiKit.Hex("#8F1F31", 0.949f);
        Color garisN = utama ? UiKit.Hex("#E0707F") : UiKit.Hex("#FFFFFF", 0.1333f);
        Color garisF = utama ? UiKit.Hex("#E9DD9A") : UiKit.Hex("#E0707F");
        Color teksN = utama ? Color.white : UiKit.Hex("#CFD8DA");

        var isi = UiKit.Kotak(b, "Tombol " + label, x, y, w, h, isiN, garisN, 1f);
        isi.raycastTarget = true;

        var btn = isi.gameObject.AddComponent<Button>();
        btn.targetGraphic = isi;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(klik);
        btn.onClick.AddListener(() => Suara.Putar("ui_confirm"));

        teks = UiKit.Teks(isi.transform, label, 0, 0, w, h, 26, teksN,
            Tebal.Semi, TextAlignmentOptions.Center);
        TombolFokus.Pasang(isi, isiN, isiF, garisN, garisF, 1f, 2f, teks, teksN, Color.white);
        return btn;
    }

    // ---------- Hitung mundur dan fokus ----------
    void Update()
    {
        if (!tampil) return;

        if (!siap)
        {
            sisa -= Time.unscaledDeltaTime;
            if (sisa > 0f)
            {
                labelLanjut.text = "Saya Mengerti (" + Mathf.CeilToInt(sisa) + ")";
                return;
            }
            siap = true;
            labelLanjut.text = "Saya Mengerti";
            tombolLanjut.interactable = true;
            grupLanjut.alpha = 1f;
            Pilih(tombolLanjut);
            return;
        }

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            Pilih(tombolLanjut);
    }

    void Pilih(Button b)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }
}