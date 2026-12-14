using UnityEngine;

public enum JenisTitik { Kunci, Item, Sembunyi }

// Penanda titik acak. Letakkan sebagai objek kosong di dalam varian ruangan atau cangkang gedung.
public class TitikAcak : MonoBehaviour
{
    public JenisTitik jenis;

    void OnDrawGizmos()
    {
        switch (jenis)
        {
            case JenisTitik.Kunci: Gizmos.color = Color.yellow; break;
            case JenisTitik.Item: Gizmos.color = Color.cyan; break;
            default: Gizmos.color = Color.green; break;
        }
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}