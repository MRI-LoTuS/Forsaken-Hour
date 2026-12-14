using System.Collections.Generic;
using UnityEngine;

// Area beracun. Pasang pada objek dengan Collider (Box atau Sphere). Collider otomatis jadi trigger.
[RequireComponent(typeof(Collider))]
public class ZonaKontaminasi : MonoBehaviour
{
    public static readonly List<ZonaKontaminasi> Semua = new List<ZonaKontaminasi>();

    public float lajuPerDetik = 4f;

    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    void OnEnable() { Semua.Add(this); }
    void OnDisable() { Semua.Remove(this); }

    public bool Berisi(Vector3 titik)
    {
        if (col == null) return false;
        return (col.ClosestPoint(titik) - titik).sqrMagnitude < 0.0001f;
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<Collider>();
        if (c == null) return;
        Gizmos.color = new Color(0.4f, 0.6f, 0.1f, 0.35f);
        Gizmos.DrawCube(c.bounds.center, c.bounds.size);
    }
}