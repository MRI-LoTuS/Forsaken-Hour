using UnityEngine;

[CreateAssetMenu(fileName = "Prodi_", menuName ="Forsaken Hour/Prodi")]
public class ProdiData : ScriptableObject
{
    public string id;
    public string namaTampil;
    [TextArea] public string deskripsi;
    public string namaAbility;
    [TextArea] public string deskripsiAbility;
    public Sprite ikon;
    public bool terbukaAwal;
    public int hargaUnlock = 500;
    public GameObject abilityPrefab;
    public int levelSyarat;
    public string ruangAwal;
    [Header("Tampilan Pilih Prodi")]
    public string infoAbility;                    // contoh: KLIK KANAN  ·  COOLDOWN 25 DETIK
    [Range(0f, 1f)] public float statKontrol = 0.5f;
    [Range(0f, 1f)] public float statUtilitas = 0.5f;
    [Range(0f, 1f)] public float statStealth = 0.5f;
    [Range(0f, 1f)] public float statKerumitan = 0.5f;
}