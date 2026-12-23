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
    float releaseTime;
    Vector3 entryDirection;
    bool holeArmed;
    bool holeInside;
    float holeEntrySpeed;
    float holeBendUsed;
    float holePeakStrength;

    void Sound(RingAudio.Cue cue)
    {
        if (arena.TryGetComponent(out RingAudio audio)) audio.Play(cue);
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
    BallOwner owner;
    bool contactPending;
    float contactTime;
    int powerBouncesLeft;
    int powerThreatBounces;
    BallOwner powerThreatFrom;
    bool pendingPowerPunish;

    bool parryFlight;
    float parryBounceTime;
    bool frozen;
    float freezeEndTime;
    Vector3 freezePosition;

    public float Radius => radius;
    public Vector3 PlanarVelocity => velocity;
    public bool IsInPlay => playReady && !frozen && !inPocket;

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
        if (!Application.isPlaying || !IsInPlay) return;
        if (wake == null) wake = new RingSpinTrail();
        Color team = owner == BallOwner.Player ? PlayerColor :
            owner == BallOwner.Enemy ? EnemyColor : NeutralColor;
        wake.Draw(transform.position, radius, team, spin);
    }

    void OnDisable()
    {
        wake?.Clear();
    }

    void OnEnable()
    {
        EnsureBindings();
        if (Application.isPlaying && !ballMaterial) ApplyColor();
        ApplyScale();

        if (!Application.isPlaying) PlaceAtCenter();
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

        if (inPocket)
        {
            UpdatePocket(Time.time);
            return;
        }

        if (frozen)
        {
            UpdateFrozen();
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
        ApplyBlackHole(dt);
        Vector3 position = transform.position + velocity * dt;
        position.y = arena.FloorY + radius;
        if (HandleGoals(ref position)) return false;
        if (BounceOnWall(ref position))
        {
            Sound(RingAudio.Cue.Wall);
            RegisterBounce();
            velocity = velocity.normalized * currentSpeed;
        }

        if (paddle != null && paddle.TryHit(ref position, radius, ref velocity))
        {
            Sound(RingAudio.Cue.Paddle);
            bool punish = powerThreatBounces > 0 && powerThreatFrom == BallOwner.Enemy;
            powerThreatBounces = 0;
            pendingPowerPunish = punish;
            SetOwner(BallOwner.Player);
            ApplyPaddleSpin(paddle.AngularSpeed);
            RegisterBounce();
            velocity = velocity.normalized * currentSpeed;
            KeepInsideArena(ref position);
            BeginContactWindow();
            if (!contactPending)
            {
                FinishPowerPunish();
            }
        }
        else if (RingBoxHit.TryHit(enemyPaddle, ref position, radius, ref velocity))
        {
            Sound(RingAudio.Cue.Paddle);
            bool punish = powerThreatBounces > 0 && powerThreatFrom == BallOwner.Player;
            powerThreatBounces = 0;
            RingEnemyPaddle enemy = EnemyPaddle();
            bool parried = punish && enemy != null && enemy.TryParry();
            if (punish && !parried && enemy != null)
            {
                enemy.Stun(powerStunSeconds);
            }

            SetOwner(BallOwner.Enemy);
            if (!punish && enemy != null && enemy.TryPowerShot())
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

        if (TryVolley(position)) return false;
        foreach (var rotor in rotors)
        {
            if (rotor && rotor.TryHit(ref position, radius, ref velocity, ref spin))
            {
                Sound(RingAudio.Cue.Rotor);
                BeginBoost(velocity.magnitude, goalBoostBounceCount);
            }
        }
        ResolveContactWindow();
        UpdateParryFlight(ref position);
        FinishBlackHole(frozen ? freezePosition : position);
        transform.position = frozen ? freezePosition : position;
        transform.Rotate(Vector3.up, spin * Mathf.Rad2Deg * dt, Space.World);
        return !frozen;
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

        wake?.Clear();
        inPocket = false;
        ResetBlackHole(true);
        ApplyScale();
        spin = 0f;
        currentSpeed = baseSpeed * SpeedScale;
        powerPeakSpeed = baseSpeed * SpeedScale;
        boostBounceCount = powerBounceCount;
        powerBouncesLeft = 0;
        contactPending = false;
        parryFlight = false;
        frozen = false;
        powerThreatBounces = 0;
        pendingPowerPunish = false;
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
        Transform target = owner == BallOwner.Player ? enemyGoal : playerGoal;
        if (owner != BallOwner.Neutral && RingBoxHit.Overlaps(target, position, radius))
        {
            Sound(owner == BallOwner.Player ? RingAudio.Cue.Point : RingAudio.Cue.Lost);
            arena.GetComponent<RingScore>().Award(owner == BallOwner.Player);
            RingBall root = primary ? primary : this;
            if (root.volley != null)
                for (int i = 1; i < root.volley.Length; i++)
                    if (root.volley[i]) root.volley[i].gameObject.SetActive(false);
            root.BeginPlay();
            root.skipFrame = Time.frameCount;
            return true;
        }

        if (RingBoxHit.TryHit(playerGoal, ref position, radius, ref velocity)
            || RingBoxHit.TryHit(enemyGoal, ref position, radius, ref velocity))
        {
            if (owner == BallOwner.Neutral) RegisterBounce();
            else BeginBoost(currentSpeed + powerSpeed * goalBoostRatio * SpeedScale, goalBoostBounceCount);
            velocity = velocity.normalized * currentSpeed;
            transform.position = position;
            return true;
        }
        return false;
    }

    bool TryVolley(Vector3 position)
    {
        if (!pocket || owner == BallOwner.Neutral || !pocket.Contains(position)) return false;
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
        shot.playReady = true;
        shot.skipFrame = Time.frameCount;
        shot.inPocket = shot.frozen = shot.parryFlight = shot.contactPending = false;
        shot.ResetBlackHole(false);
        shot.spin = 0;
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

        bool rightBuffered = paddle.WasRightClickedWithin(parryBufferTime)
            || paddle.LastRightPressTime >= contactTime;
        bool leftBuffered = paddle.WasLeftClickedWithin(powerBufferTime)
            || paddle.LastLeftPressTime >= contactTime;

        if (rightBuffered && Time.time - contactTime <= parryBufferTime)
        {
            paddle.ConsumeRightClick();
            paddle.ConsumeLeftClick();
            StartParry();
            pendingPowerPunish = false;
            contactPending = false;
            return;
        }

        if (leftBuffered && Time.time - contactTime <= powerBufferTime)
        {
            paddle.ConsumeLeftClick();
            ApplyPowerHit();
            contactPending = false;
            FinishPowerPunish();
            return;
        }

        if (Time.time - contactTime > powerBufferTime)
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
        paddle.Stun(powerStunSeconds);
    }

    RingEnemyPaddle EnemyPaddle()
    {
        return enemyPaddle != null ? enemyPaddle.GetComponent<RingEnemyPaddle>() : null;
    }

    void ApplyEnemyPower()
    {
        Sound(RingAudio.Cue.Power);
        BeginBoost(powerSpeed * SpeedScale, powerBounceCount);
        powerThreatFrom = BallOwner.Enemy;
        powerThreatBounces = Mathf.Max(1, powerStunBounces);
        if (velocity.sqrMagnitude > 0.0001f)
        {
            velocity = velocity.normalized * currentSpeed;
        }
    }

    void ApplyPowerHit()
    {
        Sound(RingAudio.Cue.Power);
        BeginBoost(powerSpeed * SpeedScale, powerBounceCount);
        powerThreatFrom = BallOwner.Player;
        powerThreatBounces = Mathf.Max(1, powerStunBounces);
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
        Sound(RingAudio.Cue.Parry);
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
        Sound(RingAudio.Cue.Power);
        frozen = false;
        SetOwner(BallOwner.Player);
        BeginBoost((powerSpeed + launchSpeedBonus) * SpeedScale, powerBounceCount);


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
        if (powerThreatBounces > 0)
        {
            powerThreatBounces--;
        }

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
        }
    }

    void PlaceAtCenter()
    {
        if (arena == null || !arena.IsReady)
        {
            return;
        }

        transform.position = new Vector3(arena.Center.x, arena.FloorY + radius, arena.Center.z);
    }

    void ResetBlackHole(bool serveFromCenter)
    {
        holeInside = false;
        holeArmed = !serveFromCenter;
        holeEntrySpeed = 0f;
        holeBendUsed = 0f;
        holePeakStrength = 0f;
    }

    void ApplyBlackHole(float dt)
    {
        if (blackHole == null || velocity.sqrMagnitude < 0.000001f)
        {
            return;
        }

        bool inside = blackHole.Contains(transform.position);
        if (!holeArmed)
        {
            if (!inside)
            {
                holeArmed = true;
            }

            return;
        }

        if (!inside)
        {
            return;
        }

        if (!holeInside)
        {
            holeInside = true;
            holeEntrySpeed = currentSpeed;
            holeBendUsed = 0f;
            holePeakStrength = 0f;
        }

        float strength = blackHole.StrengthAt(transform.position);
        holePeakStrength = Mathf.Max(holePeakStrength, strength);
        float travel = currentSpeed * dt;
        float step = blackHole.BendStep(strength, travel);
        float room = blackHole.maxBendDegrees * holePeakStrength - holeBendUsed;
        step = Mathf.Clamp(step, 0f, Mathf.Max(0f, room));
        if (step > 0f)
        {
            velocity = Quaternion.AngleAxis(step, Vector3.up) * velocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude > 0.000001f)
            {
                velocity = velocity.normalized * currentSpeed;
            }

            holeBendUsed += step;
        }

        spin += blackHole.SpinStep(strength, travel);
        float spinLimit = powerBouncesLeft > 0 ? maxSpin * powerSpinMultiplier : maxSpin;
        spin = Mathf.Clamp(spin, -spinLimit, spinLimit);
    }

    void FinishBlackHole(Vector3 position)
    {
        if (!holeArmed)
        {
            if (blackHole == null || !blackHole.Contains(position))
            {
                holeArmed = true;
            }

            return;
        }

        if (blackHole == null)
        {
            holeInside = false;
            return;
        }

        bool inside = blackHole.Contains(position);
        if (holeInside && !inside)
        {
            holeInside = false;
            currentSpeed = holeEntrySpeed * blackHole.exitSpeedMultiplier;
            if (velocity.sqrMagnitude > 0.000001f)
            {
                velocity = velocity.normalized * currentSpeed;
            }
        }
        else if (!inside)
        {
            holeInside = false;
        }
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

        if (rotors == null)
        {
            rotors = FindObjectsOfType<RingRotor>();
            pocket = FindObjectOfType<RingPillar>();
        }

        if (blackHole == null)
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

    Material ballMaterial;

    void OnDestroy()
    {
        wake?.Dispose();
        if (ballMaterial && Application.isPlaying) Destroy(ballMaterial);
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
