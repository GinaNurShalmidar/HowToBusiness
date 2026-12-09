using UnityEngine;
using UnityEngine.InputSystem;
using static Interactable;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;        // kecepatan jalan
    public float runSpeed = 9f;         // kecepatan lari (Shift / R1)
    public float rotateSpeed = 12f;
    public float gravity = -20f;
    public float animDamp = 0.05f;      // makin kecil = animasi makin responsif

    [Header("References")]
    public Animator animator;           // kosong = otomatis cari
    public Transform cameraTransform;   // kosong = otomatis Camera.main

    [Header("Interaksi")]
    public float interactRadius = 2f;
    public float repelRadius = 3.5f;    // jarak untuk mengusir preman dengan F
    public LayerMask interactLayer;     // layer khusus NPC / objek
    public bool useTimerLock = true;   // matikan kalau pakai dialog
    public bool IsTalking { get; private set; }

    CharacterController cc;
    InputAction moveAction, runAction, interactAction;
    IInteractable currentTarget;
    Transform currentTargetTransform;
    float verticalVelocity;
    public float waveDuration = 2f;   // lama player terkunci saat wave
    float talkTimer;

    static readonly int SpeedHash = Animator.StringToHash("Speed");

    

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        // Move: WASD + Arrow keys + Left Stick
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");

        // Run: Shift (keyboard) + R1 (PS) / RB (Xbox) = rightShoulder, ditahan
        runAction = new InputAction("Run", InputActionType.Button);
        runAction.AddBinding("<Keyboard>/leftShift");
        runAction.AddBinding("<Keyboard>/rightShift");
        runAction.AddBinding("<Gamepad>/rightShoulder");

        // Interact: F (keyboard) + Triangle (PS) / Y (Xbox) = buttonNorth
        interactAction = new InputAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/f");
        interactAction.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable()
    {
        moveAction.Enable();
        runAction.Enable();
        interactAction.Enable();
        interactAction.performed += OnInteract;
    }

    void OnDisable()
    {
        interactAction.performed -= OnInteract;
        moveAction.Disable();
        runAction.Disable();
        interactAction.Disable();
    }

    void Update()
    {
        Vector3 moveDir = Vector3.zero;
        bool running = false;

        if (useTimerLock)
        {
            talkTimer -= Time.deltaTime;
            if (talkTimer <= 0f) EndTalk();
        }

        if (IsTalking)
        {
            if (currentTargetTransform != null)
                FaceDirection(currentTargetTransform.position - transform.position);

            talkTimer -= Time.deltaTime;
            if (talkTimer <= 0f) EndTalk();

        }
        else
        {
            Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);

            Vector3 camForward = cameraTransform ? cameraTransform.forward : Vector3.forward;
            Vector3 camRight = cameraTransform ? cameraTransform.right : Vector3.right;
            camForward.y = 0f; camRight.y = 0f;
            camForward.Normalize(); camRight.Normalize();

            moveDir = camForward * input.y + camRight * input.x;

            if (moveDir.sqrMagnitude > 0.001f)
            {
                FaceDirection(moveDir);
                running = runAction.IsPressed();
            }
        }

        float speed = running ? runSpeed : moveSpeed;

        // Gravitasi
        if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * speed + Vector3.up * verticalVelocity;
        cc.Move(velocity * Time.deltaTime);

        // Animasi: Speed 0 = idle, ~0.5 = jalan, 1 = lari
        if (animator)
        {
            float animSpeed = moveDir.magnitude * (running ? 1f : 0.5f);
            animator.SetFloat(SpeedHash, animSpeed, animDamp, Time.deltaTime);
            
        }
    }

    void FaceDirection(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, rotateSpeed * Time.deltaTime);
    }

    void OnInteract(InputAction.CallbackContext ctx)
    {
        if (IsTalking)
        {
            EndTalk();
            return;
        }

        // Usir preman yang ada di dekat player (prioritas di atas ngobrol)
        if (AIPreman.TryRepelNearest(transform.position, repelRadius)) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, interactRadius, interactLayer);
        IInteractable closest = null;
        Transform closestT = null;
        float best = float.MaxValue;

        foreach (var h in hits)
        {
            var it = h.GetComponentInParent<IInteractable>();
            if (it == null) continue;
            var t = ((MonoBehaviour)it).transform;
            float d = (t.position - transform.position).sqrMagnitude;
            if (d < best) { best = d; closest = it; closestT = t; }
        }

        if (closest != null)
        {
            currentTarget = closest;
            currentTargetTransform = closestT;
            IsTalking = true;
            talkTimer = waveDuration;
            currentTarget.BeginInteract(transform);
        }
    }

    public void EndTalk()
    {
        IsTalking = false;
        if (currentTarget != null) currentTarget.EndInteract();
        currentTarget = null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}