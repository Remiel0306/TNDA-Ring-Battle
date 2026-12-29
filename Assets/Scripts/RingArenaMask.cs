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

    RingArena arena;
    Canvas canvas;
    Image image;
    Material material;
    Sprite sprite;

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

        float radius = MaskRadius();
        Vector3 center = arena.Center;
        center.y = arena.FloorY;
        Vector3 viewportCenter = camera.WorldToViewportPoint(center);
        Vector3 viewportX = camera.WorldToViewportPoint(center + Vector3.right * radius);
        Vector3 viewportZ = camera.WorldToViewportPoint(center + Vector3.forward * radius);

        material.SetColor("_Color", new Color(0f, 0f, 0f, darkness));
        material.SetVector("_Center", viewportCenter);
        material.SetVector("_AxisX", viewportX - viewportCenter);
        material.SetVector("_AxisY", viewportZ - viewportCenter);
        material.SetFloat("_Softness", softness);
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
