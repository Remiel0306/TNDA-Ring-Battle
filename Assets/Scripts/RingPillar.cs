using UnityEngine;

// The former chaos pillar is now a three-shot pocket.
public class RingPillar : MonoBehaviour
{
    public float radius = .36f;
    [Range(5, 35)] public float spread = 14f;
    [Min(0)] public float splitDelay = .5f;
    public float shotSpeed = 9f;
    public bool splitEnabled = true;

    public bool Contains(Vector3 position)
    {
        Vector3 d = position - transform.position;
        d.y = 0;
        return d.sqrMagnitude <= radius * radius;
    }
}
