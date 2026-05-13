using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class player : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 9f;
    public float groundAccel = 70f;
    public float airAccel = 45f;
    public float friction = 80f;

    [Header("Jump")]
    public float jumpVelocity = 17f;
    [Range(0f, 1f)] public float jumpCutMultiplier = 0.45f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.12f;

    [Header("Gravity")]
    public float gravity = 65f;
    public float maxFallSpeed = 45f;

    [Header("Dash")]
    public float dashSpeed = 26f;
    public float dashDuration = 0.15f;
    [Range(0f, 1f)] public float dashEndKeep = 0.6f;
    public float grappleDashWindow = 0.18f;
    public float grappleDashBonus = 1.6f;

    [Header("Hyper-jump")]
    [Tooltip("Window after a down-diagonal dash + ground/wall touch in which a jump becomes a hyper-jump.")]
    public float hyperWindow = 0.2f;
    [Tooltip("Horizontal speed of a hyper-jump.")]
    public float hyperBoostSpeed = 26f;
    [Range(0f, 1f)]
    [Tooltip("Multiplier on jump velocity during a hyper-jump.")]
    public float hyperJumpYMult = 0.85f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.12f;
    public LayerMask groundMask;

    [Header("Wall Check")]
    public Transform wallCheck;
    public float wallCheckDistance = 0.5f;
    public LayerMask WallMask;
    bool canGrapple = false;

    SpriteRenderer sr;

    Rigidbody2D rb;
    Vector2 velocity;
    bool isGrounded;
    bool wasGrounded;
    float coyoteTimer;
    float jumpBufferTimer;
    int facing = 1;

    bool dashAvailable = true;
    bool isDashing;
    float dashTimer;
    Vector2 dashDir;
    bool isJumping;

    bool lastDashWasDownDiagonal;
    int lastDashHorizDir = 1;
    float hyperTimer;
    int hyperDir;
    int wallTouching;
    int wasWallTouching;

    float grappleEndTimer;

    float inputX;
    float inputY;
    bool jumpPressed;
    bool jumpHeld;
    bool dashPressed;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void Update()
    {
        ReadInput();

        if (jumpPressed) jumpBufferTimer = jumpBuffer;
        else jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);

        if (dashPressed) TryDash();

        if (grappleEndTimer > 0f) grappleEndTimer -= Time.deltaTime;
        if (hyperTimer > 0f) hyperTimer -= Time.deltaTime;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        wasGrounded = isGrounded;
        isGrounded = groundCheck != null &&
                     Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundMask);

        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
            dashAvailable = true;
        }
        else
        {
            coyoteTimer -= dt;
        }

        wasWallTouching = wallTouching;
        wallTouching = 0;
        if (wallCheck != null)
        {
            if (Physics2D.Raycast(wallCheck.position, Vector2.right, wallCheckDistance, WallMask).collider != null)
                wallTouching = 1;
            else if (Physics2D.Raycast(wallCheck.position, Vector2.left, wallCheckDistance, WallMask).collider != null)
                wallTouching = -1;
        }

        if (lastDashWasDownDiagonal)
        {
            bool touchedGround = isGrounded && !wasGrounded;
            bool touchedWall = wallTouching != 0 && wasWallTouching == 0;

            if (touchedGround)
            {
                hyperTimer = hyperWindow;
                if (Mathf.Abs(inputX) > 0.1f)
                    hyperDir = (int)Mathf.Sign(inputX);
                else
                    hyperDir = facing;
                lastDashWasDownDiagonal = false;
                Debug.Log("HyperDir: " + hyperDir + " Facing: " + facing + " LastDash: " + lastDashHorizDir);
            }
            else if (touchedWall)
            {
                hyperTimer = hyperWindow;
                hyperDir = -wallTouching;
                lastDashWasDownDiagonal = false;
                dashAvailable = true;
                canGrapple = true;
            }
        }

        velocity = rb.linearVelocity;

        if (isDashing)
        {
            dashTimer -= dt;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                velocity *= dashEndKeep;
            }
        }
        else
        {
            float target = inputX * moveSpeed;
            float accel = isGrounded ? groundAccel : airAccel;
            if (Mathf.Abs(inputX) > 0.01f)
            {
                facing = inputX > 0 ? 1 : -1;
                if (sr != null)
                    sr.flipX = facing == -1;
                velocity.x = Mathf.MoveTowards(velocity.x, target, accel * dt);
            }
            else
            {
                float decel = isGrounded ? friction : airAccel * 0.3f;
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, decel * dt);
            }

            velocity.y = Mathf.Max(velocity.y - gravity * dt, -maxFallSpeed);

            bool canCoyoteJump = jumpBufferTimer > 0f && coyoteTimer > 0f;
            bool canHyperJump  = jumpBufferTimer > 0f && hyperTimer > 0f && (isGrounded || wallTouching != 0);

            if (canCoyoteJump || canHyperJump)
            {
                velocity.y = jumpVelocity;

                if (hyperTimer > 0f)
                {
                    velocity.x = hyperDir * hyperBoostSpeed;
                    velocity.y *= hyperJumpYMult;
                    hyperTimer = 0f;
                }

                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                isJumping = true;
            }

            if (isJumping && !jumpHeld && velocity.y > 0f)
            {
                velocity.y *= jumpCutMultiplier;
                isJumping = false;
            }
            if (velocity.y <= 0f) isJumping = false;
        }

        rb.linearVelocity = velocity;
    }

    void ReadInput()
    {
        inputX = 0f; inputY = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) inputX -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) inputX += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) inputY += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) inputY -= 1f;

        jumpPressed = Input.GetKeyDown(KeyCode.Space);
        jumpHeld = Input.GetKey(KeyCode.Space);
        dashPressed = Input.GetKeyDown(KeyCode.LeftShift) ||
                      Input.GetKeyDown(KeyCode.RightShift) ||
                      Input.GetKeyDown(KeyCode.J) ||
                      Input.GetMouseButtonDown(1);
    }

    void TryDash()
    {
        if (!dashAvailable || isDashing) return;

        Vector2 dir = new Vector2(inputX, inputY);
        if (dir.sqrMagnitude < 0.001f) dir = new Vector2(facing, 0f);
        dir.Normalize();

        float bonus = 1f;
        if (grappleEndTimer > 0f)
        {
            bonus = grappleDashBonus;
            grappleEndTimer = 0f;
        }

        isDashing = true;
        dashAvailable = false;
        dashTimer = dashDuration * bonus;
        dashDir = dir;
        rb.linearVelocity = dir * dashSpeed * bonus;

        lastDashWasDownDiagonal = dir.y < -0.3f && Mathf.Abs(dir.x) > 0.3f;
        if (Mathf.Abs(dir.x) > 0.01f) lastDashHorizDir = (dir.x >= 0f) ? 1 : -1;
    }

    public bool IsDashing => isDashing;
    public Vector2 DashDir => dashDir;
    public int Facing => facing;
    public bool DashAvailable => dashAvailable;
    public bool IsGrounded => isGrounded;
    public int WallTouching => wallTouching;

    public void NotifyGrappleReleased()
    {
        grappleEndTimer = grappleDashWindow;
    }

    public void OverrideVelocity(Vector2 v)
    {
        rb.linearVelocity = v;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
        if (wallCheck != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(wallCheck.position, wallCheck.position + Vector3.right * wallCheckDistance);
            Gizmos.DrawLine(wallCheck.position, wallCheck.position + Vector3.left * wallCheckDistance);
        }
    }

    public void Respawn()
    {
        if (GameManager.Instance != null && GameManager.Instance.hasCheckpoint)
        {
            rb.position = GameManager.Instance.lastCheckpointPos;
            rb.linearVelocity = Vector2.zero;

            rb.linearVelocity = new Vector2(0, 2f);
        }
    }

    public bool CanGrapple()
    {
        return canGrapple;
    }

    public void RefillDash()
    {
        dashAvailable = true;
        canGrapple = false;
    }
}
