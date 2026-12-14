using UnityEngine;

[System.Serializable]
public class DenahLantai
{
    public string nama = "Lantai 1";
    public Texture2D gambar;        // kosong = grid kosong sebagai pengganti
    public float yMin;              // tinggi dunia lantai ini (batas bawah)
    public float yMax = 4f;         // batas atas

    public bool Mencakup(float y) { return y >= yMin && y < yMax; }
}

// Data denah satu gedung: gambar tiap lantai + dua titik sudut untuk memetakan posisi dunia ke gambar.
public class DenahGedung : MonoBehaviour
{
    public static DenahGedung Instance { get; private set; }

    [SerializeField] DenahLantai[] lantai;
    [SerializeField] Transform pojokBaratDaya;   // sudut kiri-bawah denah (X dan Z terkecil)
    [SerializeField] Transform pojokTimurLaut;  // sudut kanan-atas denah (X dan Z terbesar)
    public string namaGedung = "Gedung E";

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public bool Valid { get { return pojokBaratDaya != null && pojokTimurLaut != null; } }

    public int JumlahLantai { get { return lantai == null ? 0 : lantai.Length; } }
    public DenahLantai LantaiKe(int i) { return lantai[i]; }
    public Vector3 BatasMin { get { return pojokBaratDaya.position; } }
    public Vector3 BatasMax { get { return pojokTimurLaut.position; } }

    // perbandingan lebar : tinggi denah, supaya gambar tidak gepeng
    public float Aspek
    {
        get
        {
            if (!Valid) return 1f;
            Vector3 a = pojokBaratDaya.position, b = pojokTimurLaut.position;
            float lebar = Mathf.Abs(b.x - a.x), tinggi = Mathf.Abs(b.z - a.z);
            return tinggi < 0.01f ? 1f : lebar / tinggi;
        }
    }

    public DenahLantai LantaiUntuk(float y)
    {
        if (lantai == null) return null;
        foreach (var l in lantai) if (l.Mencakup(y)) return l;
        return null;
    }

    // Posisi dunia -> 0..1 di denah (x ke kanan, y ke atas). False bila di luar denah.
    public bool KeDenah(Vector3 dunia, out Vector2 uv)
    {
        uv = Vector2.zero;
        if (!Valid) return false;



        Vector3 a = pojokBaratDaya.position, b = pojokTimurLaut.position;
        float lebar = b.x - a.x, tinggi = b.z - a.z;
        if (Mathf.Approximately(lebar, 0f) || Mathf.Approximately(tinggi, 0f)) return false;

        uv = new Vector2((dunia.x - a.x) / lebar, (dunia.z - a.z) / tinggi);
        return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
    }
}