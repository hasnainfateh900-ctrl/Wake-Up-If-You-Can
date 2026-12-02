using UnityEngine;
using UnityEngine.InputSystem;

// Third-person player movement + orbit camera.
// FIXES:
//  - CAMERA CLIPPING: the camera had no collision, so it went inside trees, rocks and the
//    Keeper (the odd blue/white close-up seen in the test video). It now pulls in closer
//    when something is between the player and the camera.
//  - ESC CONFLICT: this script AND PauseMenu both used Escape. Pressing Esc toggled the
//    cursor here while PauseMenu also changed it, so the cursor could end up locked on the
//    pause menu (buttons unclickable). Escape is now left to PauseMenu only.
//  - The cursor is only re-locked by clicking in the game window when nothing is paused.
//  - NEW: gives the player a visible body (PlayerAvatar, from the Character screen) if the
//    Player has no model, and uses the volume / mouse sensitivity from Settings.
[RequireComponent(typeof(CharacterController))]
public class ThirdPersonDreamController : MonoBehaviour
{
    [Header("References")]
    public Transform cameraTransform;

    [Header("Movement")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 8.5f;          // v11: faster sprint (was 6)

    [Header("Stamina (v11) - sprinting drains it, so you can't outrun the Keeper forever")]
    public bool useStamina = true;
    public float maxStamina = 100f;
    public float staminaDrainPerSecond = 22f;   // ~4.5 s of sprint from full
    public float staminaRegenPerSecond = 16f;
    public float regenDelay = 0.8f;             // seconds after sprinting before it refills
    public float recoverAt = 35f;               // when exhausted, sprint again at this much
    public float Stamina01 { get { return maxStamina > 0f ? stamina / maxStamina : 1f; } }
    public bool Exhausted { get { return exhausted; } }
    public float rotationSmoothTime = 0.12f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Camera")]
    public float mouseSensitivity = 0.12f;
    public float cameraDistance = 4.5f;
    public float cameraHeight = 1.6f;
    public float minPitch = -25f;
    public float maxPitch = 65f;

    [Header("Camera Collision")]
    public LayerMask cameraCollisionMask = ~0;   // untick the Player's layer here
    public float cameraRadius = 0.25f;
    public float minCameraDistance = 0.8f;

    private CharacterController controller;
    private float verticalVelocity;
    private float turnSmoothVelocity;
    private float yaw;
    private float pitch = 15f;
    private float currentDistance;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        yaw = transform.eulerAngles.y;
        currentDistance = cameraDistance;

        mouseSensitivity = CharacterSettings.Sensitivity;
        AudioListener.volume = CharacterSettings.Volume;

        if (GetComponentInChildren<Renderer>() == null && GetComponent<PlayerAvatar>() == null)
            gameObject.AddComponent<PlayerAvatar>();
    }

    private float stamina = -1f;
    private bool exhausted;
    private float lastSprintTime = -10f;
    private GameObject staminaRoot;
    private RectTransform staminaFill;
    private UnityEngine.UI.Image staminaImage;

    void UpdateStamina(bool sprinting)
    {
        if (!useStamina) return;
        if (stamina < 0f) stamina = maxStamina;
        if (sprinting)
        {
            stamina = Mathf.Max(0f, stamina - staminaDrainPerSecond * Time.deltaTime);
            lastSprintTime = Time.time;
            if (stamina <= 0f && !exhausted)
            {
                exhausted = true;
                ProceduralSfx.Play2D("breath", 0.6f);
            }
        }
        else if (Time.time - lastSprintTime > regenDelay)
        {
            stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSecond * Time.deltaTime);
        }
        if (exhausted && stamina >= recoverAt) exhausted = false;

        if (staminaRoot == null) BuildStaminaBar();
        staminaRoot.SetActive(stamina < maxStamina - 0.01f || sprinting);
        staminaFill.anchorMax = new Vector2(Stamina01, 1f);
        staminaImage.color = exhausted ? new Color(0.95f, 0.45f, 0.3f, 1f) : new Color(0.55f, 0.92f, 0.62f, 1f);
    }

    void BuildStaminaBar()
    {
        Canvas c = RuntimeUI.CreateCanvas("StaminaUI", 5);
        c.transform.SetParent(transform, false);
        RectTransform root = RuntimeUI.Rect("StaminaBar", c.transform);
        RuntimeUI.Place(root, new Vector2(1f, 1f), new Vector2(-100, -160), new Vector2(250, 14));
        UnityEngine.UI.Image bg = RuntimeUI.Box("Back", root, new Color(0f, 0f, 0f, 0.55f));
        RuntimeUI.Fill(bg.rectTransform);
        staminaImage = RuntimeUI.Box("Fill", root, Color.white);
        staminaFill = staminaImage.rectTransform;
        RuntimeUI.Stretch(staminaFill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TMPro.TextMeshProUGUI label = RuntimeUI.Text("Label", root, "STAMINA", 20, new Color(0.8f, 0.95f, 0.85f, 1f), TMPro.TextAlignmentOptions.Right);
        RuntimeUI.Stretch(label.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-120, -6), new Vector2(-10, 6));
        staminaRoot = root.gameObject;
    }

    void OnDisable() { if (staminaRoot != null) staminaRoot.SetActive(false); }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        // Click back into the game to re-lock the mouse (only while the game is running).
        if (Time.timeScale > 0f && Cursor.lockState != CursorLockMode.Locked &&
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        MovePlayer();
        ReadCamera();
    }

    void LateUpdate()
    {
        if (cameraTransform == null) return;

        Vector3 focus = transform.position + Vector3.up * cameraHeight;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rotation * Vector3.back;

        // Pull the camera in if a tree, wall or the Keeper is in the way.
        float targetDistance = cameraDistance;
        RaycastHit hit;
        if (Physics.SphereCast(focus, cameraRadius, back, out hit, cameraDistance,
                cameraCollisionMask, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform))
                targetDistance = Mathf.Max(minCameraDistance, hit.distance - 0.05f);
        }

        // Snap in fast, ease back out slowly (no popping).
        currentDistance = targetDistance < currentDistance
            ? targetDistance
            : Mathf.Lerp(currentDistance, targetDistance, Time.unscaledDeltaTime * 6f);

        cameraTransform.position = focus + back * currentDistance;
        cameraTransform.rotation = rotation;
    }

    void ReadCamera()
    {
        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 delta = Mouse.current.delta.ReadValue();
        yaw += delta.x * mouseSensitivity;
        pitch -= delta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    void MovePlayer()
    {
        Vector2 input = Vector2.zero;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        Vector3 direction = forward * input.y + right * input.x;

        if (direction.sqrMagnitude > 0.001f)
        {
            float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle,
                ref turnSmoothVelocity, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(0f, angle, 0f);
        }

        bool wantsSprint = Keyboard.current.leftShiftKey.isPressed && direction.sqrMagnitude > 0.001f;
        bool sprinting = wantsSprint && (!useStamina || (!exhausted && stamina > 0f));
        UpdateStamina(sprinting);
        float speed = sprinting ? runSpeed : walkSpeed;
        controller.Move(direction * speed * Time.deltaTime);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (controller.isGrounded && Keyboard.current.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }
}
