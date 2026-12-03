using UnityEngine;
using UnityEngine.InputSystem;

// Ability Teknik Kimia: klik kanan = lepas awan asap di depan pemain.
// Stalker yang berdiri di dalam asap cukup lama akan tertidur (GDD 7.4: "Smoke keluar, Stalker tertidur").
// Memakai daya dari SumberBaterai: berkurang bertahap selama asap aktif (FR-28),
// dan asap mati sendiri bila baterai habis (FR-27).
public class AbilityKimia : AbilityBase
{
    [Header("Lempar")]
    [SerializeField] float jangkauan = 7f;
    [SerializeField] float tinggiAsap = 1f;

    [Header("Asap")]
    [SerializeField] float radiusAsap = 4f;
    [SerializeField] float durasiAsap = 10f;
    [SerializeField] float waktuPaparan = 1.5f;      // lama di dalam asap sebelum tertidur
    [SerializeField] float durasiTidur = 8f;

    [Header("Baterai (FR-27, FR-28)")]
    [SerializeField] float pengurangPerDetik = 6f;   // 10 dtk x 6 = 60% baterai
    [SerializeField] float minimumMulai = 0.2f;      // butuh minimal 20% untuk memakai alat

    [Header("Suara (opsional)")]
    [SerializeField] AudioClip suaraRilis;           // ability_kimia_smoke_release
    [SerializeField] AudioClip suaraTidur;           // ability_kimia_stalker_sleep

    SumberBaterai baterai;
    AwanAsap awanAktif;

    protected override void SaatInisialisasi()
    {
        namaAbility = "Smoke";
        cooldown = 20f;
        baterai = SumberBaterai.Dapatkan(pemilik.gameObject);
    }

    protected override bool ResourceCukup(out string alasan)
    {
        alasan = "";
        if (awanAktif != null)
        {
            alasan = "Asap masih aktif";
            return false;
        }
        if (baterai.Habis)
        {
            alasan = "Baterai habis, tekan R untuk isi ulang";
            return false;
        }
        if (baterai.Pecahan < minimumMulai)
        {
            alasan = "Baterai terlalu lemah untuk alat smoke";
            return false;
        }
        return true;
    }

    protected override bool Eksekusi()
    {
        Camera kam = pemilik.Kamera;
        if (kam == null) return false;

        Vector3 pusat = TitikAsap(kam);
        awanAktif = AwanAsap.Buat(pusat, radiusAsap, durasiAsap, waktuPaparan, durasiTidur,
                                  pengurangPerDetik, baterai, pemilik.Pesan, suaraTidur);
        if (suaraRilis != null) AudioSource.PlayClipAtPoint(suaraRilis, pusat);

        pemilik.Pesan("Asap dilepas");
        return true;
    }

    // Titik di depan kamera, jatuh ke lantai
    Vector3 TitikAsap(Camera kam)
    {
        Vector3 asal = kam.transform.position;
        Vector3 maju = kam.transform.forward;
        Vector3 titik = asal + maju * jangkauan;

        if (Physics.Raycast(asal, maju, out RaycastHit kena, jangkauan, ~0, QueryTriggerInteraction.Ignore))
            titik = kena.point + kena.normal * 0.4f;

        if (Physics.Raycast(titik + Vector3.up * 1f, Vector3.down, out RaycastHit lantai, 6f, ~0, QueryTriggerInteraction.Ignore))
            titik = lantai.point;

        return titik + Vector3.up * tinggiAsap;
    }

    protected override void Update()
    {
        base.Update();

        // Isi ulang baterai dengan R (sama seperti DKV)
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame
            && !PauseMenu.isPaused && !Inventory.terbuka)
        {
            string pesan;
            baterai.IsiUlang(pemilik.InventoryPemain, out pesan);
            pemilik.Pesan(pesan);
        }
    }

    public override string TeksStatus()
    {
        string persen = baterai != null ? baterai.Persen + "%" : "-";
        if (awanAktif != null) return "ASAP AKTIF " + persen;
        return base.TeksStatus() + "  " + persen;
    }
}