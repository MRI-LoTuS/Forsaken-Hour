using UnityEngine;

// FR-12: titik awal (starting room) per prodi. Letakkan satu objek kosong di depan lab tiap prodi.
public class TitikAwalProdi : MonoBehaviour
{
    public string idProdi;   // sama dengan id di ProdiData: dkv, informatika, kimia, mesin, arsitek, elektro

    public static Transform Cari(string id)
    {
        foreach (var t in FindObjectsByType<TitikAwalProdi>(FindObjectsSortMode.None))
            if (t.idProdi == id) return t.transform;
        return null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.4f);
        Gizmos.DrawRay(transform.position + Vector3.up * 0.9f, transform.forward * 1.2f);
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2f, "Awal: " + idProdi);
#endif
    }
}