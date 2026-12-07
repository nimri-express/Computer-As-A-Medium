using UnityEngine;

public class HoldToQuit : MonoBehaviour
{
    public float holdDuration = 2f;
    private float holdTime = 0f;
    private bool quitting = false;

    void Update()
    {
        if (quitting) return;

        // Holding Escape starts the timer. Releasing it cancels the quit.
        if (Input.GetKey(KeyCode.Escape))
        {
            holdTime += Time.unscaledDeltaTime;

            if (holdTime >= Mathf.Max(0.1f, holdDuration))
            {
                quitting = true;
                PlayerPrefs.Save();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
        else
        {
            holdTime = 0f;
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) holdTime = 0f;
    }

    void OnGUI()
    {
        if (holdTime <= 0f) return;

        float width = Mathf.Min(360f, Screen.width * 0.85f);
        float x = (Screen.width - width) / 2f;
        float y = Mathf.Max(0f, Screen.height - 80f);
        GUI.depth = -100;
        GUI.Box(new Rect(x, y, width, 62f), "");

        GUIStyle textStyle = new GUIStyle(GUI.skin.label);
        textStyle.alignment = TextAnchor.MiddleCenter;
        textStyle.fontSize = 22;
        textStyle.fontStyle = FontStyle.Bold;
        textStyle.normal.textColor = Color.white;

        int dots = 1 + Mathf.Min(4, Mathf.FloorToInt(holdTime / Mathf.Max(0.1f, holdDuration) * 5f));
        GUI.Label(new Rect(x, y + 3f, width, 32f), "Quitting" + new string('.', dots), textStyle);

        // Fill the bar as the player continues holding Escape.
        float progress = Mathf.Clamp01(holdTime / Mathf.Max(0.1f, holdDuration));
        Color oldColor = GUI.color;
        GUI.color = Color.gray;
        GUI.DrawTexture(new Rect(x + 16f, y + 43f, width - 32f, 6f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x + 16f, y + 43f, (width - 32f) * progress, 6f), Texture2D.whiteTexture);
        GUI.color = oldColor;
    }
}
