using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Pasang di objek kasur. Tekan Triangle (PS) / Y (Xbox) / F di dekatnya
// -> layar menggelap -> hari berikutnya mulai jam 06:00.
public class BedInteractable : MonoBehaviour
{
    [Header("Deteksi")]
    public Transform player;              // kosong = otomatis cari PlayerController
    public float interactRadius = 2.5f;
    public GameObject prompt;             // opsional: teks "Tekan ? untuk tidur"

    [Header("Tidur")]
    public float jamBangun = 6f;          // harus sama dengan startHour di DayManager
    public float fadeDuration = 0.6f;
    public float holdBlack = 0.5f;
    public CanvasGroup fadeGroup;         // Image hitam fullscreen + CanvasGroup

    InputAction sleepAction;
    bool dekat, sedangTidur;

    void Awake()
    {
        if (player == null)
        {
            var pc = FindObjectOfType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        sleepAction = new InputAction("Tidur", InputActionType.Button);
        sleepAction.AddBinding("<Gamepad>/buttonNorth");   // Triangle PS / Y Xbox
        sleepAction.AddBinding("<Keyboard>/f");
    }

    void OnEnable()
    {
        sleepAction.Enable();
        sleepAction.performed += OnSleep;
    }

    void OnDisable()
    {
        sleepAction.performed -= OnSleep;
        sleepAction.Disable();
    }

    void Update()
    {
        if (player == null) return;

        dekat = (player.position - transform.position).sqrMagnitude
                <= interactRadius * interactRadius;

        if (prompt != null) prompt.SetActive(dekat && !sedangTidur);
    }

    void OnSleep(InputAction.CallbackContext ctx)
    {
        if (!dekat || sedangTidur) return;
        StartCoroutine(TidurRoutine());
    }

    IEnumerator TidurRoutine()
    {
        sedangTidur = true;
        if (prompt != null) prompt.SetActive(false);

        yield return Fade(0f, 1f, fadeDuration);

        if (DayManager.instance != null)
            DayManager.instance.Tidur(jamBangun);

        yield return new WaitForSeconds(holdBlack);

        yield return Fade(1f, 0f, fadeDuration);

        sedangTidur = false;
    }

    IEnumerator Fade(float from, float to, float dur)
    {
        if (fadeGroup == null) yield break;

        fadeGroup.blocksRaycasts = to > 0.5f;
        float t = 0f;

        while (t < dur)
        {
            t += Time.deltaTime;
            fadeGroup.alpha = Mathf.Lerp(from, to, t / dur);
            yield return null;
        }

        fadeGroup.alpha = to;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
