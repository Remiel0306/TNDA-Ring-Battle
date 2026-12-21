#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Keeps Paddle and Ball objects in the open scene Hierarchy before Play.
/// </summary>
[InitializeOnLoad]
public static class RingPaddleSceneSetup
{
    static RingPaddleSceneSetup()
    {
        EditorApplication.delayCall += EnsureSceneObjects;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.delayCall += EnsureSceneObjects;
        }
    }

    static void EnsureSceneObjects()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        GameObject pipe = GameObject.Find("Pipe (1)");
        GameObject floor = GameObject.Find("Cylinder");
        if (pipe == null || floor == null)
        {
            return;
        }

        EnsurePaddle();
        EnsureBall();
    }

    static void EnsurePaddle()
    {
        if (Object.FindObjectOfType<RingPaddle>() != null)
        {
            return;
        }

        GameObject paddleObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paddleObject.name = "Paddle";
        DestroyCollider(paddleObject);
        paddleObject.AddComponent<RingPaddle>();
        Undo.RegisterCreatedObjectUndo(paddleObject, "Create Paddle");
        EditorSceneManager.MarkSceneDirty(paddleObject.scene);
    }

    static void EnsureBall()
    {
        if (Object.FindObjectOfType<RingBall>() != null)
        {
            return;
        }

        GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballObject.name = "Ball";
        DestroyCollider(ballObject);
        ballObject.AddComponent<RingBall>();
        Undo.RegisterCreatedObjectUndo(ballObject, "Create Ball");
        EditorSceneManager.MarkSceneDirty(ballObject.scene);
    }

    static void DestroyCollider(GameObject target)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }
    }
}
#endif
