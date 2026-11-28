using UnityEngine;

// Ability Teknik Mesin: kumpulkan komponen, rakit, pasang alat yang memancarkan suara.
public class AbilityPengalih : AbilityBase
{
    [Header("Merakit (FR-17, FR-18)")]
    [SerializeField] int komponenDibutuhkan = 4;

    [Header("Alat")]
    [SerializeField] GameObject prefabAlat;       // opsional, kosong = bola kecil
    [SerializeField] float jarakPasang = 12f;
    [SerializeField] float radiusSuara = 25f;
    [SerializeField] float durasiSuara = 8f;
    [SerializeField] float intervalSuara = 1f;

    int komponen;

    protected override void SaatInisialisasi()
    {
        namaAbility = "Alat Pengalih";
        AbilityEvents.OnPickupKhusus += SaatPickup;
    }

    void OnDestroy()
    {
        AbilityEvents.OnPickupKhusus -= SaatPickup;
    }

    void SaatPickup(JenisKhusus jenis)
    {
        if (jenis != JenisKhusus.Komponen) return;

        komponen++;   // FR-17: jumlah komponen terkumpul dilacak di sini

        if (komponen >= komponenDibutuhkan)
            pemilik.Pesan("Komponen cukup. Klik kanan untuk merakit dan memasang alat");
        else
            pemilik.Pesan("Komponen " + komponen + "/" + komponenDibutuhkan);
    }

    // FR-06 dan FR-18: syarat jumlah komponen harus terpenuhi
    protected override bool ResourceCukup(out string alasan)
    {
        if (komponen < komponenDibutuhkan)
        {
            alasan = "Butuh " + (komponenDibutuhkan - komponen) + " komponen lagi untuk merakit";
            return false;
        }
        alasan = "";
        return true;
    }

    protected override bool Eksekusi()
    {
        Camera kam = pemilik.Kamera;
        if (kam == null) return false;

        Vector3 titik = TitikPasang(kam);

        GameObject alat;
        if (prefabAlat != null)
        {
            alat = Instantiate(prefabAlat, titik, Quaternion.identity);
        }
        else
        {
            alat = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            alat.transform.position = titik;
            alat.transform.localScale = Vector3.one * 0.3f;
            Destroy(alat.GetComponent<Collider>());   // tidak menghalangi pemain
        }

        alat.name = "Alat Pengalih";
        var komp = alat.AddComponent<AlatPengalih>();
        komp.Setel(radiusSuara, durasiSuara, intervalSuara);

        komponen -= komponenDibutuhkan;
        pemilik.Pesan("Alat pengalih dirakit dan dinyalakan");
        return true;
    }

    Vector3 TitikPasang(Camera kam)
    {
        Vector3 asal = kam.transform.position;
        Vector3 arah = kam.transform.forward;

        if (Physics.Raycast(asal, arah, out RaycastHit hit, jarakPasang, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + hit.normal * 0.15f;

        Vector3 ujung = asal + arah * jarakPasang;
        if (Physics.Raycast(ujung, Vector3.down, out RaycastHit lantai, 10f, ~0, QueryTriggerInteraction.Ignore))
            return lantai.point + Vector3.up * 0.15f;

        return ujung;
    }

    public override string TeksStatus()
    {
        return "komponen " + komponen + "/" + komponenDibutuhkan + "  |  " + base.TeksStatus();
    }
}