using UnityEngine;

/// <summary>
/// Flat-shaded low-poly meshes and solid paddle materials. Visual only.
/// </summary>
public static class RingLowPoly
{
    static Mesh icosahedron;
    static Mesh tetrahedron;
    static Mesh prism;
    static Mesh paddle;

    public static Mesh Icosahedron()
    {
        if (icosahedron != null) return icosahedron;
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        Vector3[] corners =
        {
            new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
            new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
            new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f)
        };
        int[] faces =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        icosahedron = BuildFlat("LowPoly Icosahedron", corners, faces, 0.5f);
        return icosahedron;
    }

    public static Mesh Tetrahedron()
    {
        if (tetrahedron != null) return tetrahedron;
        Vector3[] corners =
        {
            new Vector3(1f, 1f, 1f),
            new Vector3(1f, -1f, -1f),
            new Vector3(-1f, 1f, -1f),
            new Vector3(-1f, -1f, 1f)
        };
        int[] faces = { 0, 1, 2, 0, 3, 1, 0, 2, 3, 1, 3, 2 };
        tetrahedron = BuildFlat("LowPoly Tetrahedron", corners, faces, 0.5f);
        return tetrahedron;
    }

    public static Mesh Prism(int sides = 8)
    {
        if (prism != null) return prism;
        sides = Mathf.Max(5, sides);
        var corners = new Vector3[sides * 2 + 2];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float x = Mathf.Cos(a) * 0.5f;
            float z = Mathf.Sin(a) * 0.5f;
            corners[i] = new Vector3(x, 1f, z);
            corners[i + sides] = new Vector3(x, -1f, z);
        }

        corners[sides * 2] = new Vector3(0f, 1f, 0f);
        corners[sides * 2 + 1] = new Vector3(0f, -1f, 0f);
        var faces = new int[sides * 12];
        int w = 0;
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            faces[w++] = i;
            faces[w++] = next;
            faces[w++] = i + sides;
            faces[w++] = next;
            faces[w++] = next + sides;
            faces[w++] = i + sides;
            faces[w++] = sides * 2;
            faces[w++] = next;
            faces[w++] = i;
            faces[w++] = sides * 2 + 1;
            faces[w++] = i + sides;
            faces[w++] = next + sides;
        }

        prism = BuildFlat("LowPoly Prism", corners, faces, 0f);
        return prism;
    }

    public static Mesh Paddle()
    {
        if (paddle != null) return paddle;
        paddle = BuildBeveledBox("Solid Paddle", 0.5f, 0.08f);
        return paddle;
    }

    public static Material MakeSolidMaterial(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Diffuse");
        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.18f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.42f);
        ApplyGlow(material, color);
        return material;
    }

    public static void ApplyGlow(Material material, Color color)
    {
        if (material == null) return;
        material.color = color;
        if (!material.HasProperty("_EmissionColor")) return;
        Color emission = color * 1.7f;
        emission.a = 1f;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emission);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }

    public static void ApplyPaddleGlow(Renderer renderer, Color color)
    {
        if (renderer == null || renderer.material == null) return;
        ApplyGlow(renderer.material, color);
    }

    public static void MakeSolidPaddle(Renderer renderer, Color color)
    {
        if (renderer == null) return;
        ApplyMesh(renderer.gameObject, Paddle());
        renderer.sharedMaterial = MakeSolidMaterial(color);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    public static void MakeRailPaddle(Renderer renderer, Color color)
    {
        if (renderer == null) return;
        ApplyMesh(renderer.gameObject, Paddle());

        Shader shader = Shader.Find("Ring/Paddle3D");
        if (shader == null) shader = Shader.Find("Ring/Rail");
        Material material = shader != null ? new Material(shader) : MakeSolidMaterial(color);
        material.color = color;
        if (material.HasProperty("_Opacity")) material.SetFloat("_Opacity", 1f);
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    public static void ApplyMesh(GameObject target, Mesh mesh)
    {
        if (target == null || mesh == null) return;
        MeshFilter filter = target.GetComponent<MeshFilter>();
        if (filter != null) filter.sharedMesh = mesh;
    }

    static Mesh BuildBeveledBox(string name, float half, float bevel)
    {
        bevel = Mathf.Clamp(bevel, 0.01f, half * 0.45f);
        float inner = half - bevel;
        var vertices = new System.Collections.Generic.List<Vector3>(96);
        var triangles = new System.Collections.Generic.List<int>(144);

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            triangles.Add(i);
            triangles.Add(i + 2);
            triangles.Add(i + 1);
            triangles.Add(i);
            triangles.Add(i + 3);
            triangles.Add(i + 2);
        }

        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(i);
            triangles.Add(i + 2);
            triangles.Add(i + 1);
        }

        Quad(
            new Vector3(half, -inner, -inner),
            new Vector3(half, inner, -inner),
            new Vector3(half, inner, inner),
            new Vector3(half, -inner, inner));
        Quad(
            new Vector3(-half, -inner, inner),
            new Vector3(-half, inner, inner),
            new Vector3(-half, inner, -inner),
            new Vector3(-half, -inner, -inner));
        Quad(
            new Vector3(-inner, half, -inner),
            new Vector3(-inner, half, inner),
            new Vector3(inner, half, inner),
            new Vector3(inner, half, -inner));
        Quad(
            new Vector3(-inner, -half, inner),
            new Vector3(-inner, -half, -inner),
            new Vector3(inner, -half, -inner),
            new Vector3(inner, -half, inner));
        Quad(
            new Vector3(-inner, -inner, half),
            new Vector3(inner, -inner, half),
            new Vector3(inner, inner, half),
            new Vector3(-inner, inner, half));
        Quad(
            new Vector3(inner, -inner, -half),
            new Vector3(-inner, -inner, -half),
            new Vector3(-inner, inner, -half),
            new Vector3(inner, inner, -half));

        Quad(
            new Vector3(half, inner, -inner),
            new Vector3(inner, half, -inner),
            new Vector3(inner, half, inner),
            new Vector3(half, inner, inner));
        Quad(
            new Vector3(half, -inner, inner),
            new Vector3(inner, -half, inner),
            new Vector3(inner, -half, -inner),
            new Vector3(half, -inner, -inner));
        Quad(
            new Vector3(-half, inner, inner),
            new Vector3(-inner, half, inner),
            new Vector3(-inner, half, -inner),
            new Vector3(-half, inner, -inner));
        Quad(
            new Vector3(-half, -inner, -inner),
            new Vector3(-inner, -half, -inner),
            new Vector3(-inner, -half, inner),
            new Vector3(-half, -inner, inner));
        Quad(
            new Vector3(inner, half, inner),
            new Vector3(inner, inner, half),
            new Vector3(-inner, inner, half),
            new Vector3(-inner, half, inner));
        Quad(
            new Vector3(-inner, half, -inner),
            new Vector3(-inner, inner, -half),
            new Vector3(inner, inner, -half),
            new Vector3(inner, half, -inner));
        Quad(
            new Vector3(-inner, -half, inner),
            new Vector3(-inner, -inner, half),
            new Vector3(inner, -inner, half),
            new Vector3(inner, -half, inner));
        Quad(
            new Vector3(inner, -half, -inner),
            new Vector3(inner, -inner, -half),
            new Vector3(-inner, -inner, -half),
            new Vector3(-inner, -half, -inner));
        Quad(
            new Vector3(half, -inner, inner),
            new Vector3(half, inner, inner),
            new Vector3(inner, inner, half),
            new Vector3(inner, -inner, half));
        Quad(
            new Vector3(half, inner, -inner),
            new Vector3(half, -inner, -inner),
            new Vector3(inner, -inner, -half),
            new Vector3(inner, inner, -half));
        Quad(
            new Vector3(-half, inner, inner),
            new Vector3(-half, -inner, inner),
            new Vector3(-inner, -inner, half),
            new Vector3(-inner, inner, half));
        Quad(
            new Vector3(-half, -inner, -inner),
            new Vector3(-half, inner, -inner),
            new Vector3(-inner, inner, -half),
            new Vector3(-inner, -inner, -half));

        Tri(new Vector3(half, inner, inner), new Vector3(inner, half, inner), new Vector3(inner, inner, half));
        Tri(new Vector3(half, inner, -inner), new Vector3(inner, inner, -half), new Vector3(inner, half, -inner));
        Tri(new Vector3(half, -inner, inner), new Vector3(inner, -inner, half), new Vector3(inner, -half, inner));
        Tri(new Vector3(half, -inner, -inner), new Vector3(inner, -half, -inner), new Vector3(inner, -inner, -half));
        Tri(new Vector3(-half, inner, inner), new Vector3(-inner, inner, half), new Vector3(-inner, half, inner));
        Tri(new Vector3(-half, inner, -inner), new Vector3(-inner, half, -inner), new Vector3(-inner, inner, -half));
        Tri(new Vector3(-half, -inner, inner), new Vector3(-inner, -half, inner), new Vector3(-inner, -inner, half));
        Tri(new Vector3(-half, -inner, -inner), new Vector3(-inner, -inner, -half), new Vector3(-inner, -half, -inner));

        var flatVertices = new Vector3[triangles.Count];
        var flatTriangles = new int[triangles.Count];
        for (int i = 0; i < triangles.Count; i++)
        {
            flatVertices[i] = vertices[triangles[i]];
            flatTriangles[i] = i;
        }

        Mesh mesh = new Mesh { name = name };
        mesh.vertices = flatVertices;
        mesh.triangles = flatTriangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh BuildFlat(string name, Vector3[] corners, int[] faces, float radius)
    {
        var vertices = new Vector3[faces.Length];
        var normals = new Vector3[faces.Length];
        var triangles = new int[faces.Length];
        for (int i = 0; i < faces.Length; i += 3)
        {
            Vector3 a = corners[faces[i]];
            Vector3 b = corners[faces[i + 1]];
            Vector3 c = corners[faces[i + 2]];
            if (radius > 0f)
            {
                a = a.normalized * radius;
                b = b.normalized * radius;
                c = c.normalized * radius;
            }

            vertices[i] = a;
            vertices[i + 1] = b;
            vertices[i + 2] = c;
            triangles[i] = i;
            triangles[i + 1] = i + 1;
            triangles[i + 2] = i + 2;
        }

        Mesh mesh = new Mesh { name = name };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
