using UnityEngine;

[DisallowMultipleComponent]
public sealed class RingScore : MonoBehaviour
{
    public int PlayerPoints { get; private set; }
    public int EnemyPoints { get; private set; }

    GUIStyle label, digits;
    static readonly Color Player = new Color(.38f, .74f, 1f);
    static readonly Color Enemy = new Color(1f, .47f, .45f);

    public void Award(bool player)
    {
        if (player) PlayerPoints++;
        else EnemyPoints++;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft,
                fontSize = 13, fontStyle = FontStyle.Bold, padding = new RectOffset() };
            digits = new GUIStyle(label) { alignment = TextAnchor.MiddleRight, fontSize = 22 };
        }
        Matrix4x4 previous = GUI.matrix;
        Color tint = GUI.color;
        float scale = Mathf.Clamp(Screen.height / 850f, .72f, 2f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        GUI.color = new Color(.035f, .05f, .08f, .91f);
        GUI.DrawTexture(new Rect(14, 14, 152, 74), Texture2D.whiteTexture);
        DrawRow(20, Player, "PLAYER", PlayerPoints);
        DrawRow(52, Enemy, "AI", EnemyPoints);
        GUI.color = tint;
        GUI.matrix = previous;
    }

    void DrawRow(float y, Color color, string team, int points)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(14, y, 4, 29), Texture2D.whiteTexture);
        GUI.color = Color.white;
        label.normal.textColor = color;
        digits.normal.textColor = Color.white;
        GUI.Label(new Rect(29, y, 65, 29), team, label);
        GUI.Label(new Rect(94, y, 58, 29), points.ToString(), digits);
    }
}
