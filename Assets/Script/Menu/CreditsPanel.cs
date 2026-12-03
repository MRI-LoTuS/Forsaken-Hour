using UnityEngine;

public class CreditsPanel : MenuPanel
{
    [Header("Isi (bisa diubah di Inspector)")]
    [TextArea(4, 10)]
    [SerializeField]
    string tim =
        "Muh. Indra Anugrah\nGame design, programming, UI/UX, dan integrasi aset\n\n" +
        "Satpam, Penjaga Kantin, dan Ketua BEM\nKarakter NPC fiksi dalam game";

    [TextArea(4, 10)]
    [SerializeField]
    string aset =
        "Unity 6 (URP)\nModel 3D: dibuat di Blender\nFont UI: Inter (SIL Open Font License)\n" +
        "Input System, Cinemachine, AI Navigation\nTextMeshPro";

    [TextArea(4, 10)]
    [SerializeField]
    string terimaKasih =
        "Institut Teknologi Kalimantan\nDosen pembimbing dan rekan kelompok\n" +
        "Semua pemain yang berani menyelesaikan malam di kampus.";

    void OnEnable()
    {
        CreditsUI.Tampil(this, tim, aset, terimaKasih);
    }

    void OnDisable()
    {
        CreditsUI.Sembunyi();
    }

    public void Kembali()
    {
        if (MenuNavigator.Instance != null) MenuNavigator.Instance.Kembali();
    }
}