using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

public static class PasangPintuLabter
{
    [MenuItem("Forsaken Hour/Gedung/Pasang Pintu Labter")]
    static void Jalan()
    {
        var root = Selection.activeTransform;
        if (root == null)
        {
            EditorUtility.DisplayDialog("Pintu Labter", "Pilih dulu objek Labter di Hierarchy.", "OK");
            return;
        }

        var daun = new List<Transform>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Daun_Labter_") && t.GetComponent<MeshFilter>() != null)
                daun.Add(t);

        int baru = 0, ganda = 0, lewat = 0;
        var tabel = new Dictionary<string, Transform>();

        foreach (var d in daun)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(d.gameObject))
            {
                EditorUtility.DisplayDialog("Pintu Labter",
                    "Labter masih prefab instance.\nKlik kanan objek Labter, pilih Prefab > Unpack Completely, lalu jalankan lagi.", "OK");
                return;
            }

            // bersihkan sisa alat lama pada daun
            var lamaPintu = d.GetComponent<Pintu>(); if (lamaPintu != null) Undo.DestroyObjectImmediate(lamaPintu);
            var lamaBox = d.GetComponent<BoxCollider>(); if (lamaBox != null) Undo.DestroyObjectImmediate(lamaBox);
            var lamaNav = d.GetComponent<NavMeshModifier>(); if (lamaNav != null) Undo.DestroyObjectImmediate(lamaNav);

            Transform engsel;
            if (d.parent != null && d.parent.name.StartsWith("Engsel_"))
            {
                engsel = d.parent;
                lewat++;
            }
            else
            {
                var go = new GameObject("Engsel_" + d.name);
                Undo.RegisterCreatedObjectUndo(go, "Pasang Pintu Labter");
                engsel = go.transform;
                engsel.SetParent(d.parent, false);
                engsel.position = d.position;                 // titik engsel = pivot daun
                engsel.rotation = d.parent != null ? d.parent.rotation : Quaternion.identity; // sumbu Y tegak
                engsel.localScale = Vector3.one;
                Undo.SetTransformParent(d, engsel, "Pasang Pintu Labter");
            }

            // collider pada induk engsel (supaya ikut berputar dan terbaca Interactor)
            var mf = d.GetComponent<MeshFilter>();
            var mb = mf.sharedMesh.bounds;
            var toEngsel = engsel.worldToLocalMatrix * d.localToWorldMatrix;
            bool ada = false; Bounds lb = new Bounds();
            for (int i = 0; i < 8; i++)
            {
                var e = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                var p = toEngsel.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, e));
                if (!ada) { lb = new Bounds(p, Vector3.zero); ada = true; } else lb.Encapsulate(p);
            }

            var box = engsel.GetComponent<BoxCollider>();
            if (box == null) box = Undo.AddComponent<BoxCollider>(engsel.gameObject);
            box.center = lb.center; box.size = lb.size;

            var nav = engsel.GetComponent<NavMeshModifier>();
            if (nav == null) nav = Undo.AddComponent<NavMeshModifier>(engsel.gameObject);
            nav.ignoreFromBuild = true;

            var pintu = engsel.GetComponent<Pintu>();
            if (pintu == null) { pintu = Undo.AddComponent<Pintu>(engsel.gameObject); baru++; }
            var so = new SerializedObject(pintu);
            var pe = so.FindProperty("engsel");
            if (pe != null) pe.objectReferenceValue = engsel;
            so.ApplyModifiedProperties();

            tabel[d.name] = engsel;
        }

        // pasangkan daun A dan B: pertama lewat nama, lalu lewat jarak
        int jumlahA = 0, jumlahB = 0;
        var daftarA = new List<Transform>();
        var daftarB = new List<Transform>();
        foreach (var kv in tabel)
        {
            string n = kv.Key;
            int pos = n.LastIndexOf('_');
            string akhir = pos >= 0 ? n.Substring(pos + 1) : "";
            // buang akhiran seperti " (1)" atau ".001"
            int ekor = akhir.IndexOfAny(new[] { ' ', '.' });
            if (ekor >= 0) akhir = akhir.Substring(0, ekor);
            if (akhir == "A") { daftarA.Add(kv.Value); jumlahA++; }
            else if (akhir == "B") { daftarB.Add(kv.Value); jumlahB++; }
        }

        float maksJarak = 2.5f * Mathf.Max(1f, root.lossyScale.x);
        var terpasang = new HashSet<Transform>();
        foreach (var a in daftarA)
        {
            Transform terbaik = null; float jarakTerbaik = maksJarak;
            var ca = a.GetComponent<BoxCollider>().bounds.center;
            foreach (var b in daftarB)
            {
                if (terpasang.Contains(b)) continue;
                float j = Vector3.Distance(ca, b.GetComponent<BoxCollider>().bounds.center);
                if (j < jarakTerbaik) { jarakTerbaik = j; terbaik = b; }
            }
            if (terbaik == null) continue;
            terpasang.Add(terbaik);
            Pasang(a, terbaik);
            Pasang(terbaik, a);
            ganda++;
        }
        Debug.Log("[PintuLabter] Daun berakhiran A: " + jumlahA + ", berakhiran B: " + jumlahB);

        Debug.Log("[PintuLabter] " + daun.Count + " daun diperiksa, " + baru + " Pintu baru, "
                  + lewat + " sudah punya Engsel, " + ganda + " pasang pintu ganda.");
    }

    static void Pasang(Transform dari, Transform ke)
    {
        var p = dari.GetComponent<Pintu>();
        if (p == null) return;
        var so = new SerializedObject(p);
        var pp = so.FindProperty("pasangan");
        if (pp != null) pp.objectReferenceValue = ke.GetComponent<Pintu>();
        so.ApplyModifiedProperties();
    }
}