using UnityEngine;

public class SinarItem : MonoBehaviour
{
    public Color warna = new Color(0.3f, 0.9f, 1f);
    public float jangkauan = 7f;
    public float intensitas = 2f;
    public float kecepatanDenyut = 2f;

    Light cahaya;

    void Start()
    {
        GameObject o = new GameObject("Sinar");
        o.transform.SetParent(transform, false);
        o.transform.localPosition = Vector3.up * 0.5f;

        cahaya = o.AddComponent<Light>();
        cahaya.type = LightType.Point;
        cahaya.color = warna;
        cahaya.range = jangkauan;
        cahaya.intensity = intensitas;
        cahaya.shadows = LightShadows.None;
    }

    void Update()
    {
        if (cahaya == null) return;
        cahaya.intensity = intensitas * (0.6f + 0.4f * Mathf.Sin(Time.time * kecepatanDenyut));
    }
}