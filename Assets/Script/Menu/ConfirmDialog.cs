using System;
using UnityEngine;

// Pembungkus tipis. Tampilan dialog ada di KonfirmasiUI.
public class ConfirmDialog : MonoBehaviour
{
    public static ConfirmDialog Instance { get; private set; }
    public static bool Tampil { get { return KonfirmasiUI.Tampil; } }

    [SerializeField] GameObject kotak;   // dialog lama, disembunyikan saja

    void Awake()
    {
        Instance = this;
        if (kotak != null) kotak.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // labelTidak = null: hanya satu tombol
    public void Buka(string judul, string pesan, Action ya,
                     string labelYa = "Ya", string labelTidak = "Batal", Action tidak = null)
    {
        KonfirmasiUI.Buka(judul, pesan, labelYa, ya, labelTidak, tidak);
    }

    public void Tutup()
    {
        KonfirmasiUI.Tutup();
    }
}