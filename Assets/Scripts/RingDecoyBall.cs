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
    bool straightBounce;
    float spin;


    public void InitStage(RingArena ringArena, Vector3 startPosition, Vector3 direction, float decoySpeed, float decoyRadius, Color color, int bounceCount, float decoySpin)
    {
        straightBounce = true;
        spin = decoySpin;
        Init(ringArena, startPosition, direction, decoySpeed, decoyRadius, color, bounceCount);
        ApplyFade(color);
    }

    public void Init(RingArena ringArena, Vector3 startPosition, Vector3 direction, float decoySpeed, float decoyRadius, Color color, int bounceCount)
    {
        arena = ringArena;
        speed = decoySpeed;
        radius = decoyRadius;
        bouncesLeft = Mathf.Max(1, bounceCount);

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

        if (straightBounce && Mathf.Abs(spin) > 0.0001f)
        {
            float turnRate = Mathf.Clamp(spin, -90f * Mathf.Deg2Rad, 90f * Mathf.Deg2Rad);
            velocity = Quaternion.AngleAxis(turnRate * Mathf.Rad2Deg * Time.deltaTime, Vector3.up) * velocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude > 0.0001f)
            {
                velocity = velocity.normalized * speed;
            }

            spin = Mathf.MoveTowards(spin, 0f, 1.5f * Time.deltaTime);
        }

        Vector3 position = transform.position + velocity * Time.deltaTime;
        position.y = arena.FloorY + radius;
        BounceOnWall(ref position);
        BounceGoals(ref position);

        transform.position = position;
        transform.Rotate(Vector3.up, spin * Mathf.Rad2Deg * Time.deltaTime, Space.World);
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
        if (straightBounce)
        {
            velocity = Vector3.Reflect(velocity, normal);
            velocity.y = 0f;
        }

        RingRimGlow.Pulse(arena, position, radius);
        CountBounce();
    }

    void BounceGoals(ref Vector3 position)
    {
        TryWildBox("Player Goal", ref position);
        TryWildBox("Enemy Goal", ref position);
    }

    void TryWildBox(string objectName, ref Vector3 position)
    {
        GameObject found = GameObject.Find(objectName);
        if (found != null && RingBoxHit.TryHit(found.transform, ref position, radius, ref velocity))
        {
            CountBounce();
        }
    }

    void ApplyFade(Color color)
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;
        renderer.material = material;
    }

    void CountBounce()
    {
        if (!straightBounce)
        {
            WildRedirect();
        }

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

        RingLowPoly.ApplyMesh(gameObject, RingLowPoly.Icosahedron());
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


