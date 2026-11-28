using UnityEngine;

// Ability Teknik Elektro: klik kanan = flash yang membuat Stalker di depan terpaku sejenak.
// Panel lampu (mini-game) ada di PanelLampu dan dibuka lewat AbilityElektro.Instance.
public class AbilityElektro : AbilityBase
{
    public static AbilityElektro Instance { get; private set; }

    [Header("Flash (FR-23)")]
    [SerializeField] float radiusFlash = 14f;
    [SerializeField] float sudutFlash = 140f;       // lebar kerucut di depan pemain
    [SerializeField] float durasiTerpaku = 4f;
    [SerializeField] float toleransiTinggi = 4f;    // beda lantai tidak kena
    [SerializeField] LayerMask penghalang = ~0;

    [Header("Efek")]
    [SerializeField] Color warnaFlash = new Color(0.8f, 0.9f, 1f);
    [SerializeField] float lamaEfek = 0.45f;        // GDD: efek reaksi tidak lebih dari sekitar setengah detik

    MiniGameLampu miniGame;
    float waktuFlash = -100f;

    protected override void SaatInisialisasi()
    {
        namaAbility = "Flash";
        Instance = this;

        miniGame = gameObject.AddComponent<MiniGameLampu>();
        miniGame.Atur(pemilik);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void BukaMiniGame(PanelLampu panel)
    {
        if (miniGame != null) miniGame.Buka(panel);
    }

    protected override bool Eksekusi()
    {
        Camera kam = pemilik.Kamera;
        if (kam == null) return false;

        Vector3 asal = kam.transform.position;
        Vector3 maju = kam.transform.forward;
        int kena = 0;

        foreach (var s in Object.FindObjectsByType<StalkerAI>(FindObjectsSortMode.None))
        {
            Vector3 target = s.transform.position + Vector3.up * 1.2f;
            Vector3 arah = target - asal;

            Vector3 datar = arah;
            datar.y = 0f;
            if (datar.magnitude > radiusFlash) continue;
            if (Mathf.Abs(s.transform.position.y - pemilik.Pemain.position.y) > toleransiTinggi) continue;
            if (Vector3.Angle(maju, arah) > sudutFlash * 0.5f) continue;

            // terhalang dinding?
            if (Physics.Linecast(asal, target, out RaycastHit hit, penghalang, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(s.transform)) continue;

            s.Terpaku(durasiTerpaku);
            kena++;
        }

        // kilat cahaya di dunia
        var go = new GameObject("Flash Cahaya");
        go.transform.position = asal;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = warnaFlash;
        l.range = radiusFlash;
        l.intensity = 10f;
        l.shadows = LightShadows.None;
        Destroy(go, lamaEfek);

        waktuFlash = Time.unscaledTime;
        pemilik.Pesan(kena > 0 ? "Flash mengenai " + kena + " musuh" : "Flash tidak mengenai apa pun");
        return true;
    }

    // kilat putih di layar
    void OnGUI()
    {
        float t = (Time.unscaledTime - waktuFlash) / lamaEfek;
        if (t < 0f || t >= 1f) return;

        Color lama = GUI.color;
        GUI.color = new Color(warnaFlash.r, warnaFlash.g, warnaFlash.b, 1f - t);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = lama;
    }
}