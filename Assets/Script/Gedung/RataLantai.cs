using UnityEngine;

// Pasang di prefab tempat sembunyi. Dasar prefab diratakan ke lantai tepat di bawahnya.
public class RataLantai : MonoBehaviour
{
    public float naik = 0f;   // naikkan sedikit bila perlu (meter)

    void Start() { Ratakan(); }

    [ContextMenu("Ratakan")]
    public void Ratakan()
    {
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);

        var asal = new Vector3(b.center.x, b.max.y + 0.3f, b.center.z);
        var hits = Physics.RaycastAll(asal, Vector3.down, b.size.y + 6f, ~0, QueryTriggerInteraction.Ignore);

        float jarakTerdekat = float.MaxValue, yLantai = float.NaN;
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;   // abaikan collider lemari sendiri
            if (h.distance < jarakTerdekat) { jarakTerdekat = h.distance; yLantai = h.point.y; }
        }
        if (float.IsNaN(yLantai)) return;

        transform.position += Vector3.up * (yLantai - b.min.y + naik);
    }
}