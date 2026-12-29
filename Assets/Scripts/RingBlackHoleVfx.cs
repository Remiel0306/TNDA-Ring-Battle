using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Inward stretched sparks around the attracting black hole.
/// </summary>
public sealed class RingBlackHoleVfx : MonoBehaviour
{
    RingBlackHole hole;
    ParticleSystem sparks;
    Material sparkMaterial;
    Texture2D sparkTexture;
    float emitCarry;

    public void Bind(RingBlackHole source)
    {
        hole = source;
        Ensure();
    }

    void LateUpdate()
    {
        if (!Application.isPlaying || hole == null)
        {
            return;
        }

        Ensure();
        if (hole.Repelling)
        {
            if (sparks.isPlaying)
            {
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            emitCarry = 0f;
            return;
        }

        if (!sparks.isPlaying)
        {
            sparks.Play(true);
        }

        ParticleSystemRenderer sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
        sparkRenderer.lengthScale = Mathf.Max(1.2f, hole.sparkLength * 14f);
        sparkRenderer.velocityScale = 0.08f + hole.sparkLength * 0.2f;

        float rate = Mathf.Max(1, hole.sparkCount) * 1.35f;
        emitCarry += rate * Time.deltaTime;
        int emit = Mathf.FloorToInt(emitCarry);
        emitCarry -= emit;
        int alive = sparks.particleCount;
        int room = Mathf.Max(0, hole.sparkCount - alive);
        emit = Mathf.Min(emit, room);
        for (int i = 0; i < emit; i++)
        {
            EmitSpark();
        }
    }

    void EmitSpark()
    {
        float field = Mathf.Max(0.2f, hole.radius);
        float spawn = field * Random.Range(0.42f, 0.78f);
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawn;
        Vector3 origin = hole.transform.position + Vector3.up * 0.05f;
        Vector3 position = origin + offset;
        Vector3 inward = (origin - position).normalized;
        float speed = Mathf.Max(0.2f, hole.sparkSpeed) * Random.Range(0.85f, 1.2f);
        float core = field * 0.17f;
        float travel = Mathf.Max(0.05f, spawn - core);
        Color tint = Color.Lerp(hole.holeColorA, Color.white, Random.Range(0.35f, 0.7f));
        tint = Color.Lerp(tint, hole.holeColorB, Random.Range(0f, 0.28f));
        tint.a = 0.95f;

        sparks.Emit(new ParticleSystem.EmitParams
        {
            position = position,
            velocity = inward * speed,
            startSize = Mathf.Max(0.012f, hole.sparkLength * 0.22f),
            startLifetime = travel / speed,
            startColor = tint
        }, 1);
    }

    void Ensure()
    {
        if (sparks != null)
        {
            return;
        }

        GameObject host = new GameObject("Hole Sparks");
        host.transform.SetParent(transform, false);
        sparks = host.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = 32;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.gravityModifier = 0f;
        main.startSpeed = 0f;

        var emission = sparks.emission;
        emission.enabled = false;

        var shape = sparks.shape;
        shape.enabled = false;

        var color = sparks.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));

        sparkTexture = BuildStreakTexture();
        Shader shader = Shader.Find("Legacy Shaders/Particles/Additive");
        if (shader == null) shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Mobile/Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        sparkMaterial = new Material(shader);
        sparkMaterial.mainTexture = sparkTexture;
        sparkMaterial.color = Color.white;

        ParticleSystemRenderer renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sparkMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = RingLowPoly.Tetrahedron();
        renderer.lengthScale = 1f;
        renderer.velocityScale = 0f;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = 12;
    }

    static Texture2D BuildStreakTexture()
    {
        const int width = 32;
        const int height = 64;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        float midX = (width - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            float along = Mathf.Sin(v * Mathf.PI);
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Abs(x - midX) / midX;
                float across = Mathf.Clamp01(1f - dx);
                across *= across;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, across * along));
            }
        }

        texture.Apply(false, true);
        return texture;
    }

    void OnDestroy()
    {
        if (sparkMaterial != null) Destroy(sparkMaterial);
        if (sparkTexture != null) Destroy(sparkTexture);
    }
}
