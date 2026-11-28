using UnityEngine;

// Ability Arsitek: terkunci sampai blueprint ditemukan, lalu menampilkan denah gedung.
public class AbilityBlueprint : AbilityBase
{
    [Header("Denah")]
    [SerializeField] float durasiTampil = 10f;
    [SerializeField] float ukuranPanel = 0.62f;   // tinggi panel sebagai pecahan tinggi layar

    bool ditemukan;
    float sisaTampil;
    GUIStyle gayaJudul, gayaLabel;

    protected override void SaatInisialisasi()
    {
        namaAbility = "Denah Blueprint";
        AbilityEvents.OnPickupKhusus += SaatPickup;
    }

    void OnDestroy()
    {
        AbilityEvents.OnPickupKhusus -= SaatPickup;
    }

    void SaatPickup(JenisKhusus jenis)
    {
        if (jenis != JenisKhusus.Blueprint) return;
        ditemukan = true;
        pemilik.Pesan("Blueprint ditemukan. Klik kanan untuk membuka denah gedung");
    }

    // FR-20: ability hanya aktif setelah blueprint ditemukan
    protected override bool ResourceCukup(out string alasan)
    {
        if (!ditemukan)
        {
            alasan = "Temukan blueprint gedung ini dulu";
            return false;
        }
        alasan = "";
        return true;
    }

    protected override bool Eksekusi()
    {
        if (DenahGedung.Instance == null || !DenahGedung.Instance.Valid)
        {
            pemilik.Pesan("Denah gedung ini belum tersedia");
            return false;
        }
        sisaTampil = durasiTampil;
        return true;
    }

    protected override void Update()
    {
        base.Update();
        if (sisaTampil > 0f) sisaTampil = Mathf.Max(0f, sisaTampil - Time.deltaTime);
    }

    public override string TeksStatus()
    {
        if (!ditemukan) return "blueprint belum ditemukan";
        if (sisaTampil > 0f) return "denah aktif " + Mathf.CeilToInt(sisaTampil) + " dtk";
        return base.TeksStatus();
    }

    void OnGUI()
    {
        if (sisaTampil <= 0f || pemilik == null) return;
        if (PauseMenu.isPaused || TangkapManager.selesai || ForsakenClock.selesai) return;

        var denah = DenahGedung.Instance;
        if (denah == null || !denah.Valid) return;

        if (gayaJudul == null)
        {
            gayaJudul = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            gayaJudul.normal.textColor = new Color(0.92f, 0.9f, 0.82f);
            gayaLabel = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            gayaLabel.normal.textColor = new Color(0.92f, 0.9f, 0.82f);
        }

        Texture2D putih = Texture2D.whiteTexture;
        Color lama = GUI.color;

        float s = Screen.height * ukuranPanel;
        Rect panel = new Rect(Screen.width - s - 40f, (Screen.height - s) * 0.5f, s, s);
        Rect isi = new Rect(panel.x + 12f, panel.y + 40f, panel.width - 24f, panel.height - 52f);
        isi = FitAspek(isi, denah.Aspek);


        Vector3 posPemain = pemilik.Pemain.position;
        DenahLantai lantai = denah.LantaiUntuk(posPemain.y);

        // latar biru blueprint
        GUI.color = new Color(0.11f, 0.23f, 0.36f, 0.93f);
        GUI.DrawTexture(panel, putih);

        GUI.color = Color.white;
        GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, panel.width - 24f, 28f),
            (lantai != null ? lantai.nama : "Denah") + "   " + Mathf.CeilToInt(sisaTampil) + " dtk", gayaJudul);

        if (lantai != null && lantai.gambar != null)
        {
            GUI.DrawTexture(isi, lantai.gambar, ScaleMode.StretchToFill);
        }
        else
        {
            // pengganti bila gambar belum ada: grid tipis
            GUI.color = new Color(1f, 1f, 1f, 0.15f);
            for (int i = 0; i <= 10; i++)
            {
                GUI.DrawTexture(new Rect(isi.x + isi.width * i / 10f - 0.5f, isi.y, 1f, isi.height), putih);
                GUI.DrawTexture(new Rect(isi.x, isi.y + isi.height * i / 10f - 0.5f, isi.width, 1f), putih);
            }
        }

        // penanda tangga, pintu keluar, dll
        foreach (var m in PenandaPeta.Semua)
        {
            if (m == null) continue;
            if (lantai != null && !lantai.Mencakup(m.transform.position.y)) continue;
            if (!denah.KeDenah(m.transform.position, out Vector2 uvM)) continue;

            Vector2 p = KeLayar(isi, uvM);
            GUI.color = m.warna;
            GUI.DrawTexture(new Rect(p.x - 5f, p.y - 5f, 10f, 10f), putih);
            GUI.color = Color.white;
            GUI.Label(new Rect(p.x + 8f, p.y - 10f, 160f, 20f), m.label, gayaLabel);
        }

        // posisi dan arah hadap pemain
        if (denah.KeDenah(posPemain, out Vector2 uv))
        {
            Vector2 p = KeLayar(isi, uv);
            float arah = pemilik.Kamera != null ? pemilik.Kamera.transform.eulerAngles.y : 0f;

            Matrix4x4 simpan = GUI.matrix;
            GUIUtility.RotateAroundPivot(arah, p);
            GUI.color = new Color(0.91f, 0.87f, 0.6f);
            GUI.DrawTexture(new Rect(p.x - 5f, p.y - 9f, 10f, 18f), putih);
            GUI.DrawTexture(new Rect(p.x - 2f, p.y - 17f, 4f, 8f), putih);
            GUI.matrix = simpan;
        }

        GUI.color = lama;
    }

    static Vector2 KeLayar(Rect isi, Vector2 uv)
    {
        return new Vector2(isi.x + uv.x * isi.width, isi.yMax - uv.y * isi.height);
    }

    static Rect FitAspek(Rect r, float aspek)
    {
        float lebar = r.width, tinggi = r.width / aspek;
        if (tinggi > r.height) { tinggi = r.height; lebar = tinggi * aspek; }
        return new Rect(r.x + (r.width - lebar) * 0.5f, r.y + (r.height - tinggi) * 0.5f, lebar, tinggi);
    }
}