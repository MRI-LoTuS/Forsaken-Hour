using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// UI Inventory sesuai Figma "Inventory - Terisi".
// Dibuat otomatis oleh Inventory saat dibuka. Tidak perlu Inspector.
public class InventoryUI : MonoBehaviour
{
    const int JumlahSlot = 12;
    static InventoryUI instance;

    class Slot
    {
        public Image isi;
        public Image ikon;
        public TextMeshProUGUI jumlah;
    }

    Inventory inv;
    Canvas canvas;
    readonly Slot[] slot = new Slot[JumlahSlot];
    readonly List<string> jenis = new List<string>();
    readonly Dictionary<string, int> hitung = new Dictionary<string, int>();

    GameObject detail;
    Image ikonBesar;
    TextMeshProUGUI teksKapasitas, teksNama, teksJumlah, teksDeskripsi;
    int pilih;
    bool tampil;

    // ---------- API statis ----------
    public static void Tampil(Inventory inventory)
    {
        if (instance == null)
        {
            var go = new GameObject("InventoryUI");
            instance = go.AddComponent<InventoryUI>();
            instance.Bangun();
        }
        instance.inv = inventory;
        instance.pilih = 0;
        instance.tampil = true;
        instance.canvas.enabled = true;
        instance.Segar();
    }

    public static void Sembunyi()
    {
        if (instance == null) return;
        instance.tampil = false;
        instance.canvas.enabled = false;
    }

    public static void Segarkan()
    {
        if (instance != null && instance.tampil) instance.Segar();
    }

    // ---------- Bangun UI ----------
    void Bangun()
    {
        RectTransform bingkai;
        canvas = UiKit.BuatCanvas(gameObject, 60, out bingkai);

        // Redam layar
        UiKit.Penuh(canvas.transform, UiKit.Hex("#000000", 0.651f));

        var panel = UiKit.Kotak(bingkai, "Panel Inventory", 260, 120, 1400, 840,
            UiKit.Hex("#0B0F12", 0.949f), UiKit.Hex("#FFFFFF", 0.1216f), 1f).transform;

        UiKit.Teks(panel, "INVENTORY", 48, 36, 600, 53, 44, UiKit.Hex("#EBE6D2"),
            Tebal.Tebal, TextAlignmentOptions.TopLeft, 5f);
        teksKapasitas = UiKit.Teks(panel, "", 1000, 48, 352, 36, 30, UiKit.Hex("#E9DD9A"),
            Tebal.Semi, TextAlignmentOptions.TopRight);
        UiKit.Persegi(panel, 48, 104, 1304, 1, UiKit.Hex("#FFFFFF", 0.1333f));

        for (int i = 0; i < JumlahSlot; i++) BangunSlot(panel, i);
        BangunDetail(panel);

        UiKit.Teks(panel, "Panah: pilih      F: pakai      G: buang      E: tutup",
            48, 760, 1304, 22, 18, UiKit.Hex("#6F7F82"), Tebal.Biasa,
            TextAlignmentOptions.TopLeft, 1f);
    }

    void BangunSlot(Transform panel, int i)
    {
        float x = 48f + 148f * (i % 4);
        float y = 136f + 148f * (i / 4);

        var s = new Slot();
        s.isi = UiKit.Kotak(panel, "Slot " + (i + 1), x, y, 128, 128,
            UiKit.Hex("#FFFFFF", 0.0196f), UiKit.Hex("#FFFFFF", 0.078f), 1f);
        s.isi.raycastTarget = true;

        int indeks = i;
        var b = s.isi.gameObject.AddComponent<Button>();
        b.targetGraphic = s.isi;
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => PilihSlot(indeks));

        var rt = UiKit.Anak(s.isi.transform, "Ikon", 32, 28, 64, 64);
        s.ikon = rt.gameObject.AddComponent<Image>();
        s.ikon.preserveAspect = true;
        s.ikon.color = UiKit.Hex("#E9DD9A");
        s.ikon.raycastTarget = false;

        s.jumlah = UiKit.Teks(s.isi.transform, "", 70, 94, 46, 24, 20, UiKit.Hex("#EBE6D2"),
            Tebal.Semi, TextAlignmentOptions.TopRight);
        slot[i] = s;
    }

    void BangunDetail(Transform panel)
    {
        var d = UiKit.Kotak(panel, "Detail Item", 676, 136, 676, 424,
            UiKit.Hex("#FFFFFF", 0.0314f), UiKit.Hex("#FFFFFF", 0.1216f), 1f);
        detail = d.gameObject;
        var t = d.transform;

        var besar = UiKit.Kotak(t, "Ikon Besar", 32, 32, 96, 96,
            UiKit.Hex("#8F1F31", 0.251f), UiKit.Hex("#B3263A"), 2f);
        var rt = UiKit.Anak(besar.transform, "Ikon", 20, 20, 56, 56);
        ikonBesar = rt.gameObject.AddComponent<Image>();
        ikonBesar.preserveAspect = true;
        ikonBesar.color = UiKit.Hex("#E9DD9A");
        ikonBesar.raycastTarget = false;

        teksNama = UiKit.Teks(t, "", 152, 36, 490, 46, 38, UiKit.Hex("#EBE6D2"), Tebal.Tebal);
        teksJumlah = UiKit.Teks(t, "", 152, 92, 490, 22, 18, UiKit.Hex("#E0707F"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 3f);
        teksDeskripsi = UiKit.Teks(t, "", 32, 164, 612, 120, 22, UiKit.Hex("#CFD8DA"),
            Tebal.Biasa, TextAlignmentOptions.TopLeft, 0f, true);

        UiKit.Tombol(t, "Pakai   [F]", 32, 328, 290, 64,
            UiKit.Hex("#8F1F31", 0.949f), UiKit.Hex("#E0707F"), Color.white, 26, Tebal.Semi, Pakai);
        UiKit.Tombol(t, "Buang   [G]", 342, 328, 290, 64,
            UiKit.Hex("#FFFFFF", 0.0392f), UiKit.Hex("#FFFFFF", 0.1333f), UiKit.Hex("#CFD8DA"),
            26, Tebal.Biasa, Buang);
    }

    // ---------- Isi data ----------
    void Segar()
    {
        if (inv == null) return;

        jenis.Clear();
        hitung.Clear();
        foreach (var s in inv.Isi)
        {
            if (hitung.ContainsKey(s)) hitung[s]++;
            else { hitung[s] = 1; jenis.Add(s); }
        }
        pilih = Mathf.Clamp(pilih, 0, Mathf.Max(jenis.Count - 1, 0));
        teksKapasitas.text = inv.Isi.Count + " / " + inv.kapasitas;

        for (int i = 0; i < JumlahSlot; i++)
        {
            var s = slot[i];
            bool ada = i < jenis.Count;
            bool terpilih = ada && i == pilih;

            Color isi, garis;
            float tebal;
            if (terpilih) { isi = UiKit.Hex("#8F1F31", 0.2f); garis = UiKit.Hex("#E9DD9A"); tebal = 3f; }
            else if (ada) { isi = UiKit.Hex("#FFFFFF", 0.0392f); garis = UiKit.Hex("#FFFFFF", 0.1333f); tebal = 1f; }
            else { isi = UiKit.Hex("#FFFFFF", 0.0196f); garis = UiKit.Hex("#FFFFFF", 0.078f); tebal = 1f; }

            s.isi.color = isi;
            UiKit.UbahGaris(s.isi, garis, tebal);

            Sprite ikon = ada ? AmbilIkon(jenis[i]) : null;
            s.ikon.sprite = ikon;
            s.ikon.enabled = ikon != null;
            s.jumlah.text = (ada && hitung[jenis[i]] > 1) ? "×" + hitung[jenis[i]] : "";
        }

        detail.SetActive(jenis.Count > 0);
        if (jenis.Count > 0)
        {
            string nama = jenis[pilih];
            Sprite ik = AmbilIkon(nama);
            ikonBesar.sprite = ik;
            ikonBesar.enabled = ik != null;
            teksNama.text = nama;
            teksJumlah.text = "JUMLAH  ×" + hitung[nama];
            teksDeskripsi.text = Deskripsi(nama);
        }
    }

    static Sprite AmbilIkon(string nama)
    {
        string file = null;
        if (nama.Contains("Baterai")) file = "Item_Baterai";
        else if (nama.Contains("Kabel")) file = "Item_Kabel";
        else if (nama.Contains("Kunci")) file = "Item_Kunci";
        else if (nama.Contains("Snack")) file = "Item_Snack";
        else if (nama.Contains("Pembersih")) file = "Item_Pembersih";
        else if (nama.Contains("Obat")) file = "Item_Obat";
        return file == null ? null : Resources.Load<Sprite>("HUD/Ikon/" + file);
    }

    static string Deskripsi(string nama)
    {
        if (nama == "Baterai")
            return "Mengisi ulang daya untuk Night Vision (DKV) dan alat smoke (Teknik Kimia). Tidak bisa dipakai untuk senter.";
        if (nama == "Obat Penenang")
            return "Memulihkan 40 Sanity. Tidak bisa dipakai kalau Sanity masih penuh.";
        if (nama == "Pembersih")
            return "Mengurangi 50 Kontaminasi. Tidak bisa dipakai kalau tubuhmu bersih.";
        return "Item ini belum punya fungsi pakai.";
    }

    // ---------- Input ----------
    void PilihSlot(int i)
    {
        if (i >= jenis.Count) return;
        pilih = i;
        Segar();
    }

    void Pakai()
    {
        if (inv == null || jenis.Count == 0) return;
        inv.GunakanItem(jenis[pilih]);
        Segar();
    }

    void Buang()
    {
        if (inv == null || jenis.Count == 0) return;
        inv.Buang(jenis[pilih]);
        Segar();
    }

    void Update()
    {
        if (!tampil) return;
        var k = Keyboard.current;
        if (k == null) return;

        int p = pilih;
        if (k.leftArrowKey.wasPressedThisFrame) p -= 1;
        if (k.rightArrowKey.wasPressedThisFrame) p += 1;
        if (k.upArrowKey.wasPressedThisFrame) p -= 4;
        if (k.downArrowKey.wasPressedThisFrame) p += 4;
        if (p != pilih && jenis.Count > 0)
        {
            pilih = Mathf.Clamp(p, 0, jenis.Count - 1);
            Segar();
        }

        if (k.fKey.wasPressedThisFrame) Pakai();
        if (k.gKey.wasPressedThisFrame) Buang();
    }
}