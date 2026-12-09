using DialogueEditor;
using UnityEngine;
using UnityEngine.Events;
using static Interactable;

// Untuk NPC yang berjalan lewat waypoint dan bisa diajak dialog.
// Tidak ada wave. Saat dialog mulai: NPC berhenti dan berputar menghadap player.
// Saat dialog selesai: NPC lanjut jalan.
public class NPCDialogueTalker : MonoBehaviour, IInteractable
{
    public WaypointWalk walker;          // kosong = otomatis cari
    public float turnSpeed = 6f;

    public UnityEvent onDialogueStart;   // opsional: sambungkan ke Dialogue Editor
    public UnityEvent onDialogueEnd;

    Transform facingTarget;
    bool talking;

    void Awake()
    {
        if (walker == null) walker = GetComponent<WaypointWalk>();
    }

    // Dipanggil PlayerController saat tekan F (lewat BeginInteract)
    public void BeginInteract(Transform player)
    {
        if (talking) return;
        talking = true;
        facingTarget = player;

        if (walker != null) walker.PauseForTalk();
        onDialogueStart?.Invoke();
    }

    // Dipanggil PlayerController.EndTalk() atau event "dialog selesai"
    public void EndInteract()
    {
        if (!talking) return;
        talking = false;
        facingTarget = null;

        if (walker != null) walker.ResumeAfterTalk();
        onDialogueEnd?.Invoke();
    }

    void Update()
    {
        if (!talking || facingTarget == null) return;

        Vector3 dir = facingTarget.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(dir),
            turnSpeed * Time.deltaTime);
    }

    
}