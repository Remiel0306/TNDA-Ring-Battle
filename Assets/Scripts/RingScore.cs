using UnityEngine;

[DisallowMultipleComponent]
public sealed class RingScore : MonoBehaviour
{
    public int PlayerPoints { get; private set; }
    public int EnemyPoints { get; private set; }
    public float goalTextSeconds = 1.4f;
    public float goalFadeSeconds = 0.45f;
    public bool AnnouncementFinished => !announcing;

    GUIStyle label, digits, goalLabel;
    Font goalFont;
    bool announcing;
    bool playerScored;
    float announceStart;
    static readonly Color Player = new Color(.24f, .91f, 1f);
    static readonly Color Enemy = new Color(1f, .26f, .46f);

    public void Award(bool player)
    {
        if (player) PlayerPoints++;
        else EnemyPoints++;
    }

    public void ShowGoal(bool player)
    {
        playerScored = player;
        announcing = true;
        announceStart = Time.time;
    }

    void Update()
    {
        if (!announcing)
        {
            return;
        }

        if (Time.time - announceStart >= goalTextSeconds + goalFadeSeconds)
        {
            announcing = false;
        }
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft,
                fontSize = 13, fontStyle = FontStyle.Bold, padding = new RectOffset() };
            digits = new GUIStyle(label) { alignment = TextAnchor.MiddleRight, fontSize = 24 };
        }
        Matrix4x4 previous = GUI.matrix;
        Color tint = GUI.color;
        float scale = Mathf.Clamp(Screen.height / 850f, .72f, 2f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        DrawRow(24, Player, "PLAYER", PlayerPoints);
        DrawRow(66, Enemy, "AI", EnemyPoints);
        DrawGoalBanner(scale);
        GUI.color = tint;
        GUI.matrix = previous;
    }

    void DrawGoalBanner(float scale)
    {
        if (!announcing)
        {
            return;
        }

        if (goalLabel == null)
        {
            goalFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft JhengHei", "Microsoft YaHei", "Arial" }, 64);
            goalLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 64,
                fontStyle = FontStyle.Bold,
                font = goalFont
            };
        }

        float elapsed = Time.time - announceStart;
        float fade = elapsed <= goalTextSeconds
            ? 1f
            : 1f - Mathf.Clamp01((elapsed - goalTextSeconds) / Mathf.Max(0.01f, goalFadeSeconds));
        Color color = playerScored ? Player : Enemy;
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        GUI.color = new Color(0.016f, 0.012f, 0.059f, 0.72f * fade);
        GUI.DrawTexture(new Rect(width * 0.5f - 220f, height * 0.5f - 52f, 440f, 104f), Texture2D.whiteTexture);
        goalLabel.normal.textColor = new Color(color.r, color.g, color.b, fade);
        GUI.Label(new Rect(0f, height * 0.5f - 52f, width, 104f),
            playerScored ? "藍方進球" : "紅方進球", goalLabel);
    }

    void DrawRow(float y, Color color, string team, int points)
    {
        GUI.color = new Color(.016f,.012f,.059f,.78f);
        GUI.DrawTexture(new Rect(24, y, 150, 38), Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(24, y, 3, 38), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(27, y, 38, 1), Texture2D.whiteTexture);
        GUI.color = new Color(color.r,color.g,color.b,.32f);
        GUI.DrawTexture(new Rect(65,y,109,1),Texture2D.whiteTexture);
        GUI.color = Color.white;
        label.normal.textColor = color;
        digits.normal.textColor = Color.white;
        GUI.Label(new Rect(40, y, 70, 38), team, label);
        GUI.Label(new Rect(103, y, 58, 38), points.ToString("00"), digits);
    }
}
