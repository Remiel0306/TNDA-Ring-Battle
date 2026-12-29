using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Binds the scene paddle and ball when Play starts.
/// </summary>
public static class RingBattleBootstrap
{
    public const string First = "Assets/Scenes/1.unity";
    public const string Second = "Assets/Scenes/2.unity";
    public const string Third = "Assets/Scenes/3.unity";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != First && scene.path != Second && scene.path != Third) return;
        RingArena arena = RingArena.FindOrCreate();
        if (arena == null || arena.InnerRadius <= 0.1f)
        {
            return;
        }

        RingPaddle paddle = Object.FindObjectOfType<RingPaddle>();
        if (paddle == null)
        {
            paddle = RingPaddle.Spawn(arena);
        }
        else
        {
            paddle.BindArena(arena);
        }

        EnsureEnemyPaddle();
        if (scene.path == Second)
        {
            RingStageTwo.Ensure(arena);
        }
        else if (scene.path == Third)
        {
            RingStageThree.Ensure(arena);
        }
        else
        {
            EnsureBlackHole();
        }
        EnsureCameraShake();

        RingBall ball = Object.FindObjectOfType<RingBall>();
        if (ball == null)
        {
            ball = RingBall.Spawn(arena);
        }
        else
        {
            ball.Bind(arena, paddle);
        }
    }

    static void EnsureCameraShake()
    {
        Camera camera = Camera.main;
        if (camera != null && camera.GetComponent<RingCameraShake>() == null)
        {
            camera.gameObject.AddComponent<RingCameraShake>();
        }
    }

    static void EnsureBlackHole()
    {
        if (Object.FindObjectOfType<RingBlackHole>() != null)
        {
            return;
        }

        GameObject hole = new GameObject("Black Hole");
        hole.AddComponent<RingBlackHole>();
    }

    static void EnsureEnemyPaddle()
    {
        GameObject enemyObject = GameObject.Find("Enemy Paddle");
        if (enemyObject == null)
        {
            enemyObject = GameObject.Find("Cube");
        }

        if (enemyObject != null && enemyObject.GetComponent<RingEnemyPaddle>() == null)
        {
            enemyObject.AddComponent<RingEnemyPaddle>();
        }
    }
}
