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
    public const int WinningScore = 5;
    public bool GameOver { get; private set; }
    bool DecidingGoal => PlayerPoints >= WinningScore || EnemyPoints >= WinningScore;
    public bool AnnouncementFinished => !announcing && !GameOver;
    public bool Focusing => announcing && playerScored;

    bool announcing, playerScored, skipRequested;
    float elapsed, duration, speedBefore, sizeBefore;
    Camera view;
    Vector3 home, impact;
    RingBall server;
    RingScoreView ui;
    const float ReturnTime = .42f;

    const string GuideKey = "TNDA.FirstMatch.v1";
    public bool ReadingGuide { get; private set; }

    void Start()
    {
        ui = gameObject.AddComponent<RingScoreView>();
        ui.SetScore(0, 0);
        if (PlayerPrefs.GetInt(GuideKey,0) == 0)
        {
            ReadingGuide = true;
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ui.ShowGuide();
        }
    }

    void StartMatch()
    {
        ReadingGuide = false;
        ui.HideGuide();
        Time.timeScale = 1;
        PlayerPrefs.SetInt(GuideKey,1);
        PlayerPrefs.Save();
    }

    public void ShowGoal(bool player, Vector3 hit, RingBall root)
    {
        if (!AnnouncementFinished) return;
        if (player) PlayerPoints++;
        else EnemyPoints++;
        playerScored = player;
        announcing = true;
        skipRequested = false;
        elapsed = 0;
        duration = player ? Mathf.Max(1, focusSeconds) : 1.65f;
        ui.SetScore(PlayerPoints, EnemyPoints);
        ui.Show(player, DecidingGoal);
        if (!player && !DecidingGoal) return;

        server = root;
        speedBefore = Time.timeScale;
        Time.timeScale = 0;
        if (!player) return;
        view = Camera.main;
        if (!view) return;
        if (view.TryGetComponent(out RingCameraShake shake)) shake.StopShake();
        home = view.transform.position;
        sizeBefore = view.orthographicSize;
        impact = hit;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M) && (!announcing || GameOver))
            RingMenu.ReturnToMenu();
    }

    void LateUpdate()
    {
        if (ReadingGuide)
        {
            if (ui.ConfirmGuide()) StartMatch();
            return;
        }
        if (GameOver)
        {
            if (Input.GetKeyDown(KeyCode.R)) RestartMatch();
            return;
        }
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
        announcing = false;
        if (playerScored && view)
        {
            view.transform.position = home;
            view.orthographicSize = sizeBefore;
        }
        if (DecidingGoal)
        {
            GameOver = true;
            if (playerScored && server) server.HoldForResult();
            if (ui) ui.ShowResult(playerScored);
            return;
        }
        if (ui) ui.Hide();
        if (playerScored) ResumePlay();
    }

    public void RestartMatch()
    {
        if (!GameOver) return;
        GameOver = false;
        PlayerPoints = EnemyPoints = 0;
        ui.SetScore(0, 0);
        ui.Hide();
        FindObjectOfType<RingPaddle>()?.ClearStun();
        FindObjectOfType<RingEnemyPaddle>()?.ClearStun();
        ResumePlay();
    }

    void ResumePlay()
    {
        Time.timeScale = speedBefore;
        if (server && server.isActiveAndEnabled) server.EndGoalFocus();
        server = null;
    }

    void OnDisable()
    {
        if (ReadingGuide) Time.timeScale = 1;
        if (announcing) Finish();
        if (GameOver) Time.timeScale = speedBefore;
    }

    void OnEnable()
    {
        if (GameOver) Time.timeScale = 0;
    }
}
