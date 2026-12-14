using UnityEngine;

// Satu titik kandidat CCTV. Taruh sebagai objek kosong di gedung (anak dari wadah CctvPengatur).
// Kamera dan model baru dibuat bila titik ini terpilih oleh CctvPengatur (FR-24).
public class CctvTitik : MonoBehaviour
{
    [SerializeField] string namaLokasi = "Lorong";
    [SerializeField] float fov = 80f;
    [SerializeField] float sudutSapu = 25f;        // kamera menoleh kiri-kanan seperti CCTV asli
    [SerializeField] float kecepatanSapu = 0.4f;
    [SerializeField] GameObject prefabModel;       // opsional, kosong = kotak kecil

    Camera kam;
    Quaternion rotasiDasar;
    GameObject lampuIndikator;
    bool aktif;
    bool ditonton;

    public string NamaLokasi { get { return namaLokasi; } }
    public bool Aktif { get { return aktif; } }
    public Camera Kamera { get { return kam; } }

    public void Aktifkan()
    {
        if (aktif) return;
        aktif = true;
        rotasiDasar = transform.rotation;

        // model fisik
        GameObject model;
        if (prefabModel != null)
        {
            model = Instantiate(prefabModel, transform.position, transform.rotation, transform);
        }
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(model.GetComponent<Collider>());
            model.transform.SetParent(transform, false);
            model.transform.localScale = new Vector3(0.25f, 0.2f, 0.45f);
            model.GetComponent<Renderer>().material.color = new Color(0.1f, 0.1f, 0.12f);

            lampuIndikator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(lampuIndikator.GetComponent<Collider>());
            lampuIndikator.transform.SetParent(transform, false);
            lampuIndikator.transform.localPosition = new Vector3(0f, 0.08f, 0.2f);
            lampuIndikator.transform.localScale = Vector3.one * 0.06f;
            lampuIndikator.GetComponent<Renderer>().material.color = Color.red;
        }

        // kamera, mati sampai ditonton
        var go = new GameObject("Kamera CCTV");
        go.transform.SetParent(transform, false);
        kam = go.AddComponent<Camera>();
        kam.fieldOfView = fov;
        kam.nearClipPlane = 0.1f;
        kam.depth = -20f;
        kam.enabled = false;
    }

    public void Tonton(RenderTexture rt)
    {
        if (!aktif) return;
        ditonton = true;
        kam.targetTexture = rt;
        kam.enabled = true;
    }

    public void Berhenti()
    {
        ditonton = false;
        if (kam == null) return;
        kam.enabled = false;
        kam.targetTexture = null;
    }

    void Update()
    {
        if (!aktif) return;

        if (ditonton)
        {
            float sudut = Mathf.Sin(Time.time * kecepatanSapu * Mathf.PI * 2f * 0.25f) * sudutSapu;
            transform.rotation = rotasiDasar * Quaternion.Euler(0f, sudut, 0f);
        }

        // lampu merah berkedip
        if (lampuIndikator != null)
            lampuIndikator.SetActive(((int)(Time.time * 1.2f) % 2) == 0);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f);
        Gizmos.DrawWireCube(transform.position, new Vector3(0.25f, 0.2f, 0.45f));
        Gizmos.DrawRay(transform.position, transform.forward * 1.5f);
    }
}