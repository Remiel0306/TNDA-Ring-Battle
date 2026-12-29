using UnityEngine;
using UnityEngine.Rendering;

// Kept outside the ball hierarchy so Instantiate(ball) cannot clone old trail samples.
public sealed class RingSpinTrail
{
    readonly GameObject visual;
    readonly Material ink;
    readonly LineRenderer path, arc, flare;
    readonly ParticleSystem sparks;
    readonly Vector3[] samples = new Vector3[96];
    readonly float[] times = new float[96];
    const int Steps = 36;
    float phase;
    int count;

    public RingSpinTrail()
    {
        visual = new GameObject("Ball wake");
        ink = new Material(Shader.Find("Sprites/Default"));
        path = MakeLine(visual);
        path.widthCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
        var arrow = new GameObject("Spin arrow");
        arrow.transform.SetParent(visual.transform, false);
        arc = MakeLine(arrow);
        arc.positionCount = Steps + 1;
        arc.widthCurve = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(.72f, .34f),
            new Keyframe(28f / Steps, .34f), new Keyframe(29f / Steps, 1),
            new Keyframe(1, 0));
        var haze = new GameObject("Plasma");
        haze.transform.SetParent(visual.transform, false);
        flare = MakeLine(haze);
        flare.widthCurve = path.widthCurve;
        flare.sortingOrder = -1;
        var embers = new GameObject("Impact fragments");
        embers.transform.SetParent(visual.transform,false);
        sparks = embers.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = false;
        main.maxParticles = 72;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.enabled = false;
        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0,1,1,0));
        var particles = sparks.GetComponent<ParticleSystemRenderer>();
        particles.sharedMaterial = ink;
        particles.renderMode = ParticleSystemRenderMode.Stretch;
        particles.lengthScale = 1.2f;
        particles.velocityScale = .025f;
        Clear();
    }

    LineRenderer MakeLine(GameObject target)
    {
        var line = target.AddComponent<LineRenderer>();
        line.sharedMaterial = ink;
        line.useWorldSpace = true;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.numCornerVertices = 2;
        return line;
    }

    public void Flash(Vector3 point, Color team, bool strong)
    {
        if (!sparks) return;
        int n = strong ? 21 : 9;
        for (int j = 0; j < n; j++)
        {
            float a = j * 2.39996f + Time.time;
            float f = Mathf.Repeat(j * .732f, 1f);
            var particle = new ParticleSystem.EmitParams {
                position = point, velocity = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) *
                    (1.1f + 2f * f) * (strong ? 1.4f : 1),
                startSize = .016f + .023f * f,
                startLifetime = .115f + f * .17f,
                startColor = Color.Lerp(team, Color.white, f*.85f)
            };
            sparks.Emit(particle, 1);
        }
    }

    public void Clear()
    {
        count = 0;
        if (!path || !arc) return;
        if (sparks) sparks.Clear();
        if (flare) flare.positionCount = 0;
        path.positionCount = 0;
        arc.enabled = false;
        phase = 0;
    }

    public void Draw(Vector3 position, float radius, Color team, float spin, float lifetimeScale = 1.8f)
    {
        float strength = Mathf.Clamp01(Mathf.Abs(spin) / 8f);
        float lifetime = Mathf.Lerp(.105f, .19f, strength) * Mathf.Max(0.1f, lifetimeScale);
        int n = Mathf.Min(count, samples.Length - 1);
        while (n > 0 && Time.time - times[n - 1] > lifetime) n--;
        for (int i = n; i > 0; i--)
        {
            samples[i] = samples[i - 1];
            times[i] = times[i - 1];
        }
        samples[0] = position;
        times[0] = Time.time;
        count = n + 1;
        flare.positionCount = count;
        flare.widthMultiplier = radius * 2.05f;
        flare.startColor = new Color(team.r,team.g,team.b,.24f);
        flare.endColor = new Color(team.r,team.g,team.b,0);
        for(int i=0; i<count; i++) flare.SetPosition(i,samples[i]);
        path.positionCount = count;
        for (int i = 0; i < count; i++) path.SetPosition(i, samples[i]);
        path.widthMultiplier = radius * (.66f + .36f * strength);
        path.startColor = Color.Lerp(team, Color.white, .54f);
        path.endColor = new Color(team.r, team.g, team.b, 0);

        arc.enabled = Mathf.Abs(spin) > .02f;
        if (!arc.enabled) return;
        // Viewed from above, positive Y rotation carries +Z towards +X (clockwise).
        float sign = Mathf.Sign(spin);
        phase = Mathf.Repeat(phase + spin * Time.deltaTime, 2 * Mathf.PI);
        arc.widthMultiplier = radius * .94f;
        arc.startColor = new Color(team.r, team.g, team.b, .4f);
        arc.endColor = Color.Lerp(team, Color.white, .65f);
        Vector3 center = position + Vector3.up * (.42f * radius);
        for (int i = 0; i <= Steps; i++)
        {
            float theta = phase - sign * (1f - i / (float)Steps) * (3.5f + strength);
            Vector3 radial = new Vector3(Mathf.Sin(theta), 0, Mathf.Cos(theta));
            arc.SetPosition(i, center + radial * (1.64f * radius));
        }
    }

    public void Dispose()
    {
        if (visual) Object.Destroy(visual);
        Object.Destroy(ink);
    }
}
