using UnityEngine;

/// <summary>
/// Marker for cubes that set the ball to the goal-hit speed.
/// </summary>
public class RingSpeedCube : MonoBehaviour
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
        material.color = new Color(1f, 0.55f, 0.1f);
        renderer.material = material;
    }
}
