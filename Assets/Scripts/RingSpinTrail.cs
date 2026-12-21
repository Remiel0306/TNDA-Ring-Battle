using UnityEngine;
using UnityEngine.Rendering;

// Kept outside the ball hierarchy so Instantiate(ball) cannot clone old trail samples.
public sealed class RingSpinTrail
{
    readonly GameObject visual;
    readonly Material ink;
    readonly LineRenderer path, arc;
    readonly Vector3[] samples = new Vector3[64];
    readonly float[] times = new float[64];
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

    public void Clear()
    {
        count = 0;
        if (!path || !arc) return;
        path.positionCount = 0;
        arc.enabled = false;
        phase = 0;
    }

    public void Draw(Vector3 position, float radius, Color team, float spin)
    {
        float strength = Mathf.Clamp01(Mathf.Abs(spin) / 8f);
        float lifetime = Mathf.Lerp(.105f, .19f, strength);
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
        path.positionCount = count;
        for (int i = 0; i < count; i++) path.SetPosition(i, samples[i]);
        path.widthMultiplier = radius * (1.05f + .4f * strength);
        path.startColor = new Color(team.r, team.g, team.b, .82f);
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

