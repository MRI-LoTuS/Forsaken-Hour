using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum VarianAkhir { Menang, Tertangkap, SanityHabis, Kontaminasi }

// Panel "Run Selesai" dan "Game Over" (3 varian) dari Figma.
public class HasilRunUI : MonoBehaviour
{
    static HasilRunUI instance;
    UnityAction aksiUtama, aksiMenu;
    bool dipakai;

    public static void Munculkan(VarianAkhir v, HasilRun h, string deskripsi,
                                 UnityAction utama, UnityAction menu)
    {
        InventoryUI.Sembunyi();
        if (instance != null) Destroy(instance.gameObject);

        var go = new GameObject("HasilRunUI");
        instance = go.AddComponent<HasilRunUI>();
        instance.aksiUtama = utama;
        instance.aksiMenu = menu;
        instance.Bangun(v, h, deskripsi);
    }

    void Bangun(VarianAkhir v, HasilRun h, string deskripsi)
    {
        bool menang = v == VarianAkhir.Menang;

        // Tema per varian
        string tag = "RUN BERAKHIR", judul = "GAME OVER", penyebab;
        Color tint, warnaPenyebab, warnaGaris;
        switch (v)
        {
            case VarianAkhir.Menang:
                judul = "RUN SELESAI"; penyebab = "KAMU SELAMAT";
                tint = UiKit.Hex("#E9DD9A", 0.2f);
                warnaPenyebab = UiKit.Hex("#E9DD9A"); warnaGaris = UiKit.Hex("#E9DD9A");
                break;
            case VarianAkhir.SanityHabis:
                penyebab = "SANITY HABIS";
                tint = UiKit.Hex("#3A1F4F", 0.6f);
                warnaPenyebab = UiKit.Hex("#A88BC9"); warnaGaris = UiKit.Hex("#6B3F8F");
                break;
            case VarianAkhir.Kontaminasi:
                penyebab = "KONTAMINASI PENUH";
                tint = UiKit.Hex("#7F8F2A", 0.4f);
                warnaPenyebab = UiKit.Hex("#B5C54A"); warnaGaris = UiKit.Hex("#7F8F2A");
                break;
            default:
                penyebab = "TERTANGKAP STALKER";
                tint = UiKit.Hex("#8F1F31", 0.3f);
                warnaPenyebab = UiKit.Hex("#E0707F"); warnaGaris = UiKit.Hex("#B3263A");
                break;
        }

        string lokasi = SceneManager.GetActiveScene().name.Replace('_', ' ');
        if (menang) tag = "FAJAR  ·  " + lokasi.ToUpper();

        // Waktu bertahan
        int detik = Mathf.FloorToInt(Time.timeSinceLevelLoad);
        string waktu = string.Format("{0:00}:{1:00}", detik / 60, detik % 60);

        // ---------- Canvas ----------
        RectTransform b;
        var canvas = UiKit.BuatCanvas(gameObject, 100, out b);
        UiKit.Penuh(canvas.transform, Color.white,
            UiKit.Gradien(UiKit.Hex("#120A0D"), UiKit.Hex("#050304")));

        UiKit.Radial(b, 260, 200, 1400, 900, tint);

        UiKit.Teks(b, tag, 360, 160, 1200, 24, 20, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.Top, 8f);
        UiKit.Teks(b, judul, 360, 200, 1200, menang ? 136 : 155, menang ? 112 : 128,
            UiKit.Hex("#EBE6D2"), Tebal.Tebal, TextAlignmentOptions.Top, 10f);
        UiKit.Teks(b, penyebab, 360, 370, 1200, 41, 34, warnaPenyebab,
            Tebal.Semi, TextAlignmentOptions.Top, 6f);
        UiKit.Persegi(b, 880, 440, 160, 4, warnaGaris);
        UiKit.Teks(b, deskripsi, 560, 470, 800, 29, 24, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.Top);

        // Tiga kotak statistik
        Stat(b, 360, menang ? "LEVEL TERCAPAI" : "LEVEL TERJAUH",
             menang ? lokasi + "  ·  Selesai" : lokasi, "#EBE6D2");
        Stat(b, 770, "CURRENCY DIDAPAT", "+" + h.total, "#E9DD9A");
        Stat(b, 1180, "BERTAHAN", waktu, "#EBE6D2");

        // Baris EXP (tambahan, tidak ada di Figma)
        string exp = "EXP +" + h.exp;
        if (h.NaikLevel) exp += "   ·   NAIK LEVEL " + h.levelLama + " → " + h.levelBaru;
        UiKit.Teks(b, exp, 360, 710, 1200, 28, 22,
            h.NaikLevel ? UiKit.Hex("#E9DD9A") : UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.Top, 2f);

        // Tombol
        float yTombol = menang ? 860f : 780f;
        UiKit.Tombol(b, menang ? "Lanjut" : "Coba Lagi", 660, yTombol, 290, 72,
            UiKit.Hex("#8F1F31", 0.949f), UiKit.Hex("#E0707F"), Color.white,
            28, Tebal.Semi, () => Jalankan(aksiUtama));
        UiKit.Tombol(b, "Menu Utama", 970, yTombol, 290, 72,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), UiKit.Hex("#CFD8DA"),
            28, Tebal.Biasa, () => Jalankan(aksiMenu));

        UiKit.Teks(b, menang ? "Enter: lanjut      Esc: menu utama"
                             : "Enter: coba lagi      Esc: menu utama",
            560, 960, 800, 22, 18, UiKit.Hex("#6F7F82"),
            Tebal.Biasa, TextAlignmentOptions.Top, 1f);
    }

    void Stat(Transform induk, float x, string label, string nilai, string warnaNilai)
    {
        var k = UiKit.Kotak(induk, "Stat " + label, x, 570, 380, 128,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f).transform;
        UiKit.Teks(k, label, 28, 26, 330, 18, 15, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 4f);
        UiKit.Teks(k, nilai, 28, 58, 340, 41, 34, UiKit.Hex(warnaNilai), Tebal.Semi);
    }

    void Jalankan(UnityAction aksi)
    {
        if (dipakai) return;
        dipakai = true;
        if (aksi != null) aksi();
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
            Jalankan(aksiUtama);
        else if (k.escapeKey.wasPressedThisFrame)
            Jalankan(aksiMenu);
    }
}