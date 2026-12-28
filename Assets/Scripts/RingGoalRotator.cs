using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-5)]
public class RingGoalRotator : MonoBehaviour
{
    [Min(1)] public float interval = 20f;
    [Min(0)] public float previewSeconds = 3f;
    [Min(.01f)] public float moveSeconds = 1.5f;
    public bool IsMoving { get; private set; }

    RingArena arena;
    float start;
    int prepared;
    float turn, destination;
    readonly Transform[] goals = new Transform[2];
    readonly Transform[] previews = new Transform[2];
    readonly Material[] inks = new Material[2];
    readonly Vector3[] offsets = new Vector3[2];

    void Start()
    {
        arena = GetComponent<RingArena>();
        arena.Rebuild();
        start = Time.time;
        for (int i = 0; i < 2; i++)
        {
            var goal = GameObject.Find(i == 0 ? "Player Goal" : "Enemy Goal").transform;
            goals[i] = goal;
            offsets[i] = goal.position - arena.Center;
            var ghost = new GameObject(goal.name + " Preview");
            ghost.transform.SetParent(transform, false);
            previews[i] = ghost.transform;
            ghost.transform.localScale = goal.lossyScale;
            ghost.AddComponent<MeshFilter>().sharedMesh = goal.GetComponent<MeshFilter>().sharedMesh;
            var mesh = ghost.AddComponent<MeshRenderer>();
            mesh.shadowCastingMode = ShadowCastingMode.Off;
            mesh.receiveShadows = false;
            inks[i] = new Material(Shader.Find("Ring/Rail"));
            inks[i].SetFloat("_Gate", 1f);
            mesh.sharedMaterial = inks[i];
            ghost.SetActive(false);
        }
    }

    void Update() => ApplyTime(Time.time - start);

    void ApplyTime(float elapsed)
    {
        float period = Mathf.Max(1f, interval);
        float duration = Mathf.Clamp(moveSeconds, .01f, period);
        int step = Mathf.FloorToInt(elapsed / period);
        float phase = elapsed - step * period;
        IsMoving = step > 0 && phase < duration;
        bool warn = !IsMoving && period - phase <= previewSeconds;
        if (step + (warn ? 1 : 0) > prepared)
        {
            turn = destination;
            destination += Random.value < .5f ? 165f : 195f;
            prepared = step + (warn ? 1 : 0);
        }
        float degrees = warn ? turn : IsMoving ?
            Mathf.Lerp(turn, destination, Mathf.SmoothStep(0, 1, phase / duration)) : destination;
        for (int i = 0; i < 2; i++)
        {
            Place(goals[i], offsets[i], degrees);
            previews[i].gameObject.SetActive(warn);
            if (!warn) continue;
            Place(previews[i], offsets[i], destination);
            Color tint = i == 0 ? new Color(.2f,.63f,1f) : new Color(1f,.22f,.22f);
            tint.a = .55f + .18f * Mathf.Cos((period - phase) * 2f * Mathf.PI);
            inks[i].color = tint;
        }
    }

    void Place(Transform target, Vector3 initial, float degrees)
    {
        Vector3 offset = Quaternion.AngleAxis(degrees % 360f, Vector3.up) * initial;
        target.position = arena.Center + offset;
        offset.y = 0;
        target.rotation = Quaternion.LookRotation(-offset, Vector3.up);
    }

    void OnDisable()
    {
        IsMoving = false;
        foreach (var preview in previews) if (preview) preview.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        foreach (var ink in inks) if (ink) Destroy(ink);
    }
}
