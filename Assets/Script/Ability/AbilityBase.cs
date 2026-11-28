using UnityEngine;

// Dasar semua ability prodi. Subclass hanya mengisi Eksekusi dan, bila perlu, ResourceCukup.
public abstract class AbilityBase : MonoBehaviour
{
    [Header("Umum")]
    public string namaAbility = "Ability";
    public float cooldown = 10f;

    protected AbilityController pemilik;
    float sisaCooldown;

    public float SisaCooldown { get { return sisaCooldown; } }

    public void Inisialisasi(AbilityController p)
    {
        pemilik = p;
        SaatInisialisasi();
    }

    protected virtual void SaatInisialisasi() { }

    protected virtual void Update()
    {
        if (sisaCooldown > 0f)
            sisaCooldown = Mathf.Max(0f, sisaCooldown - Time.deltaTime);
    }

    // FR-06: validasi cooldown dan resource dulu, baru eksekusi efek
    public bool Pakai()
    {
        if (sisaCooldown > 0f)
        {
            pemilik.Pesan(namaAbility + " belum siap (" + Mathf.CeilToInt(sisaCooldown) + " dtk)");
            return false;
        }

        string alasan;
        if (!ResourceCukup(out alasan))
        {
            pemilik.Pesan(alasan);
            return false;
        }

        if (!Eksekusi()) return false;   // gagal = cooldown tidak dimulai

        sisaCooldown = cooldown;
        return true;
    }

    // Subclass menimpa ini bila butuh syarat (baterai, item, blueprint, dll)
    protected virtual bool ResourceCukup(out string alasan)
    {
        alasan = "";
        return true;
    }

    // Kembalikan true bila efek benar-benar terjadi
    protected abstract bool Eksekusi();

    // Teks status di HUD
    public virtual string TeksStatus()
    {
        return sisaCooldown > 0f ? "cooldown " + Mathf.CeilToInt(sisaCooldown) + " dtk" : "siap";
    }
}