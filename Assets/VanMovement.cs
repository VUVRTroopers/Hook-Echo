using UnityEngine;
using UnityEngine.InputSystem;

public class VanMovement : MonoBehaviour
{
    [Header("Arcade Driving Settings")]
    public float acceleration = 60f;
    public float maxSpeed = 20f;
    public float turnSpeed = 150f;

    [Range(0f, 1f)]
    public float driftFriction = 0.95f;

    [Header("Physics Tweaks")]
    public float downforce = 60f;
    public float bodyTiltSpeed = 10f; // How fast the van aligns to the hill slope

    private Rigidbody rb;
    private float moveInput;
    private float turnInput;

    // We store our compass rotation separately so steering isn't affected by hills
    private float currentYRotation;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // We FREEZE physics rotation so it doesn't tumble out of control,
        // but we will MANUALLY rotate the van's transform in FixedUpdate to match the hills!
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.linearDamping = 3f;

        currentYRotation = transform.eulerAngles.y;
    }

    void Update()
    {
        moveInput = 0f;
        turnInput = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput = 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput = -1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) turnInput = 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) turnInput = -1f;
        }
    }

    void FixedUpdate()
    {
        // --- 1. READ THE TERRAIN SLOPE ---
        Vector3 groundNormal = Vector3.up;

        // We shoot the raycast from the van's roof directly down through its floor
        Vector3 rayStart = transform.position + (transform.up * 1f);
        if (Physics.Raycast(rayStart, -transform.up, out RaycastHit hit, 6f))
        {
            groundNormal = hit.normal; // The exact angle of the dirt beneath us
        }

        // --- 2. ALIGN BODY TO HILL & STEERING ---
        // Accumulate steering input
        if (rb.linearVelocity.magnitude > 0.5f)
        {
            float directionMultiplier = (moveInput < 0) ? -1f : 1f;
            currentYRotation += turnInput * turnSpeed * directionMultiplier * Time.fixedDeltaTime;
        }

        // Calculate our steering compass direction
        Quaternion compassRotation = Quaternion.Euler(0f, currentYRotation, 0f);
        Vector3 flatForward = compassRotation * Vector3.forward;

        // Project our compass direction onto the angle of the hill
        Vector3 projectedForward = Vector3.ProjectOnPlane(flatForward, groundNormal).normalized;

        // Slerp (smoothly rotate) the van so its UP matches the hill's UP, and its FORWARD matches our steering
        if (projectedForward != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(projectedForward, groundNormal);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, Time.fixedDeltaTime * bodyTiltSpeed));
        }

        // --- 3. THE GAS PEDAL & AUTO-BRAKE ---
        // Now that the van physically tilts, we just push it entirely forward!
        if (Mathf.Abs(moveInput) > 0.1f)
        {
            rb.AddForce(transform.forward * moveInput * acceleration, ForceMode.Acceleration);
        }
        else
        {
            Vector3 forwardVel = transform.forward * Vector3.Dot(rb.linearVelocity, transform.forward);
            rb.linearVelocity -= forwardVel * 0.1f;
        }

        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        // --- 4. ARCADE GRIP ---
        Vector3 rightVelocity = transform.right * Vector3.Dot(rb.linearVelocity, transform.right);
        Vector3 forwardAndUpVelocity = rb.linearVelocity - rightVelocity;
        rb.linearVelocity = forwardAndUpVelocity + (rightVelocity * driftFriction);

        // --- 5. DOWNFORCE ---
        // Pull the van firmly against the dirt angle, not just straight down
        rb.AddForce(-groundNormal * downforce, ForceMode.Acceleration);
    }
}