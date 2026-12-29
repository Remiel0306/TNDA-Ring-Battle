using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Solid 3D arena ring aligned to the collision radius. Visual only.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(-3)]
public sealed class RingArenaRing : MonoBehaviour
{
    public const string ObjectName = "Arena Ring";
    const float WallThickness = 0.22f;
    const float WallHeight = 0.34f;
    const int Sides = 72;

    static readonly Color IdleColor = new Color(0.12f, 0.83f, 1f, 1f);

    RingArena arena;
    MeshFilter filter;
    MeshRenderer meshRenderer;
    Mesh mesh;
    Material material;
    float builtInner;
    float builtFloor;
    Vector3 builtCenter;

    public Renderer RingRenderer => meshRenderer;

    public static RingArenaRing Ensure(RingArena ringArena)
    {
        if (ringArena == null || !ringArena.IsReady) return null;

        RingArenaRing existing = FindObjectOfType<RingArenaRing>();
        if (existing == null)
        {
            GameObject host = GameObject.Find(ObjectName);
            if (host == null) host = new GameObject(ObjectName);
            existing = host.GetComponent<RingArenaRing>();
            if (existing == null) existing = host.AddComponent<RingArenaRing>();
        }

        existing.Bind(ringArena);
        return existing;
    }

    void OnEnable()
    {
        if (arena == null) arena = FindObjectOfType<RingArena>();
        if (arena != null && arena.IsReady) Bind(arena);
    }

    void LateUpdate()
    {
        if (arena == null || !arena.IsReady) return;
        if (!Mathf.Approximately(builtInner, arena.InnerRadius)
            || !Mathf.Approximately(builtFloor, arena.FloorY)
            || (builtCenter - arena.Center).sqrMagnitude > 0.0001f)
        {
            Bind(arena);
        }
    }

    public void Bind(RingArena ringArena)
    {
        arena = ringArena;
        if (arena == null || !arena.IsReady) return;

        EnsureComponents();
        transform.SetPositionAndRotation(
            new Vector3(arena.Center.x, arena.FloorY, arena.Center.z),
            Quaternion.identity);
        transform.localScale = Vector3.one;

        if (mesh == null
            || !Mathf.Approximately(builtInner, arena.InnerRadius)
            || filter.sharedMesh != mesh)
        {
            RebuildMesh(arena.InnerRadius);
        }

        builtInner = arena.InnerRadius;
        builtFloor = arena.FloorY;
        builtCenter = arena.Center;
        meshRenderer.enabled = true;
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    void EnsureComponents()
    {
        filter = GetComponent<MeshFilter>();
        if (filter == null) filter = gameObject.AddComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null) meshRenderer = gameObject.AddComponent<MeshRenderer>();

        if (material == null)
        {
            Shader shader = Shader.Find("Ring/ArenaRing");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            material.color = IdleColor;
            if (material.HasProperty("_Color")) material.SetColor("_Color", IdleColor);
            if (material.HasProperty("_Opacity")) material.SetFloat("_Opacity", 0.58f);
            material.renderQueue = 3000;
        }
    }

    void RebuildMesh(float innerRadius)
    {
        if (mesh != null)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        mesh = BuildWall(innerRadius, innerRadius + WallThickness, WallHeight, Sides);
        filter.sharedMesh = mesh;
    }

    static Mesh BuildWall(float inner, float outer, float height, int sides)
    {
        var vertices = new List<Vector3>(sides * 24);
        var normals = new List<Vector3>(sides * 24);
        var triangles = new List<int>(sides * 24);

        void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 ccw = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(ccw, outward) > 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
            }

            Vector3 n = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.up;
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            normals.Add(n);
            normals.Add(n);
            normals.Add(n);
            triangles.Add(i);
            triangles.Add(i + 1);
            triangles.Add(i + 2);
        }

        void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            AddTri(a, b, c, outward);
            AddTri(a, c, d, outward);
        }

        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides;
            float a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 r0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 r1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Vector3 inward = -(r0 + r1).normalized;
            Vector3 outward = -inward;

            Vector3 i0b = r0 * inner;
            Vector3 i1b = r1 * inner;
            Vector3 i0t = i0b + Vector3.up * height;
            Vector3 i1t = i1b + Vector3.up * height;
            Vector3 o0b = r0 * outer;
            Vector3 o1b = r1 * outer;
            Vector3 o0t = o0b + Vector3.up * height;
            Vector3 o1t = o1b + Vector3.up * height;

            AddQuad(i0b, i1b, i1t, i0t, inward);
            AddQuad(o0b, o0t, o1t, o1b, outward);
            AddQuad(i0t, i1t, o1t, o0t, Vector3.up);
            AddQuad(i0b, o0b, o1b, i1b, Vector3.down);
        }

        Mesh built = new Mesh { name = "Arena Ring" };
        built.SetVertices(vertices);
        built.SetNormals(normals);
        built.SetTriangles(triangles, 0);
        built.RecalculateBounds();
        return built;
    }

    void OnDestroy()
    {
        if (mesh != null)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        if (material != null)
        {
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
    }
}
