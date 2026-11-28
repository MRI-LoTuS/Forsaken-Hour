using UnityEngine;

public class AbilityUji : AbilityBase
{
    public float radiusSuara = 15f;

    protected override bool Eksekusi()
    {
        Kebisingan.Buat(pemilik.Pemain.position, radiusSuara);
        pemilik.Pesan("Ability uji dipakai (suara radius " + radiusSuara + ")");
        return true;
    }
}