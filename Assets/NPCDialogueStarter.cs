using UnityEngine;
using DialogueEditor;

public class NPCDialogueStarter : MonoBehaviour
{
    public NPCConversation conversation;
    public PlayerController player;   // kosong = otomatis cari

    bool started;

    public void StartDialogue()
    {
        if (conversation == null) return;
        if (player == null) player = FindObjectOfType<PlayerController>();
        ConversationManager.Instance.StartConversation(conversation);
        started = true;
    }

    void Update()
    {
        if (!started) return;

        // Ganti IsConversationActive dengan nama properti yang benar di asetmu
        if (!ConversationManager.Instance.IsConversationActive)
        {
            started = false;
            if (player != null) player.EndTalk();
        }
    }
}