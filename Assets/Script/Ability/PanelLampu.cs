using UnityEngine;

// Panel listrik di dunia: mini-game dibuka lewat interaksi (F), lampu menyala sementara bila berhasil.
public class PanelLampu : MonoBehaviour
{
    [Header("Lampu yang dinyalakan (FR-22)")]
    [SerializeField] GameObject[] objekLampu;     // anak berisi Light dan ZonaTerang, awalnya nonaktif
    [SerializeField] float durasiNyala = 45f;
    [SerializeField] float jedaGagal = 20f;
    [SerializeField] float radiusSuaraGagal = 15f;
    [SerializeField] string namaLokasi = "Gedung E";
    public string NamaLokasi { get { return namaLokasi; } }

    [Header("Indikator (opsional)")]
    [SerializeField] Renderer indikator;
    [SerializeField] Color warnaMati = new Color(0.4f, 0.08f, 0.1f);
    [SerializeField] Color warnaNyala = new Color(0.91f, 0.87f, 0.6f);

    float sisaNyala;
    float sisaGagal;

    public bool Menyala { get { return sisaNyala > 0f; } }

    void Start()
    {
        AturLampu(false);
        Warnai(warnaMati);
    }

    void Update()
    {
        if (sisaGagal > 0f) sisaGagal -= Time.deltaTime;

        if (sisaNyala > 0f)
        {
            sisaNyala -= Time.deltaTime;
            if (sisaNyala <= 0f)
            {
                sisaNyala = 0f;
                AturLampu(false);
                Warnai(warnaMati);
            }
            else if (sisaNyala < 4f)
            {
                AturLampu(PengaturanGameplay.KurangiKedip || ((int)(sisaNyala * 6f) % 2) == 1);
            }
        }
    }

    public string TeksPrompt()
    {
        if (AbilityElektro.Instance == null) return "Panel listrik (hanya Teknik Elektro yang bisa mengoperasikan)";
        if (Menyala) return "Lampu menyala (" + Mathf.CeilToInt(sisaNyala) + " dtk)";
        if (sisaGagal > 0f) return "Panel korslet (" + Mathf.CeilToInt(sisaGagal) + " dtk)";
        return "[F] Operasikan panel lampu";
    }

    public void Interaksi()
    {
        if (AbilityElektro.Instance == null || Menyala || sisaGagal > 0f) return;
        AbilityElektro.Instance.BukaMiniGame(this);
    }

    // dipanggil mini-game saat berhasil
    public void Nyalakan()
    {
        sisaNyala = durasiNyala;
        AturLampu(true);
        Warnai(warnaNyala);
        Pesan("Lampu menyala selama " + Mathf.RoundToInt(durasiNyala) + " detik");
    }

    // dipanggil mini-game saat gagal atau waktu habis
    public void Gagal(string alasan)
    {
        sisaGagal = jedaGagal;
        Kebisingan.Buat(transform.position, radiusSuaraGagal);   // percikan listrik terdengar
        Pesan(alasan);
    }

    void AturLampu(bool nyala)
    {
        if (objekLampu == null) return;
        foreach (var o in objekLampu)
            if (o != null && o.activeSelf != nyala) o.SetActive(nyala);
    }

    void Warnai(Color c)
    {
        if (indikator != null) indikator.material.color = c;
    }

    void Pesan(string teks)
    {
        if (AbilityController.Instance != null) AbilityController.Instance.Pesan(teks);
    }
}