using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;

public class PauseUI : MonoBehaviour
{
    static PauseUI instance;

    Canvas canvas;
    PauseMenu pm;
    Button tombolResume, tombolSettings, tombolMenu;
    TextMeshProUGUI teksInfo, teksPesan;
    float timerPesan;
    bool tampil;

    public static void Tampil(PauseMenu menu)
    {
        if (instance == null)
        {
            var go = new GameObject("PauseUI");
            instance = go.AddComponent<PauseUI>();
            instance.Bangun();
        }
        instance.pm = menu;
        instance.IsiInfo();
        instance.teksPesan.text = "";
        instance.tampil = true;
        instance.canvas.enabled = true;
        instance.Pilih(instance.tombolResume);
    }

    public static void Sembunyi()
    {
        if (instance == null) return;
        instance.tampil = false;
        instance.canvas.enabled = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void Bangun()
    {
        RectTransform bingkai;
        canvas = UiKit.BuatCanvas(gameObject, 90, out bingkai);
        var redam = UiKit.Penuh(canvas.transform, UiKit.Hex("#000000", 0.651f));
        redam.raycastTarget = true;

        var p = UiKit.Kotak(bingkai, "Panel Pause", 660, 190, 600, 640,
            UiKit.Hex("#0B0F12", 0.949f), UiKit.Hex("#FFFFFF", 0.1216f), 1f).transform;

        UiKit.Teks(p, "PERMAINAN DIJEDA", 40, 40, 400, 19, 16, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 5f);
        UiKit.Teks(p, "JEDA", 40, 68, 400, 77, 64, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 6f);
        UiKit.Persegi(p, 44, 154, 120, 4, UiKit.Hex("#B3263A"));
        teksInfo = UiKit.Teks(p, "", 40, 180, 520, 22, 18, UiKit.Hex("#8FA39F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 2f);

        tombolResume = Item(p, "Resume", 244, Lanjut);
        tombolSettings = Item(p, "Settings", 328, Settings);
        tombolMenu = Item(p, "Kembali ke Main Menu", 412, KeMenu);

        teksPesan = UiKit.Teks(p, "", 40, 500, 520, 24, 18, UiKit.Hex("#E0707F"));
        UiKit.Teks(p, "Esc: lanjutkan      Enter: pilih", 40, 560, 520, 22, 18,
            UiKit.Hex("#6F7F82"), Tebal.Biasa, TextAlignmentOptions.TopLeft, 1f);
    }

    Button Item(Transform induk, string label, float y, UnityAction klik)
    {
        var isi = UiKit.Kotak(induk, "Tombol " + label, 40, y, 520, 68,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        isi.raycastTarget = true;

        var b = isi.gameObject.AddComponent<Button>();
        b.targetGraphic = isi;
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(klik);

        var t = UiKit.Teks(isi.transform, label, 28, 17, 430, 34, 28,
            UiKit.Hex("#CFD8DA"), Tebal.Semi);
        var panah = UiKit.Teks(isi.transform, "›", 470, 14, 30, 41, 34, Color.white).gameObject;

        TombolFokus.Pasang(isi,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#8F1F31", 0.949f),
            UiKit.Hex("#FFFFFF", 0.1333f), UiKit.Hex("#E0707F"), 1f, 1f,
            t, UiKit.Hex("#CFD8DA"), Color.white, panah);
        return b;
    }

    void IsiInfo()
    {
        int d = Mathf.FloorToInt(Time.timeSinceLevelLoad);
        string lokasi = SceneManager.GetActiveScene().name.Replace('_', ' ').ToUpper();
        teksInfo.text = lokasi + "  ·  BERTAHAN " + string.Format("{0:00}:{1:00}", d / 60, d % 60);
    }

    void Pilih(Button b)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }

    // ---------- Aksi ----------
    void Lanjut()
    {
        if (pm != null) pm.Resume();
    }

    void Settings()
    {
        if (pm != null) pm.BukaPengaturan();
    }

    void KeMenu()
    {
        KonfirmasiUI.Buka("Kembali ke Main Menu?",
            "Progres run yang sedang berjalan tidak akan disimpan. Currency yang sudah ada di akunmu tetap aman.",
            "Keluar", () => { if (pm != null) pm.KeMenuUtama(); });
    }

    void Update()
    {
        if (!tampil) return;

        if (timerPesan > 0f)
        {
            timerPesan -= Time.unscaledDeltaTime;
            if (timerPesan <= 0f) teksPesan.text = "";
        }

        if (KonfirmasiUI.Tampil || PengaturanDiGame.Terbuka || EventSystem.current == null) return;
        var sel = EventSystem.current.currentSelectedGameObject;
        if (sel != tombolResume.gameObject && sel != tombolSettings.gameObject && sel != tombolMenu.gameObject)
            Pilih(tombolResume);
    }
}