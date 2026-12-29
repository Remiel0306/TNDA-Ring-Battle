using UnityEngine;

/// <summary>
/// Localized rim flash when a ball hits the arena edge.
/// </summary>
[DefaultExecutionOrder(20)]
public sealed class RingRimGlow : MonoBehaviour
{
    const int MaxHits = 5;
    const float Duration = 0.3f;

    static RingRimGlow instance;

    readonly float[] angles = new float[MaxHits];
    readonly float[] starts = new float[MaxHits];
    readonly float[] widths = new float[MaxHits];
    readonly Vector4[] hits = new Vector4[MaxHits];
    MaterialPropertyBlock properties;
    Renderer ring;
    RingArena arena;

    public static void Pulse(RingArena ringArena, Vector3 hit, float ballRadius)
    {
        if (!Application.isPlaying || ringArena == null) return;
        Ensure().AddHit(ringArena, hit, ballRadius);
    }

    static RingRimGlow Ensure()
    {
        if (instance != null) return instance;
        GameObject host = new GameObject("Rim Glow");
        instance = host.AddComponent<RingRimGlow>();
        return instance;
    }

    void Awake()
    {
        instance = this;
        properties = new MaterialPropertyBlock();
        for (int i = 0; i < MaxHits; i++) starts[i] = -999f;
    }

    void LateUpdate()
    {
        if (!ResolveRing()) return;

        float now = Time.time;
        float width = 0.04f;
        for (int i = 0; i < MaxHits; i++)
        {
            float age = now - starts[i];
            float glow = 0f;
            if (age >= 0f && age < Duration)
            {
                float t = age / Duration;
                glow = t < 0.5f ? t * 2f : (1f - t) * 2f;
                width = Mathf.Max(width, widths[i]);
            }

            hits[i] = new Vector4(angles[i], glow, 0f, 0f);
        }

        ring.GetPropertyBlock(properties);
        properties.SetFloat("_RimHitWidth", width);
        properties.SetVectorArray("_RimHits", hits);
        ring.SetPropertyBlock(properties);
    }

    void AddHit(RingArena ringArena, Vector3 hit, float ballRadius)
    {
        arena = ringArena;
        RingArenaRing.Ensure(ringArena);
        Vector3 offset = hit - ringArena.Center;
        offset.y = 0f;
        float angle = Mathf.Atan2(offset.z, offset.x);
        float diameter = Mathf.Max(0.01f, ballRadius * 2f);
        float width = 7.5f * diameter / Mathf.Max(0.1f, ringArena.InnerRadius);

        int slot = 0;
        float oldest = starts[0];
        for (int i = 0; i < MaxHits; i++)
        {
            if (starts[i] < 0f || Time.time - starts[i] >= Duration)
            {
                slot = i;
                oldest = -999f;
                break;
            }

            if (starts[i] < oldest)
            {
                oldest = starts[i];
                slot = i;
            }
        }

        angles[slot] = angle;
        starts[slot] = Time.time;
        widths[slot] = width;
    }

    bool ResolveRing()
    {
        if (ring != null) return true;
        if (arena == null) arena = FindObjectOfType<RingArena>();
        RingArenaRing visual = RingArenaRing.Ensure(arena);
        if (visual == null) return false;
        ring = visual.RingRenderer;
        return ring != null;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
