using System.Collections.Generic;

// FR-15: layar unlock di main menu. Memakai ConfirmDialog yang sudah ada.
// Muncul sekali per item: saat item baru bisa dibeli, atau saat level naik.
public static class PemberitahuUnlock
{
    public static void Periksa(MenuPanel panelShop)
    {
        var db = GameDatabase.Instance;
        if (db == null || ConfirmDialog.Instance == null) return;

        var p = ProfileService.Current;
        int level = Progresi.Level(p.exp);
        var baris = new List<string>();
        bool ubah = false;

        if (level > p.levelDilihat)
        {
            baris.Add("Level naik ke " + level);
            p.levelDilihat = level;
            ubah = true;
        }

        foreach (var pr in db.semuaProdi)
        {
            if (pr == null || ProfileService.ProdiTerbuka(pr.id)) continue;
            if (level < pr.levelSyarat || p.currency < pr.hargaUnlock) continue;
            string kunci = "p:" + pr.id;
            if (p.sudahDiberitahu.Contains(kunci)) continue;
            p.sudahDiberitahu.Add(kunci);
            baris.Add("Prodi " + pr.namaTampil + " (" + pr.hargaUnlock + ")");
            ubah = true;
        }

        foreach (var k in db.semuaKosmetik)
        {
            if (k == null || ProfileService.MemilikiKosmetik(k.id)) continue;
            if (level < k.levelSyarat || p.currency < k.harga) continue;
            string kunci = "k:" + k.id;
            if (p.sudahDiberitahu.Contains(kunci)) continue;
            p.sudahDiberitahu.Add(kunci);
            baris.Add("Kosmetik " + k.namaTampil + " (" + k.harga + ")");
            ubah = true;
        }

        if (!ubah) return;
        ProfileService.Simpan();
        if (baris.Count == 0) return;

        ConfirmDialog.Instance.Buka("Ada yang baru!",
            "- " + string.Join("\n- ", baris) + "\n\nBisa dibuka di Shop.",
            () => { if (MenuNavigator.Instance != null && panelShop != null) MenuNavigator.Instance.Buka(panelShop); },
            "Ke Shop", "Nanti");
    }
}