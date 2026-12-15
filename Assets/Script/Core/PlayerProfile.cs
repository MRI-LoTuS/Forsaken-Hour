using System;
using System.Collections.Generic;

[Serializable]
public class KosmetikTerpasang
{
    public string prodiId;
    public string kosmetikId;
}

[Serializable]
public class PlayerProfile
{
    public int versi = 1;

    // progres
    public int currency;
    public List<TransaksiTopUp> riwayatTopUp = new List<TransaksiTopUp>();
    public int gedungTerjauh;
    public int exp;
    public int levelDilihat = 1;
    public List<string> sudahDiberitahu = new List<string>();
    public List<string> prodiTerbuka = new List<string>();
    public List<string> kosmetikDimiliki = new List<string>();
    public string prodiTerpilih = "";
    public List<KosmetikTerpasang> terpasang = new List<KosmetikTerpasang>();

    // pengaturan
    public float volumeMaster = 1f;
    public float volumeMusik = 0.7f;
    public float volumeSfx = 1f;
    public float sensitivitas = 1f;
    public int resolusiIndex = -1;
    public bool layarPenuh = true;
    public bool sudahLihatPeringatan = false;
    public float volumeAmbience = 0.5f;
    public float volumeSuaraNpc = 0.7f;
    public bool invertY = false;
    public int kualitas = 1;            // 0 Low, 1 Medium, 2 High
    public bool vsync = true;
    public float kecerahan = 0.5f;
    public bool kurangiGetar = false;
    public bool kurangiKedip = false;
    public int modeButaWarna = 0;      // 0 Off, 1 Protan, 2 Deutan, 3 Tritan
    public bool subtitle = false;
    public float intensitasVinyet = 0.7f;

    public string tandaTangan = "";
}

[System.Serializable]
public class TransaksiTopUp
{
    public string id;
    public string produk;
    public int jumlah;
    public int rupiah;
    public string waktu;
}