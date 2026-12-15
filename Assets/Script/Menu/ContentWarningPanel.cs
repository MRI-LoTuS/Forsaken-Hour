using UnityEngine;
using UnityEngine.UI;

public class ContentWarningPanel : MenuPanel
{
    [SerializeField] float jedaDetik = 3f;

    void OnEnable()
    {
        // Isi lama buatan scene disembunyikan. Tampilan memakai PeringatanUI.
        var latar = GetComponent<Graphic>();
        if (latar != null) latar.enabled = false;
        foreach (Transform anak in transform) anak.gameObject.SetActive(false);

        PeringatanUI.Tampil(this, jedaDetik);
    }

    void OnDisable()
    {
        PeringatanUI.Sembunyi();
    }

    // Dipanggil tombol "Saya Mengerti"
    public void Lanjut()
    {
        ProfileService.Current.sudahLihatPeringatan = true;
        ProfileService.Simpan();
        MenuNavigator.Instance.KeUtama();
    }

    // Dipanggil tombol "Keluar"
    public void Keluar()
    {
        KeluarGame.Keluar();
    }
}