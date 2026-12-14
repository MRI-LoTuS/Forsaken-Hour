using System.Collections.Generic;
using UnityEngine;

// Satu slot ruangan. Anak-anaknya adalah varian tata letak. Satu varian aktif tiap run.
public class RuangSlot : MonoBehaviour
{
    public string namaRuang = "Ruang";
    public GameObject[] varian;

    public int Terpilih { get; private set; }

    void Reset() { IsiVarian(); }

    [ContextMenu("Isi Varian dari Anak")]
    public void IsiVarian()
    {
        var daftar = new List<GameObject>();
        foreach (Transform t in transform) daftar.Add(t.gameObject);
        varian = daftar.ToArray();
    }

    public void Pilih(System.Random acak)
    {
        if (varian == null || varian.Length == 0) IsiVarian();
        if (varian.Length == 0) return;

        Terpilih = acak.Next(varian.Length);
        for (int i = 0; i < varian.Length; i++)
            if (varian[i] != null) varian[i].SetActive(i == Terpilih);
    }
}