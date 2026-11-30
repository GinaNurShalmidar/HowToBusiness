using UnityEngine;

public class CameraZoom : MonoBehaviour
{
    [Header("Referensi Plane (Opsional - untuk batas otomatis)")]
    public Renderer planeRenderer; // Masukkan MeshRenderer dari plane kamu di sini

    [Header("Pengaturan Pan (Geser View)")]
    public float panSpeed = 0.5f;

    [Header("Pengaturan Zoom")]
    public float zoomSpeed = 10f;
    public float minZoom = 4f;
    public float maxZoom = 25f;

    [Header("Pengaturan Rotasi (Putar View)")]
    public float rotationSpeed = 3.0f;

    [Header("Batasan Wilayah Manual (Jika Plane Renderer kosong)")]
    public bool useBounds = true;
    public float minX = -10f;
    public float maxX = 10f;
    public float minZ = -10f;
    public float maxZ = 10f;

    private Camera cam;
    private Vector3 mouseOrigin;
    private bool isPanning;
    private bool isRotating;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            cam = Camera.main;
        }

        // Jika Plane Renderer di-assign, ambil batas otomatis dari ukuran plane tersebut
        if (planeRenderer != null)
        {
            Bounds bounds = planeRenderer.bounds;
            minX = bounds.min.x;
            maxX = bounds.max.x;
            minZ = bounds.min.z;
            maxZ = bounds.max.z;
        }
    }

    void LateUpdate()
    {
        HandlePan();
        HandleRotation();
        HandleZoom();

        if (useBounds)
        {
            ApplyBounds();
        }
    }

    // 1. Geser Kamera (Klik Kanan)
    void HandlePan()
    {
        if (Input.GetMouseButtonDown(1))
        {
            mouseOrigin = Input.mousePosition;
            isPanning = true;
        }

        if (Input.GetMouseButtonUp(1))
        {
            isPanning = false;
        }

        if (isPanning)
        {
            Vector3 pos = cam.ScreenToViewportPoint(Input.mousePosition - mouseOrigin);
            Vector3 move = new Vector3(-pos.x * panSpeed * 10f, 0, -pos.y * panSpeed * 10f);

            transform.Translate(move, Space.Self);
            mouseOrigin = Input.mousePosition;
        }
    }

    // 2. Putar / Rotate Kamera (Klik Tengah / Scroll Click atau Alt + Klik Kiri)
    void HandleRotation()
    {
        if (Input.GetMouseButtonDown(2) || (Input.GetKey(KeyCode.LeftAlt) && Input.GetMouseButtonDown(0)))
        {
            mouseOrigin = Input.mousePosition;
            isRotating = true;
        }

        if (Input.GetMouseButtonUp(2) || (Input.GetKeyUp(KeyCode.LeftAlt) || Input.GetMouseButtonUp(0)))
        {
            isRotating = false;
        }

        if (isRotating)
        {
            Vector3 pos = Input.mousePosition - mouseOrigin;
            float rotationX = pos.x * rotationSpeed * 0.5f;

            transform.Rotate(Vector3.up, rotationX, Space.World);
            mouseOrigin = Input.mousePosition;
        }
    }

    // 3. Zoom In / Out
    void HandleZoom()
    {
        float scrollData = Input.GetAxis("Mouse ScrollWheel");

        if (scrollData != 0.0f)
        {
            if (cam.orthographic)
            {
                cam.orthographicSize -= scrollData * zoomSpeed;
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
            }
            else
            {
                transform.Translate(Vector3.forward * scrollData * zoomSpeed, Space.Self);

                Vector3 pos = transform.position;
                pos.y = Mathf.Clamp(pos.y, minZoom, maxZoom);
                transform.position = pos;
            }
        }
    }

    // Batasi posisi kamera agar tertahan pas di dalam tepi plane
    void ApplyBounds()
    {
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
        transform.position = pos;
    }
}