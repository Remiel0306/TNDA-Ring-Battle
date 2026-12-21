using UnityEngine;

/// <summary>
/// Rotates both goals clockwise around the arena center.
/// </summary>
[DefaultExecutionOrder(-5)]
public class RingGoalRotator : MonoBehaviour
{
    public float goalLapSeconds = 6.5f;

    RingArena arena;
    GoalOrbit playerGoal;
    GoalOrbit enemyGoal;
    bool orbitReady;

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

        float lapSeconds = Mathf.Max(0.01f, goalLapSeconds);
        float deltaAngle = (Mathf.PI * 2f / lapSeconds) * Time.deltaTime;
        playerGoal.angle += deltaAngle;
        enemyGoal.angle += deltaAngle;
        ApplyOrbit(ref playerGoal);
        ApplyOrbit(ref enemyGoal);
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

        ApplyOrbit(ref playerGoal);
        ApplyOrbit(ref enemyGoal);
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
