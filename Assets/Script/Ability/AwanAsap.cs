using System;
using System.Collections.Generic;
using UnityEngine;

// Awan asap Teknik Kimia. Dibuat oleh AbilityKimia. Menghabiskan baterai bertahap,
// membuat Stalker di dalamnya tertidur, lalu hilang sendiri.
public class AwanAsap : MonoBehaviour
{
    float radius, sisa, waktuTidur, durasiTidur, biayaDetik;
    SumberBaterai baterai;
    Action<string> lapor;
    AudioClip suaraTidur;
    ParticleSystem asap;
    float timerCek;
    bool berakhir;
    readonly Dictionary<StalkerAI, float> paparan = new Dictionary<StalkerAI, float>();

    static Texture2D teksturAsap;
    public float Sisa { get { return sisa; } }
    public bool Aktif { get { return !berakhir; } }

    public static AwanAsap Buat(Vector3 posisi, float radius, float durasi, float waktuTidur, float durasiTidur,
                                float biayaDetik, SumberBaterai baterai, Action<string> lapor, AudioClip suaraTidur)
    {
        var go = new GameObject("Awan Asap Kimia");
        go.transform.position = posisi;
        var a = go.AddComponent<AwanAsap>();
        a.radius = radius; a.sisa = durasi; a.waktuTidur = waktuTidur; a.durasiTidur = durasiTidur;
        a.biayaDetik = biayaDetik; a.baterai = baterai; a.lapor = lapor; a.suaraTidur = suaraTidur;
        a.BuatPartikel();
        return a;
    }

    void Update()
    {
        if (berakhir) return;

        sisa -= Time.deltaTime;
        baterai.Kurangi(biayaDetik * Time.deltaTime);   // FR-28

        if (baterai.Habis)                              // FR-27
        {
            lapor?.Invoke("Baterai habis, asap berhenti");
            Akhiri();
            return;
        }
        if (sisa <= 0f)
        {
            Akhiri();
            return;
        }

        timerCek -= Time.deltaTime;
        if (timerCek <= 0f)
        {
            timerCek = 0.2f;
            CekStalker(0.2f);
        }
    }

    void CekStalker(float dt)
    {
        var semua = UnityEngine.Object.FindObjectsByType<StalkerAI>(FindObjectsSortMode.None);

        foreach (var s in semua)
        {
            if (s.Tertidur) { paparan.Remove(s); continue; }

            Vector3 d = s.transform.position - transform.position;
            float selisihY = Mathf.Abs(d.y);
            d.y = 0f;
            bool didalam = d.magnitude <= radius && selisihY <= 3.5f;

            paparan.TryGetValue(s, out float p);
            if (didalam) p += dt;
            else p = Mathf.Max(0f, p - dt * 0.5f);
            paparan[s] = p;
          //  Debug.Log("[Asap] jarak=" + d.magnitude.ToString("F1") + "/" + radius + "  dY=" + selisihY.ToString("F1")
          //+ "  paparan=" + p.ToString("F2") + "/" + waktuTidur + "  didalam=" + didalam);

            if (p >= waktuTidur)
            {
                paparan[s] = 0f;
                s.Tidur(durasiTidur);
                if (s.Tertidur)
                {
                    lapor?.Invoke("Stalker tertidur");
                    if (suaraTidur != null) AudioSource.PlayClipAtPoint(suaraTidur, s.transform.position);
                }
            }
        }
    }

    void Akhiri()
    {
        berakhir = true;
        if (asap != null)
        {
            var em = asap.emission;
            em.enabled = false;        // partikel yang ada memudar sendiri
        }
        Destroy(gameObject, 5f);
    }

    // ---------- tampilan asap (tanpa aset, dibuat lewat kode) ----------

    void BuatPartikel()
    {
        asap = gameObject.AddComponent<ParticleSystem>();
        asap.Stop();

        var main = asap.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 4.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.7f, radius * 1.1f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.78f, 0.85f, 0.8f, 0.45f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        var em = asap.emission;
        em.rateOverTime = 50f;

        var sh = asap.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = radius * 0.75f;

        var warna = asap.colorOverLifetime;
        warna.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        warna.color = g;

        var ukuran = asap.sizeOverLifetime;
        ukuran.enabled = true;
        ukuran.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.3f));

        var r = asap.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var mat = new Material(shader);
        mat.mainTexture = TeksturAsap();
        r.material = mat;
        r.sortingFudge = 2f;

        asap.Play();
    }

    static Texture2D TeksturAsap()
    {
        if (teksturAsap != null) return teksturAsap;
        const int n = 64;
        teksturAsap = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3f - 2f * a);
                teksturAsap.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        teksturAsap.Apply();
        teksturAsap.wrapMode = TextureWrapMode.Clamp;
        return teksturAsap;
    }
}