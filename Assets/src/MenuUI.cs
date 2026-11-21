using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuUI : MonoBehaviour
{
    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BuildEventSystem();
        BuildUI();
    }

    private void BuildEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void BuildUI()
    {
        var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CreateLabel(canvas.transform, "gameNTO", 110, new Vector2(0f, 210f), new Color(0.92f, 0.95f, 1f), FontStyle.Bold);
        CreateLabel(canvas.transform, "Кислород не бесконечен", 36, new Vector2(0f, 110f), new Color(0.65f, 0.7f, 0.75f), FontStyle.Normal);

        CreateButton(canvas.transform, "Играть", new Vector2(0f, -10f), () => SceneManager.LoadScene("asd"));
        CreateButton(canvas.transform, "Выйти", new Vector2(0f, -120f), Quit);
    }

    private static void CreateLabel(Transform parent, string text, int size, Vector2 position, Color color, FontStyle style)
    {
        var go = new GameObject("Label " + text, typeof(Text));
        go.transform.SetParent(parent, false);

        var label = go.GetComponent<Text>();
        label.text = text;
        label.font = UIFont.Default;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;

        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
        shadow.effectDistance = new Vector2(2f, -2f);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1200f, size * 2f);
        rect.anchoredPosition = position;
    }

    private static void CreateButton(Transform parent, string text, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject("Button " + text, typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(460f, 88f);
        rect.anchoredPosition = position;

        var image = go.GetComponent<Image>();
        image.color = new Color(0.13f, 0.15f, 0.18f, 0.95f);

        var button = go.GetComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.72f, 0.78f, 0.85f);
        colors.pressedColor = new Color(0.5f, 0.56f, 0.62f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(action);

        var labelGo = new GameObject("Text", typeof(Text));
        labelGo.transform.SetParent(go.transform, false);
        var label = labelGo.GetComponent<Text>();
        label.text = text;
        label.font = UIFont.Default;
        label.fontSize = 38;
        label.color = new Color(0.92f, 0.95f, 1f);
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.raycastTarget = false;

        var labelRect = labelGo.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
