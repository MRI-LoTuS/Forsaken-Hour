using System.Collections.Generic;
using UnityEngine;

// Pasang pada benda berkolider dan berRigidbody (kaleng, buku, vas, lampu meja).
// Jika memakai MeshCollider, centang Convex.
[RequireComponent(typeof(Rigidbody))]
public class ObjekJatuh : MonoBehaviour
{
    public static readonly List<ObjekJatuh> Semua = new List<ObjekJatuh>();

    public float radiusSuara = 14f;
    public float dorongan = 2f;
    public AudioClip klipBenturan;      // opsional

    Rigidbody rb;
    bool sudah;
    bool berbunyi;

    public bool Siap { get { return !sudah; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
    }

    void OnEnable() { Semua.Add(this); }
    void OnDisable() { Semua.Remove(this); }

    public void Jatuhkan()
    {
        if (sudah) return;
        sudah = true;
        rb.isKinematic = false;
        rb.AddForce(Random.onUnitSphere * dorongan, ForceMode.Impulse);
        rb.AddTorque(Random.onUnitSphere * dorongan, ForceMode.Impulse);
    }

    void OnCollisionEnter(Collision c)
    {
        if (!sudah || berbunyi) return;
        if (c.relativeVelocity.magnitude < 1f) return;

        berbunyi = true;
        Kebisingan.Buat(transform.position, radiusSuara);   // Stalker mendengar ini
        if (klipBenturan != null) AudioSource.PlayClipAtPoint(klipBenturan, transform.position, 1f);
        Subtitle.Tampil("[Benda jatuh]");
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.3f);
    }
}