using System.Collections.Generic;

// FR-15: layar unlock di main menu (kartu UnlockUI).
// Muncul sekali per item: saat item baru bisa dibeli, atau saat level naik.
public static class PemberitahuUnlock
{
    public static void Periksa(MenuPanel panelShop)
    {
        var db = GameDatabase.Instance;
        if (db == null) return;

        var p = ProfileService.Current;
        int level = Progresi.Level(p.exp);
        var daftar = new List<BarisUnlock>();
        bool ubah = false;

        if (level > p.levelDilihat)
        {
            daftar.Add(new BarisUnlock("LEVEL", "Level " + level, "naik"));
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
            daftar.Add(new BarisUnlock("PRODI", pr.namaTampil, pr.hargaUnlock.ToString()));
            ubah = true;
        }

        foreach (var k in db.semuaKosmetik)
        {
            if (k == null || ProfileService.MemilikiKosmetik(k.id)) continue;
            if (level < k.levelSyarat || p.currency < k.harga) continue;
            string kunci = "k:" + k.id;
            if (p.sudahDiberitahu.Contains(kunci)) continue;
            p.sudahDiberitahu.Add(kunci);
            daftar.Add(new BarisUnlock("KOSMETIK", k.namaTampil, k.harga.ToString()));
            ubah = true;
        }

        if (!ubah) return;
        ProfileService.Simpan();
        if (daftar.Count == 0) return;

        UnlockUI.Tampil(daftar, () =>
        {
            if (MenuNavigator.Instance != null && panelShop != null) MenuNavigator.Instance.Buka(panelShop);
        });
    }
}