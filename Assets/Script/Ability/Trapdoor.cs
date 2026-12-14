using UnityEngine;

// Satu ujung trapdoor. Dua ujung saling menunjuk lewat Pasangan.
public class Trapdoor : MonoBehaviour
{
    public Trapdoor pasangan;
    public Vector3 posisiLantai;           // titik di permukaan lantai
    public float radiusSuara = 10f;
    public float offsetPemainCadangan = 3.1f;
    public Color warnaPeta = new Color(1f, 0.6f, 0.2f);

    static float terakhirPakai = -10f;

    Renderer[] rend;
    Collider[] kol;
    PenandaPeta penanda;

    void Awake()
    {
        rend = GetComponentsInChildren<Renderer>(true);
        kol = GetComponentsInChildren<Collider>(true);

        penanda = GetComponent<PenandaPeta>();
        if (penanda == null) penanda = gameObject.AddComponent<PenandaPeta>();
        penanda.warna = warnaPeta;

        Tampilkan(false);
    }

    public void Tampilkan(bool ya)
    {
        if (rend == null) Awake();
        foreach (var r in rend) if (r != null) r.enabled = ya;
        foreach (var c in kol) if (c != null) c.enabled = ya;

        if (penanda != null)
        {
            if (ya) penanda.label = LabelPeta();
            penanda.enabled = ya;      // PenandaPeta mendaftar sendiri saat diaktifkan
        }
    }

    string LabelPeta()
    {
        if (pasangan == null) return "Trapdoor";
        float d = pasangan.posisiLantai.y - posisiLantai.y;
        if (d < -4f) return "Trapdoor turun";
        if (d > 4f) return "Trapdoor naik";
        return "Trapdoor";
    }

    public string TeksPrompt() { return "[F] Masuk trapdoor"; }

    public void Pakai(Transform pemain)
    {
        if (pasangan == null || !TrapdoorPengatur.Terbuka) return;
        if (Time.time - terakhirPakai < 0.6f) return;
        terakhirPakai = Time.time;

        var cc = pemain.GetComponentInParent<CharacterController>();
        Transform akar = cc != null ? cc.transform : pemain.root;

        // Tinggi pivot pemain di atas lantai, diukur saat dipakai
        float offset = offsetPemainCadangan;
        var hits = Physics.RaycastAll(akar.position + Vector3.up * 0.5f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
        float terdekat = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.collider.transform.root == akar.root) continue;
            if (h.collider.GetComponentInParent<Trapdoor>() != null) continue;
            if (h.distance < terdekat) { terdekat = h.distance; offset = akar.position.y - h.point.y; }
        }
        offset = Mathf.Clamp(offset, 0.5f, 6f);

        Vector3 tujuan = pasangan.posisiLantai + Vector3.up * (offset + 0.05f);

        Kebisingan.Buat(akar.position, radiusSuara);
        Kebisingan.Buat(tujuan, radiusSuara);

        if (cc != null) cc.enabled = false;
        akar.position = tujuan;
        if (cc != null) cc.enabled = true;
        Physics.SyncTransforms();
    }
}