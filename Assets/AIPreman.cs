using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Preman: lari ke titik serang, menyerang selama attackDuration detik, lalu hilang.
// Bisa diusir (hilang langsung) saat player menekan F di dekatnya.
// Animator butuh 1 parameter Bool bernama "IsRunning" dengan state idle & run.
[RequireComponent(typeof(NavMeshAgent))]
public class AIPreman : MonoBehaviour
{
    public static readonly List<AIPreman> Active = new List<AIPreman>();


    public float runSpeed = 6f;
    public float stopDistance = 0.3f;
    public float turnSpeed = 8f;
    public float attackDuration = 5f;   // lama menyerang setelah tiba (diisi oleh ThugRaidManager)
    public Animator animator;           // kosong = otomatis cari

    NavMeshAgent agent;
    Transform lookTarget;
    System.Action<AIPreman> onArrived;
    System.Action<AIPreman, bool> onFinished;   // bool = true kalau diusir player
    bool arrived, finished, hasDestination, warned;
    float startTime, attackTimer;

    
    static readonly int RunHash = Animator.StringToHash("IsRunning");
    static readonly int AttackHash = Animator.StringToHash("IsAttacking");

    public bool HasArrived => arrived;
    public float AttackTimeLeft => Mathf.Max(0f, attackDuration - attackTimer);

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    public void Init(Vector3 destination, Transform lookAt,
                     System.Action<AIPreman> arrivedCallback,
                     System.Action<AIPreman, bool> finishedCallback)
    {
        lookTarget = lookAt;
        onArrived = arrivedCallback;
        onFinished = finishedCallback;

        // Kalau belum di atas NavMesh, coba pindahkan ke titik NavMesh terdekat
        if (!agent.isOnNavMesh &&
            NavMesh.SamplePosition(transform.position, out var hit, 5f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning("[ThugAI] " + name + " tidak berada di NavMesh. Pindahkan SpawnPreman ke area biru, " +
                             "dan cek Agent Type di NavMeshAgent sama dengan yang di-bake.", this);
            return;
        }

        agent.speed = runSpeed;
        agent.stoppingDistance = stopDistance;
        agent.isStopped = false;

        hasDestination = agent.SetDestination(destination);
        startTime = Time.time;

        if (!hasDestination)
            Debug.LogWarning("[ThugAI] SetDestination gagal untuk " + name +
                             ". Titik serang kemungkinan di luar NavMesh.", this);
    }

    void Update()
    {
        if (finished) return;

        bool running = !arrived && agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.1f;
        if (animator)
        {
            animator.SetBool(RunHash, running);
            animator.SetBool(AttackHash, arrived);
        }

        if (arrived)
        {
            FaceTarget();
            TickAttack();
            return;
        }
        if (!hasDestination || !agent.isOnNavMesh || agent.pathPending) return;

        if (agent.pathStatus == NavMeshPathStatus.PathInvalid ||
            (!agent.hasPath && Time.time - startTime > 1f))
        {
            Warn("[ThugAI] " + name + " tidak punya jalur ke titik serang. Pastikan titik serang di atas NavMesh " +
                 "dan tersambung dengan area spawn.");
            return;
        }

        if (agent.pathStatus == NavMeshPathStatus.PathPartial)
            Warn("[ThugAI] " + name + " hanya mendapat jalur sebagian. Ada celah NavMesh antara spawn dan lapak.");

        if (agent.hasPath && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            arrived = true;
            attackTimer = 0f;
            agent.ResetPath();
            onArrived?.Invoke(this);
        }
    }

    void TickAttack()
    {
        // Waktu serangan ikut berhenti saat game dijeda (panel ganti hari / dialog)
        var dm = DayManager.instance;
        if (dm != null && (dm.isPaused || EffectKetik.WaktuBerhenti)) return;

        attackTimer += Time.deltaTime;
        if (attackTimer >= attackDuration) Finish(false);
    }

    public void Repel() { Finish(true); }

    void Finish(bool repelled)
    {
        if (finished) return;
        finished = true;
        onFinished?.Invoke(this, repelled);
        Destroy(gameObject);
    }

    // Dipanggil PlayerController saat menekan F. true = ada preman yang diusir.
    public static bool TryRepelNearest(Vector3 position, float radius)
    {
        AIPreman best = null;
        float bestSqr = radius * radius;

        foreach (var t in Active)
        {
            if (t == null || t.finished) continue;
            float d = (t.transform.position - position).sqrMagnitude;
            if (d <= bestSqr) { bestSqr = d; best = t; }
        }

        if (best == null) return false;
        best.Repel();
        return true;
    }

    void FaceTarget()
    {
        if (lookTarget == null) return;
        Vector3 dir = lookTarget.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
    }

    void Warn(string msg)
    {
        if (warned) return;
        warned = true;
        Debug.LogWarning(msg, this);
    }
}