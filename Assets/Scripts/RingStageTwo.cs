using UnityEngine;

/// <summary>
/// Stage 2 center pillar. Five hits sink it and raise three boost paddles.
/// </summary>
[ExecuteAlways]
public class RingStageTwo : MonoBehaviour
{
    public int hitsToCharge = 5;
    public float boostSeconds = 15f;
    public float boostScale = 1.12f;
    public float paddleRadiusRatio = 0.66f;
    public float moveSeconds = 0.45f;

    RingArena arena;
    Transform pillar;
    Renderer pillarRenderer;
    Material pillarMaterial;
    readonly Transform[] paddles = new Transform[3];
    enum Phase
    {
        Pillar,
        SinkingPillar,
        RisingPaddles,
        Boost,
        SinkingPaddles,
        RisingPillar
    }

    int charge;
    float spinSign = 1f;
    float currentRadius = 0.48f;
    float lastHitTime = -999f;
    float phaseTime;
    float pillarUpY;
    float pillarDownY;
    float paddleUpY;
    float paddleDownY;
    Phase phase = Phase.Pillar;

    public bool PillarSolid => phase == Phase.Pillar && pillar != null;
    public float PillarRadius => currentRadius;
    public float LastHitSpeedScale { get; private set; } = 1f;
    public float BoostScale => boostScale;

    public static RingStageTwo Ensure(RingArena ringArena)
    {
        RingStageTwo existing = FindObjectOfType<RingStageTwo>();
        if (existing != null)
        {
            existing.Bind(ringArena);
            return existing;
        }

        GameObject root = new GameObject("Stage Two");
        RingStageTwo stage = root.AddComponent<RingStageTwo>();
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
        if (pillar == null)
        {
            Build();
        }

        Place();
        HideOrbitField();
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
            if (arena == null || !arena.IsReady)
            {
                arena = RingArena.FindOrCreate();
            }

            if (arena != null && arena.IsReady)
            {
                PlacePreview();
                HideOrbitField();
                SpinPillar(Time.deltaTime);
            }

            return;
        }

        if (arena == null || !arena.IsReady)
        {
            return;
        }

        SpinPillar(Time.deltaTime);
        phaseTime += Time.deltaTime;
        float t = Mathf.Clamp01(phaseTime / Mathf.Max(0.05f, moveSeconds));
        switch (phase)
        {
            case Phase.SinkingPillar:
                SetPillarHeight(Mathf.Lerp(pillarUpY, pillarDownY, t));
                if (t >= 1f)
                {
                    phase = Phase.RisingPaddles;
                    phaseTime = 0f;
                }
                break;
            case Phase.RisingPaddles:
                SetPaddleHeight(Mathf.Lerp(paddleDownY, paddleUpY, t));
                if (t >= 1f)
                {
                    phase = Phase.Boost;
                    phaseTime = 0f;
                }
                break;
            case Phase.Boost:
                if (phaseTime >= boostSeconds)
                {
                    phase = Phase.SinkingPaddles;
                    phaseTime = 0f;
                }
                break;
            case Phase.SinkingPaddles:
                SetPaddleHeight(Mathf.Lerp(paddleUpY, paddleDownY, t));
                if (t >= 1f)
                {
                    HidePaddles();
                    charge = 0;
                    spinSign = 1f;
                    currentRadius = 0.48f;
                    ApplyPillarScale();
                    PaintPillar();
                    phase = Phase.RisingPillar;
                    phaseTime = 0f;
                }
                break;
            case Phase.RisingPillar:
                SetPillarHeight(Mathf.Lerp(pillarDownY, pillarUpY, t));
                if (t >= 1f)
                {
                    phase = Phase.Pillar;
                    phaseTime = 0f;
                }
                break;
        }
    }

    public bool TryHitPillar(ref Vector3 position, float ballRadius, ref Vector3 velocity, ref float spin)
    {
        if (!PillarSolid)
        {
            return false;
        }

        Vector3 offset = position - pillar.position;
        offset.y = 0f;
        float limit = PillarRadius + ballRadius;
        if (offset.sqrMagnitude >= limit * limit)
        {
            return false;
        }

        Vector3 incoming = velocity;
        Vector3 normal = offset.sqrMagnitude > 0.000001f ? offset.normalized : -velocity.normalized;
        position += normal * (limit + 0.001f) - offset;
        position.y = arena.FloorY + ballRadius;

        Vector3 tangent = Vector3.Cross(Vector3.up, normal);
        float side = Vector3.Dot(incoming.normalized, tangent);
        float spinSpeed = PillarSpinSpeed();
        float impulse = spinSpeed * Mathf.Deg2Rad * PillarRadius * 0.9f;
        Vector3 reflected = Vector3.Reflect(incoming, normal);
        velocity = (reflected + tangent * impulse).normalized;
        velocity.y = 0f;
        spin = Mathf.Clamp(spin + side * 3.2f + impulse * 0.35f, -8f, 8f);
        LastHitSpeedScale = 1f;
        RegisterHit();
        return true;
    }

    public bool TryHitPaddle(Transform paddle, ref Vector3 position, float ballRadius, ref Vector3 velocity)
    {
        if (phase != Phase.Boost || paddle == null || !paddle.gameObject.activeSelf)
        {
            return false;
        }

        return RingBoxHit.TryHit(paddle, ref position, ballRadius, ref velocity);
    }

    public Transform[] Paddles => paddles;

    void RegisterHit()
    {
        if (Time.time - lastHitTime < 0.2f)
        {
            return;
        }

        lastHitTime = Time.time;
        charge = Mathf.Min(hitsToCharge, charge + 1);
        spinSign = -spinSign;
        currentRadius += 0.04f;
        ApplyPillarScale();
        LastHitSpeedScale = 1.05f + charge * 0.035f;
        PaintPillar();
        if (charge >= hitsToCharge)
        {
            phase = Phase.SinkingPillar;
            phaseTime = 0f;
        }
    }

    void Build()
    {
        pillar = FindOrCreate("Charge Pillar", PrimitiveType.Cylinder, new Vector3(currentRadius * 2f, 0.52f, currentRadius * 2f));
        EnsurePillarMark();
        pillarRenderer = pillar.GetComponent<Renderer>();
        pillarMaterial = pillarRenderer.material;
        PaintPillar();

        for (int i = 0; i < paddles.Length; i++)
        {
            Transform paddle = FindOrCreate("Boost Paddle " + (i + 1), PrimitiveType.Cube, new Vector3(0.72f, 0.26f, 0.16f));
            Renderer renderer = paddle.GetComponent<Renderer>();
            renderer.material.color = new Color(1f, 0.72f, 0.22f);
            paddles[i] = paddle;
        }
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

    void PlacePreview()
    {
        if (pillar == null)
        {
            Build();
        }

        Place();
        float radius = arena.InnerRadius * paddleRadiusRatio;
        for (int i = 0; i < paddles.Length; i++)
        {
            if (paddles[i] == null)
            {
                continue;
            }

            float angle = (90f + i * 120f) * Mathf.Deg2Rad;
            Vector3 position = arena.Center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            position.y = paddleUpY;
            paddles[i].position = position;
            paddles[i].gameObject.SetActive(true);
        }
    }

    void Place()
    {
        if (arena == null || !arena.IsReady || pillar == null)
        {
            return;
        }

        pillarUpY = arena.FloorY + pillar.localScale.y;
        pillarDownY = arena.FloorY - pillar.localScale.y * 2f;
        paddleUpY = arena.FloorY + paddles[0].localScale.y * 0.5f;
        paddleDownY = arena.FloorY - paddles[0].localScale.y;

        pillar.position = new Vector3(arena.Center.x, pillarUpY, arena.Center.z);
        float radius = arena.InnerRadius * paddleRadiusRatio;
        for (int i = 0; i < paddles.Length; i++)
        {
            float angle = (90f + i * 120f) * Mathf.Deg2Rad;
            Vector3 position = arena.Center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            position.y = paddleDownY;
            paddles[i].position = position;
            Vector3 toCenter = arena.Center - position;
            toCenter.y = 0f;
            paddles[i].rotation = Quaternion.LookRotation(toCenter, Vector3.up);
            paddles[i].gameObject.SetActive(false);
        }

        pillar.gameObject.SetActive(true);
    }

    void SetPillarHeight(float y)
    {
        pillar.gameObject.SetActive(true);
        Vector3 position = pillar.position;
        position.y = y;
        pillar.position = position;
    }

    void HidePaddles()
    {
        for (int i = 0; i < paddles.Length; i++)
        {
            paddles[i].gameObject.SetActive(false);
        }
    }

    void SetPaddleHeight(float y)
    {
        for (int i = 0; i < paddles.Length; i++)
        {
            paddles[i].gameObject.SetActive(true);
            Vector3 position = paddles[i].position;
            position.y = y;
            paddles[i].position = position;
        }
    }

    void SpinPillar(float dt)
    {
        if (pillar == null || (phase != Phase.Pillar && phase != Phase.RisingPillar))
        {
            return;
        }

        pillar.Rotate(Vector3.up, PillarSpinSpeed() * dt, Space.World);
    }

    float PillarSpinSpeed()
    {
        return spinSign * (50f + charge * 40f);
    }

    void ApplyPillarScale()
    {
        if (pillar == null)
        {
            return;
        }

        pillar.localScale = new Vector3(currentRadius * 2f, 0.52f, currentRadius * 2f);
    }

    void EnsurePillarMark()
    {
        if (pillar == null || pillar.Find("Charge Mark") != null)
        {
            return;
        }

        GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mark.name = "Charge Mark";
        mark.transform.SetParent(pillar, false);
        mark.transform.localPosition = new Vector3(0.42f, 0.15f, 0f);
        mark.transform.localScale = new Vector3(0.18f, 0.22f, 0.55f);
        Collider collider = mark.GetComponent<Collider>();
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

        mark.GetComponent<Renderer>().material.color = new Color(1f, 0.92f, 0.45f);
    }

    void PaintPillar()
    {
        if (pillarMaterial == null)
        {
            return;
        }

        float t = hitsToCharge <= 0 ? 0f : charge / (float)hitsToCharge;
        pillarMaterial.color = Color.Lerp(new Color(0.35f, 0.78f, 1f), new Color(1f, 0.55f, 0.15f), t);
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
        properties.SetFloat("_Range", 0.01f);
        properties.SetFloat("_Push", 0f);
        renderer.SetPropertyBlock(properties);
    }
}
