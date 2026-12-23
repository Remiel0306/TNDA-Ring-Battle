using UnityEngine;

/// <summary>
/// Clockwise black hole at the arena center. Gravity bends and spins balls inside its radius.
/// </summary>
[ExecuteAlways]
public class RingBlackHole : MonoBehaviour
{
    public float radius = 0.306f;
    public bool matchPocketSize = true;
    public float degreesPerSecond = 90f;
    public float maxBendDegrees = 130f;
    public float spinBoost = 6f;
    public float exitSpeedMultiplier = 1.25f;

    RingArena arena;
    Transform disk;
    Transform core;
    Transform ring;

    public float Radius => Mathf.Max(0.05f, radius);

    void OnEnable()
    {
        EnsureVisual();
        PlaceAtCenter();
    }

    void Update()
    {
        EnsureVisual();
        MatchPocket();
        PlaceAtCenter();
        if (Application.isPlaying)
        {
            transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.World);
        }

        ApplyVisualScale();
    }

    public bool Contains(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= Radius * Radius;
    }

    public float StrengthAt(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        offset.y = 0f;
        return Mathf.Clamp01(1f - offset.magnitude / Radius);
    }

    public float BendStep(float strength, float travel)
    {
        return maxBendDegrees * strength * travel / (Radius * 2f);
    }

    public float SpinStep(float strength, float travel)
    {
        return spinBoost * strength * travel / (Radius * 2f);
    }

    void MatchPocket()
    {
        if (!matchPocketSize)
        {
            return;
        }

        RingPillar pocket = FindObjectOfType<RingPillar>();
        if (pocket == null)
        {
            return;
        }

        float matched = pocket.radius;
        Renderer[] renderers = pocket.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds bounds = renderers[i].bounds;
            matched = Mathf.Max(matched, bounds.extents.x, bounds.extents.z);
        }

        radius = matched;
    }

    void PlaceAtCenter()
    {
        if (arena == null || !arena.IsReady)
        {
            arena = RingArena.FindOrCreate();
        }

        if (arena == null || !arena.IsReady)
        {
            return;
        }

        Vector3 position = arena.Center;
        position.y = arena.FloorY + 0.02f;
        transform.position = position;
    }

    void EnsureVisual()
    {
        disk = FindOrCreateChild("Disk", PrimitiveType.Cylinder);
        ring = FindOrCreateChild("Ring", PrimitiveType.Cylinder);
        core = FindOrCreateChild("Core", PrimitiveType.Cylinder);
        Tint(disk, new Color(0.04f, 0.04f, 0.06f));
        Tint(ring, new Color(0.18f, 0.08f, 0.28f));
        Tint(core, Color.black);
        ApplyVisualScale();
    }

    Transform FindOrCreateChild(string childName, PrimitiveType primitive)
    {
        Transform child = transform.Find(childName);
        if (child != null)
        {
            return child;
        }

        GameObject created = GameObject.CreatePrimitive(primitive);
        created.name = childName;
        created.transform.SetParent(transform, false);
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

        return created.transform;
    }

    void ApplyVisualScale()
    {
        float diameter = Radius * 2f;
        if (ring != null)
        {
            ring.localPosition = new Vector3(0f, 0f, 0f);
            ring.localRotation = Quaternion.identity;
            ring.localScale = new Vector3(diameter, 0.01f, diameter);
        }

        if (disk != null)
        {
            disk.localPosition = new Vector3(0f, 0.008f, 0f);
            disk.localRotation = Quaternion.identity;
            disk.localScale = new Vector3(diameter * 0.82f, 0.012f, diameter * 0.82f);
        }

        if (core != null)
        {
            core.localPosition = new Vector3(0f, 0.016f, 0f);
            core.localRotation = Quaternion.identity;
            core.localScale = new Vector3(diameter * 0.28f, 0.014f, diameter * 0.28f);
        }
    }

    static void Tint(Transform target, Color color)
    {
        if (target == null)
        {
            return;
        }

        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        if (renderer.sharedMaterial == null || renderer.sharedMaterial.shader != shader)
        {
            renderer.sharedMaterial = new Material(shader);
        }

        renderer.sharedMaterial.color = color;
    }
}
