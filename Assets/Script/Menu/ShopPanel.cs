using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Panel Shop. Seluruh tampilan dibuat lewat kode, jadi tidak perlu menyusun UI di Inspector.
// Pasang script ini pada objek kosong di bawah Canvas (anak MainMenu), lalu daftarkan di MenuNavigator.
public class ShopPanel : MenuPanel
{
    enum Tab { Prodi, Kosmetik, TopUp }

    static readonly int[] PaketTopUp = { 100, 300, 1000 };

    static readonly Color WarnaLatar = new Color32(0x12, 0x12, 0x16, 255);
    static readonly Color WarnaBaris = new Color32(0x1E, 0x1E, 0x24, 255);
    static readonly Color WarnaAksi = new Color32(0x8B, 0x1E, 0x1E, 255);
    static readonly Color WarnaTabMati = new Color32(0x2A, 0x2A, 0x30, 255);

    Tab tab = Tab.Prodi;
    bool siap;
    TMP_Text teksSaldo;
    TMP_Text teksCatatan;
    RectTransform isi;
    readonly List<Image> latarTab = new List<Image>();

    void OnEnable()
    {
        if (!siap) BangunKerangka();
        ProfileService.OnBerubah += Segarkan;
        tab = Tab.Prodi;
        Segarkan();
    }

    void OnDisable()
    {
        ProfileService.OnBerubah -= Segarkan;
    }

    // ---------- Kerangka ----------

    void BangunKerangka()
    {
        siap = true;

        var rt = (RectTransform)transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var latar = gameObject.GetComponent<Image>();
        if (latar == null) latar = gameObject.AddComponent<Image>();
        latar.color = WarnaLatar;

        Teks(Kotak("Judul", rt, new Vector2(0, 1), new Vector2(0.4f, 1), new Vector2(40, -100), new Vector2(0, -20)),
             "SHOP", 52, TextAlignmentOptions.MidlineLeft);

        teksSaldo = Teks(Kotak("Saldo", rt, new Vector2(0.4f, 1), new Vector2(1, 1), new Vector2(0, -100), new Vector2(-40, -20)),
                         "", 26, TextAlignmentOptions.MidlineRight);

        // tab
        var barisTab = Kotak("Tab", rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -170), new Vector2(-40, -110));
        string[] nama = { "Prodi", "Kosmetik", "Top-up" };
        for (int i = 0; i < 3; i++)
        {
            int indeks = i;
            var r = Kotak("Tab" + i, barisTab, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), new Vector2(4, 0), new Vector2(-4, 0));
            var b = Tombol(r, nama[i], WarnaTabMati, () => { tab = (Tab)indeks; Segarkan(); });
            latarTab.Add(b.targetGraphic as Image);
        }

        teksCatatan = Teks(Kotak("Catatan", rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -215), new Vector2(-40, -175)),
                           "", 22, TextAlignmentOptions.MidlineLeft);
        teksCatatan.color = new Color(1, 1, 1, 0.6f);

        // daftar gulir
        var area = Kotak("Gulir", rt, Vector2.zero, Vector2.one, new Vector2(40, 110), new Vector2(-40, -225));
        var bg = area.gameObject.AddComponent<Image>();
        bg.color = new Color(0, 0, 0, 0.25f);
        area.gameObject.AddComponent<RectMask2D>();

        isi = Kotak("Isi", area, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
        isi.pivot = new Vector2(0.5f, 1f);

        var v = isi.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 8;
        v.padding = new RectOffset(8, 8, 8, 8);
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var f = isi.gameObject.AddComponent<ContentSizeFitter>();
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sr = area.gameObject.AddComponent<ScrollRect>();
        sr.viewport = area;
        sr.content = isi;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 40f;

        // tombol kembali
        Tombol(Kotak("Kembali", rt, Vector2.zero, Vector2.zero, new Vector2(40, 30), new Vector2(280, 90)),
               "Kembali", WarnaAksi,
               () => { if (MenuNavigator.Instance != null) MenuNavigator.Instance.Kembali(); });
    }

    // ---------- Isi ----------

    void Segarkan()
    {
        if (!siap) return;

        teksSaldo.text = "Currency: " + ProfileService.Current.currency + "\n" + Progresi.Ringkas();

        for (int i = 0; i < latarTab.Count; i++)
            latarTab[i].color = (int)tab == i ? WarnaAksi : WarnaTabMati;

        for (int i = isi.childCount - 1; i >= 0; i--)
        {
            var c = isi.GetChild(i);
            c.SetParent(null);
            Destroy(c.gameObject);
        }

        switch (tab)
        {
            case Tab.Prodi: IsiProdi(); break;
            case Tab.Kosmetik: IsiKosmetik(); break;
            default: IsiTopUp(); break;
        }
    }

    void IsiProdi()
    {
        teksCatatan.text = "Prodi baru memberi pilihan gaya main, bukan kekuatan lebih besar.";

        var db = GameDatabase.Instance;
        if (db == null) return;

        var p = ProfileService.Current;
        int level = Progresi.Level();

        foreach (var pr in db.semuaProdi)
        {
            if (pr == null) continue;
            var data = pr;

            string label;
            bool aktif;
            if (ProfileService.ProdiTerbuka(pr.id)) { label = "Dimiliki"; aktif = false; }
            else if (level < pr.levelSyarat) { label = "Butuh Lv " + pr.levelSyarat; aktif = false; }
            else { label = "Beli (" + pr.hargaUnlock + ")"; aktif = p.currency >= pr.hargaUnlock; }

            string desk = "Ability: " + pr.namaAbility;
            if (!string.IsNullOrEmpty(pr.ruangAwal)) desk += "   |   Mulai di " + pr.ruangAwal;

            Baris(pr.namaTampil, desk, label, aktif, () =>
                Konfirmasi("Buka " + data.namaTampil + "?",
                           "Harga: " + data.hargaUnlock + " currency.",
                           () => ProfileService.BukaProdi(data)));
        }
    }

    void IsiKosmetik()
    {
        teksCatatan.text = "Kosmetik hanya mengubah tampilan. Tidak memengaruhi gameplay.";

        var db = GameDatabase.Instance;
        if (db == null) return;

        var p = ProfileService.Current;
        int level = Progresi.Level();

        foreach (var k in db.semuaKosmetik)
        {
            if (k == null) continue;
            var data = k;

            string label;
            bool aktif;
            if (ProfileService.MemilikiKosmetik(k.id)) { label = "Dimiliki"; aktif = false; }
            else if (level < k.levelSyarat) { label = "Butuh Lv " + k.levelSyarat; aktif = false; }
            else { label = "Beli (" + k.harga + ")"; aktif = p.currency >= k.harga; }

            string desk = NamaTipe(k.tipe);
            if (k.prodiKhusus != null) desk += "   |   Khusus " + k.prodiKhusus.namaTampil;

            Baris(k.namaTampil, desk, label, aktif, () =>
                Konfirmasi("Beli " + data.namaTampil + "?",
                           "Harga: " + data.harga + " currency.",
                           () => ProfileService.BeliKosmetik(data)));
        }
    }

    void IsiTopUp()
    {
        teksCatatan.text = "Simulasi untuk proyek akademik. Tidak ada pembayaran uang asli.";

        foreach (int paket in PaketTopUp)
        {
            int n = paket;
            Baris("+" + n + " currency", "Paket simulasi (gratis)", "Ambil", true, () =>
                Konfirmasi("Ambil +" + n + " currency?", "Ini hanya simulasi top-up.",
                           () => ProfileService.TambahCurrency(n)));
        }
    }

    void Konfirmasi(string judul, string pesan, UnityAction ya)
    {
        if (ConfirmDialog.Instance != null)
            ConfirmDialog.Instance.Buka(judul, pesan, () => ya(), "Ya", "Batal");
        else
            ya();
    }

    static string NamaTipe(TipeKosmetik t)
    {
        switch (t)
        {
            case TipeKosmetik.Aksesori: return "Aksesori";
            case TipeKosmetik.SkinTangan: return "Skin Tangan";
            default: return "Tampilan Senter";
        }
    }

    // ---------- Pembantu UI ----------

    void Baris(string judul, string deskripsi, string label, bool aktif, UnityAction aksi)
    {
        var baris = Kotak("Baris", isi, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        baris.gameObject.AddComponent<Image>().color = WarnaBaris;
        baris.gameObject.AddComponent<LayoutElement>().preferredHeight = 100;

        Teks(Kotak("Teks", baris, Vector2.zero, new Vector2(0.68f, 1), new Vector2(20, 0), Vector2.zero),
             "<b>" + judul + "</b>\n<size=70%><color=#AAAAAA>" + deskripsi + "</color></size>",
             32, TextAlignmentOptions.MidlineLeft);

        var b = Tombol(Kotak("Aksi", baris, new Vector2(0.7f, 0.15f), new Vector2(1, 0.85f), Vector2.zero, new Vector2(-16, 0)),
                       label, WarnaAksi, aksi);
        b.interactable = aktif;
    }

    static RectTransform Kotak(string nama, Transform induk, Vector2 amin, Vector2 amax, Vector2 omin, Vector2 omax)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(induk, false);
        rt.anchorMin = amin;
        rt.anchorMax = amax;
        rt.offsetMin = omin;
        rt.offsetMax = omax;
        return rt;
    }

    static TMP_Text Teks(RectTransform rt, string isiTeks, float ukuran, TextAlignmentOptions rata)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = isiTeks;
        t.fontSize = ukuran;
        t.alignment = rata;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static Button Tombol(RectTransform rt, string label, Color warna, UnityAction aksi)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = warna;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(aksi);
        Teks(Kotak("Label", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), label, 26, TextAlignmentOptions.Center);
        return b;
    }
}