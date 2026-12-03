using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD camcorder DKV (gaya Outlast, tanpa grain). Pasang di objek "KameraDKV" (selalu aktif).
// Isi panel ada di anak "Isi" yang dinyalakan saat kamera aktif.
public class KameraDKVUI : MonoBehaviour
{
    [Header("Referensi (diisi otomatis oleh Tools/Buat UI Kamera DKV)")]
    public GameObject isi;
    public CanvasGroup grupIsi;
    public RectTransform isiBaterai;     // isi bar baterai (anchorMax.x = sisa daya)
    public TMP_Text teksTimecode;
    public TMP_Text teksCadangan;        // "2 / 10"
    public CanvasGroup titikRec;
    public RawImage vinyet;

    [Header("Pengaturan")]
    public float lamaFade = 0.25f;
    public float kecepatanKedip = 1.0f;
    public int fps = 30;                 // untuk frame di timecode
    public int maksCadangan = 10;
    public Color warnaBateraiAman = new Color(0.96f, 0.93f, 0.80f);
    public Color warnaBateraiRendah = new Color(0.90f, 0.10f, 0.12f);
    public float batasRendah = 0.2f;

    bool tampil;
    float waktuRec;
    Coroutine fade;
    Texture2D texVinyet;

    void Awake()
    {
        if (vinyet != null) { texVinyet = BuatVinyet(256); vinyet.texture = texVinyet; }
        if (isi != null) isi.SetActive(false);
    }

    void OnDestroy()
    {
        if (texVinyet != null) Destroy(texVinyet);
    }

    public void Tampil(bool nilai)
    {
        if (tampil == nilai) return;
        tampil = nilai;
        if (nilai) waktuRec = 0f;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Fade(nilai));
    }

    IEnumerator Fade(bool masuk)
    {
        if (isi == null) yield break;
        if (masuk) isi.SetActive(true);
        float awal = grupIsi != null ? grupIsi.alpha : (masuk ? 0f : 1f);
        float tujuan = masuk ? 1f : 0f;
        float t = 0f;
        while (t < lamaFade)
        {
            t += Time.unscaledDeltaTime;
            if (grupIsi != null) grupIsi.alpha = Mathf.Lerp(awal, tujuan, t / lamaFade);
            yield return null;
        }
        if (grupIsi != null) grupIsi.alpha = tujuan;
        if (!masuk) isi.SetActive(false);
    }

    void Update()
    {
        if (!tampil) return;
        waktuRec += Time.unscaledDeltaTime;

        if (teksTimecode != null)
        {
            int total = (int)waktuRec;
            int h = total / 3600, m = (total / 60) % 60, s = total % 60;
            int f = (int)((waktuRec - total) * fps);
            teksTimecode.text = h.ToString("00") + ":" + m.ToString("00") + ":" + s.ToString("00") + ":" + f.ToString("00");
        }

        if (titikRec != null)
            titikRec.alpha = (PengaturanGameplay.KurangiKedip
                || Mathf.Sin(Time.unscaledTime * kecepatanKedip * Mathf.PI * 2f) > -0.3f) ? 1f : 0f;
    }

    // Dipanggil dari AbilityDKV.Update
    public void Perbarui(float pecahan, int persen, int cadangan)
    {
        pecahan = Mathf.Clamp01(pecahan);
        if (isiBaterai != null)
        {
            isiBaterai.anchorMax = new Vector2(pecahan, 1f);
            var img = isiBaterai.GetComponent<Image>();
            if (img != null) img.color = pecahan <= batasRendah ? warnaBateraiRendah : warnaBateraiAman;
        }
        if (teksCadangan != null) teksCadangan.text = cadangan + " / " + maksCadangan;
    }

    // Vignette gelap di pinggir layar
    static Texture2D BuatVinyet(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.95f, d)) * 0.9f;
                px[y * n + x] = new Color32(0, 0, 0, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}