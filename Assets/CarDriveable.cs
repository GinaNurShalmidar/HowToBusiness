using UnityEngine;
using UnityEngine.InputSystem;

// Dekati mobil, tekan F / Segitiga -> player nonaktif, kamera ikut mobil, mobil bisa dikendarai.
// Tekan F / Segitiga lagi -> player muncul di samping mobil.
[RequireComponent(typeof(Rigidbody))]
public class CarDriveable : MonoBehaviour
{
    [Header("Referensi")]
    public GameObject player;            // kosong = otomatis cari PlayerController
    public TopDownCamera cam;            // kosong = otomatis cari
    public GameObject prompt;            // opsional: teks "Tekan F untuk mengemudi"

    [Header("Interaksi")]
    public float enterRadius = 3f;
    public Vector3 exitOffset = new Vector3(2f, 0f, 0f);   // posisi turun relatif mobil

    [Header("Mengemudi")]
    public float maxSpeed = 14f;
    public float maxReverseSpeed = 5f;
    public float acceleration = 10f;
    public float brakeForce = 16f;
    public float turnSpeed = 90f;        // derajat per detik

    Rigidbody rb;
    InputAction moveAction, enterAction;
    Transform oldCamTarget;
    Transform playerT;
    bool driving, dekat;
    float cooldown;
    float currentSpeed;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.isKinematic = true;           // parkir: tidak bisa terdorong

        if (player == null)
        {
            var pc = FindObjectOfType<PlayerController>();
            if (pc != null) player = pc.gameObject;
        }
        if (player != null) playerT = player.transform;
        if (cam == null) cam = FindObjectOfType<TopDownCamera>();

        moveAction = new InputAction("CarMove", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");

        enterAction = new InputAction("CarEnter", InputActionType.Button);
        enterAction.AddBinding("<Keyboard>/f");
        enterAction.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable()
    {
        moveAction.Enable();
        enterAction.Enable();
        enterAction.performed += OnEnterExit;
    }

    void OnDisable()
    {
        enterAction.performed -= OnEnterExit;
        moveAction.Disable();
        enterAction.Disable();
    }

    void Update()
    {
        if (cooldown > 0f) cooldown -= Time.deltaTime;

        if (!driving && playerT != null && player.activeInHierarchy)
        {
            dekat = (playerT.position - transform.position).sqrMagnitude <= enterRadius * enterRadius;
            if (prompt != null) prompt.SetActive(dekat);
        }
        else if (prompt != null) prompt.SetActive(false);
    }

    void OnEnterExit(InputAction.CallbackContext ctx)
    {
        if (cooldown > 0f) return;

        if (driving) Exit();
        else if (dekat && player != null && player.activeInHierarchy) Enter();
    }

    void Enter()
    {
        driving = true;
        cooldown = 0.5f;
        currentSpeed = 0f;

        player.SetActive(false);
        rb.isKinematic = false;

        if (cam != null)
        {
            oldCamTarget = cam.target;   // GANTI "target" kalau nama field di TopDownCamera berbeda
            cam.target = transform;
        }
    }

    void Exit()
    {
        driving = false;
        cooldown = 0.5f;
        rb.velocity = Vector3.zero;
        rb.isKinematic = true;

        // Pindahkan player ke samping mobil (CharacterController harus dimatikan dulu)
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        playerT.position = transform.TransformPoint(exitOffset);
        if (cc != null) cc.enabled = true;

        player.SetActive(true);

        if (cam != null && oldCamTarget != null)
            cam.target = oldCamTarget;   // GANTI "target" kalau namanya berbeda
    }

    void FixedUpdate()
    {
        if (!driving) return;

        Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);

        float targetSpeed = input.y >= 0f ? input.y * maxSpeed : input.y * maxReverseSpeed;
        float rate = Mathf.Abs(input.y) > 0.01f ? acceleration : brakeForce;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);

        // Belok hanya kalau mobil bergerak, dan terbalik saat mundur
        float steerFactor = Mathf.Clamp(currentSpeed / maxSpeed, -1f, 1f);
        float yaw = input.x * turnSpeed * steerFactor * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, yaw, 0f));

        Vector3 v = transform.forward * currentSpeed;
        v.y = rb.velocity.y;
        rb.velocity = v;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, enterRadius);
    }
}