using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class KonfirmasiUI : MonoBehaviour
{
    static KonfirmasiUI instance;
    public static bool Tampil { get { return instance != null && instance.aktif; } }

    Canvas canvas;
    TextMeshProUGUI teksJudul, teksIsi, teksYa, teksTidak;
    Button tombolYa, tombolTidak;
    RectTransform rtYa;
    Action aksiYa, aksiTidak;
    bool aktif;

    // labelTidak = null: hanya satu tombol (dialog info)
    public static void Buka(string judul, string isi, string labelYa, Action ya,
                            string labelTidak = "Batal", Action tidak = null)
    {
        if (instance == null)
        {
            var go = new GameObject("KonfirmasiUI");
            instance = go.AddComponent<KonfirmasiUI>();
            instance.Bangun();
        }
        instance.Isi(judul, isi, labelYa, ya, labelTidak, tidak);
    }

    // Dipanggil oleh Esc. Sama dengan menekan Batal.
    public static void Tutup()
    {
        if (instance != null && instance.aktif) instance.Batal();
    }

    void Bangun()
    {
        RectTransform bingkai;
        canvas = UiKit.BuatCanvas(gameObject, 95, out bingkai);

        // Redam Modal. Menahan klik ke belakang.
        var redam = UiKit.Penuh(canvas.transform, UiKit.Hex("#000000", 0.702f));
        redam.raycastTarget = true;

        var modal = UiKit.Kotak(bingkai, "Modal", 660, 370, 600, 340,
            UiKit.Hex("#0E1317"), UiKit.Hex("#B3263A"), 1f).transform;

        teksJudul = UiKit.Teks(modal, "", 40, 40, 520, 44, 36, UiKit.Hex("#EBE6D2"), Tebal.Tebal);
        teksIsi = UiKit.Teks(modal, "", 40, 104, 520, 96, 22, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);

        // Batal
        var isiTidak = UiKit.Kotak(modal, "Tombol Batal", 40, 240, 250, 64,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), 1f);
        isiTidak.raycastTarget = true;
        tombolTidak = isiTidak.gameObject.AddComponent<Button>();
        tombolTidak.targetGraphic = isiTidak;
        tombolTidak.transition = Selectable.Transition.None;
        tombolTidak.onClick.AddListener(Batal);
        teksTidak = UiKit.Teks(isiTidak.transform, "Batal", 0, 0, 250, 64, 26,
            UiKit.Hex("#EBE6D2"), Tebal.Semi, TextAlignmentOptions.Center);
        TombolFokus.Pasang(isiTidak,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.0588f),
            UiKit.Hex("#FFFFFF", 0.1333f), UiKit.Hex("#E9DD9A"), 1f, 2f);

        // Konfirmasi
        var isiYa = UiKit.Kotak(modal, "Tombol Konfirmasi", 310, 240, 250, 64,
            UiKit.Hex("#8F1F31", 0.949f), UiKit.Hex("#E0707F"), 1f);
        isiYa.raycastTarget = true;
        rtYa = (RectTransform)isiYa.transform;
        tombolYa = isiYa.gameObject.AddComponent<Button>();
        tombolYa.targetGraphic = isiYa;
        tombolYa.transition = Selectable.Transition.None;
        tombolYa.onClick.AddListener(Ya);
        teksYa = UiKit.Teks(isiYa.transform, "Ya", 0, 0, 250, 64, 26,
            Color.white, Tebal.Semi, TextAlignmentOptions.Center);
        TombolFokus.Pasang(isiYa,
            UiKit.Hex("#8F1F31", 0.949f), UiKit.Hex("#8F1F31", 0.949f),
            UiKit.Hex("#E0707F"), UiKit.Hex("#E9DD9A"), 1f, 2f);
    }

    void Isi(string judul, string isi, string labelYa, Action ya, string labelTidak, Action tidak)
    {
        teksJudul.text = judul;
        teksIsi.text = isi;
        teksYa.text = labelYa;
        aksiYa = ya;
        aksiTidak = tidak;

        bool dua = labelTidak != null;
        tombolTidak.gameObject.SetActive(dua);
        if (dua) teksTidak.text = labelTidak;
        rtYa.anchoredPosition = new Vector2(dua ? 310f : 175f, -240f);

        aktif = true;
        canvas.enabled = true;
        Pilih(dua ? tombolTidak : tombolYa);
    }

    void Pilih(Button b)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }

    void Ya()
    {
        var a = aksiYa;
        Sembunyi();
        if (a != null) a();
    }

    void Batal()
    {
        var a = aksiTidak;
        Sembunyi();
        if (a != null) a();
    }

    void Sembunyi()
    {
        aktif = false;
        aksiYa = null;
        aksiTidak = null;
        canvas.enabled = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void Update()
    {
        if (!aktif || EventSystem.current == null) return;
        var sel = EventSystem.current.currentSelectedGameObject;
        if (sel == null || (sel != tombolYa.gameObject && sel != tombolTidak.gameObject))
            Pilih(tombolTidak.gameObject.activeSelf ? tombolTidak : tombolYa);
    }
}