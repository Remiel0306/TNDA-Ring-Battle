using UnityEngine;

/// <summary>
/// Planar ball with power hits, parry freeze, ownership, and goals.
/// </summary>
[ExecuteAlways]
public class RingBall : MonoBehaviour
{
    // Serialized speeds retain their original tuning. Scale linear speeds only.
    public const float SpeedScale = .8f;
    public float radius = 0.2f;
    public float baseSpeed = 5f;
    public float bounceSpeed = 5f;
    public float spinFromPaddle = 1.5f;
    public float maxSpin = 8f;
    public float curveStrength = 1f;
    public float maxCurveRate = 120f;
    public float spinDecay = 1.5f;

    public float powerSpeed = 12f;
    public float powerSpinMultiplier = 1.8f;
    public float powerBufferTime = 0.25f;
    public int powerBounceCount = 3;
    public int powerStunBounces = 2;
    public float powerStunSeconds = 1.5f;

    public float parryBufferTime = 0.1f;
    public float parryFreezeDelay = 0.01f;
    public float parryFreezeDuration = 3f;
    public float launchSpeedBonus = 8f;
    public float launchAngle = 40f;

    public float goalBoostRatio = 0.6f;
    public int goalBoostBounceCount = 4;
    public float powerAimSeconds = 2f;
    public float powerAimTimeScale = 0.2f;
    public float powerAimFullSpinDegrees = 24f;
    public float powerAimLineExtend = 1.2f;
    public float powerAimLineLength = 0f;
    public float powerAimSpinScale = 1.55f;
    public float powerAimCurveScale = 1.7f;

    [Header("Trail")]
    [Tooltip("尾流長度倍率。1 為原本長度。")]
    public float trailLifetimeScale = 1.8f;

    [Header("Hit Burst")]
    [Tooltip("碰撞核心閃光顏色。")]
    public Color hitFlashColor = new Color(1f, 1f, 1f, 1f);
    [Tooltip("沿碰撞法線的光束顏色。")]
    public Color hitBeamColor = new Color(0.35f, 0.72f, 1f, 1f);
    [Tooltip("細碎火花顏色。")]
    public Color hitSparkColor = new Color(1f, 0.45f, 0.82f, 1f);
    [Tooltip("核心閃光大小。")]
    public float hitFlashSize = 0.34f;
    [Tooltip("光束長度。")]
    public float hitBeamLength = 0.52f;
    [Tooltip("光束寬度。")]
    public float hitBeamWidth = 0.055f;
    [Tooltip("火花大小。")]
    public float hitSparkSize = 0.035f;
    [Tooltip("火花數量。")]
    public int hitSparkCount = 10;
    [Tooltip("碰撞特效整體縮放。")]
    public float hitBurstScale = 1f;

    [Header("Wall Debris")]
    [Tooltip("撞邊碎石最少數量。")]
    public int debrisCountMin = 3;
    [Tooltip("撞邊碎石最多數量。")]
    public int debrisCountMax = 4;
    [Tooltip("大碎石相對球直徑的倍率。")]
    public float debrisLargeScale = 1f;
    [Tooltip("中碎石最小倍率。")]
    public float debrisMediumScaleMin = 0.5f;
    [Tooltip("中碎石最大倍率。")]
    public float debrisMediumScaleMax = 0.7f;
    [Tooltip("小碎石最小倍率。")]
    public float debrisSmallScaleMin = 0.25f;
    [Tooltip("小碎石最大倍率。")]
    public float debrisSmallScaleMax = 0.4f;
    [Tooltip("碎石最短縮小時間。")]
    public float debrisLifetimeMin = 0.4f;
    [Tooltip("碎石最長縮小時間。")]
    public float debrisLifetimeMax = 0.7f;
    [Tooltip("碎石噴散初速。")]
    public float debrisSpeed = 1.7f;
    [Tooltip("碎石自轉速度。")]
    public float debrisSpin = 260f;
    [Tooltip("碎石藍色。")]
    public Color debrisBlueColor = new Color(0.28f, 0.68f, 1f, 1f);
    [Tooltip("碎石粉色。")]
    public Color debrisPinkColor = new Color(1f, 0.42f, 0.82f, 1f);
    [Tooltip("碎石白色。")]
    public Color debrisWhiteColor = new Color(1f, 1f, 1f, 1f);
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
    RingPillar pocket;
    RingBlackHole blackHole;
    bool inPocket;
    bool orbiting;
    float orbitAngle;
    float orbitTurned;
    float orbitSign;
    float orbitRadius;
    Vector3 orbitExitDirection;
    float releaseTime;
    Vector3 entryDirection;
    bool ignoreField;
    float fieldDwell;
    RingGoalRotator goalMotion;

    void Sound(RingAudio.Cue cue)
    {
        if (arena.TryGetComponent(out RingAudio audio)) audio.Play(cue);
        if (cue == RingAudio.Cue.Wall || cue == RingAudio.Cue.Paddle || cue == RingAudio.Cue.Power ||
            cue == RingAudio.Cue.Split || cue == RingAudio.Cue.Rotor)
        {
            Color tint = owner == BallOwner.Player ? PlayerColor :
                owner == BallOwner.Enemy ? EnemyColor : NeutralColor;
            wake?.Flash(transform.position, tint, cue == RingAudio.Cue.Power || cue == RingAudio.Cue.Split);
        }
    }

    RingRotor[] rotors;
    RingBall primary;
    const int MaxBalls = 5;
    RingBall[] volley;
    int skipFrame = -1;
    Vector3 velocity;
    float spin;
    float currentSpeed;
    float powerPeakSpeed;
    int boostBounceCount;
    bool playReady;
    bool stageHidden;
    bool goalHold;
    bool serveAfterGoal;
    bool serveTowardPlayer;
    RingScore scoreboard;
    bool GoalPaused => scoreboard && (scoreboard.ReadingGuide || scoreboard.Focusing || scoreboard.GameOver);
    BallOwner owner;
    bool playerDirectShot;
    bool contactPending;
    float contactTime;
    int powerBouncesLeft;
    int powerThreatBounces;
    BallOwner powerThreatFrom;
    bool pendingPowerPunish;

    bool parryPower;
    RingCameraShake cameraShake;
    bool parryFlight;
    float parryBounceTime;
    bool frozen;
    float freezeEndTime;
    Vector3 freezePosition;
    bool powerAiming;
    bool parryAiming;
    bool clickBurstActive;
    bool aimCurveBoost;
    static RingBall activeAimBall;
    float powerAimStartUnscaled;
    Vector3 powerAimPosition;
    Vector3 powerAimVelocity;
    float powerAimSavedSpin;
    LineRenderer powerAimLine;
    Material powerAimLineMaterial;

    public float Radius => radius;
    public float PowerSpeed => powerSpeed;
    public Vector3 PlanarVelocity => velocity;
    public Vector3 StageVelocity => velocity;
    public Color TeamColor => owner == BallOwner.Player ? PlayerColor :
        owner == BallOwner.Enemy ? EnemyColor : NeutralColor;
    public bool StageLive => playReady && !stageHidden && !goalHold && gameObject.activeInHierarchy;
    public bool IsStagePrimary => primary == null;
    public RingBall StageRoot => primary ? primary : this;
    public bool IsInPlay => playReady && !frozen && !inPocket && !goalHold;
    public bool IsPowerAiming => powerAiming || parryAiming;
    public LineRenderer AimLine => powerAimLine;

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

    RingSpinTrail wake;

    void LateUpdate()
    {
        if (!Application.isPlaying || !IsInPlay || GoalPaused) return;
        if (wake == null) wake = new RingSpinTrail();
        Color team = owner == BallOwner.Player ? PlayerColor :
            owner == BallOwner.Enemy ? EnemyColor : NeutralColor;
        wake.Draw(transform.position, radius, team, spin, trailLifetimeScale);
    }

    void OnDisable()
    {
        CancelPowerAim(false);
        wake?.Clear();
    }

    void OnEnable()
    {
        EnsureBindings();
        RingLowPoly.ApplyMesh(gameObject, RingLowPoly.Icosahedron());
        if (Application.isPlaying && !ballMaterial) ApplyColor();
        ApplyScale();

        if (!Application.isPlaying) PlaceAtCenter();
    }

    void Update()
    {
        if (Application.isPlaying && !scoreboard && arena) scoreboard = arena.GetComponent<RingScore>();
        if (GoalPaused) return;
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

        if (stageHidden)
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

        if (goalHold)
        {
            RingScore score = arena.GetComponent<RingScore>();
            if (score == null || score.AnnouncementFinished)
            {
                goalHold = false;
                BeginPlay();
            }

            return;
        }

        if (inPocket)
        {
            UpdatePocket(Time.time);
            return;
        }

        if (orbiting)
        {
            UpdateCenterOrbit(Time.deltaTime);
            return;
        }

        if (frozen)
        {
            UpdateFrozen();
            return;
        }

        if (powerAiming || parryAiming)
        {
            UpdatePowerAim();
            return;
        }

        if (skipFrame == Time.frameCount) return;
        ApplyCurve();
        // Small steps keep fast parry shots from skipping the pocket or rims.
        float dt = Time.deltaTime;
        int steps = Mathf.Max(1, Mathf.CeilToInt(currentSpeed * dt / radius));
        for (int i = 0; i < steps; i++)
            if (!Advance(dt / steps)) break;
    }

    bool Advance(float dt)
    {
        if (FindObjectOfType<RingStageThree>() == null)
        {
            ApplyBlackHole(dt);
        }
        Vector3 position = transform.position + velocity * dt;
        position.y = arena.FloorY + radius;
        RingStageThree stageThree = FindObjectOfType<RingStageThree>();
        if (stageThree != null && stageThree.ScoringLocked && RingBoxHit.Overlaps(owner == BallOwner.Player ? enemyGoal : playerGoal, position, radius))
        {
            RingBoxHit.TryHit(owner == BallOwner.Player ? enemyGoal : playerGoal, ref position, radius, ref velocity);
            velocity = velocity.normalized * currentSpeed;
        }
        else if (HandleGoals(ref position)) return false;
        Vector3 incoming = velocity;
        if (BounceOnWall(ref position))
        {
            RingRimGlow.Pulse(arena, position, radius);
            Vector3 wallNormal = BounceNormal(incoming, velocity, arena.Center - position);
            PlayHitBurst(position, wallNormal);
            PlayWallDebris(position, wallNormal);
            Sound(RingAudio.Cue.Wall);
            RegisterBounce();
            playerDirectShot = false;
            velocity = velocity.normalized * currentSpeed;
        }

        incoming = velocity;
        bool freedPlayer = RingBoxHit.ReleaseBehind(paddle != null ? paddle.transform : null, ref position, radius, ref velocity);
        bool freedEnemy = RingBoxHit.ReleaseBehind(enemyPaddle, ref position, radius, ref velocity);
        if (freedPlayer || freedEnemy)
        {
            Vector3 releaseNormal = freedPlayer && paddle != null ? -paddle.transform.forward : Vector3.zero;
            if (freedEnemy && enemyPaddle != null)
            {
                releaseNormal += -enemyPaddle.forward;
            }

            PlayHitBurst(position, BounceNormal(incoming, velocity, releaseNormal));
            position.y = arena.FloorY + radius;
            KeepInsideArena(ref position);
            if (velocity.sqrMagnitude > 0.0001f)
            {
                velocity = velocity.normalized * currentSpeed;
            }
        }

        incoming = velocity;
        if (!freedPlayer && paddle != null && paddle.TryHit(ref position, radius, ref velocity))
        {
            if (paddle.CanStartPowerAim || paddle.CanStartParry(parryBufferTime))
            {
                clickBurstActive = true;
            }

            PlayHitBurst(position, BounceNormal(incoming, velocity, paddle.FaceDirection));
            Sound(RingAudio.Cue.Paddle);
            bool threatActive = powerThreatBounces > 0;
            bool punish = threatActive && powerThreatFrom == BallOwner.Enemy;
            bool heavy = parryPower && threatActive && powerThreatFrom == BallOwner.Enemy;
            powerThreatBounces = 0;
            parryPower = false;
            pendingPowerPunish = punish;
            SetOwner(BallOwner.Player);
            playerDirectShot = true;
            ShakeCamera();
            if (heavy)
            {
                paddle.HeavyStun(powerStunSeconds);
            }

            ApplyPaddleSpin(paddle.AngularSpeed);
            RegisterBounce();
            velocity = velocity.normalized * currentSpeed;
            KeepInsideArena(ref position);
            if (paddle.CanStartParry(parryBufferTime) && !AimTakenByOtherBall())
            {
                paddle.ConsumeRightClick();
                StartParry();
                BeginParryAim(position);
                transform.position = powerAimPosition;
                return false;
            }

            if (paddle.CanStartPowerAim && !AimTakenByOtherBall())
            {
                BeginPowerAim(position);
                transform.position = powerAimPosition;
                return false;
            }

            BeginContactWindow();
            if (!contactPending)
            {
                FinishPowerPunish();
            }
        }
        else if (!freedEnemy && RingBoxHit.TryHit(enemyPaddle, ref position, radius, ref velocity))
        {
            PlayHitBurst(position, BounceNormal(incoming, velocity, enemyPaddle != null ? enemyPaddle.forward : Vector3.forward));
            Sound(RingAudio.Cue.Paddle);
            bool threatActive = powerThreatBounces > 0;
            bool punish = threatActive && powerThreatFrom == BallOwner.Player;
            bool heavy = parryPower && threatActive && powerThreatFrom == BallOwner.Player;
            powerThreatBounces = 0;
            parryPower = false;
            RingEnemyPaddle enemy = EnemyPaddle();
            bool parried = punish && enemy != null && enemy.TryParry();
            if (punish && !parried && enemy != null)
            {
                enemy.Stun(powerStunSeconds * 0.5f);
            }

            SetOwner(BallOwner.Enemy);
            playerDirectShot = false;
            ShakeCamera();
            if (heavy && enemy != null)
            {
                enemy.HeavyStun(powerStunSeconds);
            }

            if (parried)
            {
                ApplyEnemyPower();
                parryPower = true;
            }
            else if (!punish && enemy != null && enemy.TryPowerShot())
            {
                ApplyEnemyPower();
            }
            else
            {
                RegisterBounce();
                velocity = velocity.normalized * currentSpeed;
            }

            KeepInsideArena(ref position);
            contactPending = false;
        }

        if (!ignoreField && TryCenterOrbit(transform.position, position))
        {
            return false;
        }

        if (!ignoreField && blackHole && blackHole.Repelling)
        {
            // A direct hit must also reverse fast shots that penetrate the field.
            Vector3 normal = position - blackHole.transform.position;
            normal.y = 0;
            float limit = (pocket ? pocket.radius : .27f) + radius;
            if (normal.sqrMagnitude < limit * limit && Vector3.Dot(normal, velocity) < 0)
            {
                position += normal.normalized * limit - normal;
                velocity = Vector3.Reflect(velocity, normal.normalized);
                PlayHitBurst(position, normal.normalized);
                Sound(RingAudio.Cue.Rotor);
                ConsumeThreatBounce();
            }
        }
        else if (FindObjectOfType<RingStageThree>() == null && !ignoreField && TryVolley(position)) return false;
        RingStageTwo stageTwo = FindObjectOfType<RingStageTwo>();
        if (stageTwo != null && stageTwo.TryHitPillar(ref position, radius, ref velocity, ref spin))
        {
            Sound(RingAudio.Cue.Wall);
            RegisterBounce();
            playerDirectShot = false;
            currentSpeed = Mathf.Min(24f, currentSpeed * stageTwo.LastHitSpeedScale);
            velocity = velocity.normalized * currentSpeed;
        }
        if (stageThree != null && stageThree.TryCatch(this, ref position))
        {
            return false;
        }
        if (stageTwo != null)
        {
            Transform[] boostPaddles = stageTwo.Paddles;
            for (int i = 0; i < boostPaddles.Length; i++)
            {
                if (stageTwo.TryPassPaddle(boostPaddles[i], transform.position, position, radius))
                {
                    Sound(RingAudio.Cue.Paddle);
                    stageTwo.PlayPaddleWave(boostPaddles[i], velocity);
                    if (owner == BallOwner.Player)
                    {
                        currentSpeed = Mathf.Max(0.1f, powerSpeed * SpeedScale - 0.4f);
                        velocity = velocity.normalized * currentSpeed;
                    }

                    break;
                }

                if (stageTwo.TryHitPaddle(boostPaddles[i], transform.position, ref position, radius, ref velocity))
                {
                    Sound(RingAudio.Cue.Paddle);
                    RegisterBounce();
                    bool boost = owner == BallOwner.Player && playerDirectShot;
                    playerDirectShot = false;
                    if (boost)
                    {
                        currentSpeed = Mathf.Max(0.1f, powerSpeed * SpeedScale - 0.4f);
                        stageTwo.PlayPaddleWave(boostPaddles[i], velocity);
                    }

                    velocity = velocity.normalized * currentSpeed;
                    break;
                }
            }
        }
        foreach (var rotor in rotors)
        {
            if (rotor && rotor.TryHit(ref position, radius, ref velocity, ref spin))
            {
                Vector3 rotorNormal = position - rotor.transform.position;
                rotorNormal.y = 0f;
                PlayHitBurst(position, rotorNormal);
                Sound(RingAudio.Cue.Rotor);
                ShakeCamera();
                BeginBoost(velocity.magnitude, goalBoostBounceCount);
            }
        }
        ResolveContactWindow();
        UpdateParryFlight(ref position);
        transform.position = frozen ? freezePosition : position;
        transform.Rotate(Vector3.up, spin * Mathf.Rad2Deg * dt, Space.World);
        return !frozen;
    }

    public void Bind(RingArena ringArena, RingPaddle ringPaddle)
    {
        arena = ringArena;
        if (ringPaddle != null)
        {
            paddle = ringPaddle;
        }
    }

    public void AdoptPrimary(RingBall root)
    {
        primary = root;
    }

    public void StageLaunch(Vector3 start, Vector3 direction, float speed, float shotSpin)
    {
        stageHidden = false;
        playReady = true;
        goalHold = false;
        frozen = false;
        inPocket = false;
        gameObject.SetActive(true);
        SetBallVisible(true);
        transform.position = start;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector3.forward;
        }

        currentSpeed = speed;
        velocity = direction.normalized * speed;
        spin = shotSpin;
        skipFrame = Time.frameCount;
    }

    public void StagePark()
    {
        stageHidden = true;
        playReady = false;
        velocity = Vector3.zero;
        spin = 0f;
        wake?.Clear();
        SetBallVisible(false);
    }

    public void StageReflect(Vector3 normal)
    {
        velocity = Vector3.Reflect(velocity, normal);
        velocity.y = 0f;
        if (velocity.sqrMagnitude > 0.0001f)
        {
            velocity = velocity.normalized * currentSpeed;
        }
    }

    public void StageSetVelocity(Vector3 next)
    {
        next.y = 0f;
        velocity = next.sqrMagnitude > 0.0001f ? next.normalized * currentSpeed : velocity;
    }

    public void EndGoalFocus()
    {
        ClearExtraBalls();
        BeginPlay();
        skipFrame = Time.frameCount;
    }

    public void ClearServeSide()
    {
        serveAfterGoal = false;
    }

    void ClearExtraBalls()
    {
        if (volley != null)
        {
            for (int i = 1; i < volley.Length; i++)
                if (volley[i]) volley[i].gameObject.SetActive(false);
        }

        RingStageThree stageThree = FindObjectOfType<RingStageThree>();
        if (stageThree != null)
        {
            stageThree.ClearRound();
        }
    }

    public void HoldForResult()
    {
        ClearExtraBalls();
        HoldAfterGoal();
    }

    void HoldAfterGoal()
    {
        goalHold = true;
        playReady = true;
        velocity = Vector3.zero;
        frozen = false;
        inPocket = false;
        orbiting = false;
        parryFlight = false;
        contactPending = false;
        CancelPowerAim(false);
        aimCurveBoost = false;
        wake?.Clear();
        SetBallVisible(false);
        PlaceAtCenter();
    }

    void SetBallVisible(bool visible)
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.enabled = visible;
        }
    }

    void BeginPlay()
    {
        if (arena == null)
        {
            return;
        }

        wake?.Clear();
        goalHold = false;
        inPocket = false;
        orbiting = false;
        ignoreField = true;
        fieldDwell = 0f;
        ApplyScale();
        spin = 0f;
        currentSpeed = baseSpeed * SpeedScale;
        powerPeakSpeed = baseSpeed * SpeedScale;
        boostBounceCount = powerBounceCount;
        powerBouncesLeft = 0;
        contactPending = false;
        parryFlight = false;
        frozen = false;
        CancelPowerAim(false);
        aimCurveBoost = false;
        parryPower = false;
        clickBurstActive = false;
        powerThreatBounces = 0;
        pendingPowerPunish = false;
        SetOwner(BallOwner.Neutral);
        playerDirectShot = false;
        stageHidden = false;
        SetBallVisible(true);
        PlaceAtCenter();
        RingStageThree openingStage = FindObjectOfType<RingStageThree>();
        if (openingStage != null)
        {
            openingStage.MarkClearing(this);
        }

        Vector3 direction = ServeDirection();
        velocity = direction * currentSpeed;
        playReady = true;
        TintSides();
    }

    bool HandleGoals(ref Vector3 position)
    {
        if (!goalMotion) goalMotion = arena.GetComponent<RingGoalRotator>();
        Transform target = owner == BallOwner.Player ? enemyGoal : playerGoal;
        if (owner != BallOwner.Neutral && RingBoxHit.Overlaps(target, position, radius))
        {
            scoreboard = arena.GetComponent<RingScore>();
            if (!scoreboard.AnnouncementFinished) return true;
            bool playerScored = owner == BallOwner.Player;
            Sound(playerScored ? RingAudio.Cue.Point : RingAudio.Cue.Lost);
            RingBall root = primary ? primary : this;
            // End slow-motion aiming before recording the pause time scale.
            root.CancelPowerAim(false);
            if (root.volley != null)
                foreach (var shot in root.volley)
                    if (shot && shot != root && shot.gameObject.activeSelf)
                        shot.CancelPowerAim(false);
            transform.position = position;
            PlayHitBurst(position, velocity.sqrMagnitude > 0.0001f ? velocity.normalized : Vector3.forward);
            scoreboard.ShowGoal(playerScored, position, root);
            root.serveAfterGoal = true;
            root.serveTowardPlayer = !playerScored;
            return true;
        }

        Vector3 incoming = velocity;
        if (RingBoxHit.TryHit(playerGoal, ref position, radius, ref velocity)
            || RingBoxHit.TryHit(enemyGoal, ref position, radius, ref velocity))
        {
            PlayHitBurst(position, BounceNormal(incoming, velocity, velocity));
            if (owner == BallOwner.Neutral) RegisterBounce();
            else
            {
                ConsumeThreatBounce();
                BeginBoost(currentSpeed + powerSpeed * goalBoostRatio * SpeedScale, goalBoostBounceCount);
            }
            velocity = velocity.normalized * currentSpeed;
            transform.position = position;
            return true;
        }
        return false;
    }

    bool TryCenterOrbit(Vector3 from, Vector3 to)
    {
        if (!blackHole || (pocket && pocket.splitEnabled))
        {
            return false;
        }

        Vector3 center = blackHole.transform.position;
        center.y = 0f;
        Vector3 start = from;
        Vector3 end = to;
        start.y = 0f;
        end.y = 0f;
        float core = CenterOrbitRadius();
        if (!SegmentHitsCore(start, end, center, core))
        {
            return false;
        }

        Vector3 travel = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : (end - start).normalized;
        if (travel.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        orbiting = true;
        orbitExitDirection = travel;
        orbitSign = Random.value < 0.5f ? -1f : 1f;
        orbitRadius = Mathf.Max(core, 0.12f);
        orbitTurned = 0f;
        Vector3 entry = start - center;
        if (entry.sqrMagnitude < 0.0001f)
        {
            entry = -travel;
        }

        orbitAngle = Mathf.Atan2(entry.x, entry.z);
        contactPending = false;
        wake?.Clear();
        Sound(RingAudio.Cue.Rotor);
        PlaceOnOrbit();
        return true;
    }

    float CenterOrbitRadius()
    {
        float core = pocket ? pocket.radius : 0.27f;
        return Mathf.Max(0.08f, core * 0.55f);
    }

    static bool SegmentHitsCore(Vector3 from, Vector3 to, Vector3 center, float core)
    {
        Vector3 delta = to - from;
        float lengthSq = delta.sqrMagnitude;
        float t = lengthSq > 0.000001f ? Mathf.Clamp01(Vector3.Dot(center - from, delta) / lengthSq) : 0f;
        Vector3 closest = from + delta * t;
        return (closest - center).sqrMagnitude <= core * core;
    }

    void UpdateCenterOrbit(float dt)
    {
        float speed = Mathf.Max(currentSpeed, 3f);
        float step = speed * dt / Mathf.Max(0.05f, orbitRadius);
        orbitAngle += orbitSign * step;
        orbitTurned += step;
        PlaceOnOrbit();
        if (orbitTurned < Mathf.PI * 2f)
        {
            return;
        }

        orbiting = false;
        ignoreField = true;
        fieldDwell = 0f;
        Vector3 center = blackHole.transform.position;
        Vector3 exit = center + orbitExitDirection * (orbitRadius + radius + 0.02f);
        exit.y = arena.FloorY + radius;
        transform.position = exit;
        velocity = orbitExitDirection * currentSpeed;
        skipFrame = Time.frameCount;
    }

    void PlaceOnOrbit()
    {
        Vector3 center = blackHole.transform.position;
        Vector3 point = center + new Vector3(Mathf.Sin(orbitAngle), 0f, Mathf.Cos(orbitAngle)) * orbitRadius;
        point.y = arena.FloorY + radius;
        transform.position = point;
        Vector3 tangent = new Vector3(Mathf.Cos(orbitAngle), 0f, -Mathf.Sin(orbitAngle)) * orbitSign;
        velocity = tangent.normalized * currentSpeed;
    }

    bool TryVolley(Vector3 position)
    {
        if (!pocket || !pocket.splitEnabled || owner == BallOwner.Neutral || !pocket.Contains(position)) return false;
        if (velocity.sqrMagnitude < .000001f) return false;

        // Keep this ball active while waiting so it still occupies one slot.
        entryDirection = velocity.normalized;
        velocity = Vector3.zero;
        frozen = parryFlight = contactPending = false;
        wake?.Clear();
        inPocket = true;
        releaseTime = Time.time + pocket.splitDelay;
        Vector3 center = pocket.transform.position;
        center.y = arena.FloorY + radius;
        transform.position = center;
        Sound(RingAudio.Cue.Pocket);
        return true;
    }

    void UpdatePocket(float now)
    {
        float remaining = releaseTime - now;
        if (remaining > 0)
        {
            float t = Mathf.Clamp01(remaining / Mathf.Max(.001f, pocket.splitDelay));
            transform.localScale = Vector3.one * (radius * 2f * Mathf.Lerp(.18f, 1f, t * t));
            return;
        }

        inPocket = false;
        ApplyScale();
        RingBall root = primary ? primary : this;
        if (root.volley == null)
        {
            root.volley = new RingBall[MaxBalls];
            root.volley[0] = root;
        }

        // The entering ball is always the straight shot. Claim only free slots
        // at release, including when two balls leave the pocket in one frame.
        Vector3 center = transform.position;
        LaunchShot(this, center, 0f);
        int added = 0;
        for (int i = 1; i < root.volley.Length && added < 2; i++)
        {
            RingBall shot = root.volley[i];
            if (shot && shot.gameObject.activeSelf) continue;
            if (!shot)
            {
                shot = Instantiate(this);
                shot.name = "Volley " + i;
                shot.primary = root;
                root.volley[i] = shot;
            }
            LaunchShot(shot, center, added == 0 ? -pocket.spread : pocket.spread);
            added++;
        }
        Sound(added > 0 ? RingAudio.Cue.Split : RingAudio.Cue.Paddle);
    }

    void LaunchShot(RingBall shot, Vector3 center, float angle)
    {
        shot.gameObject.SetActive(true);
        shot.SetBallVisible(true);
        shot.playReady = true;
        shot.goalHold = false;
        shot.skipFrame = Time.frameCount;
        shot.inPocket = shot.frozen = shot.parryFlight = shot.contactPending = false;
        shot.ignoreField = true;
        shot.fieldDwell = 0f;
        shot.spin = 0;
        shot.parryPower = false;
        shot.powerThreatBounces = 0;
        shot.pendingPowerPunish = false;
        shot.SetOwner(owner);
        Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * entryDirection;
        float offset = pocket.radius + .01f + radius * (angle == 0f ? 3f : 2f);
        shot.transform.position = center + direction * offset;
        shot.BeginBoost(pocket.shotSpeed * SpeedScale, powerBounceCount);
        shot.velocity = direction * shot.currentSpeed;
    }

    void BeginBoost(float peakSpeed, int bounceCount)
    {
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

        bool rightBuffered = paddle.CanStartParry(parryBufferTime)
            || (!paddle.RightHeld && paddle.LastRightPressTime >= contactTime);

        if (rightBuffered && Time.time - contactTime <= parryBufferTime
            && !AimTakenByOtherBall())
        {
            paddle.ConsumeRightClick();
            paddle.ConsumeLeftClick();
            StartParry();
            BeginParryAim(transform.position);
            pendingPowerPunish = false;
            contactPending = false;
            return;
        }

        if (Time.time - contactTime > parryBufferTime)
        {
            contactPending = false;
            FinishPowerPunish();
        }
    }

    void FinishPowerPunish()
    {
        if (!pendingPowerPunish || parryFlight || paddle == null)
        {
            return;
        }

        pendingPowerPunish = false;
        paddle.Stun(powerStunSeconds * 0.5f);
    }

    RingEnemyPaddle EnemyPaddle()
    {
        return enemyPaddle != null ? enemyPaddle.GetComponent<RingEnemyPaddle>() : null;
    }

    void ShakeCamera()
    {
        if (cameraShake == null && Camera.main != null)
        {
            cameraShake = Camera.main.GetComponent<RingCameraShake>();
            if (cameraShake == null)
            {
                cameraShake = Camera.main.gameObject.AddComponent<RingCameraShake>();
            }
        }

        if (cameraShake != null)
        {
            cameraShake.Shake();
        }
    }

    void ShakeCameraPower()
    {
        if (cameraShake == null && Camera.main != null)
        {
            cameraShake = Camera.main.GetComponent<RingCameraShake>();
            if (cameraShake == null)
            {
                cameraShake = Camera.main.gameObject.AddComponent<RingCameraShake>();
            }
        }

        if (cameraShake != null)
        {
            cameraShake.ShakePower();
        }
    }

    void ApplyEnemyPower()
    {
        Sound(RingAudio.Cue.Power);
        ShakeCameraPower();
        BeginBoost(powerSpeed * SpeedScale, powerBounceCount);
        powerThreatFrom = BallOwner.Enemy;
        powerThreatBounces = Mathf.Max(1, powerStunBounces);
        if (velocity.sqrMagnitude > 0.0001f)
        {
            velocity = velocity.normalized * currentSpeed;
        }
    }

    void BeginPowerAim(Vector3 position)
    {
        powerAiming = true;
        powerAimStartUnscaled = Time.unscaledTime;
        powerAimPosition = position;
        powerAimPosition.y = arena.FloorY + radius;
        powerAimVelocity = velocity;
        powerAimSavedSpin = spin;
        contactPending = false;
        ClaimAimTime();
        if (paddle != null)
        {
            paddle.BeginPowerAim();
        }

        ApplyAimSpin();
        DrawPowerAimLine();
    }

    void UpdatePowerAim()
    {
        transform.position = powerAimPosition;
        ApplyAimSpin();
        DrawPowerAimLine();

        bool released = paddle != null && (parryAiming
            ? paddle.RightReleasedThisFrame
            : paddle.PowerReleasedThisFrame);
        if (released)
        {
            if (parryAiming)
            {
                FireParryAim();
            }
            else
            {
                FirePowerAim();
            }

            return;
        }

        if (Time.unscaledTime - powerAimStartUnscaled >= Mathf.Max(0.05f, powerAimSeconds))
        {
            if (parryAiming)
            {
                FireParryAim();
            }
            else
            {
                CancelPowerAim(true);
            }
        }
    }

    void FirePowerAim()
    {
        ApplyAimSpin();
        float firedSpin = spin;
        if (paddle != null)
        {
            paddle.ConsumeLeftClick();
            paddle.EndPowerAim(true);
        }

        ReleaseAimTime();
        HidePowerAimLine();
        powerAiming = false;
        velocity = powerAimVelocity;
        spin = firedSpin;
        aimCurveBoost = true;
        ApplyPowerHit();
        if (velocity.sqrMagnitude > 0.0001f)
        {
            velocity = velocity.normalized * currentSpeed;
        }

        FinishPowerPunish();
        skipFrame = Time.frameCount;
    }

    void CancelPowerAim(bool resumeBounce)
    {
        if (!powerAiming && !parryAiming)
        {
            HidePowerAimLine();
            return;
        }

        if (paddle != null && paddle.PowerAiming)
        {
            paddle.EndPowerAim(false);
        }

        ReleaseAimTime();
        HidePowerAimLine();
        bool wasAiming = powerAiming || parryAiming;
        powerAiming = false;
        parryAiming = false;
        if (!wasAiming || !resumeBounce)
        {
            return;
        }

        spin = powerAimSavedSpin;
        aimCurveBoost = false;
        velocity = powerAimVelocity;
        transform.position = powerAimPosition;
        clickBurstActive = false;
        FinishPowerPunish();
        skipFrame = Time.frameCount;
    }

    bool AimTakenByOtherBall()
    {
        return activeAimBall != null && activeAimBall != this && activeAimBall.IsPowerAiming;
    }

    void ClaimAimTime()
    {
        activeAimBall = this;
        Time.timeScale = Mathf.Clamp(powerAimTimeScale, 0.05f, 1f);
    }

    void ReleaseAimTime()
    {
        if (activeAimBall != null && activeAimBall != this)
        {
            return;
        }

        activeAimBall = null;
        Time.timeScale = 1f;
    }

    void ApplyAimSpin()
    {
        if (paddle == null)
        {
            spin = 0f;
            return;
        }

        float full = Mathf.Max(1f, powerAimFullSpinDegrees);
        float amount = Mathf.Clamp(paddle.AimSpinDegrees / full, -1f, 1f);
        spin = amount * maxSpin * Mathf.Max(1f, powerAimSpinScale);
    }

    void DrawPowerAimLine()
    {
        EnsurePowerAimLine();
        if (powerAimLine == null || arena == null)
        {
            return;
        }

        float previewPeak = Mathf.Max(0.1f, (parryAiming ? powerSpeed + launchSpeedBonus : powerSpeed) * SpeedScale);
        float previewSpeed = previewPeak;
        int previewBouncesLeft = Mathf.Max(1, powerBounceCount);
        int previewBoostCount = previewBouncesLeft;
        bool previewBoost = true;
        float previewSpin = spin * powerSpinMultiplier;
        float powerMaxSpin = maxSpin * Mathf.Max(1f, powerAimSpinScale) * powerSpinMultiplier;
        previewSpin = Mathf.Clamp(previewSpin, -powerMaxSpin, powerMaxSpin);

        Vector3 point = powerAimPosition;
        Vector3 direction = powerAimVelocity.sqrMagnitude > 0.0001f
            ? powerAimVelocity.normalized
            : Vector3.forward;
        float step = Mathf.Max(0.04f, radius * 0.45f);
        float limit = arena.InnerRadius - radius;
        float maxLength = powerAimLineLength > 0.1f
            ? powerAimLineLength
            : arena.InnerRadius * 2.2f + Mathf.Max(0.05f, powerAimLineExtend);
        float traveled = 0f;
        int count = 0;
        Vector3[] points = new Vector3[320];
        points[count++] = point;

        while (count < points.Length && traveled < maxLength)
        {
            float curveScale = previewBoost ? Mathf.Max(1f, powerAimCurveScale) : 1f;
            float curveLimit = maxCurveRate * curveScale;
            float dt = step / Mathf.Max(0.1f, previewSpeed);
            if (Mathf.Abs(previewSpin) > 0.0001f)
            {
                float turnRate = Mathf.Clamp(
                    previewSpin * curveStrength,
                    -curveLimit * Mathf.Deg2Rad,
                    curveLimit * Mathf.Deg2Rad);
                direction = Quaternion.AngleAxis(turnRate * Mathf.Rad2Deg * dt, Vector3.up) * direction;
                direction.y = 0f;
                direction.Normalize();
                previewSpin = Mathf.MoveTowards(previewSpin, 0f, spinDecay * dt);
            }

            point += direction * step;
            point.y = arena.FloorY + radius;
            Vector3 offset = point - arena.Center;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance > limit && distance > 0.0001f)
            {
                Vector3 normal = offset / distance;
                point = arena.Center + normal * limit;
                point.y = arena.FloorY + radius;
                direction = Vector3.Reflect(direction, normal);
                direction.y = 0f;
                direction.Normalize();
                ApplyPreviewBounce(ref previewSpeed, ref previewBouncesLeft, previewBoostCount, previewPeak, ref previewBoost);
            }

            points[count++] = point;
            traveled += step;
        }

        powerAimLine.positionCount = count;
        for (int i = 0; i < count; i++)
        {
            powerAimLine.SetPosition(i, points[i] + Vector3.up * 0.04f);
        }

        powerAimLine.enabled = true;
    }

    void ApplyPreviewBounce(ref float speed, ref int bouncesLeft, int boostCount, float peak, ref bool boost)
    {
        if (bouncesLeft <= 0)
        {
            speed = Mathf.Max(0.1f, bounceSpeed * SpeedScale);
            return;
        }

        bouncesLeft--;
        float t = 1f - bouncesLeft / (float)Mathf.Max(1, boostCount);
        speed = Mathf.Lerp(peak, baseSpeed * SpeedScale, t);
        if (bouncesLeft <= 0)
        {
            speed = Mathf.Max(0.1f, baseSpeed * SpeedScale);
            boost = false;
        }
    }

    void EnsurePowerAimLine()
    {
        if (powerAimLine != null)
        {
            return;
        }

        GameObject lineObject = new GameObject("Power Aim Line");
        powerAimLine = lineObject.AddComponent<LineRenderer>();
        powerAimLine.useWorldSpace = true;
        powerAimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        powerAimLine.receiveShadows = false;
        powerAimLine.textureMode = LineTextureMode.Stretch;
        powerAimLine.numCapVertices = 4;
        powerAimLine.startWidth = 0.09f;
        powerAimLine.endWidth = 0.035f;
        powerAimLine.startColor = new Color(0.85f, 1f, 1f, 0.98f);
        powerAimLine.endColor = new Color(0.7f, 0.95f, 1f, 0.35f);

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        powerAimLineMaterial = new Material(shader);
        powerAimLineMaterial.color = new Color(0.9f, 1f, 1f, 0.98f);
        powerAimLine.material = powerAimLineMaterial;
        powerAimLine.enabled = false;
    }

    void HidePowerAimLine()
    {
        if (powerAimLine != null)
        {
            powerAimLine.enabled = false;
        }
    }

    void ApplyPowerHit()
    {
        clickBurstActive = true;
        Sound(RingAudio.Cue.Power);
        ShakeCameraPower();
        BeginBoost(powerSpeed * SpeedScale, powerBounceCount);
        powerThreatFrom = BallOwner.Player;
        powerThreatBounces = Mathf.Max(1, powerStunBounces);
        spin *= powerSpinMultiplier;
        float spinScale = aimCurveBoost || powerAiming ? Mathf.Max(1f, powerAimSpinScale) : 1f;
        float powerMaxSpin = maxSpin * spinScale * powerSpinMultiplier;
        spin = Mathf.Clamp(spin, -powerMaxSpin, powerMaxSpin);
        if (velocity.sqrMagnitude > 0.0001f)
        {
            velocity = velocity.normalized * currentSpeed;
        }

        if (paddle != null)
        {
            paddle.Recoil(velocity, false);
        }
    }

    void StartParry()
    {
        clickBurstActive = true;
        Sound(RingAudio.Cue.Parry);
        parryFlight = false;
        frozen = false;
        contactPending = false;
        powerBouncesLeft = 0;
        pendingPowerPunish = false;
    }

    void BeginParryAim(Vector3 position)
    {
        parryAiming = true;
        powerAiming = false;
        powerAimStartUnscaled = Time.unscaledTime;
        powerAimPosition = position;
        powerAimPosition.y = arena.FloorY + radius;
        powerAimVelocity = ParryLaunchDirection();
        powerAimSavedSpin = spin;
        contactPending = false;
        ClaimAimTime();
        if (paddle != null)
        {
            paddle.BeginPowerAim();
        }

        SetBallColor(new Color(1f, 0.85f, 0.2f));
        ApplyAimSpin();
        DrawPowerAimLine();
    }

    Vector3 ParryLaunchDirection()
    {
        Vector3 direction = paddle != null ? paddle.FaceDirection : Vector3.forward;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = arena.Center - transform.position;
            direction.y = 0f;
        }

        direction.Normalize();
        float side = paddle != null ? paddle.GetHitSide(transform.position) : 0f;
        return Quaternion.AngleAxis(side * launchAngle, Vector3.up) * direction;
    }

    void FireParryAim()
    {
        ApplyAimSpin();
        float firedSpin = spin;
        if (paddle != null)
        {
            paddle.ConsumeRightClick();
            paddle.EndPowerAim(true);
        }

        ReleaseAimTime();
        HidePowerAimLine();
        parryAiming = false;
        frozen = false;
        velocity = powerAimVelocity;
        spin = firedSpin;
        aimCurveBoost = true;
        LaunchFromParry();
        skipFrame = Time.frameCount;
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

        wake?.Clear();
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
        clickBurstActive = true;
        Sound(RingAudio.Cue.Power);
        ShakeCameraPower();
        frozen = false;
        SetOwner(BallOwner.Player);
        playerDirectShot = true;
        BeginBoost((powerSpeed + launchSpeedBonus) * SpeedScale, powerBounceCount);
        parryPower = true;
        powerThreatFrom = BallOwner.Player;
        powerThreatBounces = Mathf.Max(1, powerStunBounces);

        Vector3 direction = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : ParryLaunchDirection();
        spin *= powerSpinMultiplier;
        float spinScale = aimCurveBoost ? Mathf.Max(1f, powerAimSpinScale) : 1f;
        float powerMaxSpin = maxSpin * spinScale * powerSpinMultiplier;
        spin = Mathf.Clamp(spin, -powerMaxSpin, powerMaxSpin);
        velocity = direction * currentSpeed;
        if (paddle != null)
        {
            paddle.Recoil(velocity, true);
        }
    }

    void ConsumeThreatBounce()
    {
        if (powerThreatBounces > 0)
        {
            powerThreatBounces--;
        }

        if (powerThreatBounces <= 0)
        {
            parryPower = false;
        }
    }

    void RegisterBounce()
    {
        ConsumeThreatBounce();

        if (powerBouncesLeft <= 0)
        {
            currentSpeed = bounceSpeed * SpeedScale;
            return;
        }

        powerBouncesLeft--;
        float t = 1f - powerBouncesLeft / (float)Mathf.Max(1, boostBounceCount);
        currentSpeed = Mathf.Lerp(powerPeakSpeed, baseSpeed * SpeedScale, t);
        if (powerBouncesLeft <= 0)
        {
            currentSpeed = baseSpeed * SpeedScale;
            aimCurveBoost = false;
            if (!parryPower && !parryFlight && !frozen && !powerAiming && !parryAiming)
            {
                clickBurstActive = false;
            }
        }
    }

    Vector3 ServeDirection()
    {
        EnsureBindings();
        Transform goal = serveTowardPlayer ? playerGoal : enemyGoal;
        if (serveAfterGoal && goal != null && arena != null)
        {
            Vector3 toward = goal.position - arena.Center;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.0001f)
            {
                return toward.normalized;
            }
        }

        Vector2 random = Random.insideUnitCircle.normalized;
        if (random.sqrMagnitude < 0.001f)
        {
            random = Vector2.right;
        }

        return new Vector3(random.x, 0f, random.y);
    }

    void PlaceAtCenter()
    {
        if (arena == null || !arena.IsReady)
        {
            return;
        }

        transform.position = new Vector3(arena.Center.x, arena.FloorY + radius, arena.Center.z);
    }

    void ApplyBlackHole(float dt)
    {
        if (!blackHole) return;
        Vector3 offset = transform.position - blackHole.transform.position;
        offset.y = 0;
        bool inside = offset.sqrMagnitude < blackHole.radius * blackHole.radius;

        // Exempt serves and freshly split balls until they clear the rim.
        if (ignoreField)
        {
            ignoreField = inside;
            if (!inside) fieldDwell = 0f;
            return;
        }

        if (!inside)
        {
            fieldDwell = 0f;
            return;
        }

        fieldDwell += dt;
        if (fieldDwell >= blackHole.maxStaySeconds)
        {
            Vector3 outward = offset.sqrMagnitude > .0001f ? offset.normalized : velocity.normalized;
            velocity = outward * Mathf.Max(currentSpeed, 3f);
            ignoreField = true;
            fieldDwell = 0f;
            return;
        }

        Vector3 force = blackHole.ForceAt(transform.position);
        if (force.sqrMagnitude == 0) return;
        Vector3 next = velocity + force * dt;
        if (next.sqrMagnitude < .000001f) next = force;
        currentSpeed = Mathf.Clamp(next.magnitude, 1.6f, 24f);
        velocity = next.normalized * currentSpeed;
    }

    void ApplyCurve()
    {
        if (Mathf.Abs(spin) < 0.0001f || velocity.sqrMagnitude < 0.0001f)
        {
            spin = 0f;
            return;
        }

        float curveLimit = maxCurveRate * (aimCurveBoost ? Mathf.Max(1f, powerAimCurveScale) : 1f);
        float turnRate = Mathf.Clamp(spin * curveStrength, -curveLimit * Mathf.Deg2Rad, curveLimit * Mathf.Deg2Rad);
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
        return true;
    }

    void ApplyPaddleSpin(float angularSpeed)
    {
        spin += angularSpeed * spinFromPaddle;
        float spinScale = aimCurveBoost ? Mathf.Max(1f, powerAimSpinScale) : 1f;
        float spinLimit = powerBouncesLeft > 0 ? maxSpin * spinScale * powerSpinMultiplier : maxSpin;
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

        if (rotors == null)
        {
            rotors = FindObjectsOfType<RingRotor>();
            pocket = FindObjectOfType<RingPillar>();
        }

        if (FindObjectOfType<RingStageThree>() != null)
        {
            blackHole = null;
        }
        else if (blackHole == null)
        {
            blackHole = FindObjectOfType<RingBlackHole>();
        }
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

    public Shader rails;

    void Tint(Transform target, Color color)
    {
        if (target == null)
        {
            return;
        }

        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null && renderer.material != null)
        {
            bool railPaddle = target.GetComponent<RingPaddle>() != null
                || target.GetComponent<RingEnemyPaddle>() != null;
            if (railPaddle)
            {
                RingLowPoly.MakeRailPaddle(renderer, color);
                return;
            }

            if (rails)
            {
                renderer.material.shader = rails;
                renderer.material.SetFloat("_Gate", target.name.EndsWith("Goal") ? 1 : 0);
            }
            renderer.material.color = color;
        }
    }

    void ApplyScale()
    {
        transform.localScale = Vector3.one * (radius * 2f);
    }

    void PlayWallDebris(Vector3 point, Vector3 inward)
    {
        if (!Application.isPlaying) return;
        point.y = arena != null ? arena.FloorY + radius : point.y;
        int minCount = Mathf.Clamp(debrisCountMin, 3, 4);
        int maxCount = Mathf.Clamp(debrisCountMax, minCount, 4);
        RingDebrisBurst.Play(point, inward, new RingDebrisBurst.Settings
        {
            count = Random.Range(minCount, maxCount + 1),
            ballDiameter = radius * 2f,
            largeScale = debrisLargeScale,
            mediumScaleMin = debrisMediumScaleMin,
            mediumScaleMax = debrisMediumScaleMax,
            smallScaleMin = debrisSmallScaleMin,
            smallScaleMax = debrisSmallScaleMax,
            lifetimeMin = debrisLifetimeMin,
            lifetimeMax = debrisLifetimeMax,
            speed = debrisSpeed,
            spin = debrisSpin,
            blueColor = debrisBlueColor,
            pinkColor = debrisPinkColor,
            whiteColor = debrisWhiteColor
        });
    }

    void PlayHitBurst(Vector3 point, Vector3 normal)
    {
        if (!Application.isPlaying) return;
        point.y = arena != null ? arena.FloorY + radius : point.y;
        RingHitBurst.Play(point, normal, new RingHitBurst.Settings
        {
            flashColor = hitFlashColor,
            beamColor = hitBeamColor,
            sparkColor = hitSparkColor,
            flashSize = hitFlashSize,
            beamLength = hitBeamLength,
            beamWidth = hitBeamWidth,
            sparkSize = hitSparkSize,
            sparkCount = hitSparkCount,
            scale = hitBurstScale * (UseClickBurstScale() ? 2f : 1f)
        });
    }

    bool UseClickBurstScale()
    {
        if (clickBurstActive || powerAiming || parryAiming || parryPower || parryFlight || frozen)
        {
            return true;
        }

        return paddle != null && (paddle.PowerHeld || paddle.RightHeld
            || paddle.CanStartPowerAim || paddle.CanStartParry(parryBufferTime));
    }

    static Vector3 BounceNormal(Vector3 incoming, Vector3 outgoing, Vector3 fallback)
    {
        Vector3 delta = outgoing - incoming;
        delta.y = 0f;
        if (delta.sqrMagnitude > 0.0001f) return delta.normalized;
        fallback.y = 0f;
        return fallback.sqrMagnitude > 0.0001f ? fallback.normalized : Vector3.forward;
    }

    Material ballMaterial;

    void OnDestroy()
    {
        CancelPowerAim(false);
        wake?.Dispose();
        if (ballMaterial && Application.isPlaying) Destroy(ballMaterial);
        if (powerAimLineMaterial && Application.isPlaying) Destroy(powerAimLineMaterial);
        if (powerAimLine && Application.isPlaying) Destroy(powerAimLine.gameObject);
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
        ballMaterial = material;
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
