using UnityEngine;

public class RingRotor : MonoBehaviour
{
    public float radius = .45f;
    public float degreesPerSecond = 300f;
    [Range(0, 2)] public float grip = 1.25f;

    void Update()
    {
        transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime);
    }

    public bool TryHit(ref Vector3 position, float ballRadius, ref Vector3 velocity, ref float spin)
    {
        Vector3 delta = position - transform.position;
        delta.y = 0;
        float limit = radius + ballRadius;
        if (delta.sqrMagnitude >= limit * limit) return false;
        Vector3 normal = delta.sqrMagnitude > .000001f ? delta.normalized : -velocity.normalized;
        position += normal * (limit + .001f) - delta;
        if (Vector3.Dot(velocity, normal) >= 0) return false;

        Vector3 tangent = Vector3.Cross(Vector3.up, normal);
        float impulse = degreesPerSecond * Mathf.Deg2Rad * radius * grip * RingBall.SpeedScale;
        Vector3 reflected = Vector3.Reflect(velocity, normal);
        // Tangential work changes sign when the incoming shot opposes the rim.
        float speed = Mathf.Clamp(velocity.magnitude + impulse * Vector3.Dot(velocity.normalized, tangent), 2f * RingBall.SpeedScale, 24f * RingBall.SpeedScale);
        velocity = (reflected + tangent * impulse).normalized * speed;
        spin = Mathf.Clamp(spin + impulse * .45f / RingBall.SpeedScale, -8f, 8f);
        return true;
    }
}
