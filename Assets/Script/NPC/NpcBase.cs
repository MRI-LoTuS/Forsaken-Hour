using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public abstract class NpcBase : MonoBehaviour
{
    public string namaNpc = "NPC";
    public float jarak = 3f;
    public float sudutHadap = 60f;
    public InputActionReference aksiInteraksi;   // opsional. Kosong = tombol E

    protected Transform pemain;
    bool bicara;
    bool punyaPrompt;

    protected abstract void Mulai();

    void OnDisable() { SetPrompt(false); }

    protected virtual void Update()
    {
        if (pemain == null)
        {
            var c = Camera.main;
            if (c == null) { SetPrompt(false); return; }
            pemain = c.transform;
        }

        if (bicara)
        {
            SetPrompt(false);
            Hadap();
            if (!DialogUI.Terbuka) bicara = false;
            return;
        }

        if (DialogUI.Terbuka || Inventory.terbuka || PauseMenu.isPaused || ForsakenClock.selesai
            || TangkapManager.selesai || PemainSembunyi.Bersembunyi) { SetPrompt(false); return; }

        Vector3 ke = (transform.position + Vector3.up * transform.lossyScale.y) - pemain.position;
        if (ke.magnitude > jarak || Vector3.Angle(pemain.forward, ke) > sudutHadap)
        {
            SetPrompt(false);
            return;
        }

        SetPrompt(true);
        if (Dipencet())
        {
            bicara = true;
            Mulai();
        }
    }

    void SetPrompt(bool ya)
    {
        if (ya)
        {
            HudData.PromptNpc = "[" + Tombol() + "] Bicara dengan " + namaNpc;
            punyaPrompt = true;
        }
        else if (punyaPrompt)
        {
            HudData.PromptNpc = "";
            punyaPrompt = false;
        }
    }

    bool Dipencet()
    {
        if (aksiInteraksi != null && aksiInteraksi.action != null)
        {
            if (!aksiInteraksi.action.enabled) aksiInteraksi.action.Enable();
            return aksiInteraksi.action.WasPressedThisFrame();
        }
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }

    void Hadap()
    {
        Vector3 d = pemain.position - transform.position;
        d.y = 0;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 5f * Time.unscaledDeltaTime);
    }

    string Tombol()
    {
        if (aksiInteraksi != null && aksiInteraksi.action != null)
        {
            string s = aksiInteraksi.action.GetBindingDisplayString();
            if (!string.IsNullOrEmpty(s)) return s;
        }
        return "E";
    }
}