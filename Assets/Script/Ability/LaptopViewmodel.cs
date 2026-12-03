using System;
using System.Collections;
using UnityEngine;

// Model laptop di depan kamera pemain (anak kamera, posisi lokal 0, rotasi 0).
// Klip: Angkat, Buka, Diam, Ketik, Pindah, Tutup, Turun.
// Buka() memberi tahu lewat callback saat layar sudah menyala, Tutup() saat laptop selesai menutup.
public class LaptopViewmodel : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] RuntimeAnimatorController controller;   // cadangan jika Animator kosong
    [SerializeField] Renderer rendererTutup;

    Material matLayar;
    Coroutine alur;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (animator != null && animator.runtimeAnimatorController == null && controller != null)
            animator.runtimeAnimatorController = controller;
        if (animator == null || animator.runtimeAnimatorController == null)
            Debug.LogError("[Laptop] Animator Controller kosong di LaptopViewmodel. Jalankan menu Siapkan Prefab lagi.");

        if (rendererTutup != null)
            foreach (var m in rendererTutup.materials)
                if (m.name.StartsWith("Layar_Laptop")) matLayar = m;
        gameObject.SetActive(false);
    }

    float Panjang(string nama)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return 0.5f;
        foreach (var k in animator.runtimeAnimatorController.animationClips)
            if (k.name == nama) return k.length;
        return 0.5f;
    }

    void Putar(string nama, float campur = 0.05f)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        animator.CrossFadeInFixedTime(nama, campur, 0, 0f);
    }

    // Angkat, buka tutup, layar menyala. saatLayarHidup dipanggil sedikit sebelum animasi buka selesai.
    public void Buka(RenderTexture layar, Action saatLayarHidup)
    {
        gameObject.SetActive(true);
        AturLayar(null);
        if (alur != null) StopCoroutine(alur);
        alur = StartCoroutine(AlurBuka(layar, saatLayarHidup));
    }

    IEnumerator AlurBuka(RenderTexture layar, Action saatLayarHidup)
    {
        Putar("Angkat", 0f);
        yield return new WaitForSeconds(Panjang("Angkat"));
        Putar("Buka", 0f);
        float buka = Panjang("Buka");
        yield return new WaitForSeconds(buka * 0.3f);
        AturLayar(layar);                              // layar menyala saat tutup hampir terbuka
        yield return new WaitForSeconds(buka * 0.35f);
        if (saatLayarHidup != null) saatLayarHidup();  // tampilan CCTV layar penuh dimulai
        yield return new WaitForSeconds(buka * 0.35f);
        Putar("Diam");
    }

    // Tutup laptop. saatSelesai dipanggil setelah klip Tutup selesai; laptop lalu turun sendiri.
    public void Tutup(Action saatSelesai)
    {
        if (alur != null) StopCoroutine(alur);
        alur = StartCoroutine(AlurTutup(saatSelesai));
    }

    IEnumerator AlurTutup(Action saatSelesai)
    {
        Putar("Tutup", 0.03f);
        float t = Panjang("Tutup");
        yield return new WaitForSeconds(t * 0.15f);
        AturLayar(null);
        yield return new WaitForSeconds(t * 0.85f);
        if (saatSelesai != null) saatSelesai();        // pemain bisa bergerak lagi
        Putar("Turun", 0f);
        yield return new WaitForSeconds(Panjang("Turun"));
        gameObject.SetActive(false);
    }

    void AturLayar(RenderTexture rt)
    {
        if (matLayar == null) return;
        if (rt != null)
        {
            matLayar.EnableKeyword("_EMISSION");
            matLayar.SetTexture("_EmissionMap", rt);
            matLayar.SetColor("_EmissionColor", Color.white * 1.1f);
        }
        else
        {
            matLayar.SetColor("_EmissionColor", Color.black);
        }
    }
}