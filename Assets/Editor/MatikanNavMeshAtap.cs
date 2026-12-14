using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

public static class MatikanNavMeshAtap
{
    [MenuItem("Forsaken Hour/Gedung/Matikan NavMesh di Atap Labter")]
    static void Jalan()
    {
        var root = Selection.activeTransform;
        if (root == null)
        {
            EditorUtility.DisplayDialog("Atap Labter", "Pilih dulu objek Labter di Hierarchy.", "OK");
            return;
        }

        int n = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.GetComponent<MeshFilter>() == null) continue;
            string nama = t.name;
            bool atap = nama.Contains("Atap") || nama.StartsWith("Plafon");
            if (!atap) continue;

            var m = t.GetComponent<NavMeshModifier>();
            if (m == null) m = Undo.AddComponent<NavMeshModifier>(t.gameObject);
            m.overrideArea = true;
            m.area = 1;                 // 1 = Not Walkable
            EditorUtility.SetDirty(m);
            n++;
        }
        Debug.Log("[AtapLabter] " + n + " objek atap ditandai Not Walkable.");
    }
}