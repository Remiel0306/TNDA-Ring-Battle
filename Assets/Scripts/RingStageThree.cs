using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stage 3 center hole. Every 22 seconds it rises into a rotating pipe pillar.
/// </summary>
[ExecuteAlways]
public class RingStageThree : MonoBehaviour
{
    public float holeRadius = 1.15f;
    public float modeSeconds = 22f;
    public float pillarSeconds = 20f;
    public float splitKeepSeconds = 5f;
    public float splitSpread = 50f;
    public float splitSpeed = 7.6f;
    public float moveSeconds = 0.45f;
    public float pillarSpin = 80f;
    public float shotSpin = 7.5f;
    public float holdSeconds = 0.4f;
    public float mouthCatchRadius = 0.24f;

    RingArena arena;
    Transform hole;
    Transform pillar;
    readonly Transform[] mouths = new Transform[2];
    readonly Transform[] pipes = new Transform[2];
    readonly List<RingBall> extras = new List<RingBall>();
    readonly HashSet<RingBall> clearing = new HashSet<RingBall>();
    float splitUntil = -1f;
    RingBall splitSource;
    RingBall heldBall;
    float holdUntil;
    int exitPipe;

    enum Phase
    {
        Hole,
        Rising,
        Pillar,
        Sinking
    }

    Phase phase = Phase.Hole;
    float phaseTime;
    float holeTime;
    float spinSign = 1f;
    float pillarUpY;
    float pillarDownY;

    public bool ScoringLocked => false;

    public static RingStageThree Ensure(RingArena ringArena)
    {
        RingStageThree existing = FindObjectOfType<RingStageThree>();
        if (existing != null)
        {
            existing.Bind(ringArena);
            return existing;
        }

        GameObject root = new GameObject("Stage Three");
        RingStageThree stage = root.AddComponent<RingStageThree>();
        stage.Bind(ringArena);
        return stage;
    }

    void OnEnable()
    {
        if (arena == null)
        {
            arena = RingArena.FindOrCreate();
        }

        if (arena != null)
        {
            Bind(arena);
        }
    }

    public void Bind(RingArena ringArena)
    {
        arena = ringArena;
        Build();

        HideCenterObjects();
        HideOrbitField();
        Place();
    }

    void Update()
    {
        if (arena == null || !arena.IsReady)
        {
            arena = RingArena.FindOrCreate();
        }

        if (arena == null || !arena.IsReady)
        {
            return;
        }

        if (!Application.isPlaying)
        {
            Place();
            ShowHole();
            return;
        }

        if (phase == Phase.Pillar || phase == Phase.Rising)
        {
            pillar.Rotate(Vector3.up, spinSign * pillarSpin * Time.deltaTime, Space.World);
        }

        ExpireSplitBalls();
        ReleaseHeldBall();
        phaseTime += Time.deltaTime;
        if (phase == Phase.Hole)
        {
            holeTime += Time.deltaTime;
            if (holeTime >= modeSeconds)
            {
                phase = Phase.Rising;
                phaseTime = 0f;
            }
        }
        else if (phase == Phase.Pillar && phaseTime >= pillarSeconds)
        {
            phase = Phase.Sinking;
            phaseTime = 0f;
        }

        float t = Mathf.Clamp01(phaseTime / Mathf.Max(0.05f, moveSeconds));
        if (phase == Phase.Rising)
        {
            SetPillarHeight(Mathf.Lerp(pillarDownY, pillarUpY, t));
            if (t >= 1f)
            {
                phase = Phase.Pillar;
                phaseTime = 0f;
            }
        }
        else if (phase == Phase.Sinking)
        {
            SetPillarHeight(Mathf.Lerp(pillarUpY, pillarDownY, t));
            if (t >= 1f)
            {
                phase = Phase.Hole;
                phaseTime = 0f;
                holeTime = 0f;
                ShowHole();
            }
        }
    }

    public bool TryCatch(RingBall ball, ref Vector3 position)
    {
        if (ball == null || arena == null)
        {
            return false;
        }

        if (clearing.Contains(ball))
        {
            if (OutsideCatch(position))
            {
                clearing.Remove(ball);
            }

            return false;
        }

        if (phase == Phase.Hole && InsideHole(position, ball.Radius))
        {
            if (!CanSplit())
            {
                return false;
            }

            SplitBall(ball);
            return true;
        }

        if (phase != Phase.Pillar || pillar == null)
        {
            return false;
        }

        if (TryEnterMouth(ball, position))
        {
            return true;
        }

        BouncePillar(ball, ref position);
        return false;
    }

    public void MarkClearing(RingBall ball)
    {
        if (ball != null)
        {
            clearing.Add(ball);
        }
    }

    public void ClearRound()
    {
        for (int i = 0; i < extras.Count; i++)
        {
            if (extras[i] != null)
            {
                Destroy(extras[i].gameObject);
            }
        }

        extras.Clear();
        clearing.Clear();
        splitUntil = -1f;
        splitSource = null;
        heldBall = null;
    }

    bool CanSplit()
    {
        if (splitUntil >= 0f)
        {
            return false;
        }

        for (int i = 0; i < extras.Count; i++)
        {
            if (extras[i] != null && extras[i].StageLive)
            {
                return false;
            }
        }

        return CountLiveBalls() == 1;
    }

    void SplitBall(RingBall ball)
    {
        splitSource = ball;
        Vector3 entry = ball.StageVelocity;
        entry.y = 0f;
        if (entry.sqrMagnitude < 0.0001f)
        {
            entry = Vector3.forward;
        }

        entry.Normalize();
        float speed = splitSpeed;
        LaunchSplit(ball, entry, speed);
        LaunchSplit(TakeExtra(ball), Quaternion.AngleAxis(-splitSpread, Vector3.up) * entry, speed);
        LaunchSplit(TakeExtra(ball), Quaternion.AngleAxis(splitSpread, Vector3.up) * entry, speed);
        splitUntil = Time.time + splitKeepSeconds;
    }

    void LaunchSplit(RingBall ball, Vector3 direction, float speed)
    {
        direction.y = 0f;
        direction.Normalize();
        Vector3 start = arena.Center + direction * (holeRadius + ball.Radius + 0.04f);
        start.y = arena.FloorY + ball.Radius;
        ball.StageLaunch(start, direction, speed, 0f);
        MarkClearing(ball);
    }

    void ExpireSplitBalls()
    {
        if (splitUntil < 0f || Time.time < splitUntil)
        {
            return;
        }

        splitUntil = -1f;
        for (int i = 0; i < extras.Count; i++)
        {
            if (extras[i] != null && extras[i] != splitSource && extras[i].StageLive)
            {
                extras[i].StagePark();
            }
        }
    }

    bool TryEnterMouth(RingBall ball, Vector3 position)
    {
        for (int i = 0; i < mouths.Length; i++)
        {
            if (mouths[i] == null)
            {
                continue;
            }

            Vector3 offset = position - mouths[i].position;
            offset.y = 0f;
            if (offset.sqrMagnitude > mouthCatchRadius * mouthCatchRadius)
            {
                continue;
            }

            SwallowBall(ball);
            return true;
        }

        return false;
    }

    void SwallowBall(RingBall ball)
    {
        heldBall = ball;
        holdUntil = Time.time + holdSeconds;
        exitPipe = Random.Range(0, pipes.Length);
        ball.StagePark();
    }

    void ReleaseHeldBall()
    {
        if (heldBall == null)
        {
            return;
        }

        if (phase == Phase.Pillar && Time.time < holdUntil)
        {
            return;
        }

        Transform pipe = pipes[Mathf.Clamp(exitPipe, 0, pipes.Length - 1)];
        LaunchFromPipe(heldBall, pipe, ShotSpeed(heldBall), spinSign * shotSpin);
        heldBall = null;
    }

    void LaunchFromPipe(RingBall ball, Transform pipe, float speed, float spin)
    {
        Vector3 direction = pipe.position - pillar.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector3.forward;
        }

        direction.Normalize();
        Vector3 tangent = Vector3.Cross(Vector3.up, direction) * spinSign;
        Vector3 launch = (direction * 0.35f + tangent * 0.9f).normalized;
        float halfLength = Mathf.Abs(pipe.lossyScale.y);
        Vector3 start = pipe.position + direction * (halfLength + ball.Radius + 0.04f);
        start.y = arena.FloorY + ball.Radius;
        ball.StageLaunch(start, launch, speed, spin);
        MarkClearing(ball);
    }

    RingBall TakeExtra(RingBall source)
    {
        RingBall extra = FindInactiveExtra();
        if (extra == null)
        {
            extra = Instantiate(source);
            extra.name = "Stage Three Ball";
            extras.Add(extra);
        }

        extra.gameObject.SetActive(true);
        extra.AdoptPrimary(source.StageRoot);
        extra.Bind(arena, null);
        return extra;
    }

    void BouncePillar(RingBall ball, ref Vector3 position)
    {
        Vector3 offset = position - pillar.position;
        offset.y = 0f;
        float limit = 0.5f + ball.Radius;
        if (offset.sqrMagnitude < limit * limit && offset.sqrMagnitude > 0.000001f)
        {
            Vector3 normal = offset.normalized;
            position += normal * (limit + 0.001f) - offset;
            position.y = arena.FloorY + ball.Radius;
            ball.StageReflect(normal);
        }

        for (int i = 0; i < pipes.Length; i++)
        {
            HitPipe(pipes[i], ball, ref position);
        }
    }

    void HitPipe(Transform pipe, RingBall ball, ref Vector3 position)
    {
        if (pipe == null)
        {
            return;
        }

        Vector3 axis = pipe.up;
        axis.y = 0f;
        if (axis.sqrMagnitude < 0.0001f)
        {
            return;
        }

        axis.Normalize();
        float halfLength = Mathf.Abs(pipe.lossyScale.y);
        float pipeRadius = Mathf.Abs(pipe.lossyScale.x) * 0.5f;
        Vector3 offset = position - pipe.position;
        offset.y = 0f;
        float along = Mathf.Clamp(Vector3.Dot(offset, axis), -halfLength, halfLength);
        Vector3 closest = pipe.position + axis * along;
        Vector3 delta = position - closest;
        delta.y = 0f;
        float distance = delta.magnitude;
        float limit = pipeRadius + ball.Radius;
        if (distance >= limit)
        {
            return;
        }

        Vector3 normal = distance > 0.0001f ? delta / distance : Vector3.Cross(Vector3.up, axis).normalized;
        position += normal * (limit - distance + 0.001f);
        position.y = arena.FloorY + ball.Radius;
        ball.StageReflect(normal);
    }

    bool InsideHole(Vector3 position, float ballRadius)
    {
        Vector3 offset = position - arena.Center;
        offset.y = 0f;
        float limit = holeRadius - ballRadius * 0.15f;
        return offset.sqrMagnitude <= limit * limit;
    }

    bool OutsideCatch(Vector3 position)
    {
        Vector3 offset = position - arena.Center;
        offset.y = 0f;
        float limit = phase == Phase.Pillar ? 1.35f : holeRadius + 0.2f;
        return offset.sqrMagnitude > limit * limit;
    }

    int CountLiveBalls()
    {
        int count = 0;
        RingBall[] balls = FindObjectsOfType<RingBall>();
        for (int i = 0; i < balls.Length; i++)
        {
            if (balls[i] != null && balls[i].StageLive)
            {
                count++;
            }
        }

        return count;
    }

    RingBall FindInactiveExtra()
    {
        for (int i = 0; i < extras.Count; i++)
        {
            if (extras[i] != null && !extras[i].StageLive)
            {
                return extras[i];
            }
        }

        return null;
    }

    static float ShotSpeed(RingBall ball)
    {
        return Mathf.Max(0.1f, ball.PowerSpeed * RingBall.SpeedScale - 0.4f);
    }

    void Build()
    {
        hole = FindOrCreate("Stage Hole", PrimitiveType.Cylinder, new Vector3(holeRadius * 2f, 0.02f, holeRadius * 2f)).transform;
        Paint(hole, new Color(0.05f, 0.06f, 0.08f, 1f));

        pillar = FindOrCreate("Stage Pillar", PrimitiveType.Cylinder, new Vector3(1f, 0.42f, 1f)).transform;
        Paint(pillar, new Color(0.55f, 0.62f, 0.72f, 1f));

        mouths[0] = MakeChild(pillar, "Pillar Mouth A", PrimitiveType.Cylinder, new Vector3(0.42f, 0.08f, 0.42f), new Vector3(0.52f, 0.1f, 0f), Quaternion.Euler(0f, 0f, 90f));
        mouths[1] = MakeChild(pillar, "Pillar Mouth B", PrimitiveType.Cylinder, new Vector3(0.42f, 0.08f, 0.42f), new Vector3(-0.52f, 0.1f, 0f), Quaternion.Euler(0f, 0f, 90f));
        Paint(mouths[0], new Color(0.04f, 0.04f, 0.05f, 1f));
        Paint(mouths[1], new Color(0.04f, 0.04f, 0.05f, 1f));

        pipes[0] = MakeChild(pillar, "Pillar Pipe A", PrimitiveType.Cylinder, PipeScale, new Vector3(0f, 0.05f, PipeOffset), Quaternion.Euler(90f, 0f, 0f));
        pipes[1] = MakeChild(pillar, "Pillar Pipe B", PrimitiveType.Cylinder, PipeScale, new Vector3(0f, 0.05f, -PipeOffset), Quaternion.Euler(90f, 0f, 0f));
        Paint(pipes[0], new Color(0.78f, 0.8f, 0.84f, 1f));
        Paint(pipes[1], new Color(0.78f, 0.8f, 0.84f, 1f));
    }

    static readonly Vector3 PipeScale = new Vector3(0.28f, 0.29f, 0.28f);
    const float PipeOffset = 0.62f;

    void FitPipes()
    {
        if (pipes[0] != null)
        {
            pipes[0].localScale = PipeScale;
            pipes[0].localPosition = new Vector3(0f, 0.05f, PipeOffset);
        }

        if (pipes[1] != null)
        {
            pipes[1].localScale = PipeScale;
            pipes[1].localPosition = new Vector3(0f, 0.05f, -PipeOffset);
        }
    }

    Transform MakeChild(Transform parent, string name, PrimitiveType type, Vector3 scale, Vector3 localPosition, Quaternion localRotation)
    {
        Transform existing = parent.Find(name);
        Transform child = existing != null ? existing : CreateBody(name, type, scale).transform;
        child.SetParent(parent, false);
        child.localPosition = localPosition;
        child.localRotation = localRotation;
        child.localScale = scale;
        return child;
    }

    Transform FindOrCreate(string name, PrimitiveType type, Vector3 scale)
    {
        Transform existing = transform.Find(name);
        if (existing != null)
        {
            existing.localScale = scale;
            return existing;
        }

        return CreateBody(name, type, scale).transform;
    }

    GameObject CreateBody(string name, PrimitiveType type, Vector3 scale)
    {
        GameObject body = GameObject.CreatePrimitive(type);
        body.name = name;
        body.transform.SetParent(transform, true);
        Collider collider = body.GetComponent<Collider>();
        if (collider != null)
        {
            if (Application.isPlaying)
            {
                Destroy(collider);
            }
            else
            {
                DestroyImmediate(collider);
            }
        }

        body.transform.localScale = scale;
        return body;
    }

    void Place()
    {
        if (arena == null || !arena.IsReady || hole == null || pillar == null)
        {
            return;
        }

        pillarUpY = arena.FloorY + pillar.localScale.y;
        pillarDownY = arena.FloorY - pillar.localScale.y * 2f;
        hole.position = new Vector3(arena.Center.x, arena.FloorY + 0.02f, arena.Center.z);
        hole.localScale = new Vector3(holeRadius * 2f, 0.02f, holeRadius * 2f);
        FitPipes();
        if (phase == Phase.Hole || !Application.isPlaying)
        {
            ShowHole();
        }
    }

    void ShowHole()
    {
        hole.gameObject.SetActive(true);
        pillar.gameObject.SetActive(false);
        Vector3 position = pillar.position;
        position.x = arena.Center.x;
        position.z = arena.Center.z;
        position.y = pillarDownY;
        pillar.position = position;
    }

    void SetPillarHeight(float y)
    {
        hole.gameObject.SetActive(phase != Phase.Pillar);
        pillar.gameObject.SetActive(true);
        Vector3 position = pillar.position;
        position.x = arena.Center.x;
        position.z = arena.Center.z;
        position.y = y;
        pillar.position = position;
    }

    void HideCenterObjects()
    {
        HideNamed("Black Hole");
        HideNamed("Triple Shot Pocket");
    }

    static void HideNamed(string name)
    {
        GameObject found = GameObject.Find(name);
        if (found != null)
        {
            found.SetActive(false);
        }
    }

    void HideOrbitField()
    {
        GameObject court = GameObject.Find("Orbital Court");
        if (court == null)
        {
            return;
        }

        Renderer renderer = court.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetFloat("_Range", 0.001f);
        properties.SetFloat("_Push", 0f);
        properties.SetFloat("_Warning", 0f);
        renderer.SetPropertyBlock(properties);
    }

    static void Paint(Transform target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
        {
            var tint = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(tint);
            tint.SetColor("_Color", color);
            renderer.SetPropertyBlock(tint);
        }
    }
}
