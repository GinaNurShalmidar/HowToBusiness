using UnityEngine;
using UnityEngine.Events;

// Pasang di NPC / objek yang bisa diajak bicara
public class Interactable : MonoBehaviour
{
    public Animator npcAnimator;                 // opsional: animasi ngobrol NPC
    public string talkBoolName = "IsTalking";
    [TextArea] public string[] dialogueLines;    // isi dialog (untuk UI nanti)

    public UnityEvent onInteractStart;
    public UnityEvent onInteractEnd;

    public void BeginInteract(Transform player)
    {
        // NPC menghadap player
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);

        if (npcAnimator) npcAnimator.SetBool(talkBoolName, true);
        onInteractStart?.Invoke();
    }

    public void EndInteract()
    {
        if (npcAnimator) npcAnimator.SetBool(talkBoolName, false);
        onInteractEnd?.Invoke();
    }
}