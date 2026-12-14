using UnityEngine;

// Mengisi label lokasi dan lantai di HUD dari DenahGedung scene ini.
public class LabelLokasi : MonoBehaviour
{
    Transform pemain;
    DenahGedung denah;

    void Start()
    {
        denah = FindFirstObjectByType<DenahGedung>();
        var pm = FindFirstObjectByType<playerMovement>();
        if (pm != null) pemain = pm.transform;

        if (denah != null) HudData.Lokasi = denah.namaGedung.ToUpperInvariant();
    }

    void Update()
    {
        if (denah == null || pemain == null) return;

        for (int i = 0; i < denah.JumlahLantai; i++)
        {
            if (denah.LantaiKe(i).Mencakup(pemain.position.y))
            {
                HudData.Lantai = i + 1;
                return;
            }
        }
    }
}