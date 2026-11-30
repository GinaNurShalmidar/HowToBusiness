using UnityEngine;
using UnityEngine.AI;

public class GroupManager : MonoBehaviour
{
    public GameObject prefabNPC;
    [Range(4, 5)] public int jumlahNPC = 5;
    public float spawnRadius = 2f;
    public Transform[] waypoints;
    public float jarakTerima = 3f;   // jarak dianggap sudah sampai waypoint

    [HideInInspector] public GroupMember[] members;
    int waypointIndex;
    bool selesai;

    void Start()
    {
        members = new GroupMember[jumlahNPC];
        for (int i = 0; i < jumlahNPC; i++)
        {
            Vector2 r = Random.insideUnitCircle * spawnRadius;
            Vector3 pos = transform.position + new Vector3(r.x, 0, r.y);

            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 20f, NavMesh.AllAreas))
                pos = hit.position;

            GameObject go = Instantiate(prefabNPC, pos, Quaternion.identity);
            members[i] = go.GetComponent<GroupMember>();
            members[i].manager = this;
        }
    }

    void Update()
    {
        if (selesai || waypoints.Length == 0) return;

        Vector3 center = GetGroupCenter();
        transform.position = new Vector3(center.x, transform.position.y, center.z);

        Vector3 target = waypoints[waypointIndex].position;
        float jarak = Vector3.Distance(
            new Vector3(center.x, 0, center.z),
            new Vector3(target.x, 0, target.z));

        if (jarak < jarakTerima)
        {
            // sudah di waypoint terakhir -> hancurkan grup
            if (waypointIndex >= waypoints.Length - 1)
            {
                selesai = true;
                DestroyGroup();
                return;
            }
            waypointIndex++;
        }
    }

    void DestroyGroup()
    {
        foreach (var m in members)
        {
            if (m != null) Destroy(m.gameObject);
        }
        Destroy(gameObject); // hapus manager juga (hapus baris ini jika manager mau dipakai lagi)
    }

    public Vector3 CurrentGoal()
    {
        return waypoints.Length > 0 ? waypoints[waypointIndex].position : transform.position;
    }

    public Vector3 GetGroupCenter()
    {
        Vector3 c = Vector3.zero;
        int n = 0;
        foreach (var m in members)
        {
            if (m == null) continue;
            c += m.transform.position;
            n++;
        }
        return n > 0 ? c / n : transform.position;
    }
}