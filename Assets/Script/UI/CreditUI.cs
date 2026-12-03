using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Layar Credits sesuai Figma "Credits".
public class CreditsUI : MonoBehaviour
{
    static CreditsUI instance;

    CreditsPanel panel;
    Canvas canvas;
    TextMeshProUGUI isiTim, isiAset, isiTerima;
    Button tombolKembali;
    bool tampil;

    // ---------- API statis ----------
    public static void Tampil(CreditsPanel p, string tim, string aset, string terima)
    {
        if (instance == null)
        {
            var go = new GameObject("CreditsUI");
            instance = go.AddComponent<CreditsUI>();
            instance.Bangun();
        }
        instance.panel = p;
        instance.tampil = true;
        instance.canvas.enabled = true;
        instance.isiTim.text = tim;
        instance.isiAset.text = aset;
        instance.isiTerima.text = terima;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(instance.tombolKembali.gameObject);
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
        canvas = UiKit.BuatCanvas(gameObject, 10, out b);
        UiKit.Latar(canvas.transform, "Menu/LatarCredits");

        UiKit.Teks(b, "FORSAKEN HOUR", 100, 56, 500, 24, 20, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Teks(b, "CREDITS", 96, 88, 700, 77, 64, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Persegi(b, 100, 170, 140, 4, UiKit.Hex("#B3263A"));

        isiTim = Kolom(b, "TIM", 96, 38f);
        isiAset = Kolom(b, "ASET DAN TEKNOLOGI", 690, 44f);
        isiTerima = Kolom(b, "TERIMA KASIH", 1284, 38f);

        // Tombol Kembali
        Color isiN = UiKit.Hex("#FFFFFF", 0.0392f);
        Color garisN = UiKit.Hex("#FFFFFF", 0.1333f);
        var isi = UiKit.Kotak(b, "Tombol Kembali", 96, 944, 240, 64, isiN, garisN, 1f);
        isi.raycastTarget = true;
        tombolKembali = isi.gameObject.AddComponent<Button>();
        tombolKembali.targetGraphic = isi;
        tombolKembali.transition = Selectable.Transition.None;
        tombolKembali.onClick.AddListener(() => panel.Kembali());

        var label = UiKit.Teks(isi.transform, "‹  Kembali", 0, 0, 240, 64, 26,
            UiKit.Hex("#CFD8DA"), Tebal.Biasa, TextAlignmentOptions.Center);
        TombolFokus.Pasang(isi, isiN, UiKit.Hex("#8F1F31", 0.949f), garisN, UiKit.Hex("#E0707F"),
            1f, 1f, label, UiKit.Hex("#CFD8DA"), Color.white);

        UiKit.Teks(b, "Esc: kembali", 560, 962, 800, 22, 18, UiKit.Hex("#6F7F82"),
            Tebal.Biasa, TextAlignmentOptions.Top, 1f);
    }

    // Satu kolom: kotak, judul merah muda, isi teks.
    // tinggiBaris = jarak antar baris dalam piksel (Figma: 38 atau 44).
    TextMeshProUGUI Kolom(Transform b, string judul, float x, float tinggiBaris)
    {
        var k = UiKit.Kotak(b, "Kolom " + judul, x, 230, 540, 640,
            UiKit.Hex("#FFFFFF", 0.0314f), UiKit.Hex("#FFFFFF", 0.1216f), 1f).transform;

        UiKit.Teks(k, judul, 36, 36, 468, 19, 16, UiKit.Hex("#E0707F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 6f);

        var t = UiKit.Teks(k, "", 36, 80, 468, 520, 24, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);
        // Tinggi baris bawaan font sekitar 29 px pada ukuran 24.
        t.lineSpacing = (tinggiBaris - 29f) / 24f * 100f;
        return t;
    }

    // ---------- Fokus ----------
    void Update()
    {
        if (!tampil || EventSystem.current == null) return;
        if (EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(tombolKembali.gameObject);
    }
}