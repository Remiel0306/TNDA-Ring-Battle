using UnityEngine;

// Apply the focus after camera shake and before the arena mask samples the camera.
[DefaultExecutionOrder(60)]
[DisallowMultipleComponent]
public sealed class RingScore : MonoBehaviour
{
    public int PlayerPoints { get; private set; }
    public int EnemyPoints { get; private set; }
    [Min(1)] public float focusSeconds = 2.6f;
    [Range(1.2f, 3f)] public float zoom = 2.15f;
    public bool AnnouncementFinished => !announcing;
    public bool Focusing => announcing && playerScored;

    bool announcing, playerScored, skipRequested;
    float elapsed, duration, speedBefore, sizeBefore;
    Camera view;
    Vector3 home, impact;
    RingBall server;
    RingScoreView ui;
    const float ReturnTime = .42f;

    void Start()
    {
        ui = gameObject.AddComponent<RingScoreView>();
        ui.SetScore(0, 0);
    }

    public void ShowGoal(bool player, Vector3 hit, RingBall root)
    {
        if (announcing) return;
        if (player) PlayerPoints++;
        else EnemyPoints++;
        playerScored = player;
        announcing = true;
        skipRequested = false;
        elapsed = 0;
        duration = player ? Mathf.Max(1, focusSeconds) : 1.65f;
        ui.SetScore(PlayerPoints, EnemyPoints);
        ui.Show(player);
        if (!player) return;

        server = root;
        speedBefore = Time.timeScale;
        Time.timeScale = 0;
        view = Camera.main;
        if (!view) return;
        if (view.TryGetComponent(out RingCameraShake shake)) shake.StopShake();
        home = view.transform.position;
        sizeBefore = view.orthographicSize;
        impact = hit;
    }

    void LateUpdate()
    {
        if (!announcing) return;
        elapsed += Time.unscaledDeltaTime;
        if (Focusing && Input.GetKeyDown(KeyCode.Space)) Skip();
        if (skipRequested && elapsed >= .34f)
            elapsed = Mathf.Max(elapsed, duration - ReturnTime);
        if (elapsed >= duration)
        {
            Finish();
            return;
        }
        float enter = Mathf.SmoothStep(0, 1, elapsed / .34f);
        float exit = Mathf.SmoothStep(0, 1, (duration - elapsed) / ReturnTime);
        float weight = enter * exit;
        if (Focusing && view)
        {
            var tr = view.transform;
            float size = sizeBefore / zoom;
            // Place the scoring ball above the lower-third scorecard.
            Vector3 pan = Vector3.ProjectOnPlane(impact - home, tr.forward) - tr.up * (.26f * size);
            tr.position = home + pan * weight;
            view.orthographicSize = Mathf.Lerp(sizeBefore, size, weight);
        }
        ui.Animate(weight, 1f - elapsed / duration);
    }

    public void Skip()
    {
        if (Focusing) skipRequested = true;
    }

    void Finish()
    {
        if (!announcing) return;
        bool resume = Focusing;
        announcing = false;
        if (ui) ui.Hide();
        if (!resume) return;
        if (view)
        {
            view.transform.position = home;
            view.orthographicSize = sizeBefore;
        }
        Time.timeScale = speedBefore;
        if (server && server.isActiveAndEnabled) server.EndGoalFocus();
        server = null;
    }

    void OnDisable() => Finish();
}
