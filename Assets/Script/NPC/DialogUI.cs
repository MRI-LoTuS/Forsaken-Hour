using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class PilihanDialog
{
    public string label;
    public System.Action aksi;
    public PilihanDialog(string label, System.Action aksi) { this.label = label; this.aksi = aksi; }
}

public class DialogUI : MonoBehaviour
{
    public static bool Terbuka { get; private set; }
    static DialogUI inst;
    static readonly List<MonoBehaviour> dinonaktifkan = new List<MonoBehaviour>();

    Canvas canvas;
    TextMeshProUGUI teksNama, teksIsi;
    RectTransform wadah;
    readonly List<GameObject> tombol = new List<GameObject>();
    List<PilihanDialog> pilihan = new List<PilihanDialog>();
    float huruf;
    int total, frameIsi;
    bool pilihanTampil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Terbuka = false; inst = null; dinonaktifkan.Clear(); }

    // ---------- API ----------
    public static void Tampil(string nama, string teks, List<PilihanDialog> p)
    {
        if (inst == null)
        {
            var go = new GameObject("DialogUI");
            inst = go.AddComponent<DialogUI>();
            inst.Bangun();
        }
        if (!Terbuka) Buka();
        inst.Isi(nama, teks, p);
    }

    public static void Tutup()
    {
        if (!Terbuka) return;
        Terbuka = false;
        if (inst != null) inst.canvas.enabled = false;
        foreach (var s in dinonaktifkan) if (s != null) s.enabled = true;
        dinonaktifkan.Clear();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    static void Buka()
    {
        Terbuka = true;
        inst.canvas.enabled = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        dinonaktifkan.Clear();
        // pakai daftar skrip pemain yang sama dengan Inventory
        var inv = FindFirstObjectByType<Inventory>();
        if (inv != null && inv.scriptDimatikan != null)
            foreach (var s in inv.scriptDimatikan)
                if (s != null && s.enabled) { s.enabled = false; dinonaktifkan.Add(s); }
    }

    void OnDestroy() { if (inst == this) { Terbuka = false; inst = null; } }

    // ---------- Isi ----------
    void Isi(string nama, string teks, List<PilihanDialog> p)
    {
        foreach (var t in tombol) { if (t == null) continue; t.SetActive(false); Destroy(t); }
        tombol.Clear();
        pilihan = p ?? new List<PilihanDialog>();
        teksNama.text = nama;
        teksIsi.text = teks;
        total = teks.Length;
        huruf = 0;
        teksIsi.maxVisibleCharacters = 0;
        pilihanTampil = false;
        frameIsi = Time.frameCount;
    }

    void TampilPilihan()
    {
        pilihanTampil = true;
        teksIsi.maxVisibleCharacters = total;
        for (int i = 0; i < pilihan.Count; i++) Tombol(i, pilihan[i].label);
    }

    void Pilih(int i)
    {
        if (i < 0 || i >= pilihan.Count) return;
        var a = pilihan[i].aksi;
        if (a != null) a(); else Tutup();
    }

    void Update()
    {
        if (!Terbuka) return;
        if (PauseMenu.isPaused || ForsakenClock.selesai || TangkapManager.selesai) { Tutup(); return; }

        if (!pilihanTampil)
        {
            huruf += 45f * Time.unscaledDeltaTime;
            int n = Mathf.Min(total, (int)huruf);
            teksIsi.maxVisibleCharacters = n;

            bool lewati = false;
            if (Time.frameCount != frameIsi)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) lewati = true;
                var k = Keyboard.current;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) lewati = true;
            }
            if (n >= total || lewati) TampilPilihan();
        }
        else if (Keyboard.current != null && Time.frameCount != frameIsi)
        {
            for (int i = 0; i < pilihan.Count && i < 9; i++)
                if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) { Pilih(i); break; }
        }
    }

    // ---------- Bangun UI ----------
    void Bangun()
    {
        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        var cs = root.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        panel.transform.SetParent(root.transform, false);
        panel.GetComponent<Image>().color = new Color(0.04f, 0.04f, 0.06f, 0.97f);   
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, 40);
        rt.sizeDelta = new Vector2(1300, 0);
        var vl = panel.GetComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(28, 28, 20, 20);
        vl.spacing = 12;
        vl.childControlWidth = vl.childControlHeight = true;
        vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
        panel.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        teksNama = Teks(panel.transform, 30, Color.white);                           
        teksNama.fontStyle = FontStyles.Bold;
        teksIsi = Teks(panel.transform, 28, Color.white);

        var w = new GameObject("Pilihan", typeof(RectTransform), typeof(VerticalLayoutGroup));
        w.transform.SetParent(panel.transform, false);
        wadah = w.GetComponent<RectTransform>();
        var wl = w.GetComponent<VerticalLayoutGroup>();
        wl.spacing = 8;
        wl.childControlWidth = wl.childControlHeight = true;
        wl.childForceExpandWidth = true; wl.childForceExpandHeight = false;

        canvas.enabled = false;
    }

    TextMeshProUGUI Teks(Transform induk, float ukuran, Color warna)
    {
        var go = new GameObject("Teks", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(induk, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.fontSize = ukuran; t.color = warna; t.raycastTarget = false;
        return t;
    }

    void Tombol(int i, string label)
    {
        var go = new GameObject("Pilihan", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(wadah, false);
        var img = go.GetComponent<Image>();
        img.color = new Color(0.13f, 0.13f, 0.17f, 1f);
        go.GetComponent<LayoutElement>().preferredHeight = 46;
        var b = go.GetComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.highlightedColor = new Color(0.45f, 0.38f, 0.15f, 1f);
        cb.pressedColor = new Color(0.6f, 0.5f, 0.2f, 1f);
        b.colors = cb;
        int idx = i;
        b.onClick.AddListener(() => Pilih(idx));

        var t = Teks(go.transform, 24, Color.white);
        t.text = (i + 1) + ".  " + label;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        var r = t.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(20, 0); r.offsetMax = new Vector2(-20, 0);
        tombol.Add(go);
    }
}