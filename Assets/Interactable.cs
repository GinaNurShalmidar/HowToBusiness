using UnityEngine;
using UnityEngine.Events;
using static Interactable;

// Pasang di NPC / objek yang bisa diajak berinteraksi.
// Saat interaksi, NPC dan player sama-sama wave.
public class Interactable : MonoBehaviour, IInteractable
{

    public interface IInteractable
    {
        void BeginInteract(Transform player);
        void EndInteract();
    }

    public Animator npcAnimator;               // kosong = otomatis cari di child
    public string waveTriggerName = "Wave";    // nama parameter Trigger di Animator
    public bool facePlayer = true;

    public UnityEvent onInteractStart;
    public UnityEvent onInteractEnd;

    void Awake()
    {
        if (npcAnimator == null) npcAnimator = GetComponentInChildren<Animator>();
    }

    public void BeginInteract(Transform player)
    {
        if (facePlayer)
        {
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir);
        }

        // NPC wave
        if (npcAnimator) npcAnimator.SetTrigger(waveTriggerName);

        // Player wave
        var playerAnim = player.GetComponentInChildren<Animator>();
        if (playerAnim) playerAnim.SetTrigger(waveTriggerName);

        onInteractStart?.Invoke();
    }

    public void EndInteract()
    {
        onInteractEnd?.Invoke();
    }
}