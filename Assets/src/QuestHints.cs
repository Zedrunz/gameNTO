using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class QuestHints : MonoBehaviour
{
    private const string IntroHint = "Надо собрать бумаги";
    private const string ExitHint = "Теперь на выход";
    private const string DoorMessage = "Дверь не открывается, видимо что-то с электричеством. Проверю как работает реактор, только найти бы книгу как им пользоваться";

    private static QuestHints instance;

    private Text label;
    private GameObject strip;
    private Collider doorCollider;
    private string persistentHint = IntroHint;
    private float tempTimer;
    private int collected;
    private int total;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Menu") return;
        if (FindAnyObjectByType<QuestHints>() != null) return;
        new GameObject("QuestHints").AddComponent<QuestHints>();
    }

    private void Awake()
    {
        instance = this;
        BuildUI();
        label.text = string.Empty;  // задачу показывает строка objective, дубль снизу не нужен
    }

    private void Start()
    {
        total = FindObjectsByType<InspectableVaporize>().Length;

        foreach (var t in FindObjectsByType<Transform>())
        {
            if (!string.Equals(t.name, "door", System.StringComparison.OrdinalIgnoreCase)) continue;
            doorCollider = t.GetComponent<Collider>();
            break;
        }
    }

    private void OnDisable()
    {
        // Компонент отключают из GameSession.Start: старый подсказчик уступает новой логике.
        // Раньше Update переставал тикать, а текст в центре экрана оставался навсегда —
        // именно он не пропадал при клике.
        tempTimer = 0f;
        if (label != null) label.text = string.Empty;
        if (instance == this) instance = null;
    }

    private void Update()
    {
        if (tempTimer > 0f)
        {
            tempTimer -= Time.deltaTime;
            if (tempTimer <= 0f) label.text = string.Empty;
        }

        // Любой клик убирает висящую подсказку, чтобы она не оставалась поверх игры.
        if (!string.IsNullOrEmpty(label.text) && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            label.text = string.Empty;
            tempTimer = 0f;
        }

        if (!doorCollider || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (!cam) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider == doorCollider)
            ShowTemporary(DoorMessage, 8f);
    }

    public static void DocumentCollected()
    {
        if (!instance) return;

        instance.collected++;
        if (instance.total > 0 && instance.collected >= instance.total)
        {
            instance.persistentHint = ExitHint;
            if (instance.tempTimer <= 0f) instance.ShowTemporary(ExitHint, 6f);
        }
    }

    private void ShowTemporary(string text, float seconds)
    {
        label.text = text;
        tempTimer = seconds;
    }

    private void BuildUI()
    {
        var canvasGo = new GameObject("HintsCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var textGo = new GameObject("Hint", typeof(Text));
        textGo.transform.SetParent(canvasGo.transform, false);
        label = textGo.GetComponent<Text>();
        label.font = UIFont.Default;
        label.fontSize = 26;
        label.color = new Color(0.86f, 0.88f, 0.89f);
        label.alignment = TextAnchor.LowerCenter;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;

        var shadow = textGo.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(1.5f, -2f);

        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0f);
        textRect.anchorMax = new Vector2(0.5f, 0f);
        textRect.pivot = new Vector2(0.5f, 0f);
        textRect.sizeDelta = new Vector2(1200f, 80f);
        textRect.anchoredPosition = new Vector2(0f, 56f);
    }
}
