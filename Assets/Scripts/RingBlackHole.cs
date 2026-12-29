using UnityEngine;

[DefaultExecutionOrder(-6)]
public class RingBlackHole : MonoBehaviour
{
    [Min(.5f)] public float radius = 1.1625f;
    [Min(.1f)] public float maxStaySeconds = 0.7f;
    [Min(0)] public float acceleration = 25f;
    [Min(1)] public float phaseSeconds = 20f;
    public Renderer backdrop;
    public bool Repelling { get; private set; }
    public float Remaining { get; private set; }
    float start;
    RingArena arena;
    MaterialPropertyBlock properties;

    void Start()
    {
        arena = RingArena.FindOrCreate();
        start = Time.time;
        properties = new MaterialPropertyBlock();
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
        properties.SetFloat("_Push", Repelling ? 1 : 0);
        properties.SetFloat("_Range", radius / arena.InnerRadius);
        properties.SetFloat("_Warning", Mathf.Clamp01(1 - Remaining / 3));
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
