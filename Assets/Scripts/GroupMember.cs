using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class GroupMember : MonoBehaviour
{
    public GroupManager manager;
    public float minSpeed = 1.2f, maxSpeed = 1.8f;
    public float separationDistance = 1.2f;
    public float cohesionWeight = 1f;
    public float goalWeight = 1.5f;
    public float separationWeight = 2f;
    public float updateInterval = 0.2f;

    NavMeshAgent agent;
    Animator anim;
    float timer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        agent.speed = Random.Range(minSpeed, maxSpeed);
        timer = Random.Range(0f, updateInterval);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = updateInterval;
            UpdateTarget();
        }

        if (anim != null)
            anim.SetFloat("Speed", agent.velocity.magnitude);
    }

    void UpdateTarget()
    {
        Vector3 center = manager.GetGroupCenter();
        Vector3 goalDir = (manager.CurrentGoal() - transform.position).normalized;
        Vector3 cohesionDir = (center - transform.position);
        cohesionDir.y = 0;

        Vector3 separation = Vector3.zero;
        foreach (var other in manager.members)
        {
            if (other == null || other == this) continue;
            float d = Vector3.Distance(transform.position, other.transform.position);
            if (d < separationDistance)
                separation += (transform.position - other.transform.position) / Mathf.Max(d, 0.1f);
        }

        Vector3 desired = goalDir * goalWeight
                        + cohesionDir.normalized * cohesionWeight
                        + separation * separationWeight;
        desired.y = 0;

        Vector3 destination = transform.position + desired.normalized * 3f;

        if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }
}