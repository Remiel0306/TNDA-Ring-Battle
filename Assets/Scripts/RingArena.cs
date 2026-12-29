using UnityEngine;

/// <summary>
/// Reads the current ring arena from the Pipe wall and Cylinder floor.
/// </summary>
[ExecuteAlways]
public class RingArena : MonoBehaviour
{
    public Vector3 Center { get; private set; }
    public float InnerRadius { get; private set; }
    public float FloorY { get; private set; }

    public bool IsReady => InnerRadius > 0.1f;

    public static RingArena FindOrCreate()
    {
        RingArena existing = FindObjectOfType<RingArena>();
        if (existing != null)
        {
            existing.Rebuild();
            return existing.IsReady ? existing : null;
        }

        GameObject pipe = FindPipe();
        GameObject floor = GameObject.Find("Cylinder");
        if (pipe == null || floor == null)
        {
            Debug.LogWarning("RingArena: 找不到 Pipe 或 Cylinder，無法建立圓盤資料。");
            return null;
        }

        GameObject arenaObject = new GameObject("RingArena");
        RingArena arena = arenaObject.AddComponent<RingArena>();
        arena.Rebuild();
        return arena.IsReady ? arena : null;
    }

    void OnEnable()
    {
        if (Application.isPlaying && !GetComponent<RingScore>())
            gameObject.AddComponent<RingScore>();
        if (Application.isPlaying && !GetComponent<RingAudio>())
            gameObject.AddComponent<RingAudio>();
        if (Application.isPlaying && !GetComponent<RingArenaMask>())
            gameObject.AddComponent<RingArenaMask>();
        Rebuild();
        if (IsReady)
        {
            RingArenaRing.Ensure(this);
        }

        if (gameObject.scene.path == RingBattleBootstrap.Second)
        {
            RingStageTwo.Ensure(this);
        }
        else if (gameObject.scene.path == RingBattleBootstrap.Third)
        {
            RingStageThree.Ensure(this);
        }
    }

    public void Rebuild()
    {
        GameObject pipe = FindPipe();
        GameObject floor = GameObject.Find("Cylinder");
        if (pipe == null || floor == null)
        {
            Center = Vector3.zero;
            InnerRadius = 0f;
            FloorY = 0f;
            return;
        }

        BuildFromScene(pipe, floor);
    }

    void BuildFromScene(GameObject pipe, GameObject floor)
    {
        MeshFilter pipeFilter = pipe.GetComponent<MeshFilter>();
        Renderer floorRenderer = floor.GetComponent<Renderer>();
        Renderer pipeRenderer = pipe.GetComponent<Renderer>();
        if (pipeFilter == null || pipeFilter.sharedMesh == null || floorRenderer == null || pipeRenderer == null)
        {
            Debug.LogWarning("RingArena: Pipe 或 Cylinder 缺少 Mesh / Renderer。");
            Center = Vector3.zero;
            InnerRadius = 0f;
            FloorY = 0f;
            return;
        }

        Bounds pipeBounds = pipeRenderer.bounds;
        Center = new Vector3(pipeBounds.center.x, 0f, pipeBounds.center.z);
        InnerRadius = ComputeInnerRadius(pipeFilter, pipeBounds.center);
        FloorY = floorRenderer.bounds.max.y;
        if (IsReady)
        {
            RingArenaRing.Ensure(this);
        }
    }

    static float ComputeInnerRadius(MeshFilter pipeFilter, Vector3 boundsCenter)
    {
        Vector3[] vertices = pipeFilter.sharedMesh.vertices;
        Transform pipeTransform = pipeFilter.transform;
        float minRadius = float.MaxValue;

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 world = pipeTransform.TransformPoint(vertices[i]);
            float dx = world.x - boundsCenter.x;
            float dz = world.z - boundsCenter.z;
            float radius = Mathf.Sqrt(dx * dx + dz * dz);
            if (radius < minRadius)
            {
                minRadius = radius;
            }
        }

        return minRadius;
    }

    static GameObject FindPipe()
    {
        GameObject named = GameObject.Find("Pipe (1)");
        if (named != null)
        {
            return named;
        }

        Transform[] transforms = FindObjectsOfType<Transform>();
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name.StartsWith("Pipe"))
            {
                return transforms[i].gameObject;
            }
        }

        return null;
    }
}
