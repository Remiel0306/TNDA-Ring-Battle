using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Pooled three-layer hit burst: core flash, stretched beams, and sparks.
/// </summary>
public sealed class RingHitBurst : MonoBehaviour
{
    public struct Settings
    {
        public Color flashColor;
        public Color beamColor;
        public Color sparkColor;
        public float flashSize;
        public float beamLength;
        public float beamWidth;
        public float sparkSize;
        public int sparkCount;
        public float scale;
    }

    static readonly List<RingHitBurst> pool = new List<RingHitBurst>();
    static Material glowMaterial;
    static Texture2D glowTexture;
    static Transform poolRoot;

    ParticleSystem flash;
    ParticleSystem beams;
    ParticleSystem sparks;
    float recycleAt;
    bool playing;

    public static void Play(Vector3 point, Vector3 normal, Settings settings)
    {
        if (!Application.isPlaying) return;
        RingHitBurst burst = Rent();
        burst.Fire(point, normal, settings);
    }

    static RingHitBurst Rent()
    {
        for (int i = pool.Count - 1; i >= 0; i--)
        {
            RingHitBurst candidate = pool[i];
            if (!candidate)
            {
                pool.RemoveAt(i);
                continue;
            }

            if (!candidate.playing)
            {
                return candidate;
            }
        }

        EnsureRoot();
        GameObject host = new GameObject("Hit Burst");
        host.transform.SetParent(poolRoot, false);
        RingHitBurst created = host.AddComponent<RingHitBurst>();
        created.Build();
        pool.Add(created);
        return created;
    }

    static void EnsureRoot()
    {
        if (poolRoot) return;
        GameObject root = new GameObject("Hit Burst Pool");
        poolRoot = root.transform;
    }

    static void EnsureMaterial()
    {
        if (glowMaterial) return;

        glowTexture = BuildGlowTexture();
        Shader shader = Shader.Find("Legacy Shaders/Particles/Additive");
        if (shader == null) shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Mobile/Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        glowMaterial = new Material(shader);
        glowMaterial.mainTexture = glowTexture;
        glowMaterial.color = Color.white;
    }

    static Texture2D BuildGlowTexture()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        float mid = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - mid) / mid;
                float dy = (y - mid) / mid;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - d);
                alpha *= alpha;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply(false, true);
        return texture;
    }

    void Build()
    {
        EnsureMaterial();
        flash = CreateSystem("Flash", ParticleSystemRenderMode.Billboard, 0f, 0f);
        beams = CreateSystem("Beams", ParticleSystemRenderMode.Stretch, 2.4f, 0.08f);
        sparks = CreateSystem("Sparks", ParticleSystemRenderMode.Mesh, 1f, 0f);
        sparks.GetComponent<ParticleSystemRenderer>().mesh = RingLowPoly.Tetrahedron();
        gameObject.SetActive(false);
    }

    ParticleSystem CreateSystem(string name, ParticleSystemRenderMode mode, float lengthScale, float velocityScale)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(transform, false);
        ParticleSystem system = child.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.4f;
        main.maxParticles = 32;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.gravityModifier = 0f;

        var emission = system.emission;
        emission.enabled = false;

        var shape = system.shape;
        shape.enabled = false;

        var color = system.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.05f));

        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = glowMaterial;
        renderer.renderMode = mode;
        renderer.lengthScale = lengthScale;
        renderer.velocityScale = velocityScale;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = 20;
        return system;
    }

    void Fire(Vector3 point, Vector3 normal, Settings settings)
    {
        EnsureMaterial();
        normal.y = 0f;
        if (normal.sqrMagnitude < 0.0001f) normal = Vector3.forward;
        normal.Normalize();

        float scale = Mathf.Max(0.05f, settings.scale);
        transform.position = point;
        transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
        gameObject.SetActive(true);
        playing = true;

        flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        beams.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        flash.Play(true);
        beams.Play(true);
        sparks.Play(true);

        Color flashColor = settings.flashColor;
        flashColor.a = 1f;
        Color beamColor = settings.beamColor;
        beamColor.a = 1f;
        Color sparkColor = settings.sparkColor;
        sparkColor.a = 1f;

        float flashSize = Mathf.Max(0.02f, settings.flashSize) * scale;
        flash.Emit(new ParticleSystem.EmitParams
        {
            position = point,
            velocity = Vector3.zero,
            startSize = flashSize,
            startLifetime = 0.12f,
            startColor = Color.white
        }, 1);
        flash.Emit(new ParticleSystem.EmitParams
        {
            position = point,
            velocity = Vector3.zero,
            startSize = flashSize * 1.55f,
            startLifetime = 0.18f,
            startColor = new Color(beamColor.r, beamColor.g, beamColor.b, 0.7f)
        }, 1);

        float beamLength = Mathf.Max(0.05f, settings.beamLength) * scale;
        float beamWidth = Mathf.Max(0.01f, settings.beamWidth) * scale;
        const int beamCount = 7;
        for (int i = 0; i < beamCount; i++)
        {
            float t = beamCount == 1 ? 0f : (i / (float)(beamCount - 1)) * 2f - 1f;
            float yaw = t * 26f;
            Vector3 direction = Quaternion.AngleAxis(yaw, Vector3.up) * normal;
            float lengthJitter = 1f - Mathf.Abs(t) * 0.38f;
            beams.Emit(new ParticleSystem.EmitParams
            {
                position = point,
                velocity = direction * (beamLength * 7.5f * lengthJitter),
                startSize = beamWidth * (1.15f - Mathf.Abs(t) * 0.45f),
                startLifetime = 0.11f + 0.05f * lengthJitter,
                startColor = BeamColor(beamColor, i)
            }, 1);
        }

        int sparkCount = Mathf.Clamp(settings.sparkCount, 0, 24);
        float sparkSize = Mathf.Max(0.005f, settings.sparkSize) * scale;
        for (int i = 0; i < sparkCount; i++)
        {
            float angle = i * 2.39996f + Time.time * 3.1f;
            float lift = ((i % 3) - 1) * 0.18f;
            Vector3 spray = new Vector3(Mathf.Cos(angle), lift, Mathf.Sin(angle)).normalized;
            spray = Vector3.Slerp(spray, normal, 0.35f).normalized;
            float speed = 1.4f + (i % 5) * 0.35f;
            Color tint = sparkColor;
            if (i % 3 == 0) tint = new Color(0.32f, 0.7f, 1f, 1f);
            else if (i % 3 == 1) tint = Color.Lerp(sparkColor, Color.white, 0.2f);
            else tint = Color.white;
            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = point + spray * 0.02f * scale,
                velocity = spray * speed * scale,
                startSize = sparkSize * (0.7f + (i % 3) * 0.2f),
                startLifetime = 0.16f + (i % 4) * 0.04f,
                startColor = tint
            }, 1);
        }

        recycleAt = Time.time + 0.42f;
    }

    static Color BeamColor(Color beamColor, int index)
    {
        if (index % 3 == 0) return beamColor;
        if (index % 3 == 1) return Color.Lerp(beamColor, new Color(1f, 0.45f, 0.82f, 1f), 0.7f);
        return Color.white;
    }

    void Update()
    {
        if (!playing) return;
        if (Time.time < recycleAt) return;
        if (flash.IsAlive(true) || beams.IsAlive(true) || sparks.IsAlive(true)) return;
        Recycle();
    }

    void Recycle()
    {
        playing = false;
        flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        beams.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        pool.Remove(this);
    }
}
