using System.Collections.Generic;
using UnityEngine;

public class FlockManager : MonoBehaviour
{
    [Header("Spawn")]
    public GameObject prefabBurung;
    public int jumlahBurung = 30;
    public Vector3 flyLimit = new Vector3(30, 10, 30);
    public float minHeight = 5f;

    [HideInInspector] public List<FlockBird> allBirds = new List<FlockBird>();

    [Header("Spawn Berulang")]
    public bool spawnBerulang = false;
    public float jedaSpawn = 2f;
    public int maxBurung = 40;
    float timerSpawn;

    [Header("Setting Burung")]
    public float minSpeed = 4f;
    public float maxSpeed = 6f;
    public float neighDistance = 12f;
    public float avoidDistance = 3f;
    public float rotationSpeed = 4f;

    [Header("Bobot Aturan")]
    public float cohesionWeight = 1f;
    public float separationWeight = 1.5f;
    public float alignmentWeight = 0.5f;
    public float goalWeight = 4f;

    [Header("Waypoint")]
    public Transform[] waypoints;
    public bool acakUrutan = false;
    public float jarakGantiWaypoint = 10f;
    public float minWaktuPerWaypoint = 5f;
    public float timeoutWaypoint = 20f;

    [HideInInspector] public Vector3 goalpos;
    int indexWaypoint = 0;
    float timerWaypoint;

    void Start()
    {
        goalpos = (waypoints != null && waypoints.Length > 0 && waypoints[0] != null)
            ? waypoints[0].position : transform.position;

        for (int i = 0; i < jumlahBurung; i++) SpawnBurung();
    }

    void Update()
    {
        UpdateWaypoint();

        if (spawnBerulang && allBirds.Count < maxBurung)
        {
            timerSpawn -= Time.deltaTime;
            if (timerSpawn <= 0f) { SpawnBurung(); timerSpawn = jedaSpawn; }
        }
    }

    void UpdateWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0 || waypoints[indexWaypoint] == null)
        {
            goalpos = transform.position;
            return;
        }

        goalpos = waypoints[indexWaypoint].position;
        timerWaypoint += Time.deltaTime;
        if (allBirds.Count == 0) return;

        Vector3 pusat = Vector3.zero;
        foreach (FlockBird b in allBirds) pusat += b.transform.position;
        pusat /= allBirds.Count;

        bool sampai = Vector3.Distance(pusat, goalpos) < jarakGantiWaypoint;

        if ((sampai && timerWaypoint > minWaktuPerWaypoint) || timerWaypoint > timeoutWaypoint)
        {
            timerWaypoint = 0f;
            indexWaypoint = acakUrutan ? Random.Range(0, waypoints.Length)
                                       : (indexWaypoint + 1) % waypoints.Length;
            Debug.Log("Goal pindah ke waypoint " + indexWaypoint);
        }
    }

    public Vector3 RandomPointInArea()
    {
        Vector3 p = transform.position + new Vector3(
            Random.Range(-flyLimit.x, flyLimit.x),
            Random.Range(-flyLimit.y, flyLimit.y),
            Random.Range(-flyLimit.z, flyLimit.z));
        p.y = Mathf.Max(p.y, minHeight);
        return p;
    }

    public void SpawnBurung()
    {
        GameObject go = Instantiate(prefabBurung, RandomPointInArea(), Random.rotation);
        FlockBird bird = go.GetComponent<FlockBird>();
        bird.mymanager = this;
        allBirds.Add(bird);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, flyLimit * 2);
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(goalpos, 2f);
        if (waypoints == null) return;
        Gizmos.color = Color.green;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawWireSphere(waypoints[i].position, 1.5f);
            Transform n = waypoints[(i + 1) % waypoints.Length];
            if (n != null) Gizmos.DrawLine(waypoints[i].position, n.position);
        }
    }
}