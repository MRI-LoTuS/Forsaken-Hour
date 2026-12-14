using UnityEngine;

// Gerak idle sederhana untuk model tanpa tulang: napas (skala Y) dan goyang kecil.
// Pasang di objek MODEL (anak dari root NPC), bukan di root. Root diputar oleh NpcBase.
public class IdleSederhana : MonoBehaviour
{
    [SerializeField] float napas = 0.012f;
    [SerializeField] float kecepatanNapas = 1.4f;
    [SerializeField] float goyang = 1.2f;          // derajat
    [SerializeField] float kecepatanGoyang = 0.7f;

    Vector3 skalaAwal;
    Quaternion rotAwal;
    float fase;

    void Start()
    {
        if (transform.parent == null)
            Debug.LogWarning("IdleSederhana: pasang di objek model (anak), bukan di root " + name);

        skalaAwal = transform.localScale;
        rotAwal = transform.localRotation;
        fase = Random.value * 10f;
    }

    void Update()
    {
        float t = Time.time + fase;
        float s = 1f + Mathf.Sin(t * kecepatanNapas) * napas;
        transform.localScale = new Vector3(skalaAwal.x, skalaAwal.y * s, skalaAwal.z);
        transform.localRotation = rotAwal * Quaternion.Euler(0f, 0f, Mathf.Sin(t * kecepatanGoyang) * goyang);
    }
}