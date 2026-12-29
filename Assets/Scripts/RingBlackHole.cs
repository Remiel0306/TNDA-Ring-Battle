using UnityEngine;

[DefaultExecutionOrder(-6)]
public class RingBlackHole : MonoBehaviour
{
    [Min(.5f)] public float radius = 1.1625f;
    [Min(.1f)] public float maxStaySeconds = 0.7f;
    [Min(0)] public float acceleration = 40f;
    [Min(1)] public float phaseSeconds = 20f;
    public Renderer backdrop;

    [Header("Black Hole Visual")]
    [Tooltip("吸積環粉紫主色。")]
    public Color holeColorA = new Color(1f, 0.42f, 0.82f, 1f);
    [Tooltip("吸積環青藍主色。")]
    public Color holeColorB = new Color(0.22f, 0.78f, 1f, 1f);
    [Tooltip("吸積環旋轉速度。")]
    public float holeSpinSpeed = 1.15f;
    [Tooltip("黑洞發光強度。")]
    public float holeGlow = 1f;
    [Tooltip("同時存在的吸入火花數量。")]
    public int sparkCount = 12;
    [Tooltip("吸入火花長度。")]
    public float sparkLength = 0.18f;
    [Tooltip("吸入火花速度。")]
    public float sparkSpeed = 1.7f;

    public bool Repelling { get; private set; }
    public float Remaining { get; private set; }
    float start;
    RingArena arena;
    MaterialPropertyBlock properties;
    RingBlackHoleVfx holeVfx;

    void Start()
    {
        arena = RingArena.FindOrCreate();
        start = Time.time;
        properties = new MaterialPropertyBlock();
        holeVfx = GetComponent<RingBlackHoleVfx>();
        if (holeVfx == null) holeVfx = gameObject.AddComponent<RingBlackHoleVfx>();
        holeVfx.Bind(this);
        SetPhase(0);
    }

    void Update() => SetPhase(Time.time - start);

    // Offset the changes from the goal swaps by half a cycle.
    void SetPhase(float elapsed)
    {
        float period = Mathf.Max(1, phaseSeconds);
        float clock = elapsed + period * .5f;
        Repelling = Mathf.FloorToInt(clock / period) % 2 != 0;
        Remaining = period - clock % period;
        if (!backdrop) return;
        backdrop.GetPropertyBlock(properties);
        properties.SetFloat("_Push", Repelling ? 1 : 0);
        properties.SetFloat("_Range", radius / arena.InnerRadius);
        properties.SetFloat("_Warning", Mathf.Clamp01(1 - Remaining / 3));
        properties.SetColor("_HoleColorA", holeColorA);
        properties.SetColor("_HoleColorB", holeColorB);
        properties.SetFloat("_HoleSpin", holeSpinSpeed);
        properties.SetFloat("_HoleGlow", holeGlow);
        backdrop.SetPropertyBlock(properties);
    }

    public Vector3 ForceAt(Vector3 position)
    {
        Vector3 outward = position - transform.position;
        outward.y = 0;
        float strength = Mathf.Clamp01(1 - outward.magnitude / radius);
        return outward.normalized * (Repelling ? acceleration : -acceleration) * strength;
    }
}
