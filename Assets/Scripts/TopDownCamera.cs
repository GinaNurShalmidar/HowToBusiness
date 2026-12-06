using UnityEngine;

// Kamera dari atas, sudut miring, mengikuti player (gaya GTA Chinatown Wars)
public class TopDownCamera : MonoBehaviour
{
    public Transform target;
    public PlayerController player;   // opsional, untuk zoom saat ngobrol

    [Header("Posisi")]
    public float height = 16f;        // tinggi kamera
    public float distance = 8f;       // jarak mundur dari player
    public float pitch = 60f;         // sudut miring (90 = lurus ke bawah)
    public float yaw = 0f;            // putar kamera (45 = isometrik)

    [Header("Smooth & Zoom")]
    public float smoothTime = 0.2f;
    public float talkZoom = 0.6f;     // 0.6 = lebih dekat saat ngobrol
    public float zoomSpeed = 4f;

    [Header("Getar (diatur oleh ThugRaidManager)")]
    public float shakeIntensity = 0f; // 0 = tidak bergetar

    Vector3 velocity;
    Vector3 basePos;
    bool initialized;
    float currentZoom = 1f;

    void LateUpdate()
    {
        if (target == null) return;

        float targetZoom = (player != null && player.IsTalking) ? talkZoom : 1f;
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, zoomSpeed * Time.deltaTime);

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
}