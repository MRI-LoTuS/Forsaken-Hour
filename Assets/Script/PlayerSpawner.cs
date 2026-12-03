using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    public Transform spawnPoint;   // cadangan jika prodi tidak punya titik awal

    void Start()
    {
        CharacterController controller = GetComponent<CharacterController>();

        if (GameSession.ProdiAktif == null) GameSession.MulaiRun();

        Transform titik = spawnPoint;
        if (GameSession.ProdiAktif != null)
        {
            var khusus = TitikAwalProdi.Cari(GameSession.ProdiAktif.id);
            if (khusus != null) titik = khusus;
        }

        if (controller != null && titik != null)
            transform.SetPositionAndRotation(titik.position, titik.rotation);

        if (controller != null)
            controller.enabled = true;
    }
}