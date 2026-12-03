using TMPro;
using UnityEngine;

// Subtitle di bawah layar. Hanya tampil bila setting Subtitles ON.
// Pemakaian: Subtitle.Tampil("[Langkah kaki]");
public class Subtitle : MonoBehaviour
{
    static Subtitle instance;
    TextMeshProUGUI teks;
    GameObject kotak;
    float sisa;

    public static void Tampil(string isi, float durasi = 2.5f)
    {
        var p = ProfileService.Current;
        if (p == null || !p.subtitle) return;

        if (instance == null)
        {
            var go = new GameObject("Subtitle");
            instance = go.AddComponent<Subtitle>();
            instance.Bangun();
        }
        instance.teks.text = isi;
        instance.sisa = durasi;
        instance.kotak.SetActive(true);
    }

    void Bangun()
    {
        RectTransform b;
        UiKit.BuatCanvas(gameObject, 40, out b);
        var k = UiKit.Kotak(b, "Kotak Subtitle", 560, 900, 800, 64,
            UiKit.Hex("#000000", 0.7f), Color.clear, 0f, 8f);
        kotak = k.gameObject;
        teks = UiKit.Teks(k.transform, "", 0, 14, 800, 36, 28, UiKit.Hex("#EBE6D2"),
            Tebal.Semi, TextAlignmentOptions.Top);
        kotak.SetActive(false);
    }

    void Update()
    {
        if (sisa <= 0f) return;
        sisa -= Time.unscaledDeltaTime;
        if (sisa <= 0f) kotak.SetActive(false);
    }
}