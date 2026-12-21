using UnityEngine;

/// <summary>
/// Player paddle that slides along the inner ring and follows the mouse.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(-10)]
public class RingPaddle : MonoBehaviour
{
    public float width = 1.2f;
    public float height = 0.35f;
    public float thickness = 0.28f;
    public float inwardOffset = 0.25f;
    public float followRange = 1.8f;
    public float fadeRange = 1.2f;
    public float moveDelay = 0.08f;
    public bool lockCursorInRange = true;
    public float cursorSensitivity = 25f;
    public bool showControlRange = true;

    RingArena arena;
    float angle;
    float previousAngle;
    float angleVelocity;
    bool angleReady;
    bool cursorLockActive;
    Vector2 virtualScreenPos;
    Vector3 cursorWorldPos;
    Transform cursorMarker;
    LineRenderer rangeRing;

    public float AngularSpeed { get; private set; }
    public float CursorDistance { get; private set; }
    public float CursorLimit => followRange + fadeRange;
    public float LastLeftPressTime { get; private set; } = -999f;
    public float LastRightPressTime { get; private set; } = -999f;
    public bool LeftPressedThisFrame { get; private set; }
    public Vector3 FaceDirection => transform.forward;

    public static RingPaddle Spawn(RingArena arena)
    {
        GameObject paddleObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paddleObject.name = "Paddle";

        Collider paddleCollider = paddleObject.GetComponent<Collider>();
        if (paddleCollider != null)
        {
            Destroy(paddleCollider);
        }

        RingPaddle paddle = paddleObject.AddComponent<RingPaddle>();
        paddle.BindArena(arena);
        paddle.ApplyScale();
        paddle.ApplyColor();
        paddle.PlaceAtStartAngle();
        return paddle;
    }

    void OnEnable()
    {
        EnsureArena();
        ApplyColor();
        ApplyScale();
        SyncAngleFromTransform();
        ApplyPose();
    }

    void PlaceAtStartAngle()
    {
        Camera camera = Camera.main;
        Vector3 toCamera = camera != null
            ? camera.transform.position - arena.Center
            : Vector3.back;
        toCamera.y = 0f;
        angle = Mathf.Atan2(toCamera.x, toCamera.z);
        previousAngle = angle;
        angleVelocity = 0f;
        angleReady = true;
        ApplyPose();
    }

    void Update()
    {
        EnsureArena();
        if (arena == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            ReadClicks();
            UpdateCursorLock();
            FollowMouse();
            UpdateAngularSpeed();
            UpdateRangeVisual();
        }
        else
        {
            AngularSpeed = 0f;
            ReleaseCursorLock();
        }

        ApplyScale();
        ApplyPose();
    }

    void UpdateAngularSpeed()
    {
        if (!angleReady || Time.deltaTime <= 0f)
        {
            AngularSpeed = 0f;
            previousAngle = angle;
            return;
        }

        float delta = Mathf.DeltaAngle(previousAngle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        AngularSpeed = delta / Time.deltaTime;
        previousAngle = angle;
    }

    public void BindArena(RingArena ringArena)
    {
        arena = ringArena;
    }

    void ReadClicks()
    {
        LeftPressedThisFrame = Input.GetMouseButtonDown(0);
        if (LeftPressedThisFrame)
        {
            LastLeftPressTime = Time.time;
        }

        if (Input.GetMouseButtonDown(1))
        {
            LastRightPressTime = Time.time;
        }
    }

    public bool WasLeftClickedWithin(float bufferTime)
    {
        return Time.time - LastLeftPressTime <= bufferTime;
    }

    public bool WasRightClickedWithin(float bufferTime)
    {
        return Time.time - LastRightPressTime <= bufferTime;
    }

    public float GetHitSide(Vector3 ballPosition)
    {
        Vector3 local = transform.InverseTransformPoint(ballPosition);
        float halfWidth = Mathf.Max(0.0001f, width * 0.5f);
        return Mathf.Clamp(local.x / halfWidth, -1f, 1f);
    }

    public void ConsumeLeftClick()
    {
        LastLeftPressTime = -999f;
        LeftPressedThisFrame = false;
    }

    public void ConsumeRightClick()
    {
        LastRightPressTime = -999f;
    }

    void EnsureArena()
    {
        if (arena == null || !arena.IsReady)
        {
            arena = RingArena.FindOrCreate();
        }
    }

    void SyncAngleFromTransform()
    {
        if (arena == null)
        {
            return;
        }

        Vector3 offset = transform.position - arena.Center;
        offset.y = 0f;
        if (offset.sqrMagnitude < 0.01f)
        {
            PlaceAtStartAngle();
            return;
        }

        angle = Mathf.Atan2(offset.x, offset.z);
        previousAngle = angle;
        angleVelocity = 0f;
        angleReady = true;
    }

    void ApplyScale()
    {
        transform.localScale = new Vector3(width, height, thickness);
    }

    void OnDisable()
    {
        ReleaseCursorLock();
    }

    void UpdateCursorLock()
    {
        if (!lockCursorInRange)
        {
            ReleaseCursorLock();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ReleaseCursorLock();
            lockCursorInRange = false;
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        if (!cursorLockActive)
        {
            BeginCursorLock(camera);
        }

        virtualScreenPos.x += Input.GetAxisRaw("Mouse X") * cursorSensitivity;
        virtualScreenPos.y += Input.GetAxisRaw("Mouse Y") * cursorSensitivity;
        ClampCursorToRange(camera);
        UpdateCursorMarker();
    }

    void BeginCursorLock(Camera camera)
    {
        cursorLockActive = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        cursorWorldPos = transform.position;
        cursorWorldPos.y = arena.FloorY;
        virtualScreenPos = camera.WorldToScreenPoint(cursorWorldPos);
        EnsureCursorMarker();
    }

    void ClampCursorToRange(Camera camera)
    {
        Ray ray = camera.ScreenPointToRay(virtualScreenPos);
        Plane floor = new Plane(Vector3.up, new Vector3(0f, arena.FloorY, 0f));
        if (!floor.Raycast(ray, out float enter))
        {
            virtualScreenPos = camera.WorldToScreenPoint(cursorWorldPos);
            return;
        }

        Vector3 hit = ray.GetPoint(enter);
        Vector3 offset = hit - transform.position;
        offset.y = 0f;
        float limit = CursorLimit;
        if (offset.magnitude > limit && offset.sqrMagnitude > 0.0001f)
        {
            hit = transform.position + offset.normalized * limit;
            hit.y = arena.FloorY;
        }

        cursorWorldPos = hit;
        cursorWorldPos.y = arena.FloorY;
        CursorDistance = Vector3.Distance(
            new Vector3(cursorWorldPos.x, 0f, cursorWorldPos.z),
            new Vector3(transform.position.x, 0f, transform.position.z));
        virtualScreenPos = camera.WorldToScreenPoint(cursorWorldPos);

        if (CursorDistance > CursorLimit + 0.05f)
        {
            Debug.LogWarning("Cursor lock failed. Distance=" + CursorDistance + " Limit=" + CursorLimit);
        }
    }

    void EnsureCursorMarker()
    {
        if (cursorMarker != null)
        {
            return;
        }

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "CursorMarker";
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            Destroy(markerCollider);
        }

        marker.transform.localScale = Vector3.one * 0.18f;
        Renderer renderer = marker.GetComponent<Renderer>();
        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        Material material = new Material(shader);
        material.color = new Color(1f, 0.9f, 0.2f);
        renderer.material = material;
        cursorMarker = marker.transform;
    }

    void UpdateCursorMarker()
    {
        if (cursorMarker == null)
        {
            return;
        }

        cursorMarker.position = cursorWorldPos + Vector3.up * 0.12f;
    }

    void UpdateRangeVisual()
    {
        if (!showControlRange)
        {
            if (rangeRing != null)
            {
                rangeRing.enabled = false;
            }

            return;
        }

        if (rangeRing == null)
        {
            GameObject ringObject = new GameObject("ControlRange");
            rangeRing = ringObject.AddComponent<LineRenderer>();
            rangeRing.loop = true;
            rangeRing.widthMultiplier = 0.04f;
            rangeRing.positionCount = 48;
            rangeRing.material = new Material(Shader.Find("Sprites/Default"));
            rangeRing.startColor = new Color(1f, 0.9f, 0.2f, 0.8f);
            rangeRing.endColor = new Color(1f, 0.9f, 0.2f, 0.8f);
        }

        rangeRing.enabled = true;
        float limit = CursorLimit;
        for (int i = 0; i < rangeRing.positionCount; i++)
        {
            float t = i / (float)rangeRing.positionCount * Mathf.PI * 2f;
            Vector3 point = transform.position + new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * limit;
            point.y = arena.FloorY + 0.03f;
            rangeRing.SetPosition(i, point);
        }
    }

    void ReleaseCursorLock()
    {
        if (!cursorLockActive)
        {
            return;
        }

        cursorLockActive = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (cursorMarker != null)
        {
            Destroy(cursorMarker.gameObject);
            cursorMarker = null;
        }

        if (rangeRing != null)
        {
            Destroy(rangeRing.gameObject);
            rangeRing = null;
        }
    }

    void FollowMouse()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        Vector3 hit;
        if (lockCursorInRange && cursorLockActive)
        {
            hit = cursorWorldPos;
        }
        else
        {
            Ray ray = camera.ScreenPointToRay(Input.mousePosition);
            Plane floor = new Plane(Vector3.up, new Vector3(0f, arena.FloorY, 0f));
            if (!floor.Raycast(ray, out float enter))
            {
                return;
            }

            hit = ray.GetPoint(enter);
        }
        Vector3 toMouse = hit - transform.position;
        toMouse.y = 0f;

        float influence = GetFollowInfluence(toMouse.magnitude);
        if (influence <= 0f)
        {
            return;
        }

        Vector3 offset = hit - arena.Center;
        offset.y = 0f;
        if (offset.sqrMagnitude < 0.0001f)
        {
            return;
        }

        float targetAngle = Mathf.Atan2(offset.x, offset.z);
        float currentDeg = angle * Mathf.Rad2Deg;
        float targetDeg = targetAngle * Mathf.Rad2Deg;
        float desiredDeg = Mathf.LerpAngle(currentDeg, targetDeg, influence);
        float smoothTime = Mathf.Max(0.0001f, moveDelay);
        angle = Mathf.SmoothDampAngle(currentDeg, desiredDeg, ref angleVelocity, smoothTime) * Mathf.Deg2Rad;
    }

    float GetFollowInfluence(float distance)
    {
        if (distance <= followRange)
        {
            return 1f;
        }

        if (fadeRange <= 0.0001f)
        {
            return 0f;
        }

        float fadeT = (distance - followRange) / fadeRange;
        return Mathf.Clamp01(1f - fadeT);
    }

    void ApplyPose()
    {
        if (arena == null || !angleReady)
        {
            return;
        }

        float radius = arena.InnerRadius - thickness * 0.5f - inwardOffset;
        radius = Mathf.Max(0.1f, radius);
        Vector3 position = arena.Center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
        position.y = arena.FloorY + height * 0.5f;
        transform.position = position;
        transform.rotation = Quaternion.LookRotation(arena.Center - position, Vector3.up);
    }

    public bool TryHit(ref Vector3 ballPosition, float ballRadius, ref Vector3 ballVelocity)
    {
        Vector3 local = transform.InverseTransformPoint(ballPosition);
        float halfWidth = width * 0.5f;
        float halfThickness = thickness * 0.5f;

        float closestX = Mathf.Clamp(local.x, -halfWidth, halfWidth);
        float closestZ = Mathf.Clamp(local.z, -halfThickness, halfThickness);
        Vector3 closestLocal = new Vector3(closestX, local.y, closestZ);
        Vector3 closestWorld = transform.TransformPoint(closestLocal);

        Vector3 delta = ballPosition - closestWorld;
        delta.y = 0f;
        float distance = delta.magnitude;

        bool centerInside = Mathf.Abs(local.x) <= halfWidth && Mathf.Abs(local.z) <= halfThickness;
        if (!centerInside && distance >= ballRadius)
        {
            return false;
        }

        Vector3 normal;
        if (centerInside || distance < 0.0001f)
        {
            float pushX = halfWidth - Mathf.Abs(local.x);
            float pushZ = halfThickness - Mathf.Abs(local.z);
            if (pushX < pushZ)
            {
                normal = transform.right * Mathf.Sign(local.x == 0f ? 1f : local.x);
            }
            else
            {
                normal = transform.forward * Mathf.Sign(local.z == 0f ? 1f : local.z);
            }
        }
        else
        {
            normal = delta / distance;
        }

        normal.y = 0f;
        normal.Normalize();

        float penetration = centerInside ? ballRadius : ballRadius - distance;
        ballPosition += normal * (penetration + 0.001f);
        ballVelocity = Vector3.Reflect(ballVelocity, normal);
        ballVelocity.y = 0f;
        return true;
    }

    void ApplyColor()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        Material material = new Material(shader);
        material.color = new Color(0.2f, 0.55f, 0.95f);
        renderer.material = material;
    }
}
