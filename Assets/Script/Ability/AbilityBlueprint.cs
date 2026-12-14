using UnityEngine;

// Ability Arsitek: terkunci sampai blueprint ditemukan, lalu menampilkan denah gedung.
public class AbilityBlueprint : AbilityBase
{
    [Header("Denah")]
    [SerializeField] float durasiTampil = 10f;  

    bool ditemukan;
    float sisaTampil;

    protected override void SaatInisialisasi()
    {
        namaAbility = "Denah Blueprint";
        AbilityEvents.OnPickupKhusus += SaatPickup;
    }

    void OnDestroy()
    {
        AbilityEvents.OnPickupKhusus -= SaatPickup;
    }

    void SaatPickup(JenisKhusus jenis)
    {
        if (jenis != JenisKhusus.Blueprint) return;
        ditemukan = true;
        pemilik.Pesan("Blueprint ditemukan. Klik kanan untuk membuka denah gedung");
    }

    // FR-20: ability hanya aktif setelah blueprint ditemukan
    protected override bool ResourceCukup(out string alasan)
    {
        if (!ditemukan)
        {
            alasan = "Temukan blueprint gedung ini dulu";
            return false;
        }
        alasan = "";
        return true;
    }

    protected override bool Eksekusi()
    {
        if (DenahGedung.Instance == null || !DenahGedung.Instance.Valid)
        {
            pemilik.Pesan("Denah gedung ini belum tersedia");
            return false;
        }
        sisaTampil = durasiTampil;
        return true;
    }

    protected override void Update()
    {
        base.Update();
        if (sisaTampil > 0f) sisaTampil = Mathf.Max(0f, sisaTampil - Time.deltaTime);

        bool tampil = sisaTampil > 0f && pemilik != null
                      && !PauseMenu.isPaused && !TangkapManager.selesai && !ForsakenClock.selesai;

        if (tampil) DenahUI.Perbarui(pemilik, sisaTampil, durasiTampil, cooldown);
        else DenahUI.Sembunyi();
    }

    void OnDisable()
    {
        DenahUI.Sembunyi();
    }

    public override string TeksStatus()
    {
        if (!ditemukan) return "blueprint belum ditemukan";
        if (sisaTampil > 0f) return "denah aktif " + Mathf.CeilToInt(sisaTampil) + " dtk";
        return base.TeksStatus();
    }
}