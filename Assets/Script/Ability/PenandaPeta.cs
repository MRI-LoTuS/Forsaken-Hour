using System.Collections.Generic;
using UnityEngine;

// Pasang di objek yang harus muncul di denah (tangga, pintu keluar, ruang aman).
public class PenandaPeta : MonoBehaviour
{
    public static readonly List<PenandaPeta> Semua = new List<PenandaPeta>();

    public string label = "Tangga";
    public Color warna = new Color(0.91f, 0.87f, 0.6f);

    void OnEnable() { Semua.Add(this); }
    void OnDisable() { Semua.Remove(this); }
}