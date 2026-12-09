using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Pasang di objek kasur. Tekan Triangle (PS) / Y (Xbox) / F di dekatnya.
// Syarat: uang harian tercapai DAN goal email selesai.
public class BedInteractable : MonoBehaviour
{
    [Header("Deteksi")]
    public Transform player;
    public float interactRadius = 2.5f;
    public GameObject prompt;

    [Header("Syarat Tidur")]
    public string idGoalUang = "UangHarian";
    public bool wajibUang = true;
    public bool wajibEmail = true;
    public GameObject panelUangKurang;     // pesan: "Kumpulkan $300 dulu hari ini!"
    public GameObject panelEmailBelum;     // pesan: "Selesaikan email dulu!"
    public float durasiPesan = 2.5f;

    [Header("Tidur")]
    public float jamBangun = 6f;
    public float fadeDuration = 0.6f;
    public float holdBlack = 0.5f;
    public CanvasGroup fadeGroup;

    InputAction sleepAction;
    bool dekat, sedangTidur;
    Coroutine pesanRoutine;

    void Awake()
    {
        if (player == null)
        {
            var pc = FindObjectOfType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        sleepAction = new InputAction("Tidur", InputActionType.Button);
        sleepAction.AddBinding("<Gamepad>/buttonNorth");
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

        var gm = GoalManager.Instance;
        if (gm != null)
        {
            if (wajibUang && !gm.IsSelesai(idGoalUang))
            {
                TampilkanPesan(panelUangKurang);
                return;
            }
            if (wajibEmail && !gm.EmailTerbuka)
            {
                TampilkanPesan(panelEmailBelum);
                return;
            }
        }

        StartCoroutine(TidurRoutine());
    }

    void TampilkanPesan(GameObject panel)
    {
        if (panel == null) return;
        if (pesanRoutine != null) StopCoroutine(pesanRoutine);
        if (panelUangKurang != null) panelUangKurang.SetActive(false);
        if (panelEmailBelum != null) panelEmailBelum.SetActive(false);
        pesanRoutine = StartCoroutine(PesanRoutine(panel));
    }

    IEnumerator PesanRoutine(GameObject panel)
    {
        panel.SetActive(true);
        yield return new WaitForSeconds(durasiPesan);
        panel.SetActive(false);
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