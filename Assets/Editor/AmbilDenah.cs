using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Membuat gambar denah (garis dinding putih di latar biru) dari mesh scene untuk satu lantai.
public class AmbilDenah : EditorWindow
{
    DenahGedung denah;
    int lantaiKe;
    bool potongManual;
    float potongY;
    float tinggiMinimalObjek = 2.5f;   // objek lebih pendek (perabot) diabaikan
    int tinggiPiksel = 1024;

    // dipakai saat menggambar
    Vector3 batasMin;
    float lebarDunia, tinggiDunia;
    int w, h;

    [MenuItem("Tools/Ambil Denah")]
    static void Buka() { GetWindow<AmbilDenah>("Ambil Denah"); }

    void OnGUI()
    {
        denah = (DenahGedung)EditorGUILayout.ObjectField("Denah Gedung", denah, typeof(DenahGedung), true);
        if (denah == null || !denah.Valid)
        {
            EditorGUILayout.HelpBox("Pilih objek DenahGedung yang pojoknya sudah diisi.", MessageType.Info);
            return;
        }
        if (denah.JumlahLantai == 0)
        {
            EditorGUILayout.HelpBox("Tambahkan elemen di array Lantai dulu.", MessageType.Info);
            return;
        }

        lantaiKe = EditorGUILayout.IntSlider("Lantai ke", lantaiKe, 0, denah.JumlahLantai - 1);
        DenahLantai l = denah.LantaiKe(lantaiKe);

        potongManual = EditorGUILayout.Toggle("Atur tinggi potong sendiri", potongManual);
        float potong;
        if (potongManual)
        {
            potongY = EditorGUILayout.FloatField("Tinggi potong (Y)", potongY);
            potong = potongY;
        }
        else
        {
            potong = (l.yMin + l.yMax) * 0.5f;
            EditorGUILayout.LabelField("Tinggi potong (Y)", potong.ToString("0.00"));
        }

        tinggiMinimalObjek = EditorGUILayout.FloatField("Tinggi minimal objek", tinggiMinimalObjek);
        tinggiPiksel = EditorGUILayout.IntField("Tinggi gambar (piksel)", tinggiPiksel);

        if (GUILayout.Button("Ambil denah lantai ini")) Ambil(l, potong);
    }

    void Ambil(DenahLantai l, float potong)
    {
        Vector3 a = denah.BatasMin, b = denah.BatasMax;
        batasMin = a;
        lebarDunia = b.x - a.x;
        tinggiDunia = b.z - a.z;
        if (Mathf.Approximately(lebarDunia, 0f) || Mathf.Approximately(tinggiDunia, 0f))
        {
            Debug.LogError("AmbilDenah: kedua pojok berada di titik yang sama");
            return;
        }

        h = Mathf.Max(64, tinggiPiksel);
        w = Mathf.Max(64, Mathf.RoundToInt(h * Mathf.Abs(lebarDunia / tinggiDunia)));

        var px = new Color32[w * h];
        var latar = new Color32(29, 58, 92, 255);
        var garis = new Color32(226, 236, 247, 255);
        for (int i = 0; i < px.Length; i++) px[i] = latar;

        int segmen = 0;
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
            if (mr.bounds.size.y < tinggiMinimalObjek) continue;
            if (potong < mr.bounds.min.y || potong > mr.bounds.max.y) continue;

            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            Mesh m = mf.sharedMesh;
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            Matrix4x4 mat = mr.transform.localToWorldMatrix;
            for (int i = 0; i < v.Length; i++) v[i] = mat.MultiplyPoint3x4(v[i]);

            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 p0 = v[t[i]], p1 = v[t[i + 1]], p2 = v[t[i + 2]];
                Vector3 titik1 = default, titik2 = default, r;
                int n = 0;

                if (Potong(p0, p1, potong, out r)) { titik1 = r; n++; }
                if (Potong(p1, p2, potong, out r)) { if (n == 0) titik1 = r; else titik2 = r; n++; }
                if (Potong(p2, p0, potong, out r)) { if (n == 0) titik1 = r; else if (n == 1) titik2 = r; n++; }

                if (n == 2)
                {
                    Garis(px, KePiksel(titik1), KePiksel(titik2), garis);
                    segmen++;
                }
            }
        }

        if (segmen == 0)
        {
            EditorUtility.DisplayDialog("Ambil Denah",
                "Tidak ada dinding yang terdeteksi.\n\nCoba: turunkan 'Tinggi minimal objek', atur 'Tinggi potong' ke tinggi dada di lantai itu, " +
                "dan pastikan model punya MeshRenderer. Kalau ada error soal Read/Write, centang 'Read/Write' di import settings FBX.", "OK");
            return;
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        DestroyImmediate(tex);

        string nama = l.nama.Replace(' ', '_');
        string folder = "Assets/Art/UI/Denah";
        Directory.CreateDirectory(Application.dataPath + "/Art/UI/Denah");
        string path = folder + "/Denah_" + denah.gameObject.scene.name + "_" + nama + ".png";
        File.WriteAllBytes(path, png);
        AssetDatabase.ImportAsset(path);

        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }

        var hasil = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var so = new SerializedObject(denah);
        var elemen = so.FindProperty("lantai").GetArrayElementAtIndex(lantaiKe);
        elemen.FindPropertyRelative("gambar").objectReferenceValue = hasil;
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(denah.gameObject.scene);

        Debug.Log("Denah dibuat: " + path + " (" + segmen + " garis)");
        EditorGUIUtility.PingObject(hasil);
    }

    // titik potong sisi p-q dengan bidang y; false bila sisi tidak memotong
    static bool Potong(Vector3 p, Vector3 q, float y, out Vector3 hasil)
    {
        hasil = default;
        if ((p.y - y) * (q.y - y) >= 0f) return false;
        float t = (y - p.y) / (q.y - p.y);
        hasil = p + (q - p) * t;
        return true;
    }

    Vector2Int KePiksel(Vector3 p)
    {
        float u = (p.x - batasMin.x) / lebarDunia;
        float v = (p.z - batasMin.z) / tinggiDunia;
        return new Vector2Int(Mathf.RoundToInt(u * (w - 1)), Mathf.RoundToInt(v * (h - 1)));
    }

    void Garis(Color32[] px, Vector2Int p, Vector2Int q, Color32 c)
    {
        // lewati garis yang seluruhnya di luar gambar
        if ((p.x < 0 && q.x < 0) || (p.x >= w && q.x >= w) || (p.y < 0 && q.y < 0) || (p.y >= h && q.y >= h)) return;

        int dx = Mathf.Abs(q.x - p.x), dy = -Mathf.Abs(q.y - p.y);
        int sx = p.x < q.x ? 1 : -1, sy = p.y < q.y ? 1 : -1;
        int err = dx + dy;
        int x = p.x, y = p.y;

        while (true)
        {
            Titik(px, x, y, c); Titik(px, x + 1, y, c); Titik(px, x, y + 1, c); Titik(px, x + 1, y + 1, c);
            if (x == q.x && y == q.y) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x += sx; }
            if (e2 <= dx) { err += dx; y += sy; }
        }
    }

    void Titik(Color32[] px, int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return;
        px[y * w + x] = c;
    }
}