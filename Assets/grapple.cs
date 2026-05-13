using UnityEngine;

[RequireComponent(typeof(player))]
[RequireComponent(typeof(Rigidbody2D))]
public class grapple : MonoBehaviour
{
    public enum HookState { Ready, Shooting, Attached, Reloading }

    [Header("Hook")]
    public float maxLength = 14f;
    public float travelSpeed = 60f;
    public float reloadTime = 0.9f;
    public LayerMask grappleMask;
    public Transform hookPoint;

    [Header("Pull")]
    [Tooltip("Constant acceleration toward the anchor while attached. Higher = snappier hook.")]
    public float pullAccel = 90f;
    [Tooltip("Optional cap on speed while hooked. 0 = unlimited.")]
    public float maxSpeed = 0f;
    [Tooltip("Auto-detach when the player gets this close to the anchor.")]
    public float detachDistance = 0.5f;

    [Header("Visuals")]
    public LineRenderer line;
    public Camera cam;

    public HookState State { get; private set; } = HookState.Ready;
    public float ReloadProgress01 =>
        State == HookState.Ready ? 1f :
        State == HookState.Reloading ? 1f - Mathf.Clamp01(reloadTimer / reloadTime) :
        0f;

    player ply;
    Rigidbody2D rb;

    Vector2 hookTip;
    Vector2 hookDir;
    Vector2 anchor;
    float hookLen;
    float reloadTimer;
    bool attachAirborne;

    void Awake()
    {
        ply = GetComponent<player>();
        rb = GetComponent<Rigidbody2D>();
        if (cam == null) cam = Camera.main;
        if (line != null)
        {
            line.positionCount = 2;
            line.enabled = false;
        }
    }

    void Update()
    {
        bool down = Input.GetMouseButtonDown(0);
        bool up   = Input.GetMouseButtonUp(0);
        if (down && State == HookState.Ready)
            Shoot();
        if (up && (State == HookState.Shooting || State == HookState.Attached)) Release();

        if (line != null)
        {
            bool show = State == HookState.Shooting || State == HookState.Attached;
            line.enabled = show;
            if (show)
            {
                Vector3 origin = hookPoint != null ? hookPoint.position : transform.position;
                Vector3 end = State == HookState.Attached ? (Vector3)anchor : (Vector3)hookTip;
                line.SetPosition(0, origin);
                line.SetPosition(1, end);
            }
        }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        switch (State)
        {
            case HookState.Shooting:
            {
                float step = travelSpeed * dt;
                Vector2 prev = hookTip;
                hookTip += hookDir * step;
                hookLen += step;

                RaycastHit2D hit = Physics2D.Raycast(prev, hookDir, step, grappleMask);
                if (hit.collider != null)
                {
                    anchor = hit.point;
                    State = HookState.Attached;
                    attachAirborne = !ply.IsGrounded;
                    ply.RefillDash();
                }
                else if (hookLen >= maxLength)
                {
                    State = HookState.Reloading;
                    reloadTimer = reloadTime;
                }
                break;
            }

            case HookState.Attached:
            {
                if (ply.IsDashing) break;

                if (!ply.IsGrounded) attachAirborne = true;

                if (attachAirborne && ply.IsGrounded)
                {
                    rb.linearVelocity = Vector2.zero;
                    Release();
                    break;
                }

                Vector2 origin = hookPoint != null ? (Vector2)hookPoint.position : rb.position;
                Vector2 toAnchor = anchor - origin;
                float dist = toAnchor.magnitude;

                if (dist < detachDistance)
                {
                    Release();
                    break;
                }

                Vector2 dir = toAnchor / dist;
                Vector2 v = rb.linearVelocity + dir * pullAccel * dt;

                if (maxSpeed > 0f && v.magnitude > maxSpeed)
                    v = v.normalized * maxSpeed;

                rb.linearVelocity = v;
                break;
            }

            case HookState.Reloading:
            {
                reloadTimer -= dt;
                if (reloadTimer <= 0f) State = HookState.Ready;
                break;
            }
        }
    }

    void Shoot()
    {
        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2 origin = hookPoint != null ? (Vector2)hookPoint.position : (Vector2)transform.position;
        Vector2 dir = (Vector2)mouseWorld - origin;
        if (dir.sqrMagnitude < 0.001f) return;
        hookDir = dir.normalized;
        hookTip = origin;
        hookLen = 0f;
        State = HookState.Shooting;
    }

    void Release()
    {
        State = HookState.Reloading;
        reloadTimer = reloadTime;
        ply.NotifyGrappleReleased();
    }
}
