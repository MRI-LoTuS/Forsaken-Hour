using UnityEngine;

// Di build rilis hanya peringatan dan error yang dicatat. Di Editor dan Development Build semua log tetap tampil.
public static class SenyapkanLog
{
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Mulai()
    {
        Debug.unityLogger.filterLogType = LogType.Warning;
    }
#endif
}