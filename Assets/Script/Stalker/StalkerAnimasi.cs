using UnityEngine;
using UnityEngine.AI;

// Menggerakkan Animator Stalker dari NavMeshAgent dan StalkerAI.
[RequireComponent(typeof(NavMeshAgent))]
public class StalkerAnimasi : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] float redam = 0.1f;

    static readonly int Kecepatan = Animator.StringToHash("Kecepatan");
    static readonly int Tangkap = Animator.StringToHash("Tangkap");

    NavMeshAgent agent;
    StalkerAI ai;
    bool tangkapDimainkan;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<StalkerAI>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;   // gerak maju diatur NavMeshAgent
    }

    void Update()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        float v = (ai != null && ai.Tertidur) ? 0f : agent.velocity.magnitude;
        animator.SetFloat(Kecepatan, v, redam, Time.deltaTime);

        if (ai != null && ai.StateSekarang == StalkerAI.State.Catch && !tangkapDimainkan)
        {
            tangkapDimainkan = true;
            animator.SetTrigger(Tangkap);
        }
    }
}