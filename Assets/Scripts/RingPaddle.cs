using UnityEngine;

/// <summary>
/// Player paddle that slides along the inner ring and follows the mouse.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(-10)]
public class RingPaddle : MonoBehaviour
{
    public float width = 1.2763591f;
    public float height = 0.35f;
    public float thickness = 0.28f;
    public float inwardOffset = 0.15f;
    [Min(1f), Tooltip("Maximum travel along the ring in degrees per second.")]
    public float maxDegreesPerSecond = 270f;
    public bool lockCursorInRange = true;
    public float cursorSensitivity = 25f;
    public float mouseSlideSensitivity = 16f;
    [Range(0.05f, 1f)] public float aimSlideSensitivityScale = 0.5f;
    public bool enableArrowKeys = true;
    public float keyDegreesPerSecond = 270f;
    public float stunSpeedScale = 0.35f;
    public float heavyStunSpeedScale = 0.12f;
    public float powerRecoilSeconds = 0.17f;
    public float parryRecoilSeconds = 0.4f;
    public float powerRecoilDistance = 0.55f;
    public float parryRecoilDistance = 0.95f;

    float stunUntil;
    bool heavyStun;
    float recoilUntil;
    float recoilDuration;
    Vector3 recoilBack;
    Vector3 recoilOffset;
    bool recoilMouseLock;

    RingArena arena;
    float angle;
    float previousAngle;

    bool angleReady;
    bool buttonMode;
    bool cursorLockActive;
    Vector2 virtualScreenPos;
    Vector3 cursorWorldPos;
    Transform cursorMarker;
    Transform ghost;
    Material ghostMaterial;
    bool powerAiming;
    float aimAngle;
    float targetAngle;
    bool ignoreParryUntilRelease;
    bool ignorePowerUntilRelease;

    public float AngularSpeed { get; private set; }

    public float LastLeftPressTime { get; private set; } = -999f;
    public float LastRightPressTime { get; private set; } = -999f;
    public bool LeftPressedThisFrame { get; private set; }
    public bool PowerHeld { get; private set; }
    public bool PowerReleasedThisFrame { get; private set; }
    public bool RightHeld { get; private set; }
    public bool RightReleasedThisFrame { get; private set; }
    public bool CanStartPowerAim => !ignorePowerUntilRelease && PowerHeld && !Recoiling;

    public bool CanStartParry(float bufferTime)
    {
        return !Recoiling
            && !ignoreParryUntilRelease
            && (RightHeld || WasRightClickedWithin(bufferTime));
    }
    public Vector3 FaceDirection => -transform.forward;
    public void ClearStun()
    {
        stunUntil = 0f;
        heavyStun = false;
        ApplyScale();
        recoilUntil = 0f;
        recoilBack = Vector3.zero;
        recoilOffset = Vector3.zero;
        recoilMouseLock = false;
    }

    public bool Stunned => Time.time < stunUntil;
    public bool Recoiling => Time.time < recoilUntil;

    public void Recoil(Vector3 ballVelocity, bool parryShot)
    {
        if (!angleReady)
        {
            return;
        }

        float seconds = parryShot ? parryRecoilSeconds : powerRecoilSeconds;
        float distance = parryShot ? parryRecoilDistance : powerRecoilDistance;
        Vector3 shot = ballVelocity;
        shot.y = 0f;
        Vector3 back = shot.sqrMagnitude > 0.0001f ? -shot.normalized : -FaceDirection;
        back.y = 0f;
        if (back.sqrMagnitude < 0.0001f)
        {
            back = Vector3.back;
        }

        recoilDuration = Mathf.Max(0.01f, seconds);
        recoilUntil = Time.time + recoilDuration;
        recoilBack = back.normalized * Mathf.Max(0.02f, distance);
        recoilOffset = Vector3.zero;
        recoilMouseLock = true;
        targetAngle = angle;
        if (ghost)
        {
            ghost.gameObject.SetActive(false);
        }
    }
    public bool PowerAiming => powerAiming;
    public float AimSpinDegrees => Mathf.DeltaAngle(angle * Mathf.Rad2Deg, aimAngle * Mathf.Rad2Deg);

    public void Stun(float seconds)
    {
        stunUntil = Mathf.Max(stunUntil, Time.time + Mathf.Max(0f, seconds));
        ApplyScale();
    }

    public void HeavyStun(float seconds)
    {
        heavyStun = true;
        Stun(seconds);
    }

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
        targetAngle = angle;

        angleReady = true;
        ApplyPose();
    }

    void Update()
    {
        if (Application.isPlaying && Time.timeScale == 0f) return;
        EnsureArena();
        if (arena == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            if (powerAiming)
            {
                UpdatePowerAimInput();
                AngularSpeed = 0f;
                previousAngle = angle;
            }
            else if (Recoiling)
            {
                UpdateControlMode();
                if (buttonMode)
                {
                    ReadKeyboardPower();
                }
                else
                {
                    ReadMouseClicks();
                    UpdateCursorLock();
                }

                ApplyRecoil();
                UpdateAngularSpeed();
            }
            else
            {
                recoilOffset = Vector3.zero;
                if (recoilMouseLock)
                {
                    targetAngle = angle;
                    recoilMouseLock = false;
                }

                UpdateControlMode();
                if (buttonMode)
                {
                    ReadKeyboardPower();
                    MoveWithArrowKeys();
                }
                else
                {
                    ReadMouseClicks();
                    UpdateCursorLock();
                    MoveWithMouseSlide(Time.deltaTime);
                }

                UpdateAngularSpeed();
            }

            UpdateAimLocks();
            ApplyStunColor();

        }
        else
        {
            AngularSpeed = 0f;
            PowerHeld = false;
            PowerReleasedThisFrame = false;
            RightHeld = false;
            RightReleasedThisFrame = false;
            ReleaseCursorLock();
        }

        ApplyScale();
        ApplyPose();
    }

    void ApplyRecoil()
    {
        float left = recoilUntil - Time.time;
        float t = recoilDuration <= 0f ? 1f : 1f - Mathf.Clamp01(left / recoilDuration);
        float kick = Mathf.Sin(t * Mathf.PI);
        recoilOffset = recoilBack * kick;
        targetAngle = angle;
        recoilMouseLock = true;
        if (ghost)
        {
            ghost.gameObject.SetActive(false);
        }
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

    void ReadMouseClicks()
    {
        LeftPressedThisFrame = Input.GetMouseButtonDown(0);
        PowerHeld = Input.GetMouseButton(0);
        PowerReleasedThisFrame = Input.GetMouseButtonUp(0);
        if (LeftPressedThisFrame)
        {
            LastLeftPressTime = Time.time;
        }

        RightHeld = Input.GetMouseButton(1);
        RightReleasedThisFrame = Input.GetMouseButtonUp(1);
        if (Input.GetMouseButtonDown(1))
        {
            LastRightPressTime = Time.time;
        }
    }

    void ReadKeyboardPower()
    {
        bool up = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow);
        LeftPressedThisFrame = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow);
        PowerReleasedThisFrame = (Input.GetKeyUp(KeyCode.UpArrow) || Input.GetKeyUp(KeyCode.DownArrow)) && !up;
        PowerHeld = up;
        RightHeld = false;
        RightReleasedThisFrame = false;
        if (LeftPressedThisFrame)
        {
            LastLeftPressTime = Time.time;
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
        return Mathf.Clamp(-local.x / halfWidth, -1f, 1f);
    }

    public void ConsumeLeftClick()
    {
        LastLeftPressTime = -999f;
        LeftPressedThisFrame = false;
        PowerReleasedThisFrame = false;
    }

    public void BeginPowerAim()
    {
        powerAiming = true;
        aimAngle = angle;
        AngularSpeed = 0f;
        previousAngle = angle;
        ConsumeLeftClick();
        ShowAimTarget();
    }

    public void EndPowerAim(bool moveToAim)
    {
        if (moveToAim)
        {
            angle = aimAngle;
            previousAngle = angle;
        }

        powerAiming = false;
        AngularSpeed = 0f;
        targetAngle = angle;
        LockAimButtonsUntilRelease();
        if (ghost)
        {
            ghost.gameObject.SetActive(false);
        }
    }

    void UpdatePowerAimInput()
    {
        if (buttonMode)
        {
            ReadKeyboardPower();
            MoveAimWithArrowKeys();
        }
        else
        {
            ReadMouseClicks();
            UpdateCursorLock();
            MoveAimWithMouseSlide();
        }

        ShowAimTarget();
    }

    void MoveAimWithMouseSlide()
    {
        aimAngle += MouseSlideDegrees(aimAngle) * Mathf.Deg2Rad;
    }

    void MoveAimWithArrowKeys()
    {
        if (!enableArrowKeys)
        {
            return;
        }

        float input = 0f;
        if (Input.GetKey(KeyCode.LeftArrow))
        {
            input -= 1f;
        }

        if (Input.GetKey(KeyCode.RightArrow))
        {
            input += 1f;
        }

        if (Mathf.Abs(input) < 0.01f)
        {
            return;
        }

        float step = input * ScreenTurnSign() * Mathf.Max(1f, keyDegreesPerSecond) * AimSensitivityScale() * Time.unscaledDeltaTime;
        aimAngle += step * Mathf.Deg2Rad;
    }

    void ShowAimTarget()
    {
        ShowTarget(aimAngle * Mathf.Rad2Deg, true);
    }

    public void ConsumeRightClick()
    {
        LastRightPressTime = -999f;
        RightReleasedThisFrame = false;
    }

    public void LockAimButtonsUntilRelease()
    {
        if (RightHeld)
        {
            ignoreParryUntilRelease = true;
        }

        if (PowerHeld)
        {
            ignorePowerUntilRelease = true;
        }
    }

    void UpdateAimLocks()
    {
        if (!RightHeld)
        {
            ignoreParryUntilRelease = false;
        }

        if (!PowerHeld)
        {
            ignorePowerUntilRelease = false;
        }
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
        targetAngle = angle;

        angleReady = true;
    }

    void ApplyScale()
    {
        transform.localScale = new Vector3(Stunned ? width * .5f : width, height, thickness);
        if (ghost) ghost.localScale = transform.localScale;
    }

    void OnDisable()
    {
        powerAiming = false;
        ReleaseCursorLock();
        if (ghost) Destroy(ghost.gameObject);
        if (ghostMaterial) Destroy(ghostMaterial);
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
    }

    void BeginCursorLock(Camera camera)
    {
        cursorLockActive = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    bool TryProject(Camera camera, Vector2 screen, out Vector3 hit)
    {
        Ray ray = camera.ScreenPointToRay(screen);
        Plane floor = new Plane(Vector3.up, arena.FloorY * Vector3.up);
        hit = default;
        if (!floor.Raycast(ray, out float distance)) return false;
        hit = ray.GetPoint(distance);
        return true;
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

    }

    void UpdateControlMode()
    {
        if (!enableArrowKeys)
        {
            buttonMode = false;
            return;
        }

        bool moveKeyHeld = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);
        if (moveKeyHeld)
        {
            EnterButtonMode();
            return;
        }

        if (!buttonMode)
        {
            return;
        }

        bool mouseClicked = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1);
        if (!mouseClicked)
        {
            return;
        }

        SyncCursorToPaddle();
        LastLeftPressTime = -999f;
        LastRightPressTime = -999f;
        LeftPressedThisFrame = false;
        buttonMode = false;
    }

    void EnterButtonMode()
    {
        if (!buttonMode)
        {
            LastLeftPressTime = -999f;
            LastRightPressTime = -999f;
            LeftPressedThisFrame = false;
        }

        buttonMode = true;
        if (ghost)
        {
            ghost.gameObject.SetActive(false);
        }
    }

    void SyncCursorToPaddle()
    {
        Camera camera = Camera.main;
        if (camera == null || arena == null)
        {
            return;
        }

        cursorWorldPos = transform.position;
        cursorWorldPos.y = arena.FloorY;
        virtualScreenPos = camera.WorldToScreenPoint(cursorWorldPos);
        targetAngle = angle;
    }

    bool MoveWithArrowKeys()
    {
        if (!enableArrowKeys || !angleReady)
        {
            return false;
        }

        float input = 0f;
        if (Input.GetKey(KeyCode.LeftArrow))
        {
            input -= 1f;
        }

        if (Input.GetKey(KeyCode.RightArrow))
        {
            input += 1f;
        }

        if (Mathf.Abs(input) < 0.01f)
        {
            return false;
        }

        float screenSign = ScreenTurnSign();
        float step = input * screenSign * Mathf.Max(1f, keyDegreesPerSecond) * StunScale() * Time.deltaTime;
        angle += step * Mathf.Deg2Rad;
        targetAngle = angle;
        if (ghost)
        {
            ghost.gameObject.SetActive(false);
        }

        return true;
    }

    float ScreenTurnSign()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            return 1f;
        }

        Vector3 camRight = camera.transform.right;
        camRight.y = 0f;
        if (camRight.sqrMagnitude < 0.0001f)
        {
            return 1f;
        }

        camRight.Normalize();
        Vector3 tangent = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
        float along = Vector3.Dot(tangent, camRight);
        return along >= 0f ? 1f : -1f;
    }

    void MoveWithMouseSlide(float dt)
    {
        targetAngle += MouseSlideDegrees(targetAngle) * Mathf.Deg2Rad;
        float current = angle * Mathf.Rad2Deg;
        float desired = targetAngle * Mathf.Rad2Deg;
        float step = Mathf.Max(1f, maxDegreesPerSecond) * StunScale() * dt;
        angle = Mathf.MoveTowardsAngle(current, desired, step) * Mathf.Deg2Rad;
        ShowTarget(desired);
    }

    float MouseSlideDegrees(float fromAngle)
    {
        Vector2 mouse = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        if (mouse.sqrMagnitude < 0.000001f)
        {
            return 0f;
        }

        Vector2 tangent = ScreenRingTangent(fromAngle);
        if (tangent.sqrMagnitude < 0.0001f)
        {
            return 0f;
        }

        float along = Vector2.Dot(mouse, tangent.normalized);
        float sensitivity = Mathf.Max(0.1f, mouseSlideSensitivity);
        if (powerAiming)
        {
            sensitivity *= AimSensitivityScale();
        }

        return along * sensitivity;
    }

    float AimSensitivityScale()
    {
        return Mathf.Clamp(aimSlideSensitivityScale, 0.05f, 1f);
    }

    Vector2 ScreenRingTangent(float fromAngle)
    {
        Camera camera = Camera.main;
        if (camera == null || arena == null)
        {
            return Vector2.zero;
        }

        float radius = arena.InnerRadius - thickness * 0.5f - inwardOffset;
        radius = Mathf.Max(0.1f, radius);
        Vector3 here = arena.Center + new Vector3(Mathf.Sin(fromAngle), 0f, Mathf.Cos(fromAngle)) * radius;
        Vector3 tangent = new Vector3(Mathf.Cos(fromAngle), 0f, -Mathf.Sin(fromAngle));
        Vector3 screenHere = camera.WorldToScreenPoint(here);
        Vector3 screenNext = camera.WorldToScreenPoint(here + tangent);
        return new Vector2(screenNext.x - screenHere.x, screenNext.y - screenHere.y);
    }

    void MoveTowardCursor(Vector3 target, float dt)
    {
        Vector3 offset = target - arena.Center;
        offset.y = 0f;
        if (offset.sqrMagnitude < .0001f)
        {
            if (ghost) ghost.gameObject.SetActive(false);
            return;
        }
        float desired = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
        float current = angle * Mathf.Rad2Deg;
        float step = Mathf.Max(1f, maxDegreesPerSecond) * StunScale() * dt;
        angle = Mathf.MoveTowardsAngle(current, desired, step) * Mathf.Deg2Rad;
        ShowTarget(desired);
    }

    void ShowTarget(float desired)
    {
        ShowTarget(desired, false);
    }

    void ShowTarget(float desired, bool keepVisible)
    {
        float gap = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, desired));
        if (!keepVisible && gap < .5f)
        {
            if (ghost) ghost.gameObject.SetActive(false);
            return;
        }
        if (!ghost)
        {
            var marker = new GameObject("Paddle Target");
            ghost = marker.transform;
            marker.AddComponent<MeshFilter>().sharedMesh = GetComponent<MeshFilter>().sharedMesh;
            var mesh = marker.AddComponent<MeshRenderer>();
            mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mesh.receiveShadows = false;
            ghostMaterial = new Material(Shader.Find("Ring/Rail"));
            ghostMaterial.SetFloat("_Striker", marker.GetComponent<MeshFilter>().sharedMesh.name == "Striker" ? 1 : 0);
            mesh.sharedMaterial = ghostMaterial;
        }
        ghost.gameObject.SetActive(true);
        float fade = keepVisible ? 1f : Mathf.Clamp01(gap / 6f);
        ghostMaterial.color = new Color(.16f, .82f, 1f, .44f * fade);
        SetPose(ghost, desired * Mathf.Deg2Rad);
        ghost.localScale = transform.localScale;
    }

    void ApplyPose()
    {
        if (arena == null || !angleReady)
        {
            return;
        }

        SetPose(transform, angle);
        if (recoilOffset.sqrMagnitude < 0.000001f)
        {
            return;
        }

        Vector3 kicked = transform.position + recoilOffset;
        kicked.y = transform.position.y;
        transform.position = kicked;
    }

    void SetPose(Transform target, float radians)
    {
        float radius = arena.InnerRadius - thickness * 0.5f - inwardOffset;
        radius = Mathf.Max(0.1f, radius);
        Vector3 position = arena.Center + new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)) * radius;
        position.y = arena.FloorY + height * 0.5f;
        target.position = position;
        target.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)));
    }

    public bool TryHit(ref Vector3 ballPosition, float ballRadius, ref Vector3 ballVelocity)
    {
        return RingBoxHit.TryHit(transform, ref ballPosition, ballRadius, ref ballVelocity);
    }

    float StunScale()
    {
        if (!Stunned)
        {
            heavyStun = false;
            return 1f;
        }

        float scale = heavyStun ? heavyStunSpeedScale : stunSpeedScale;
        return Mathf.Clamp(scale, 0.05f, 1f);
    }

    void ApplyStunColor()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer == null || renderer.material == null)
        {
            return;
        }

        if (Stunned && heavyStun)
        {
            bool flash = Mathf.FloorToInt(Time.time * 12f) % 2 == 0;
            renderer.material.color = flash ? new Color(0.72f, 0.72f, 0.74f) : new Color(0.45f, 0.45f, 0.48f);
            return;
        }

        renderer.material.color = Stunned
            ? Color.Lerp(new Color(0.2f, 0.55f, 0.95f), new Color(0.75f, 0.75f, 0.8f), 0.65f)
            : new Color(0.2f, 0.55f, 0.95f);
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
