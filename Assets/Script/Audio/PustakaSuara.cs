using System.Collections.Generic;
using UnityEngine;

// Daftar semua klip suara. Dicari lewat nama file (tanpa .ogg).
public class PustakaSuara : ScriptableObject
{
    public string[] nama;
    public AudioClip[] klip;

    Dictionary<string, AudioClip> kamus;
    Dictionary<string, List<AudioClip>> cacheAwalan = new Dictionary<string, List<AudioClip>>();

    void Isi()
    {
        kamus = new Dictionary<string, AudioClip>();
        if (nama == null || klip == null) return;
        for (int i = 0; i < nama.Length && i < klip.Length; i++)
            if (klip[i] != null) kamus[nama[i]] = klip[i];
    }

    public AudioClip Ambil(string n)
    {
        if (kamus == null) Isi();
        AudioClip k;
        return kamus.TryGetValue(n, out k) ? k : null;
    }

    // Pilih satu klip acak yang namanya diawali teks tertentu.
    // Contoh: "stalker_step_patrol_" memilih antara _01, _02, _03.
    public AudioClip AmbilAcak(string awalan)
    {
        if (kamus == null) Isi();
        List<AudioClip> daftar;
        if (!cacheAwalan.TryGetValue(awalan, out daftar))
        {
            daftar = new List<AudioClip>();
            foreach (var p in kamus)
                if (p.Key.StartsWith(awalan)) daftar.Add(p.Value);
            cacheAwalan[awalan] = daftar;
        }
        if (daftar.Count == 0) return null;
        return daftar[Random.Range(0, daftar.Count)];
    }
}