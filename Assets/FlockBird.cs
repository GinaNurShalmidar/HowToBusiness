using UnityEngine;

public class FlockBird : MonoBehaviour
{
    [HideInInspector] public FlockManager mymanager;
    public float speed;

    [Header("Rintangan (kosongkan kalau tidak perlu)")]
    public LayerMask obstacleMask;
    public float obstacleDistance = 10f;

    [Header("Animator (opsional)")]
    public Animator animator;
    public float animSpeedMultiplier = 0.15f;

    Vector3 flockDir;
    float timerFlock;

    void Start()
    {
        speed = Random.Range(mymanager.minSpeed, mymanager.maxSpeed);
        flockDir = transform.forward;
        timerFlock = Random.value * 0.2f;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, Random.value);
        }
    }

    void Update()
    {
        // 1. aturan flock dihitung tiap ~0.15 detik
        timerFlock -= Time.deltaTime;
        if (timerFlock <= 0f)
        {
            HitungFlock();
            timerFlock = 0.15f + Random.value * 0.1f;
        }

        // 2. goal dihitung SETIAP frame
        Vector3 keGoal = (mymanager.goalpos - transform.position).normalized;
        Vector3 desired = flockDir + keGoal * mymanager.goalWeight;

        // 3. jangan terlalu rendah
        if (transform.position.y < mymanager.minHeight)
            desired += Vector3.up * 3f;

        // 4. hindari rintangan (hanya kalau mask diisi)
        if (obstacleMask.value != 0 &&
            Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, obstacleDistance, obstacleMask))
        {
            desired += hit.normal * 4f;
        }

        // 5. belok & maju
        if (desired.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(desired.normalized),
                mymanager.rotationSpeed * Time.deltaTime);
        }
        transform.Translate(0, 0, speed * Time.deltaTime);

        if (animator != null)
            animator.speed = Mathf.Max(0.1f, speed * animSpeedMultiplier);
    }

    void HitungFlock()
    {
        Vector3 center = Vector3.zero, avoid = Vector3.zero, align = Vector3.zero;
        float groupSpeed = 0f;
        int n = 0;

        foreach (FlockBird o in mymanager.allBirds)
        {
            if (o == null || o == this) continue;
            float d = Vector3.Distance(o.transform.position, transform.position);
            if (d > mymanager.neighDistance) continue;

            center += o.transform.position;
            align += o.transform.forward;
            groupSpeed += o.speed;
            n++;

            if (d < mymanager.avoidDistance && d > 0.001f)
                avoid += (transform.position - o.transform.position) / d;
        }

        if (n == 0) { flockDir = Vector3.zero; return; }

        center /= n;
        flockDir =
            (center - transform.position).normalized * mymanager.cohesionWeight +
            avoid.normalized * mymanager.separationWeight +
            align.normalized * mymanager.alignmentWeight;

        speed = Mathf.Clamp(Mathf.Lerp(speed, groupSpeed / n, 0.1f), mymanager.minSpeed, mymanager.maxSpeed);
    }

    void OnDrawGizmosSelected()
    {
        if (mymanager == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, mymanager.goalpos);
    }
}