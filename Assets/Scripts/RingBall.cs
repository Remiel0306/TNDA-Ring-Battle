using UnityEngine;

/// <summary>
/// Planar ball with power hits, parry freeze, ownership, and goals.
/// </summary>
[ExecuteAlways]
public class RingBall : MonoBehaviour
{
    public float radius = 0.2f;
    public float baseSpeed = 4.5f;
    public float bounceSpeed = 4.966f;
    public float spinFromPaddle = 1.5f;
    public float maxSpin = 8f;
    public float curveStrength = 1f;
    public float maxCurveRate = 120f;
    public float spinDecay = 1.5f;
    public float wallSpinCancel = 4f;

    public float powerSpeed = 5.897f;
    public float powerSpinMultiplier = 1.8f;
    public float powerBufferTime = 0.25f;
    public int powerBounceCount = 3;

    public float parryBufferTime = 0.1f;
    public float parryFreezeDelay = 0.01f;
    public float parryFreezeDuration = 3f;
    public float launchSpeedBonus = 3.103f;
    public float launchAngle = 40f;

    public float goalBoostRatio = 0.6f;
    public int goalBoostBounceCount = 4;
    public int chaosBounceCount = 5;
    public int chaosReturnBounceCount = 4;
    public int decoyCount = 5;
    public float decoyColorFade = 0.35f;

    enum BallOwner
    {
        Neutral,
        Player,
        Enemy
    }

    static readonly Color NeutralColor = new Color(0.92f, 0.92f, 0.92f);
    static readonly Color PlayerColor = new Color(0.2f, 0.55f, 0.95f);
    static readonly Color EnemyColor = new Color(0.9f, 0.2f, 0.2f);

    RingArena arena;
    RingPaddle paddle;
    Transform enemyPaddle;
    Transform playerGoal;
    Transform enemyGoal;
    RingSpeedCube[] speedCubes;
    RingPillar[] pillars;
    RingDecoyBall[] decoys;
    Vector3 velocity;
    float spin;
    float currentSpeed;
    float powerPeakSpeed;
    int boostBounceCount;
    bool playReady;
    BallOwner owner;
    bool firstReboundArmed;
    bool chaosActive;
    int chaosBouncesLeft;
    float chaosSpeed;
    float pillarHitLockUntil;

    bool contactPending;
    float contactTime;
    int powerBouncesLeft;

    bool parryFlight;
    float parryBounceTime;
    bool frozen;
    float freezeEndTime;
    Vector3 freezePosition;

    public float Radius => radius;
    public Vector3 PlanarVelocity => velocity;
    public bool IsInPlay => playReady && !frozen;
    public float MaxSpeed => baseSpeed * 2f;

    public static RingBall Spawn(RingArena arena)
    {
        GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballObject.name = "Ball";

        Collider ballCollider = ballObject.GetComponent<Collider>();
        if (ballCollider != null)
        {
            Destroy(ballCollider);
        }

        RingBall ball = ballObject.AddComponent<RingBall>();
        ball.Bind(arena, FindPlayerPaddle());
        return ball;
    }

    void OnEnable()
    {
        EnsureBindings();
        ApplyColor();
        ApplyScale();

        if (Application.isPlaying)
        {
            BeginPlay();
        }
        else
        {
            PlaceAtCenter();
        }
    }

    void Update()
    {
        EnsureBindings();
        ApplyScale();

        if (!Application.isPlaying)
        {
            PlaceAtCenter();
            return;
        }

        if (arena == null || !arena.IsReady)
        {
            return;
        }

        if (!playReady)
        {
            BeginPlay();
        }

        if (!playReady)
        {
            return;
        }

        if (frozen)
        {
            UpdateFrozen();
            return;
        }

        if (!chaosActive)
        {
            ApplyCurve();
        }
        else
        {
            currentSpeed = chaosSpeed;
            velocity = velocity.normalized * chaosSpeed;
        }

        Vector3 position = transform.position + velocity * Time.deltaTime;
        position.y = arena.FloorY + radius;

        if (HandleGoals(ref position))
        {
            transform.position = position;
            return;
        }

        if (BounceOnWall(ref position))
        {
            if (chaosActive)
            {
                RegisterChaosBounce();
            }
            else
            {
                ConsumeFirstRebound();
                RegisterBounce();
                velocity = velocity.normalized * currentSpeed;
            }
        }
        else
        {
            KeepInsideArena(ref position);
        }

        if (paddle != null && paddle.TryHit(ref position, radius, ref velocity))
        {
            if (chaosActive)
            {
                EndChaosAndStartReturn();
            }

            SetOwner(BallOwner.Player);
            ApplyPaddleSpin(paddle.AngularSpeed);
            RegisterBounce();
            velocity = velocity.normalized * currentSpeed;
            position.y = arena.FloorY + radius;
            KeepInsideArena(ref position);
            firstReboundArmed = true;
            BeginContactWindow();
        }
        else if (RingBoxHit.TryHit(enemyPaddle, ref position, radius, ref velocity))
        {
            if (chaosActive)
            {
                RegisterChaosBounce();
            }
            else
            {
                ConsumeFirstRebound();
                SetOwner(BallOwner.Enemy);
                RegisterBounce();
                velocity = velocity.normalized * currentSpeed;
            }

            position.y = arena.FloorY + radius;
            KeepInsideArena(ref position);
            contactPending = false;
        }

        HandleSpeedCubes(ref position);
        HandlePillars(ref position);

        ResolveContactWindow();
        UpdateParryFlight(ref position);

        transform.position = frozen ? freezePosition : position;
        transform.Rotate(Vector3.up, spin * Mathf.Rad2Deg * Time.deltaTime, Space.World);
    }

    public void Bind(RingArena ringArena, RingPaddle ringPaddle)
    {
        arena = ringArena;
        paddle = ringPaddle;
    }

    void BeginPlay()
    {
        if (arena == null)
        {
            return;
        }

        spin = 0f;
        currentSpeed = baseSpeed;
        powerPeakSpeed = baseSpeed;
        boostBounceCount = powerBounceCount;
        powerBouncesLeft = 0;
        contactPending = false;
        parryFlight = false;
        frozen = false;
        firstReboundArmed = false;
        ClearChaos();
        DestroyDecoys();
        SetOwner(BallOwner.Neutral);
        PlaceAtCenter();

        Vector2 direction = Random.insideUnitCircle.normalized;
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.right;
        }

        velocity = new Vector3(direction.x, 0f, direction.y) * currentSpeed;
        playReady = true;
        TintSides();
    }

    bool HandleGoals(ref Vector3 position)
    {
        if (TryScore(enemyGoal, BallOwner.Player, position) || TryScore(playerGoal, BallOwner.Enemy, position))
        {
            BeginPlay();
            position = transform.position;
            return true;
        }

        if (BounceChaosGoal(playerGoal, ref position)
            || BounceChaosGoal(enemyGoal, ref position)
            || BounceOwnedGoal(playerGoal, BallOwner.Player, ref position)
            || BounceOwnedGoal(enemyGoal, BallOwner.Enemy, ref position)
            || BounceNeutralGoal(playerGoal, ref position)
            || BounceNeutralGoal(enemyGoal, ref position))
        {
            position.y = arena.FloorY + radius;
            KeepInsideArena(ref position);
        }

        return false;
    }

    bool TryScore(Transform goal, BallOwner scoringOwner, Vector3 position)
    {
        return !chaosActive && owner == scoringOwner && RingBoxHit.Overlaps(goal, position, radius);
    }

    bool BounceOwnedGoal(Transform goal, BallOwner goalOwner, ref Vector3 position)
    {
        if (owner != goalOwner || !RingBoxHit.TryHit(goal, ref position, radius, ref velocity))
        {
            return false;
        }

        if (chaosActive)
        {
            RegisterChaosBounce();
        }
        else
        {
            ConsumeFirstRebound();
            ApplyGoalBoost();
            velocity = velocity.normalized * currentSpeed;
        }

        return true;
    }

    bool BounceNeutralGoal(Transform goal, ref Vector3 position)
    {
        if (owner != BallOwner.Neutral || !RingBoxHit.TryHit(goal, ref position, radius, ref velocity))
        {
            return false;
        }

        if (chaosActive)
        {
            RegisterChaosBounce();
        }
        else
        {
            ConsumeFirstRebound();
            RegisterBounce();
            velocity = velocity.normalized * currentSpeed;
        }

        return true;
    }

    bool BounceChaosGoal(Transform goal, ref Vector3 position)
    {
        if (!chaosActive || !RingBoxHit.TryHit(goal, ref position, radius, ref velocity))
        {
            return false;
        }

        RegisterChaosBounce();
        return true;
    }

    void ApplyGoalBoost()
    {
        float boostedSpeed = ClampSpeed(currentSpeed + powerSpeed * goalBoostRatio);
        BeginBoost(boostedSpeed, goalBoostBounceCount);
    }

    void HandleSpeedCubes(ref Vector3 position)
    {
        if (speedCubes == null || speedCubes.Length == 0)
        {
            speedCubes = FindObjectsOfType<RingSpeedCube>();
        }

        if (speedCubes == null)
        {
            return;
        }

        for (int i = 0; i < speedCubes.Length; i++)
        {
            RingSpeedCube speedCube = speedCubes[i];
            if (speedCube == null || !RingBoxHit.TryHit(speedCube.transform, ref position, radius, ref velocity))
            {
                continue;
            }

            if (chaosActive)
            {
                RegisterChaosBounce();
            }
            else if (firstReboundArmed && owner == BallOwner.Player)
            {
                firstReboundArmed = false;
                ApplySpeedCube();
                velocity = velocity.normalized * currentSpeed;
            }
            else
            {
                ConsumeFirstRebound();
                RegisterBounce();
                velocity = velocity.normalized * currentSpeed;
            }

            position.y = arena.FloorY + radius;
            KeepInsideArena(ref position);
            return;
        }
    }

    void HandlePillars(ref Vector3 position)
    {
        if (pillars == null || pillars.Length == 0)
        {
            pillars = FindObjectsOfType<RingPillar>();
        }

        if (pillars == null)
        {
            return;
        }

        for (int i = 0; i < pillars.Length; i++)
        {
            RingPillar pillar = pillars[i];
            if (pillar == null || Time.time < pillarHitLockUntil || !pillar.TryHit(ref position, radius, ref velocity))
            {
                continue;
            }

            pillarHitLockUntil = Time.time + 0.12f;

            if (chaosActive)
            {
                RegisterChaosBounce();
            }
            else if (firstReboundArmed && owner == BallOwner.Player)
            {
                firstReboundArmed = false;
                StartChaos(position);
            }
            else
            {
                ConsumeFirstRebound();
                ApplySpeedCube();
                velocity = velocity.normalized * currentSpeed;
            }

            position.y = arena.FloorY + radius;
            KeepInsideArena(ref position);
            return;
        }
    }

    void ApplySpeedCube()
    {
        float goalHitSpeed = ClampSpeed(bounceSpeed + powerSpeed * goalBoostRatio);
        BeginBoost(goalHitSpeed, goalBoostBounceCount);
    }

    void ConsumeFirstRebound()
    {
        firstReboundArmed = false;
    }

    void StartChaos(Vector3 position)
    {
        chaosActive = true;
        chaosSpeed = ClampSpeed(powerSpeed + launchSpeedBonus);
        currentSpeed = chaosSpeed;
        powerBouncesLeft = 0;
        chaosBouncesLeft = Mathf.Max(1, chaosBounceCount);
        WildRedirect();
        SpawnDecoys(position);
        RegisterChaosBounce();
    }

    void RegisterChaosBounce()
    {
        if (!chaosActive)
        {
            return;
        }

        currentSpeed = chaosSpeed;
        WildRedirect();
        chaosBouncesLeft--;
        if (chaosBouncesLeft <= 0)
        {
            EndChaosAndStartReturn();
        }
    }

    void EndChaosAndStartReturn()
    {
        if (!chaosActive)
        {
            return;
        }

        chaosActive = false;
        chaosBouncesLeft = 0;
        BeginBoost(chaosSpeed, chaosReturnBounceCount);
        velocity = velocity.normalized * currentSpeed;
    }

    void ClearChaos()
    {
        chaosActive = false;
        chaosBouncesLeft = 0;
    }

    void WildRedirect()
    {
        Vector2 direction = Random.insideUnitCircle.normalized;
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.right;
        }

        velocity = new Vector3(direction.x, 0f, direction.y) * currentSpeed;
    }

    void SpawnDecoys(Vector3 position)
    {
        DestroyDecoys();
        int count = Mathf.Max(0, decoyCount);
        decoys = new RingDecoyBall[count];
        Color ownerColor = owner == BallOwner.Enemy ? EnemyColor : PlayerColor;
        Color decoyColor = Color.Lerp(ownerColor, Color.white, Mathf.Clamp01(decoyColorFade));

        for (int i = 0; i < count; i++)
        {
            GameObject decoyObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            decoyObject.name = "Decoy Ball";
            Collider decoyCollider = decoyObject.GetComponent<Collider>();
            if (decoyCollider != null)
            {
                Destroy(decoyCollider);
            }

            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = Vector2.right;
            }

            Vector3 start = position + new Vector3(direction.x, 0f, direction.y) * (radius * 4f);
            start.y = arena.FloorY + radius;
            RingDecoyBall decoy = decoyObject.AddComponent<RingDecoyBall>();
            decoy.Init(arena, start, new Vector3(direction.x, 0f, direction.y), chaosSpeed, radius, decoyColor, chaosBounceCount);
            decoys[i] = decoy;
        }
    }

    void DestroyDecoys()
    {
        if (decoys == null)
        {
            return;
        }

        for (int i = 0; i < decoys.Length; i++)
        {
            if (decoys[i] != null)
            {
                Destroy(decoys[i].gameObject);
            }
        }

        decoys = null;
    }

    void BeginBoost(float peakSpeed, int bounceCount)
    {
        peakSpeed = ClampSpeed(peakSpeed);
        powerPeakSpeed = peakSpeed;
        currentSpeed = peakSpeed;
        boostBounceCount = Mathf.Max(1, bounceCount);
        powerBouncesLeft = boostBounceCount;
    }

    void BeginContactWindow()
    {
        contactPending = true;
        contactTime = Time.time;
        ResolveContactWindow();
    }

    void ResolveContactWindow()
    {
        if (!contactPending || paddle == null)
        {
            return;
        }

        bool rightBuffered = paddle.WasRightClickedWithin(parryBufferTime)
            || paddle.LastRightPressTime >= contactTime;
        bool leftBuffered = paddle.WasLeftClickedWithin(powerBufferTime)
            || paddle.LastLeftPressTime >= contactTime;

        if (rightBuffered && Time.time - contactTime <= parryBufferTime)
        {
            paddle.ConsumeRightClick();
            paddle.ConsumeLeftClick();
            StartParry();
            contactPending = false;
            return;
        }

        if (leftBuffered && Time.time - contactTime <= powerBufferTime)
        {
            paddle.ConsumeLeftClick();
            ApplyPowerHit();
            contactPending = false;
            return;
        }

        if (Time.time - contactTime > powerBufferTime)
        {
            contactPending = false;
        }
    }

    void ApplyPowerHit()
    {
        BeginBoost(powerSpeed, powerBounceCount);
        spin *= powerSpinMultiplier;
        float powerMaxSpin = maxSpin * powerSpinMultiplier;
        spin = Mathf.Clamp(spin, -powerMaxSpin, powerMaxSpin);
        if (velocity.sqrMagnitude > 0.0001f)
        {
            velocity = velocity.normalized * currentSpeed;
        }
    }

    void StartParry()
    {
        parryFlight = true;
        parryBounceTime = Time.time;
        contactPending = false;
        powerBouncesLeft = 0;
    }

    void UpdateParryFlight(ref Vector3 position)
    {
        if (!parryFlight)
        {
            return;
        }

        if (Time.time - parryBounceTime < parryFreezeDelay)
        {
            return;
        }

        frozen = true;
        parryFlight = false;
        freezePosition = position;
        freezePosition.y = arena.FloorY + radius;
        position = freezePosition;
        freezeEndTime = Time.time + parryFreezeDuration;
        velocity = Vector3.zero;
        spin = 0f;
        SetBallColor(new Color(1f, 0.85f, 0.2f));
    }

    void UpdateFrozen()
    {
        transform.position = freezePosition;

        bool launchPressed = paddle != null && paddle.LeftPressedThisFrame;
        if (launchPressed || Time.time >= freezeEndTime)
        {
            if (launchPressed)
            {
                paddle.ConsumeLeftClick();
            }

            LaunchFromParry();
        }
    }

    void LaunchFromParry()
    {
        frozen = false;
        SetOwner(BallOwner.Player);
        BeginBoost(ClampSpeed(powerSpeed + launchSpeedBonus), powerBounceCount);
        firstReboundArmed = true;

        Vector3 direction = paddle != null ? paddle.FaceDirection : Vector3.forward;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = arena.Center - transform.position;
            direction.y = 0f;
        }

        direction.Normalize();
        float side = paddle != null ? paddle.GetHitSide(transform.position) : 0f;
        direction = Quaternion.AngleAxis(side * launchAngle, Vector3.up) * direction;
        velocity = direction * currentSpeed;

        if (paddle != null)
        {
            ApplyPaddleSpin(paddle.AngularSpeed);
        }
    }

    void RegisterBounce()
    {
        if (powerBouncesLeft <= 0)
        {
            currentSpeed = ClampSpeed(bounceSpeed);
            return;
        }

        powerBouncesLeft--;
        float t = 1f - powerBouncesLeft / (float)Mathf.Max(1, boostBounceCount);
        currentSpeed = ClampSpeed(Mathf.Lerp(powerPeakSpeed, baseSpeed, t));
        if (powerBouncesLeft <= 0)
        {
            currentSpeed = baseSpeed;
        }
    }

    float ClampSpeed(float speed)
    {
        return Mathf.Min(speed, MaxSpeed);
    }

    void PlaceAtCenter()
    {
        if (arena == null || !arena.IsReady)
        {
            return;
        }

        transform.position = new Vector3(arena.Center.x, arena.FloorY + radius, arena.Center.z);
    }

    void ApplyCurve()
    {
        if (Mathf.Abs(spin) < 0.0001f || velocity.sqrMagnitude < 0.0001f)
        {
            spin = 0f;
            return;
        }

        float turnRate = Mathf.Clamp(spin * curveStrength, -maxCurveRate * Mathf.Deg2Rad, maxCurveRate * Mathf.Deg2Rad);
        velocity = Quaternion.AngleAxis(turnRate * Mathf.Rad2Deg * Time.deltaTime, Vector3.up) * velocity;
        velocity = velocity.normalized * currentSpeed;
        spin = Mathf.MoveTowards(spin, 0f, spinDecay * Time.deltaTime);
    }

    bool BounceOnWall(ref Vector3 position)
    {
        Vector3 offset = position - arena.Center;
        offset.y = 0f;
        float distance = offset.magnitude;
        float limit = arena.InnerRadius - radius;

        if (distance <= limit || distance <= 0.0001f)
        {
            return false;
        }

        Vector3 normal = offset / distance;
        position = arena.Center + normal * limit;
        position.y = arena.FloorY + radius;
        velocity = Vector3.Reflect(velocity, normal);
        velocity.y = 0f;
        spin = Mathf.MoveTowards(spin, 0f, Mathf.Max(0f, wallSpinCancel));
        return true;
    }

    void ApplyPaddleSpin(float angularSpeed)
    {
        spin += angularSpeed * spinFromPaddle;
        float spinLimit = powerBouncesLeft > 0 ? maxSpin * powerSpinMultiplier : maxSpin;
        spin = Mathf.Clamp(spin, -spinLimit, spinLimit);
    }

    void KeepInsideArena(ref Vector3 position)
    {
        Vector3 offset = position - arena.Center;
        offset.y = 0f;
        float distance = offset.magnitude;
        float limit = arena.InnerRadius - radius;
        if (distance > limit && distance > 0.0001f)
        {
            Vector3 normal = offset / distance;
            position = arena.Center + normal * limit;
            position.y = arena.FloorY + radius;
        }
    }

    void SetOwner(BallOwner nextOwner)
    {
        owner = nextOwner;
        if (owner == BallOwner.Player)
        {
            SetBallColor(PlayerColor);
        }
        else if (owner == BallOwner.Enemy)
        {
            SetBallColor(EnemyColor);
        }
        else
        {
            SetBallColor(NeutralColor);
        }
    }

    void EnsureBindings()
    {
        if (arena == null || !arena.IsReady)
        {
            arena = RingArena.FindOrCreate();
        }

        if (paddle == null)
        {
            paddle = FindPlayerPaddle();
        }

        if (playerGoal == null)
        {
            playerGoal = FindNamed("Player Goal");
        }

        if (enemyGoal == null)
        {
            enemyGoal = FindNamed("Enemy Goal");
        }

        if (enemyPaddle == null)
        {
            enemyPaddle = FindNamed("Enemy Paddle");
            if (enemyPaddle == null)
            {
                enemyPaddle = FindNamed("Cube");
            }
        }

        speedCubes = FindObjectsOfType<RingSpeedCube>();
        pillars = FindObjectsOfType<RingPillar>();
    }

    static RingPaddle FindPlayerPaddle()
    {
        GameObject playerObject = GameObject.Find("Paddle");
        if (playerObject != null)
        {
            return playerObject.GetComponent<RingPaddle>();
        }

        return FindObjectOfType<RingPaddle>();
    }

    static Transform FindNamed(string objectName)
    {
        GameObject found = GameObject.Find(objectName);
        return found != null ? found.transform : null;
    }

    void TintSides()
    {
        Tint(playerGoal, PlayerColor);
        Tint(enemyGoal, EnemyColor);
        Tint(enemyPaddle, EnemyColor);
        if (paddle != null)
        {
            Tint(paddle.transform, PlayerColor);
        }
    }

    static void Tint(Transform target, Color color)
    {
        if (target == null)
        {
            return;
        }

        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null && renderer.material != null)
        {
            renderer.material.color = color;
        }
    }

    void ApplyScale()
    {
        transform.localScale = Vector3.one * (radius * 2f);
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
        material.color = NeutralColor;
        renderer.material = material;
    }

    void SetBallColor(Color color)
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null && renderer.material != null)
        {
            renderer.material.color = color;
        }
    }
}
