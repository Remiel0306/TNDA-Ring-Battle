using UnityEngine;

/// <summary>
/// Light-colored decoy ball that bounces wildly during pillar chaos.
/// </summary>
public class RingDecoyBall : MonoBehaviour
{
    RingArena arena;
    Vector3 velocity;
    float radius;
    float speed;
    int bouncesLeft;
    float pillarLockUntil;

    public void Init(RingArena ringArena, Vector3 startPosition, Vector3 direction, float decoySpeed, float decoyRadius, Color color, int bounceCount)
    {
        arena = ringArena;
        speed = decoySpeed;
        radius = decoyRadius;
        bouncesLeft = Mathf.Max(1, bounceCount);
        pillarLockUntil = Time.time + 0.12f;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector3.right;
        }

        velocity = direction.normalized * speed;
        transform.position = startPosition;
        transform.localScale = Vector3.one * (radius * 2f);
        ApplyColor(color);
    }

    void Update()
    {
        if (arena == null || !arena.IsReady)
        {
            return;
        }

        Vector3 position = transform.position + velocity * Time.deltaTime;
        position.y = arena.FloorY + radius;
        BounceOnWall(ref position);
        BounceGoals(ref position);
        BouncePillars(ref position);
        transform.position = position;
    }

    void BounceOnWall(ref Vector3 position)
    {
        Vector3 offset = position - arena.Center;
        offset.y = 0f;
        float distance = offset.magnitude;
        float limit = arena.InnerRadius - radius;
        if (distance <= limit || distance <= 0.0001f)
        {
            return;
        }

        Vector3 normal = offset / distance;
        position = arena.Center + normal * limit;
        position.y = arena.FloorY + radius;
        CountBounce();
    }

    void BounceGoals(ref Vector3 position)
    {
        TryWildBox("Player Goal", ref position);
        TryWildBox("Enemy Goal", ref position);
    }

    void BouncePillars(ref Vector3 position)
    {
        RingPillar[] pillars = FindObjectsOfType<RingPillar>();
        for (int i = 0; i < pillars.Length; i++)
        {
            if (pillars[i] != null && Time.time >= pillarLockUntil && pillars[i].TryHit(ref position, radius, ref velocity))
            {
                pillarLockUntil = Time.time + 0.12f;
                CountBounce();
            }
        }
    }

    void TryWildBox(string objectName, ref Vector3 position)
    {
        GameObject found = GameObject.Find(objectName);
        if (found != null && RingBoxHit.TryHit(found.transform, ref position, radius, ref velocity))
        {
            CountBounce();
        }
    }

    void CountBounce()
    {
        WildRedirect();
        bouncesLeft--;
        if (bouncesLeft <= 0)
        {
            Destroy(gameObject);
        }
    }

    void WildRedirect()
    {
        Vector2 direction = Random.insideUnitCircle.normalized;
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.right;
        }

        velocity = new Vector3(direction.x, 0f, direction.y) * speed;
    }

    void ApplyColor(Color color)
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

        Material material = new Material(shader);
        material.color = color;
        renderer.material = material;
    }
}
