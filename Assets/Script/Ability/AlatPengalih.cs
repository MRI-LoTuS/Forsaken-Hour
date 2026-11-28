using UnityEngine;

public class AlatPengalih : MonoBehaviour
{
    float radius, durasi, interval;
    float timer;

    public void Setel(float r, float d, float i)
    {
        radius = r;
        durasi = d;
        interval = i;
    }

    void Update()
    {
        durasi -= Time.deltaTime;
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            Kebisingan.Buat(transform.position, radius);
            timer = interval;
        }

        if (durasi <= 0f) Destroy(gameObject);
    }
}