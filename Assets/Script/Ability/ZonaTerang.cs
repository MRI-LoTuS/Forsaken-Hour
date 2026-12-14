using System.Collections.Generic;
using UnityEngine;

// Area terang untuk pemulihan sanity. Dua mode:
// 1) Objek punya Collider: area = collider (kotak, bola, dll).
// 2) Objek punya Light dan tidak punya Collider: area = lingkaran sejauh Range x pengali, dengan batas tinggi.
// Zona hanya dihitung saat objeknya aktif (PanelLampu mengaktifkannya).
public class ZonaTerang : MonoBehaviour
{
    public static readonly List<ZonaTerang> Semua = new List<ZonaTerang>();

    [Header("Mode lampu")]
    [SerializeField, Range(0.3f, 1f)] float pengaliRadius = 0.8f;
    [SerializeField] float tinggiAtas = 3f;      // batas di atas lampu
    [SerializeField] float tinggiBawah = 10f;    // batas di bawah lampu (menjangkau lantai)

    Collider[] kolider;
    Light lampu;

    void Awake()
    {
        kolider = GetComponents<Collider>();
        foreach (var c in kolider) c.isTrigger = true;
        lampu = GetComponent<Light>();
    }

    void OnEnable() { if (!Semua.Contains(this)) Semua.Add(this); }
    void OnDisable() { Semua.Remove(this); }

    public bool Berisi(Vector3 titik)
    {
        if (kolider != null && kolider.Length > 0)
        {
            foreach (var c in kolider)
            {
                if (c == null) continue;
                if ((c.ClosestPoint(titik) - titik).sqrMagnitude < 0.0001f) return true;
            }
            return false;
        }

        if (lampu == null || !lampu.enabled) return false;

        Vector3 d = titik - transform.position;
        if (d.y > tinggiAtas || d.y < -tinggiBawah) return false;
        d.y = 0f;
        return d.magnitude <= lampu.range * pengaliRadius;
    }

    void OnDrawGizmosSelected()
    {
        var l = GetComponent<Light>();
        if (l == null) return;
        Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, l.range * pengaliRadius);
    }
}