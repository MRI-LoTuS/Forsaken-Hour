#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Menu: Tools/Buat UI Kamera DKV
// Membuat HUD camcorder (gaya Outlast, tanpa grain) di bawah Canvas yang dipilih (atau Canvas pertama).
public static class BuatUIKameraDKV
{
    static readonly Color Krem = new Color(0.96f, 0.93f, 0.80f, 0.95f);
    static readonly Color Gelap = new Color(0.05f, 0.08f, 0.06f, 0.92f);
    static readonly Color Merah = new Color(0.90f, 0.10f, 0.12f, 1f);
    static readonly Color TintTeal = new Color(0.10f, 0.80f, 0.70f, 0.16f);

    [MenuItem("Tools/Buat UI Kamera DKV")]
    static void Buat()
    {
        Canvas canvas = Selection.activeGameObject != null
            ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { EditorUtility.DisplayDialog("UI Kamera DKV", "Tidak ada Canvas di scene.", "OK"); return; }

        var root = Anak(canvas.transform, "KameraDKV", Stretch);
        var ui = root.gameObject.AddComponent<KameraDKVUI>();

        var isi = Anak(root, "Isi", Stretch);
        var grup = isi.gameObject.AddComponent<CanvasGroup>();
        grup.blocksRaycasts = false; grup.interactable = false;

        // Lapisan layar: tint teal + vignette
        Kotak(isi, "OverlayNV", Stretch, TintTeal);
        var vinyet = Raw(isi, "Vinyet", Stretch, Color.white);

        // ===== Kiri atas: REC + timecode =====
        var rec = Anak(isi, "Rec", Pojok(new Vector2(0, 1), Vector2.zero, new Vector2(1, 1)));
        var titik = Bulat(rec, "TitikRec", Pojok(new Vector2(0, 1), new Vector2(108, -90), new Vector2(26, 26)), Merah);
        var cgTitik = titik.gameObject.AddComponent<CanvasGroup>();
        Teks(rec, "TeksRec", "REC", 40, Merah, TextAlignmentOptions.MidlineLeft,
            Pojok(new Vector2(0, 1), new Vector2(200, -90), new Vector2(110, 48)), true);
        var timecode = Teks(rec, "Timecode", "00:00:00:00", 24, Merah, TextAlignmentOptions.MidlineLeft,
            Pojok(new Vector2(0, 1), new Vector2(375, -90), new Vector2(230, 36)), true);

        // ===== Tengah atas: bar zoom W ... T =====
        var zoom = Anak(isi, "Zoom", Pojok(new Vector2(0.5f, 1), Vector2.zero, new Vector2(1, 1)));
        Teks(zoom, "W", "W", 30, Krem, TextAlignmentOptions.Midline,
            Pojok(new Vector2(0.5f, 1), new Vector2(-120, -85), new Vector2(40, 40)));
        var luarZoom = Kotak(zoom, "BarZoom", Pojok(new Vector2(0.5f, 1), new Vector2(0, -85), new Vector2(170, 18)), Krem);
        var dalamZoom = Kotak(luarZoom, "Dalam", Stretch, Gelap);
        dalamZoom.offsetMin = new Vector2(2, 2); dalamZoom.offsetMax = new Vector2(-2, -2);
        Kotak(dalamZoom, "Penanda", new Tata
        {
            amin = new Vector2(0, 0),
            amax = new Vector2(0, 1),
            pivot = new Vector2(0, .5f),
            pos = new Vector2(2, 0),
            ukuran = new Vector2(10, -4)
        }, Krem);
        Teks(zoom, "T", "T", 30, Krem, TextAlignmentOptions.Midline,
            Pojok(new Vector2(0.5f, 1), new Vector2(120, -85), new Vector2(40, 40)));

        // ===== Kanan atas: baterai =====
        var bat = Anak(isi, "Baterai", Pojok(new Vector2(1, 1), Vector2.zero, new Vector2(1, 1)));
        var tCad = Teks(bat, "TeksCadangan", "0 / 10", 24, Krem, TextAlignmentOptions.MidlineRight,
            Pojok(new Vector2(1, 1), new Vector2(-215, -85), new Vector2(120, 32)));
        var luar = Kotak(bat, "IkonBaterai", Pojok(new Vector2(1, 1), new Vector2(-95, -85), new Vector2(112, 36)), Krem);
        var dalam = Kotak(luar, "Dalam", Stretch, Gelap);
        dalam.offsetMin = new Vector2(3, 3); dalam.offsetMax = new Vector2(-3, -3);
        var isiBar = Kotak(dalam, "Isi", Stretch, Krem);
        isiBar.offsetMin = new Vector2(3, 3); isiBar.offsetMax = new Vector2(-3, -3);
        Kotak(bat, "Kepala", Pojok(new Vector2(1, 1), new Vector2(-35, -85), new Vector2(6, 16)), Krem);

        // Kotak ikon NV dan MIC
        var nv = Kotak(bat, "IkonNV", Pojok(new Vector2(1, 1), new Vector2(-108, -125), new Vector2(46, 26)), Krem);
        Teks(nv, "Teks", "NV", 16, new Color(0.05f, 0.08f, 0.06f), TextAlignmentOptions.Midline, Stretch, true);
        var mic = Kotak(bat, "IkonMIC", Pojok(new Vector2(1, 1), new Vector2(-56, -125), new Vector2(46, 26)), Krem);
        Teks(mic, "Teks", "MIC", 16, new Color(0.05f, 0.08f, 0.06f), TextAlignmentOptions.Midline, Stretch, true);

        // ===== Tengah: bingkai fokus =====
        var fokus = Anak(isi, "Fokus", Tengah(240, 190));
        Siku(fokus, "KiriAtas", -1, 1);
        Siku(fokus, "KananAtas", 1, 1);
        Siku(fokus, "KiriBawah", -1, -1);
        Siku(fokus, "KananBawah", 1, -1);

        // ===== Kiri bawah: HD, AUTO, F2.4 =====
        var info = Anak(isi, "Info", Pojok(new Vector2(0, 0), Vector2.zero, new Vector2(1, 1)));
        var hd = Kotak(info, "HD", Pojok(new Vector2(0, 0), new Vector2(145, 170), new Vector2(76, 36)), Krem);
        Teks(hd, "Teks", "HD", 26, new Color(0.05f, 0.08f, 0.06f), TextAlignmentOptions.Midline, Stretch, true);
        var auto = Kotak(info, "AUTO", Pojok(new Vector2(0, 0), new Vector2(155, 124), new Vector2(96, 36)), Krem);
        Teks(auto, "Teks", "AUTO", 26, new Color(0.05f, 0.08f, 0.06f), TextAlignmentOptions.Midline, Stretch, true);
        Teks(info, "Apertur", "F2.4", 28, Krem, TextAlignmentOptions.MidlineLeft,
            Pojok(new Vector2(0, 0), new Vector2(150, 80), new Vector2(120, 36)), true);

        // Petunjuk kecil di bawah tengah
        Teks(isi, "Petunjuk", "[Klik Kanan] matikan   [R] ganti baterai", 16,
            new Color(0.96f, 0.93f, 0.80f, 0.45f), TextAlignmentOptions.Midline,
            Pojok(new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(700, 26)));

        // Sambungkan referensi
        ui.isi = isi.gameObject; ui.grupIsi = grup;
        ui.isiBaterai = isiBar; ui.teksTimecode = timecode;
        ui.teksCadangan = tCad; ui.titikRec = cgTitik;
        ui.vinyet = vinyet;
        isi.gameObject.SetActive(false);

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Buat UI Kamera DKV");
        Selection.activeGameObject = root.gameObject;
        Debug.Log("UI Kamera DKV (gaya Outlast, tanpa grain) dibuat. AbilityDKV menemukannya otomatis saat game mulai.");
    }

    // ---------- pembantu ----------
    struct Tata { public Vector2 amin, amax, pivot, pos, ukuran; public bool stretch; }

    static Tata Stretch => new Tata { amin = Vector2.zero, amax = Vector2.one, pivot = new Vector2(.5f, .5f), stretch = true };
    static Tata Tengah(float w, float h, float x = 0, float y = 0) =>
        new Tata { amin = new Vector2(.5f, .5f), amax = new Vector2(.5f, .5f), pivot = new Vector2(.5f, .5f), pos = new Vector2(x, y), ukuran = new Vector2(w, h) };
    static Tata Pojok(Vector2 a, Vector2 pos, Vector2 ukuran) =>
        new Tata { amin = a, amax = a, pivot = new Vector2(.5f, .5f), pos = pos, ukuran = ukuran };

    static RectTransform Anak(Transform induk, string nama, Tata t)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = t.amin; r.anchorMax = t.amax; r.pivot = t.pivot;
        if (t.stretch) { r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }
        else { r.anchoredPosition = t.pos; r.sizeDelta = t.ukuran; }
        return r;
    }

    static RectTransform Kotak(Transform induk, string nama, Tata t, Color warna)
    {
        var r = Anak(induk, nama, t);
        var img = r.gameObject.AddComponent<Image>();
        img.color = warna; img.raycastTarget = false;
        return r;
    }

    static RawImage Raw(Transform induk, string nama, Tata t, Color warna)
    {
        var r = Anak(induk, nama, t);
        var raw = r.gameObject.AddComponent<RawImage>();
        raw.color = warna; raw.raycastTarget = false;
        return raw;
    }

    static RectTransform Bulat(Transform induk, string nama, Tata t, Color warna)
    {
        var r = Kotak(induk, nama, t, warna);
        r.GetComponent<Image>().sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        return r;
    }

    // Siku bingkai fokus: dua garis tipis membentuk huruf L di sudut
    static void Siku(Transform induk, string nama, int sx, int sy)
    {
        const float hw = 120f, hh = 95f, panjang = 38f, tebal = 2f;
        var b = Anak(induk, nama, Tengah(1, 1));
        Kotak(b, "H", Tengah(panjang, tebal, sx * (hw - panjang / 2f), sy * hh), Krem);
        Kotak(b, "V", Tengah(tebal, panjang, sx * hw, sy * (hh - panjang / 2f)), Krem);
    }

    static TMP_Text Teks(Transform induk, string nama, string isi, float ukuran, Color warna,
        TextAlignmentOptions rata, Tata t, bool tebal = false)
    {
        var r = Anak(induk, nama, t);
        var tmp = r.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = isi; tmp.fontSize = ukuran; tmp.color = warna; tmp.alignment = rata;
        tmp.raycastTarget = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        if (tebal) tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }
}
#endif