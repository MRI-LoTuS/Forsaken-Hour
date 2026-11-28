using System;

// Papan pengumuman item khusus ability. Interactor menyiarkan, ability mendengarkan.
public static class AbilityEvents
{
    public static event Action<JenisKhusus> OnPickupKhusus;

    public static void PickupKhusus(JenisKhusus jenis)
    {
        if (OnPickupKhusus != null) OnPickupKhusus(jenis);
    }
}