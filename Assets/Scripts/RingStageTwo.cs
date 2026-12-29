using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Stage 2 center pillar. Five hits sink it and raise three boost paddles.
/// </summary>
[ExecuteAlways]
public class RingStageTwo : MonoBehaviour
{
    public int hitsToCharge = 5;
    public float boostSeconds = 15f;
    public float boostScale = 1.12f;
    public float paddleRadiusRatio = 0.54f;
    public float paddleYawOffset = 16f;
    public float moveSeconds = 0.45f;

    RingArena arena;
    Transform pillar;
    Renderer pillarRenderer;
    Material pillarMaterial;
    readonly Transform[] paddles = new Transform[3];
    readonly List<PaddleWave> waves = new List<PaddleWave>();
    static readonly Color FrontColor = new Color(0.22f, 0.52f, 0.95f);
    static readonly Color BackColor = new Color(0.46f, 0.47f, 0.5f);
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
        TickWaves(Time.deltaTime);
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

    public bool TryPassPaddle(Transform paddle, Vector3 from, Vector3 position, float ballRadius)
    {
        if (phase != Phase.Boost || paddle == null || !paddle.gameObject.activeSelf)
        {
            return false;
        }

        // Local +Z faces the center. Only a first contact from the outward back counts as a pass.
        if (paddle.InverseTransformPoint(from).z > 0f || RingBoxHit.Overlaps(paddle, from, ballRadius))
        {
            return false;
        }

        if (RingBoxHit.Overlaps(paddle, position, ballRadius))
        {
            return true;
        }

        Vector3 scale = paddle.lossyScale;
        Vector3 localFrom = paddle.InverseTransformPoint(from);
        Vector3 localTo = paddle.InverseTransformPoint(position);
        float extentX = 0.5f + ballRadius / Mathf.Max(0.0001f, Mathf.Abs(scale.x));
        float extentZ = 0.5f + ballRadius / Mathf.Max(0.0001f, Mathf.Abs(scale.z));
        return SegmentHitsBox(localFrom, localTo, extentX, extentZ, out _, out _);
    }

    public bool TryHitPaddle(Transform paddle, Vector3 from, ref Vector3 position, float ballRadius, ref Vector3 velocity)
    {
        if (phase != Phase.Boost || paddle == null || !paddle.gameObject.activeSelf)
        {
            return false;
        }

        // Local +Z faces the center. A ball arriving from the outward back passes through.
        Vector3 localFrom = paddle.InverseTransformPoint(from);
        if (localFrom.z <= 0f)
        {
            return false;
        }

        // Still crossing toward the center after a back pass: do not bounce on the front.
        Vector3 localVelocity = paddle.InverseTransformDirection(velocity);
        if (localVelocity.z > 0f && RingBoxHit.Overlaps(paddle, from, ballRadius))
        {
            return false;
        }

        if (RingBoxHit.TryHit(paddle, ref position, ballRadius, ref velocity))
        {
            return true;
        }

        return SweepPaddle(paddle, from, ref position, ballRadius, ref velocity);
    }

    public void PlayPaddleWave(Transform paddle, Vector3 direction)
    {
        if (!Application.isPlaying || paddle == null)
        {
            return;
        }

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = paddle.forward;
            direction.y = 0f;
        }

        direction.Normalize();
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Boost Wave";
        Collider collider = body.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }

        Vector3 origin = paddle.position + direction * (paddle.lossyScale.z * 0.5f + 0.04f);
        origin.y = arena != null ? arena.FloorY + 0.03f : paddle.position.y;
        body.transform.position = origin;
        body.transform.rotation = Quaternion.identity;
        body.transform.localScale = new Vector3(0.18f, 0.008f, 0.18f);

        Material material = new Material(Shader.Find("Sprites/Default"));
        material.color = new Color(0.55f, 0.82f, 1f, 0.7f);
        Renderer renderer = body.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        waves.Add(new PaddleWave
        {
            body = body.transform,
            material = material,
            direction = direction,
            origin = origin,
            age = 0f
        });
    }

    static bool SweepPaddle(Transform paddle, Vector3 from, ref Vector3 position, float ballRadius, ref Vector3 velocity)
    {
        Vector3 scale = paddle.lossyScale;
        Vector3 localFrom = paddle.InverseTransformPoint(from);
        Vector3 localTo = paddle.InverseTransformPoint(position);
        float extentX = 0.5f + ballRadius / Mathf.Max(0.0001f, Mathf.Abs(scale.x));
        float extentZ = 0.5f + ballRadius / Mathf.Max(0.0001f, Mathf.Abs(scale.z));
        if (!SegmentHitsBox(localFrom, localTo, extentX, extentZ, out float hitT, out Vector3 localNormal))
        {
            return false;
        }

        Vector3 hitLocal = Vector3.Lerp(localFrom, localTo, hitT);
        Vector3 worldNormal = paddle.TransformDirection(localNormal);
        worldNormal.y = 0f;
        if (worldNormal.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        worldNormal.Normalize();
        position = paddle.TransformPoint(hitLocal) + worldNormal * 0.002f;
        position.y = from.y;
        velocity = Vector3.Reflect(velocity, worldNormal);
        velocity.y = 0f;
        return true;
    }

    static bool SegmentHitsBox(Vector3 from, Vector3 to, float extentX, float extentZ, out float hitT, out Vector3 normal)
    {
        hitT = 0f;
        normal = Vector3.zero;
        Vector3 delta = to - from;
        float tMin = 0f;
        float tMax = 1f;
        float nx = 0f;
        float nz = 0f;
        if (!ClipAxis(from.x, delta.x, extentX, ref tMin, ref tMax, ref nx) ||
            !ClipAxis(from.z, delta.z, extentZ, ref tMin, ref tMax, ref nz))
        {
            return false;
        }

        if (tMin <= 0f)
        {
            return false;
        }

        hitT = tMin;
        normal = PickEntryNormal(from, delta, extentX, extentZ, tMin);
        return normal.sqrMagnitude > 0f;
    }

    static Vector3 PickEntryNormal(Vector3 from, Vector3 delta, float extentX, float extentZ, float hitT)
    {
        Vector3 hit = from + delta * hitT;
        float dx = extentX - Mathf.Abs(hit.x);
        float dz = extentZ - Mathf.Abs(hit.z);
        if (dx < dz)
        {
            return new Vector3(Mathf.Sign(hit.x == 0f ? 1f : hit.x), 0f, 0f);
        }

        return new Vector3(0f, 0f, Mathf.Sign(hit.z == 0f ? 1f : hit.z));
    }

    static bool ClipAxis(float start, float delta, float extent, ref float tMin, ref float tMax, ref float normal)
    {
        if (Mathf.Abs(delta) < 0.000001f)
        {
            return Mathf.Abs(start) <= extent;
        }

        float enter = (-extent - start) / delta;
        float exit = (extent - start) / delta;
        float sign = -1f;
        if (enter > exit)
        {
            float swap = enter;
            enter = exit;
            exit = swap;
            sign = 1f;
        }

        if (enter > tMin)
        {
            tMin = enter;
            normal = sign;
        }

        tMax = Mathf.Min(tMax, exit);
        return tMin <= tMax;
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
        currentRadius += 0.08f;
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
        RingLowPoly.ApplyMesh(pillar.gameObject, RingLowPoly.Prism());
        EnsurePillarMark();
        pillarRenderer = pillar.GetComponent<Renderer>();
        pillarMaterial = pillarRenderer.material;
        MakePillarTransparent();
        PaintPillar();

        for (int i = 0; i < paddles.Length; i++)
        {
            Transform paddle = FindOrCreate("Boost Paddle " + (i + 1), PrimitiveType.Cube, new Vector3(0.56f, 0.22f, 0.14f));
            PaintPaddle(paddle);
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
        for (int i = 0; i < paddles.Length; i++)
        {
            PaintPaddle(paddles[i]);
        }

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
            paddles[i].rotation = Quaternion.LookRotation(toCenter, Vector3.up) * Quaternion.Euler(0f, paddleYawOffset, 0f);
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
        return spinSign * (70f + charge * 70f);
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

    void PaintPaddle(Transform paddle)
    {
        if (paddle == null)
        {
            return;
        }

        Renderer body = paddle.GetComponent<Renderer>();
        if (body != null)
        {
            body.enabled = false;
        }

        PaintFace(paddle, "Front Face", new Vector3(0f, 0f, 0.25f), FrontColor);
        PaintFace(paddle, "Back Face", new Vector3(0f, 0f, -0.25f), BackColor);
    }

    void PaintFace(Transform paddle, string name, Vector3 localPosition, Color color)
    {
        Transform face = paddle.Find(name);
        if (face == null)
        {
            GameObject created = GameObject.CreatePrimitive(PrimitiveType.Cube);
            created.name = name;
            created.transform.SetParent(paddle, false);
            Collider collider = created.GetComponent<Collider>();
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

            face = created.transform;
        }

        face.localPosition = localPosition;
        face.localRotation = Quaternion.identity;
        face.localScale = new Vector3(1f, 1f, 0.5f);
        MeshFilter filter = face.GetComponent<MeshFilter>();
        if (filter != null)
        {
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (cube != null)
            {
                filter.sharedMesh = cube;
            }
        }

        face.GetComponent<Renderer>().material.color = color;
    }

    void TickWaves(float dt)
    {
        for (int i = waves.Count - 1; i >= 0; i--)
        {
            PaddleWave wave = waves[i];
            if (wave.body == null)
            {
                waves.RemoveAt(i);
                continue;
            }

            wave.age += dt;
            float t = Mathf.Clamp01(wave.age / 0.28f);
            float size = Mathf.Lerp(0.18f, 0.62f, t);
            wave.body.position = wave.origin + wave.direction * (0.42f * t);
            wave.body.localScale = new Vector3(size, 0.008f, size);
            if (wave.material != null)
            {
                Color color = wave.material.color;
                color.a = 0.7f * (1f - t);
                wave.material.color = color;
            }

            if (t >= 1f)
            {
                Destroy(wave.body.gameObject);
                if (wave.material != null)
                {
                    Destroy(wave.material);
                }

                waves.RemoveAt(i);
            }
            else
            {
                waves[i] = wave;
            }
        }
    }

    void PaintPillar()
    {
        if (pillarMaterial == null)
        {
            return;
        }

        float t = hitsToCharge <= 0 ? 0f : charge / (float)hitsToCharge;
        Color color = Color.Lerp(new Color(0.35f, 0.78f, 1f), new Color(1f, 0.55f, 0.15f), t);
        color.a = 0.5f;
        pillarMaterial.color = color;
    }

    void MakePillarTransparent()
    {
        if (pillarMaterial == null)
        {
            return;
        }

        if (pillarMaterial.HasProperty("_Mode"))
        {
            pillarMaterial.SetFloat("_Mode", 3f);
            pillarMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            pillarMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            pillarMaterial.SetInt("_ZWrite", 0);
            pillarMaterial.DisableKeyword("_ALPHATEST_ON");
            pillarMaterial.EnableKeyword("_ALPHABLEND_ON");
            pillarMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            pillarMaterial.renderQueue = 3000;
        }

        if (pillarRenderer != null)
        {
            pillarRenderer.shadowCastingMode = ShadowCastingMode.Off;
            pillarRenderer.receiveShadows = false;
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
        properties.SetFloat("_Range", 0.01f);
        properties.SetFloat("_Push", 0f);
        renderer.SetPropertyBlock(properties);
    }

    struct PaddleWave
    {
        public Transform body;
        public Material material;
        public Vector3 direction;
        public Vector3 origin;
        public float age;
    }
}
