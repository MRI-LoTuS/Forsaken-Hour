using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

// Menggerakkan Animator tubuh pemain dari CharacterController dan playerMovement.
// Tubuh disembunyikan dari kamera pemain (first person), tetapi tetap terlihat oleh kamera lain (CCTV).
[RequireComponent(typeof(CharacterController))]
public class PemainAnimasi : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] Transform model;
    [SerializeField] Camera kameraPemain;                    // kosong = Camera.main
    [SerializeField] string namaLayerBadan = "BadanPemain";
    [SerializeField] Transform arahPandang;                  // opsional

    static readonly int HashKecepatan = Animator.StringToHash("Kecepatan");
    static readonly int HashJongkok = Animator.StringToHash("Jongkok");

    CharacterController cc;
    playerMovement gerak;
    int layerBadan = -1;
    float timerPaksa;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        gerak = GetComponent<playerMovement>();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            if (model == null) model = animator.transform;
        }

        layerBadan = LayerMask.NameToLayer(namaLayerBadan);
        SembunyikanBadan();
    }

    void OnEnable()
    {
        SembunyikanBadan();
        RenderPipelineManager.beginCameraRendering += SaatKameraMerender;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= SaatKameraMerender;
    }
    void Start() { SembunyikanBadan(); }

    void Update()
    {
        // Periksa ulang tiap 0,5 detik, supaya badan tetap tersembunyi
        // walau kamera baru siap setelah scene dimuat.
        timerPaksa -= Time.unscaledDeltaTime;
        if (timerPaksa <= 0f)
        {
            timerPaksa = 0.5f;
            SembunyikanBadan();
        }

        if (animator != null)
        {
            Vector3 v = cc.velocity;
            v.y = 0f;
            animator.SetFloat(HashKecepatan, v.magnitude, 0.1f, Time.deltaTime);
            animator.SetBool(HashJongkok, gerak != null && gerak.Jongkok);
        }

        // Kaki model selalu di dasar CharacterController, juga saat jongkok
        if (model != null)
            model.localPosition = new Vector3(0f, cc.center.y - cc.height * 0.5f, 0f);
    }

    void SaatKameraMerender(ScriptableRenderContext konteks, Camera k)
    {
        if (layerBadan < 0) return;
        if (k.cameraType != CameraType.Game) return;   // Scene view tetap melihat badan
        if (k.targetTexture != null) return;           // kamera CCTV tetap melihat badan
        k.cullingMask &= ~(1 << layerBadan);
    }

    void LateUpdate()
    {
        if (model == null) return;

        Transform arah = CariArahPandang();
        if (arah == null) return;

        Quaternion tujuan = Quaternion.Euler(0f, arah.eulerAngles.y, 0f);
        model.rotation = Quaternion.RotateTowards(model.rotation, tujuan, 540f * Time.deltaTime);
    }

    // ---------- Sembunyikan badan dari kamera ----------

    void SembunyikanBadan()
    {
        if (model == null) return;

        if (layerBadan >= 0)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (t.gameObject.layer != layerBadan) t.gameObject.layer = layerBadan;

            // Pastikan semua renderer milik badan ini ikut pindah layer,
            // juga yang tidak berada di bawah 'model'.
            if (animator != null)
            {
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    // Hanya renderer yang Animator terdekatnya adalah Animator badan pemain.
                    // Viewmodel ability tidak ikut.
                    if (r.GetComponentInParent<Animator>(true) == animator
                        && r.gameObject.layer != layerBadan)
                        r.gameObject.layer = layerBadan;
                }
            }

            SembunyikanDi(kameraPemain);
            SembunyikanDi(Camera.main);
            var brain = AmbilBrain();
            if (brain != null) SembunyikanDi(brain.OutputCamera);
        }
        else
        {
            // Layer belum dibuat: tubuh tidak terlihat, tetapi bayangannya tetap ada
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                    r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }

    void SembunyikanDi(Camera k)
    {
        if (k == null) return;
        k.cullingMask &= ~(1 << layerBadan);
    }

    // ---------- Arah pandang (Cinemachine) ----------

    static CinemachineBrain AmbilBrain()
    {
        return CinemachineBrain.ActiveBrainCount > 0 ? CinemachineBrain.GetActiveBrain(0) : null;
    }

    Transform CariArahPandang()
    {
        if (arahPandang != null) return arahPandang;

        var brain = AmbilBrain();
        if (brain != null)
        {
            var vc = brain.ActiveVirtualCamera as Component;
            if (vc != null) return vc.transform;
            return brain.transform;
        }

        if (Camera.main != null) return Camera.main.transform;
        return null;
    }


    [ContextMenu("Debug Kamera dan Badan")]
    void DebugKamera()
    {
        foreach (var c in Camera.allCameras)
            Debug.Log("[Kamera] " + c.name
                + " depth=" + c.depth
                + " badanTersembunyi=" + ((c.cullingMask & (1 << layerBadan)) == 0)
                + " keTexture=" + (c.targetTexture != null));

        int salah = 0;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            if (r.gameObject.layer != layerBadan)
            {
                salah++;
                Debug.Log("[Badan] bukan layer badan: " + r.name
                    + " layer=" + LayerMask.LayerToName(r.gameObject.layer));
            }
        Debug.Log("[Badan] renderer di luar layer badan: " + salah);
    }
}