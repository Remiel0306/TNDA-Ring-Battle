using UnityEngine;

/// <summary>
/// Marker for the chaos pillar.
/// </summary>
public class RingPillar : MonoBehaviour
{
    void OnEnable()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        Shader shader = Shader.Find("Standard");
        if (shader == null)
        {
            shader = Shader.Find("Diffuse");
        }

        if (shader == null)
        {
            return;
        }

        Material material = new Material(shader);
        material.color = new Color(0.25f, 0.85f, 0.75f);
        renderer.material = material;
    }

    public float Radius
    {
        get
        {
            Vector3 scale = transform.lossyScale;
            return Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)) * 0.5f;
        }
    }

    public bool TryHit(ref Vector3 ballPosition, float ballRadius, ref Vector3 ballVelocity)
    {
        Vector3 offset = ballPosition - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;
        float limit = Radius + ballRadius;
        if (distance >= limit)
        {
            return false;
        }

        Vector3 normal = distance > 0.0001f ? offset / distance : Vector3.right;
        ballPosition += normal * (limit - distance + 0.001f);
        ballVelocity = Vector3.Reflect(ballVelocity, normal);
        ballVelocity.y = 0f;
        return true;
    }
}
