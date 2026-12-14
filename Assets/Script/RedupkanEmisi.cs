using System.Collections.Generic;
using UnityEngine;

// Mematikan cahaya-sendiri (Emission) material saat game mulai, tanpa mengubah aset.
// Pasang di objek akar model gedung. Material yang namanya ada di daftar "tetapMenyala" tidak disentuh.
public class RedupkanEmisi : MonoBehaviour
{
    [SerializeField] string[] tetapMenyala = { "EXIT", "Exit", "Layar", "Proyektor" };
    [SerializeField, Range(0f, 1f)] float sisa = 0f;   // 0 = mati total, 0.1 = redup sedikit
    [SerializeField] bool catatLog = true;

    static readonly int IdEmisi = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        var mpb = new MaterialPropertyBlock();
        var dimatikan = new HashSet<string>();
        int jumlahRenderer = 0;

        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            var bahan = r.sharedMaterials;
            bool ubah = false;

            for (int i = 0; i < bahan.Length; i++)
            {
                var m = bahan[i];
                if (m == null || !m.HasProperty(IdEmisi)) continue;
                if (!m.IsKeywordEnabled("_EMISSION")) continue;

                Color e = m.GetColor(IdEmisi);
                if (e.maxColorComponent <= 0.001f) continue;
                if (Dikecualikan(m.name)) continue;

                r.GetPropertyBlock(mpb, i);
                mpb.SetColor(IdEmisi, e * sisa);
                r.SetPropertyBlock(mpb, i);
                dimatikan.Add(m.name);
                ubah = true;
            }
            if (ubah) jumlahRenderer++;
        }

        if (catatLog)
            Debug.Log("[Emisi] " + jumlahRenderer + " renderer diredupkan. Material: " + string.Join(", ", dimatikan));
    }

    bool Dikecualikan(string nama)
    {
        foreach (var k in tetapMenyala)
            if (!string.IsNullOrEmpty(k) && nama.Contains(k)) return true;
        return false;
    }
}