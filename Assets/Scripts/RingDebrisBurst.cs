using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Low-poly debris burst when the ball hits the arena wall. Visual only.
/// </summary>
public sealed class RingDebrisBurst : MonoBehaviour
{
    public struct Settings
    {
        public int count;
        public float ballDiameter;
        public float largeScale;
        public float mediumScaleMin;
        public float mediumScaleMax;
        public float smallScaleMin;
        public float smallScaleMax;
        public float lifetimeMin;
        public float lifetimeMax;
        public float speed;
        public float spin;
        public Color blueColor;
        public Color pinkColor;
        public Color whiteColor;
    }

    static readonly List<RingDebrisBurst> pool = new List<RingDebrisBurst>();
    static Material debrisMaterial;
    static Transform poolRoot;

    ParticleSystem debris;
    float recycleAt;
    bool playing;

    public static void Play(Vector3 point, Vector3 inward, Settings settings)
    {
        if (!Application.isPlaying) return;
        RingDebrisBurst burst = Rent();
        burst.Fire(point, inward, settings);
    }

    static RingDebrisBurst Rent()
    {
        for (int i = pool.Count - 1; i >= 0; i--)
        {
            RingDebrisBurst candidate = pool[i];
            if (!candidate)
            {
                pool.RemoveAt(i);
                continue;
            }

            if (!candidate.playing) return candidate;
        }

        EnsureRoot();
        GameObject host = new GameObject("Debris Burst");
        host.transform.SetParent(poolRoot, false);
        RingDebrisBurst created = host.AddComponent<RingDebrisBurst>();
        created.Build();
        pool.Add(created);
        return created;
    }

    static void EnsureRoot()
    {
        if (poolRoot) return;
        GameObject root = new GameObject("Debris Burst Pool");
        poolRoot = root.transform;
    }

    static void EnsureMaterial()
    {
        if (debrisMaterial) return;
        Shader shader = Shader.Find("Ring/Debris");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");
        debrisMaterial = new Material(shader);
        debrisMaterial.color = Color.white;
        if (debrisMaterial.HasProperty("_Color")) debrisMaterial.SetColor("_Color", Color.white);
        if (debrisMaterial.HasProperty("_Emission")) debrisMaterial.SetColor("_Emission", new Color(0.85f, 0.85f, 0.85f, 1f));
    }

    void Build()
    {
        EnsureMaterial();
        debris = gameObject.AddComponent<ParticleSystem>();
        debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = debris.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.8f;
        main.maxParticles = 16;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.gravityModifier = 0f;
        main.startRotation3D = true;

        var emission = debris.emission;
        emission.enabled = false;

        var shape = debris.shape;
        shape.enabled = false;

        var size = debris.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve shrink = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -0.35f),
            new Keyframe(0.55f, 0.62f, -0.9f, -0.9f),
            new Keyframe(1f, 0f, -1.4f, 0f));
        size.size = new ParticleSystem.MinMaxCurve(1f, shrink);

        var rotation = debris.rotationOverLifetime;
        rotation.enabled = true;
        rotation.separateAxes = true;
        rotation.x = new ParticleSystem.MinMaxCurve(-4.2f, 4.2f);
        rotation.y = new ParticleSystem.MinMaxCurve(-5.4f, 5.4f);
        rotation.z = new ParticleSystem.MinMaxCurve(-4.2f, 4.2f);

        ParticleSystemRenderer renderer = debris.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = debrisMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = RingLowPoly.Icosahedron();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sortingOrder = 18;
        gameObject.SetActive(false);
    }

    void Fire(Vector3 point, Vector3 inward, Settings settings)
    {
        EnsureMaterial();
        inward.y = 0f;
        if (inward.sqrMagnitude < 0.0001f) inward = Vector3.forward;
        inward.Normalize();

        transform.position = point;
        gameObject.SetActive(true);
        playing = true;
        debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        debris.Play(true);

        int count = Mathf.Clamp(settings.count, 3, 4);
        float diameter = Mathf.Max(0.04f, settings.ballDiameter);
        float longest = 0.4f;

        for (int i = 0; i < count; i++)
        {
            float scale = SizeFor(i, count, settings);
            float size = diameter * scale;
            float life = Random.Range(
                Mathf.Min(settings.lifetimeMin, settings.lifetimeMax),
                Mathf.Max(settings.lifetimeMin, settings.lifetimeMax));
            longest = Mathf.Max(longest, life);

            Vector3 spray = SprayDirection(inward, i);
            float speed = Mathf.Max(0.2f, settings.speed) * Random.Range(0.72f, 1.28f);
            Color tint = DebrisColor(i, settings);
            tint.a = 1f;

            debris.Emit(new ParticleSystem.EmitParams
            {
                position = point + spray * size * 0.18f,
                velocity = spray * speed,
                startSize = size,
                startLifetime = life,
                startColor = tint,
                rotation3D = new Vector3(
                    Random.Range(0f, 360f),
                    Random.Range(0f, 360f),
                    Random.Range(0f, 360f)),
                angularVelocity3D = Random.onUnitSphere * Mathf.Max(30f, settings.spin)
            }, 1);
        }

        recycleAt = Time.time + longest + 0.05f;
    }

    static Color DebrisColor(int index, Settings settings)
    {
        int pick = index % 3;
        if (pick == 0) return settings.blueColor;
        if (pick == 1) return settings.pinkColor;
        return settings.whiteColor;
    }

    static float SizeFor(int index, int count, Settings settings)
    {
        if (index == 0) return Mathf.Max(0.2f, settings.largeScale);
        if (index == count - 1)
        {
            return Random.Range(
                Mathf.Min(settings.smallScaleMin, settings.smallScaleMax),
                Mathf.Max(settings.smallScaleMin, settings.smallScaleMax));
        }

        return Random.Range(
            Mathf.Min(settings.mediumScaleMin, settings.mediumScaleMax),
            Mathf.Max(settings.mediumScaleMin, settings.mediumScaleMax));
    }

    static Vector3 SprayDirection(Vector3 inward, int index)
    {
        float yaw = (index - 1.5f) * 22f + Random.Range(-16f, 16f);
        Vector3 spray = Quaternion.AngleAxis(yaw, Vector3.up) * inward;
        spray.y = Random.Range(-0.08f, 0.22f);
        if (spray.sqrMagnitude < 0.0001f) spray = inward;
        return spray.normalized;
    }

    void Update()
    {
        if (!playing) return;
        if (Time.time < recycleAt) return;
        if (debris != null && debris.IsAlive(true)) return;
        Recycle();
    }

    void Recycle()
    {
        playing = false;
        if (debris != null) debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        pool.Remove(this);
    }
}
