using UnityEngine;
using UnityEngine.InputSystem;

// Kamera dari atas, sudut miring, mengikuti player (gaya GTA Chinatown Wars).
// Analog kanan memutar kamera mengelilingi player.
public class TopDownCamera : MonoBehaviour
{
    public Transform target;
    public PlayerController player;   // opsional, untuk zoom saat ngobrol

    [Header("Posisi")]
    public float height = 16f;        // tinggi kamera
    public float distance = 8f;       // jarak mundur dari player
    [Range(10f, 89f)] public float pitch = 60f;   // sudut miring (90 = lurus ke bawah)
    public float yaw = 0f;            // putar kamera (45 = isometrik)

    [Header("Rotasi Analog Kanan")]
    public float rotateSpeed = 140f;  // derajat/detik saat stick didorong penuh
    public float rotateSmooth = 14f;  // makin besar makin responsif
    public float pitchMin = 25f;      // batas bawah kemiringan
    public float pitchMax = 80f;      // batas atas kemiringan
    public bool balikHorizontal = false;
    public bool balikVertikal = false;
    public bool bisaPutarSaatNgobrol = true;
    [Tooltip("Aktifkan untuk tes di Editor pakai mouse (delta mouse).")]
    public bool pakaiMouseDiEditor = true;

    [Header("Smooth & Zoom")]
    public float smoothTime = 0.2f;
    public float talkZoom = 0.6f;     // 0.6 = lebih dekat saat ngobrol
    public float zoomSpeed = 4f;

    [Header("Getar (diatur oleh ThugRaidManager)")]
    public float shakeIntensity = 0f; // 0 = tidak bergetar

    InputAction lookAction;

    Vector3 velocity;
    Vector3 basePos;
    bool initialized;
    float currentZoom = 1f;
    float targetYaw;
    float targetPitch;

    void Awake()
    {
        targetYaw = yaw;
        targetPitch = Mathf.Clamp(pitch, pitchMin, pitchMax);

        lookAction = new InputAction("Look", InputActionType.Value);

        // Analog kanan PS4 / Xbox. Deadzone supaya kamera tidak merayap saat stick netral.
        lookAction.AddBinding("<Gamepad>/rightStick")
                  .WithProcessor("stickDeadzone(min=0.15,max=0.95)");

        if (pakaiMouseDiEditor)
            lookAction.AddBinding("<Mouse>/delta");
    }

    void OnEnable()
    {
        lookAction.Enable();
    }

    void OnDisable()
    {
        lookAction.Disable();
    }

    void LateUpdate()
    {
        if (target == null) return;

        BacaInputRotasi();

        float targetZoom = (player != null && player.IsTalking) ? talkZoom : 1f;
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, zoomSpeed * Time.deltaTime);

        // Smoothing sudut: frame-rate independent, jadi tidak beda rasa di 30 vs 60 fps
        float t = 1f - Mathf.Exp(-rotateSmooth * Time.deltaTime);
        yaw = Mathf.LerpAngle(yaw, targetYaw, t);
        pitch = Mathf.LerpAngle(pitch, targetPitch, t);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, height, -distance);
        Vector3 desired = target.position + offset * currentZoom;

        if (!initialized) { basePos = transform.position; initialized = true; }

        // Posisi dasar dihaluskan terpisah, supaya getaran tidak ikut "tersangkut" di smoothing
        basePos = Vector3.SmoothDamp(basePos, desired, ref velocity, smoothTime);

        Vector3 shake = shakeIntensity > 0f ? Random.insideUnitSphere * shakeIntensity : Vector3.zero;

        transform.position = basePos + shake;
        transform.rotation = rot;   // rotasi tetap, tidak ikut berputar
    }

    void BacaInputRotasi()
    {
        if (!bisaPutarSaatNgobrol && player != null && player.IsTalking) return;

        Vector2 input = lookAction.ReadValue<Vector2>();

        // Delta mouse jauh lebih besar dari stick, jadi diskalakan turun
        float scale = (Gamepad.current != null) ? 1f : 0.15f;

        float x = input.x * (balikHorizontal ? -1f : 1f);
        float y = input.y * (balikVertikal ? -1f : 1f);

        targetYaw += x * rotateSpeed * scale * Time.deltaTime;

        // Vertikal dibuat lebih pelan (0.6x) supaya kemiringan tidak terasa terlalu sensitif
        targetPitch -= y * rotateSpeed * 0.6f * scale * Time.deltaTime;
        targetPitch = Mathf.Clamp(targetPitch, pitchMin, pitchMax);
    }
}
