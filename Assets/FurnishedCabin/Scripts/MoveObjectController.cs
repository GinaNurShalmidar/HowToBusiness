using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Pintu otomatis: terbuka saat player atau NPC masuk area trigger,
// menutup lagi kalau semuanya sudah keluar. Tanpa kamera, raycast, atau tombol.
public class MoveObjectController : MonoBehaviour
{
    [Header("Siapa yang membuka pintu")]
    [Tooltip("Objek dengan tag ini membuka pintu. Tambahkan tag NPC kalau perlu.")]
    public string[] tagPembuka = { "Player", "NPC" };
    [Tooltip("Hidup = objek yang punya NavMeshAgent (NPC/preman/pelanggan) juga membuka pintu.")]
    public bool navMeshAgentJugaMembuka = true;

    [Header("Opsional")]
    [Tooltip("Jeda sebelum pintu menutup setelah semua orang keluar (detik).")]
    public float delayTutup = 0.3f;

    private Animator anim;
    private int objectNumber = 1;
    private string animBoolNameNum;
    private const string animBoolName = "isOpen_Obj_";

    // Semua yang sedang berada di dalam trigger
    private readonly HashSet<Collider> penghuni = new HashSet<Collider>();
    private readonly List<Collider> buang = new List<Collider>();

    private bool terbuka;
    private float timerTutup;

    void Start()
    {
        anim = GetComponent<Animator>();
        if (anim == null)
        {
            Debug.LogError("[MoveObjectController] Animator tidak ditemukan di " + name, this);
            enabled = false;
            return;
        }

        // MoveableObject biasanya ada di child (daun pintu)
        MoveableObject mo = GetComponentInChildren<MoveableObject>();
        if (mo == null) mo = GetComponentInParent<MoveableObject>();
        if (mo != null) objectNumber = mo.objectNumber;

        animBoolNameNum = animBoolName + objectNumber;
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsPembuka(other)) penghuni.Add(other);
    }

    void OnTriggerExit(Collider other)
    {
        penghuni.Remove(other);
    }

    void Update()
    {
        BersihkanPenghuni();

        bool adaOrang = penghuni.Count > 0;

        if (adaOrang)
        {
            timerTutup = delayTutup;
            if (!terbuka) SetPintu(true);
        }
        else if (terbuka)
        {
            timerTutup -= Time.deltaTime;
            if (timerTutup <= 0f) SetPintu(false);
        }
    }

    // Buang collider yang sudah dihancurkan / dimatikan (NPC hilang saat di dalam trigger)
    private void BersihkanPenghuni()
    {
        if (penghuni.Count == 0) return;

        buang.Clear();
        foreach (Collider c in penghuni)
        {
            if (c == null || !c.enabled || !c.gameObject.activeInHierarchy)
                buang.Add(c);
        }
        foreach (Collider c in buang) penghuni.Remove(c);
    }

    private void SetPintu(bool buka)
    {
        terbuka = buka;
        anim.enabled = true;
        anim.SetBool(animBoolNameNum, buka);
    }

    private bool IsPembuka(Collider other)
    {
        if (other == null || other.isTrigger) return false;

        GameObject root = other.attachedRigidbody != null
            ? other.attachedRigidbody.gameObject
            : other.transform.root.gameObject;

        foreach (string t in tagPembuka)
        {
            if (string.IsNullOrEmpty(t)) continue;
            if (other.CompareTag(t) || root.CompareTag(t)) return true;
        }

        if (navMeshAgentJugaMembuka && other.GetComponentInParent<NavMeshAgent>() != null)
            return true;

        return false;
    }
}