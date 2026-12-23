using UnityEngine;

/// <summary>
/// Keeps both goals still, then swaps them every interval and turns them around the center.
/// </summary>
[DefaultExecutionOrder(-5)]
public class RingGoalRotator : MonoBehaviour
{
    public float swapSeconds = 15f;
    public float warningSeconds = 2f;
    public float swapTurnDegrees = 15f;
    public float blinkInterval = 0.12f;

    RingArena arena;
    GoalOrbit playerGoal;
    GoalOrbit enemyGoal;
    Renderer[] goalRenderers;
    bool orbitReady;
    float nextSwapTime;
    float nextBlinkTime;
    bool blinkVisible = true;

    struct GoalOrbit
    {
        public Transform transform;
        public float angle;
        public float radius;
        public float height;
    }

    void OnEnable()
    {
        orbitReady = false;
        blinkVisible = true;
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (arena == null || !arena.IsReady)
        {
            arena = RingArena.FindOrCreate();
        }

        if (arena == null || !arena.IsReady)
        {
            return;
        }

        if (!orbitReady)
        {
            BeginOrbit();
        }

        if (!orbitReady)
        {
            return;
        }

        float warningStart = nextSwapTime - Mathf.Max(0f, warningSeconds);
        if (Time.time >= nextSwapTime)
        {
            SwapGoals();
            nextSwapTime = Time.time + Mathf.Max(0.1f, swapSeconds);
            SetBlinkVisible(true);
        }
        else if (Time.time >= warningStart)
        {
            UpdateBlink();
        }
        else if (!blinkVisible)
        {
            SetBlinkVisible(true);
        }
    }

    void BeginOrbit()
    {
        playerGoal = CaptureGoal("Player Goal");
        enemyGoal = CaptureGoal("Enemy Goal");
        orbitReady = playerGoal.transform != null && enemyGoal.transform != null;
        if (!orbitReady)
        {
            return;
        }

        goalRenderers = CollectRenderers();
        nextSwapTime = Time.time + Mathf.Max(0.1f, swapSeconds);
        ApplyOrbit(ref playerGoal);
        ApplyOrbit(ref enemyGoal);
        SetBlinkVisible(true);
    }

    void SwapGoals()
    {
        float playerAngle = playerGoal.angle;
        playerGoal.angle = enemyGoal.angle;
        enemyGoal.angle = playerAngle;

        float turn = (Random.value < 0.5f ? -1f : 1f) * swapTurnDegrees * Mathf.Deg2Rad;
        playerGoal.angle += turn;
        enemyGoal.angle += turn;

        ApplyOrbit(ref playerGoal);
        ApplyOrbit(ref enemyGoal);
    }

    void UpdateBlink()
    {
        if (Time.time < nextBlinkTime)
        {
            return;
        }

        nextBlinkTime = Time.time + Mathf.Max(0.04f, blinkInterval);
        SetBlinkVisible(!blinkVisible);
    }

    void SetBlinkVisible(bool visible)
    {
        blinkVisible = visible;
        if (goalRenderers == null)
        {
            return;
        }

        for (int i = 0; i < goalRenderers.Length; i++)
        {
            if (goalRenderers[i] != null)
            {
                goalRenderers[i].enabled = visible;
            }
        }
    }

    Renderer[] CollectRenderers()
    {
        Renderer playerRenderer = playerGoal.transform != null ? playerGoal.transform.GetComponent<Renderer>() : null;
        Renderer enemyRenderer = enemyGoal.transform != null ? enemyGoal.transform.GetComponent<Renderer>() : null;
        return new[] { playerRenderer, enemyRenderer };
    }

    GoalOrbit CaptureGoal(string goalName)
    {
        GoalOrbit orbit = new GoalOrbit();
        GameObject goalObject = GameObject.Find(goalName);
        if (goalObject == null || arena == null)
        {
            return orbit;
        }

        orbit.transform = goalObject.transform;
        Vector3 offset = orbit.transform.position - arena.Center;
        offset.y = 0f;
        orbit.radius = Mathf.Max(0.1f, offset.magnitude);
        orbit.angle = Mathf.Atan2(offset.x, offset.z);
        orbit.height = orbit.transform.position.y;
        return orbit;
    }

    void ApplyOrbit(ref GoalOrbit orbit)
    {
        if (orbit.transform == null || arena == null)
        {
            return;
        }

        Vector3 position = arena.Center + new Vector3(Mathf.Sin(orbit.angle), 0f, Mathf.Cos(orbit.angle)) * orbit.radius;
        position.y = orbit.height;
        orbit.transform.position = position;

        Vector3 toCenter = arena.Center - position;
        toCenter.y = 0f;
        if (toCenter.sqrMagnitude > 0.0001f)
        {
            orbit.transform.rotation = Quaternion.LookRotation(toCenter, Vector3.up);
        }
    }
}
