using UnityEngine;

/// <summary>
/// Binds the scene paddle and ball when Play starts.
/// </summary>
public static class RingBattleBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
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
