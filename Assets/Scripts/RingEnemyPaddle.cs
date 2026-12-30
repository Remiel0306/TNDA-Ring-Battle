using UnityEngine;

/// <summary>
/// Enemy paddle that guards its goal and tries to hit the ball toward the player goal.
/// </summary>
[DefaultExecutionOrder(-4)]
public class RingEnemyPaddle : MonoBehaviour
{
    public enum EnemyStrength
    {
        Weak = 1,
        Normal = 2,
        Strong = 3
    }

    public EnemyStrength strength = EnemyStrength.Normal;
    public float inwardOffset = 0.15f;
    public float guardArc = 75f;
    public float stunSeconds = 1.5f;
    public float stunSpeedScale = 0.35f;
    public float heavyStunSpeedScale = 0.12f;

    float stunUntil;
    float? widthBeforeStun;
    bool heavyStun;

    RingArena arena;
    RingBall ball;
    Transform enemyGoal;
    Transform playerGoal;
    float angle;
    float angleVelocity;
    float targetAngle;
    float nextThinkTime;
    float aimError;
    bool angleReady;

    void OnEnable()
    {
        angleReady = false;
    }

    void Update()
    {
        if (Application.isPlaying && Time.timeScale == 0f) return;
        if (!Application.isPlaying)
        {
            return;
        }

        if (widthBeforeStun.HasValue && !Stunned) RestoreWidth();
        EnsureBindings();
        if (arena == null || !arena.IsReady)
        {
            return;
        }

        if (!angleReady)
        {
            SyncAngleFromGoal();
        }

        if (Time.time >= nextThinkTime)
        {
            Think();
        }

        MoveTowardTarget();
        ApplyPose();
        ApplyStunColor();
    }

    public void ClearStun()
    {
        stunUntil = 0f;
        heavyStun = false;
        RestoreWidth();
    }

    void RestoreWidth()
    {
        if (!widthBeforeStun.HasValue) return;
        Vector3 scale = transform.localScale;
        scale.x = widthBeforeStun.Value;
        transform.localScale = scale;
        widthBeforeStun = null;
    }

    public bool Stunned => Time.time < stunUntil;

    public void Stun(float seconds)
    {
        stunUntil = Mathf.Max(stunUntil, Time.time + Mathf.Max(0f, seconds));
        if (!Stunned || widthBeforeStun.HasValue) return;
        Vector3 scale = transform.localScale;
        widthBeforeStun = scale.x;
        scale.x *= .5f;
        transform.localScale = scale;
    }

    public void HeavyStun(float seconds)
    {
        heavyStun = true;
        Stun(seconds);
    }

    public bool TryParry()
    {
        if (Stunned)
        {
            return false;
        }

        return Random.value < ParryChance();
    }

    public bool TryPowerShot()
    {
        if (Stunned)
        {
            return false;
        }

        return Random.value < PowerChance();
    }

    float ParryChance()
    {
        if (strength == EnemyStrength.Weak)
        {
            return 0.2f;
        }

        if (strength == EnemyStrength.Strong)
        {
            return 0.65f;
        }

        return 0.4f;
    }

    float PowerChance()
    {
        if (strength == EnemyStrength.Weak)
        {
            return 0.18f;
        }

        if (strength == EnemyStrength.Strong)
        {
            return 0.55f;
        }

        return 0.35f;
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
            ? Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(0.75f, 0.75f, 0.8f), 0.65f)
            : new Color(0.9f, 0.2f, 0.2f);
    }

    void EnsureBindings()
    {
        if (arena == null || !arena.IsReady)
        {
            arena = RingArena.FindOrCreate();
        }

        if (ball == null)
        {
            ball = FindObjectOfType<RingBall>();
        }

        if (enemyGoal == null)
        {
            GameObject goal = GameObject.Find("Enemy Goal");
            enemyGoal = goal != null ? goal.transform : null;
        }

        if (playerGoal == null)
        {
            GameObject goal = GameObject.Find("Player Goal");
            playerGoal = goal != null ? goal.transform : null;
        }
    }

    void SyncAngleFromGoal()
    {
        targetAngle = GoalAngle(enemyGoal);
        angle = targetAngle;
        angleVelocity = 0f;
        angleReady = true;
        ApplyPose();
    }

    void Think()
    {
        float reaction;
        float errorDegrees;
        GetStrength(out reaction, out _, out errorDegrees, out _);
        nextThinkTime = Time.time + reaction;
        aimError = Random.Range(-errorDegrees, errorDegrees) * Mathf.Deg2Rad;

        float goalAngle = GoalAngle(enemyGoal);
        float desired = goalAngle;

        float interceptAngle = angle;
        float earliest = float.PositiveInfinity;
        RingBall best = null;
        foreach (var candidate in FindObjectsByType<RingBall>(FindObjectsSortMode.None))
        {
            if (!candidate.IsInPlay) continue;
            ball = candidate;
            if (TryPredictIntercept(out float intercept, out float eta) && eta < earliest)
            {
                earliest = eta;
                best = candidate;
                interceptAngle = intercept;
            }
        }
        ball = best;
        if (best != null)
        {
            float paddleError = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, interceptAngle * Mathf.Rad2Deg));
            float aim = 0f;
            // Lean the return toward the player goal only after the paddle is already on the intercept.
            if (playerGoal != null && paddleError < 12f)
            {
                float goalDelta = Mathf.DeltaAngle(interceptAngle * Mathf.Rad2Deg, GoalAngle(playerGoal) * Mathf.Rad2Deg);
                float aimScale = strength == EnemyStrength.Weak ? 0.28f : strength == EnemyStrength.Strong ? 0.68f : 0.54f;
                aim = Mathf.Clamp(goalDelta, -28f, 28f) * aimScale * Mathf.Deg2Rad;
            }

            desired = interceptAngle + aim + aimError;
        }

        targetAngle = ClampToGuard(desired, goalAngle);
    }

    void MoveTowardTarget()
    {
        float reaction;
        float maxSpeed;
        float errorDegrees;
        float smoothTime;
        GetStrength(out reaction, out maxSpeed, out errorDegrees, out smoothTime);

        float currentDeg = angle * Mathf.Rad2Deg;
        float targetDeg = targetAngle * Mathf.Rad2Deg;
        if (!Stunned)
        {
            heavyStun = false;
        }

        float stunScale = Stunned ? Mathf.Clamp(heavyStun ? heavyStunSpeedScale : stunSpeedScale, 0.05f, 1f) : 1f;
        float nextDeg = Mathf.SmoothDampAngle(currentDeg, targetDeg, ref angleVelocity, smoothTime, maxSpeed * stunScale * Mathf.Rad2Deg);
        angle = nextDeg * Mathf.Deg2Rad;
        angle = ClampToGuard(angle, GoalAngle(enemyGoal));
    }

    void GetStrength(out float reaction, out float maxSpeed, out float errorDegrees, out float smoothTime)
    {
        if (strength == EnemyStrength.Weak)
        {
            reaction = 0.28f;
            maxSpeed = 2.1f;
            errorDegrees = 16f;
            smoothTime = 0.22f;
            return;
        }

        if (strength == EnemyStrength.Strong)
        {
            reaction = 0.05f;
            maxSpeed = 6.8f;
            errorDegrees = 3f;
            smoothTime = 0.06f;
            return;
        }

        reaction = 0.14f;
        maxSpeed = 4.2f;
        errorDegrees = 8f;
        smoothTime = 0.12f;
    }

    bool TryPredictIntercept(out float interceptAngle, out float eta)
    {
        eta = 0;
        interceptAngle = angle;
        if (ball == null || arena == null)
        {
            return false;
        }

        float reaction;
        float maxSpeed;
        float errorDegrees;
        float predictionTime;
        GetStrength(out reaction, out maxSpeed, out errorDegrees, out predictionTime);
        predictionTime = strength == EnemyStrength.Weak ? 0.7f : strength == EnemyStrength.Strong ? 1.8f : 1.2f;

        Vector3 position = ball.transform.position;
        Vector3 velocity = ball.PlanarVelocity;
        if (velocity.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        float paddleRadius = PaddleRadius();
        float step = 0.04f;
        int steps = Mathf.CeilToInt(predictionTime / step);
        float goalAngle = GoalAngle(enemyGoal);

        for (int i = 0; i < steps; i++)
        {
            position += velocity * step;
            BouncePredict(ref position, ref velocity);

            Vector3 offset = position - arena.Center;
            offset.y = 0f;
            float distance = offset.magnitude;
            float ballAngle = Mathf.Atan2(offset.x, offset.z);
            bool onGuardSide = Mathf.Abs(Mathf.DeltaAngle(ballAngle * Mathf.Rad2Deg, goalAngle * Mathf.Rad2Deg)) <= guardArc + 20f;
            bool movingOut = Vector3.Dot(velocity, offset.normalized) > 0f;
            bool nearPaddle = distance >= paddleRadius - 0.35f;

            if (onGuardSide && nearPaddle && (movingOut || distance >= paddleRadius - 0.12f))
            {
                eta = (i + 1) * step;
                interceptAngle = ballAngle;
                return true;
            }
        }

        return false;
    }

    void BouncePredict(ref Vector3 position, ref Vector3 velocity)
    {
        Vector3 offset = position - arena.Center;
        offset.y = 0f;
        float distance = offset.magnitude;
        float limit = arena.InnerRadius - ball.Radius;
        if (distance <= limit || distance <= 0.0001f)
        {
            return;
        }

        Vector3 normal = offset / distance;
        position = arena.Center + normal * limit;
        velocity = Vector3.Reflect(velocity, normal);
        velocity.y = 0f;
    }

    void ApplyPose()
    {
        if (arena == null || !angleReady)
        {
            return;
        }

        float radius = PaddleRadius();
        Vector3 position = arena.Center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
        position.y = arena.FloorY + transform.lossyScale.y * 0.5f;
        transform.position = position;
        // Center is on y=0, not at paddle height. Keep the hit face vertical.
        transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)));
    }

    float PaddleRadius()
    {
        float thickness = Mathf.Abs(transform.lossyScale.z);
        return Mathf.Max(0.1f, arena.InnerRadius - thickness * 0.5f - inwardOffset);
    }

    float GoalAngle(Transform goal)
    {
        if (goal == null || arena == null)
        {
            return angle;
        }

        Vector3 offset = goal.position - arena.Center;
        offset.y = 0f;
        if (offset.sqrMagnitude < 0.0001f)
        {
            return angle;
        }

        return Mathf.Atan2(offset.x, offset.z);
    }

    float ClampToGuard(float value, float goalAngle)
    {
        float delta = Mathf.DeltaAngle(goalAngle * Mathf.Rad2Deg, value * Mathf.Rad2Deg);
        float clamped = Mathf.Clamp(delta, -guardArc, guardArc);
        return (goalAngle * Mathf.Rad2Deg + clamped) * Mathf.Deg2Rad;
    }
}
