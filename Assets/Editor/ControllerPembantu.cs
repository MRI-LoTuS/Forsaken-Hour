using System.Linq;
using UnityEditor;
using UnityEditor.Animations;

public static class ControllerPembantu
{
    // Pakai controller yang sudah ada (ID tetap), atau buat baru bila belum ada.
    public static AnimatorController Ambil(string jalur)
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(jalur);
        if (c == null) return AnimatorController.CreateAnimatorControllerAtPath(jalur);

        var sm = c.layers[0].stateMachine;
        foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state);
        foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);
        foreach (var p in c.parameters.ToArray()) c.RemoveParameter(p);
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(jalur).OfType<BlendTree>().ToArray())
            UnityEngine.Object.DestroyImmediate(o, true);
        return c;
    }
}