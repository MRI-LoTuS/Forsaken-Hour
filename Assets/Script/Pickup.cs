using UnityEngine;

public enum JenisKhusus { Tidak, Komponen, Blueprint }

public class Pickup : MonoBehaviour
{
    public string namaItem = "baterai";
    public bool adalahKunci = false;
    public JenisKhusus khusus = JenisKhusus.Tidak;
}