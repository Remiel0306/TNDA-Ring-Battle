using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen UI mask that darkens everything outside the ring arena.
/// </summary>
[DefaultExecutionOrder(100)]
public class RingArenaMask : MonoBehaviour
{
    [Range(0f, 1f)] public float darkness = 0.62f;
    [Min(0.001f)] public float softness = 0.05f;
    public float extraRadius = 0.12f;
    [Range(0f, 1f)] public float aimDarkness = 0.78f;
    [Min(0.05f)] public float aimBallSpot = 0.045f;
    [Min(0.05f)] public float aimPaddleSpot = 0.09f;

    RingArena arena;
    RingPerimeter perimeter;
    RingBall ball;
    RingPaddle paddle;
    Canvas canvas;
    Image image;
    Material material;
    Sprite sprite;
    readonly Vector4[] lineSpots = new Vector4[16];

    void OnEnable()
    {
        EnsureUi();
    }

    void OnDisable()
    {
        if (canvas != null)
        {
            canvas.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
        }

        if (material != null)
        {
            Destroy(material);
        }

        if (sprite != null)
        {
            Destroy(sprite);
        }
    }

    void LateUpdate()
    {
        EnsureUi();
        UpdateMask();
    }

    void EnsureUi()
    {
        if (canvas != null)
        {
            canvas.gameObject.SetActive(true);
            return;
        }

        if (arena == null)
        {
            arena = GetComponent<RingArena>();
            perimeter = FindObjectOfType<RingPerimeter>();
        }

        Shader shader = Shader.Find("Ring/ArenaMask");
        if (shader == null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("Arena Mask");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvasObject.AddComponent<CanvasScaler>();

        GameObject imageObject = new GameObject("Mask");
        imageObject.transform.SetParent(canvasObject.transform, false);
        image = imageObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = Color.white;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Texture2D texture = Texture2D.whiteTexture;
        sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        image.sprite = sprite;

        material = new Material(shader);
        image.material = material;
    }

    void UpdateMask()
    {
        if (material == null || arena == null || !arena.IsReady)
        {
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        float radius = perimeter ? RingPerimeter.OuterRadius : MaskRadius();
        Vector3 center = perimeter ? perimeter.transform.position : arena.Center;
        float top = perimeter ? perimeter.WallTop : arena.FloorY;
        float bottom = perimeter ? perimeter.WallBottom : arena.FloorY;
        // Reconstruct camera rays in arena-relative coordinates, including during goal zoom.
        Matrix4x4 view = camera.worldToCameraMatrix *
            Matrix4x4.Translate(new Vector3(center.x, top, center.z));
        material.SetMatrix("_ClipToArena", (camera.projectionMatrix * view).inverse);
        material.SetVector("_Bounds", new Vector4(radius, bottom - top, 0, 0));
        material.SetColor("_Color", new Color(0f, 0f, 0f, darkness));
        material.SetFloat("_Softness", softness);
        UpdateAimMask(camera, radius);
    }

    void UpdateAimMask(Camera camera, float maskRadius)
    {
        if (ball == null)
        {
            ball = FindObjectOfType<RingBall>();
        }

        if (paddle == null)
        {
            paddle = FindObjectOfType<RingPaddle>();
        }

        bool aiming = ball != null && ball.IsPowerAiming;
        material.SetFloat("_Aim", aiming ? 1f : 0f);
        if (!aiming) return;
        material.SetFloat("_AimDarkness", aimDarkness);
        float inner = arena.InnerRadius / Mathf.Max(0.1f, maskRadius);
        material.SetFloat("_RingInner", Mathf.Clamp(inner, 0.5f, 0.98f));
        material.SetVector("_Ball", Spot(camera, ball != null ? ball.transform.position : Vector3.zero, aiming ? aimBallSpot : 0f));
        material.SetVector("_Paddle", Spot(camera, paddle != null ? paddle.transform.position : Vector3.zero, aiming ? aimPaddleSpot : 0f));

        Transform ghost = GameObject.Find("Paddle Target")?.transform;
        bool ghostVisible = aiming && ghost != null && ghost.gameObject.activeInHierarchy;
        material.SetVector("_Ghost", Spot(camera, ghostVisible ? ghost.position : Vector3.zero, ghostVisible ? aimPaddleSpot : 0f));
        SetLineSpots(camera, aiming ? ball.AimLine : null);
    }

    void SetLineSpots(Camera camera, LineRenderer line)
    {
        int samples = lineSpots.Length;
        int count = line != null && line.enabled ? line.positionCount : 0;
        for (int i = 0; i < samples; i++)
        {
            Vector4 spot = Vector4.zero;
            if (count > 1)
            {
                float t = i / (float)(samples - 1);
                int index = Mathf.Min(count - 2, Mathf.FloorToInt(t * (count - 1)));
                float local = t * (count - 1) - index;
                Vector3 point = Vector3.Lerp(line.GetPosition(index), line.GetPosition(index + 1), local);
                spot = Spot(camera, point, 0.028f);
            }

            lineSpots[i] = spot;
        }

        material.SetVector("_Line0", lineSpots[0]);
        material.SetVector("_Line1", lineSpots[1]);
        material.SetVector("_Line2", lineSpots[2]);
        material.SetVector("_Line3", lineSpots[3]);
        material.SetVector("_Line4", lineSpots[4]);
        material.SetVector("_Line5", lineSpots[5]);
        material.SetVector("_Line6", lineSpots[6]);
        material.SetVector("_Line7", lineSpots[7]);
        material.SetVector("_Line8", lineSpots[8]);
        material.SetVector("_Line9", lineSpots[9]);
        material.SetVector("_Line10", lineSpots[10]);
        material.SetVector("_Line11", lineSpots[11]);
        material.SetVector("_Line12", lineSpots[12]);
        material.SetVector("_Line13", lineSpots[13]);
        material.SetVector("_Line14", lineSpots[14]);
        material.SetVector("_Line15", lineSpots[15]);
    }

    static Vector4 Spot(Camera camera, Vector3 world, float radius)
    {
        if (radius <= 0f)
        {
            return Vector4.zero;
        }

        Vector3 viewport = camera.WorldToViewportPoint(world);
        return new Vector4(viewport.x, viewport.y, radius, 0.05f);
    }

    float MaskRadius()
    {
        float outer = arena.InnerRadius;
        GameObject pipe = GameObject.Find("Pipe (1)");
        MeshFilter filter = pipe != null ? pipe.GetComponent<MeshFilter>() : null;
        if (filter != null && filter.sharedMesh != null)
        {
            Vector3[] vertices = filter.sharedMesh.vertices;
            Transform pipeTransform = filter.transform;
            float maxRadius = 0f;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 world = pipeTransform.TransformPoint(vertices[i]);
                float dx = world.x - arena.Center.x;
                float dz = world.z - arena.Center.z;
                float radius = Mathf.Sqrt(dx * dx + dz * dz);
                if (radius > maxRadius)
                {
                    maxRadius = radius;
                }
            }

            if (maxRadius > outer)
            {
                outer = maxRadius;
            }
        }

        return outer + extraRadius;
    }
}
