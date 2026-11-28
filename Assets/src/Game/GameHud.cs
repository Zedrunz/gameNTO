using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Glubina
{
    /// <summary>
    /// HUD и маршрутизация мыши. Строится в рантайме, ссылок из сцены не требует.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        private GameSession session;
        private Font font;

        private Text objectiveLabel, assistantLabel, hoverLabel;
        private CanvasGroup objectiveGroup;
        private Coroutine objectiveFade;
        private string shownObjective;
        private PhysicalIndicators indicators;
        private RectTransform logRoot;
        private readonly List<Text> logLines = new List<Text>();
        private Canvas canvas;
        private GameObject tutorialPanel;
        private GameObject keypadPanel;
        private Text keypadDisplay;
        private string keypadBuffer = "";
        private float shakeTimer;
        private RectTransform keypadRect;
        private GameObject endingPanel;
        private float clickCooldown;

        private static readonly Color Panel = new Color(0.05f, 0.06f, 0.07f, 0.82f);
        private static readonly Color Accent = new Color(0.66f, 0.85f, 0.45f);
        private static readonly Color Warn = new Color(0.95f, 0.72f, 0.25f);
        private static readonly Color Bad = new Color(0.9f, 0.3f, 0.28f);
        private static readonly Color Dim = new Color(0.78f, 0.81f, 0.83f);

        public void Build(GameSession s)
        {
            session = s;
            font = UIFont.Default;

            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            EnsureEventSystem();
            BuildObjective();
            BuildHoverLabel();
            BuildLog();
            BuildAssistant();
            indicators = gameObject.AddComponent<PhysicalIndicators>();
            indicators.Setup(s);
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            go.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        }

        private void BuildObjective()
        {
            var root = new GameObject("Objective", typeof(RectTransform), typeof(CanvasGroup));
            var rt = root.GetComponent<RectTransform>();
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(520f, 64f);
            objectiveGroup = root.GetComponent<CanvasGroup>();
            objectiveGroup.blocksRaycasts = false;

            var divider = new GameObject("Divider", typeof(Image));
            var line = divider.GetComponent<RectTransform>();
            line.SetParent(rt, false);
            line.anchorMin = line.anchorMax = new Vector2(0f, 1f);
            line.pivot = new Vector2(0f, 1f);
            line.anchoredPosition = new Vector2(0f, -1f);
            line.sizeDelta = new Vector2(520f, 1f);
            var lineColor = Accent;
            lineColor.a = 0.55f;
            divider.GetComponent<Image>().color = lineColor;
            divider.GetComponent<Image>().raycastTarget = false;

            objectiveLabel = MakeText(rt, "", 20, TextAnchor.UpperLeft,
                new Vector2(0f, -14f), new Vector2(520f, 48f), Dim);
        }

        private void BuildHoverLabel()
        {
            hoverLabel = MakeText(canvas.transform, "", 18, TextAnchor.MiddleCenter,
                new Vector2(0f, 24f), new Vector2(600f, 28f), Dim);
            hoverLabel.rectTransform.anchorMin = hoverLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hoverLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
            hoverLabel.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            hoverLabel.gameObject.SetActive(false);
        }

        private void BuildLog()
        {
            var panel = MakePanel(canvas.transform, "Log", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 24f), new Vector2(740f, 220f), new Vector2(0f, 0f));
            logRoot = panel;
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
        }

        private void BuildAssistant()
        {
            var panel = MakePanel(canvas.transform, "LoopAssistant", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 24f), new Vector2(430f, 142f), new Vector2(1f, 0f));
            MakeText(panel, "БОРТ-БОТ · КОНТРОЛЬ ЦИКЛА", 15, TextAnchor.UpperLeft,
                new Vector2(14f, -10f), new Vector2(402f, 22f), Accent);
            assistantLabel = MakeText(panel, "Проверяю системы отсека...", 18, TextAnchor.UpperLeft,
                new Vector2(14f, -34f), new Vector2(402f, 58f), Dim);

            var hint = MakeKeyButton(panel, "Подсказать", new Vector2(-112f, -102f), new Vector2(150f, 32f));
            var hintText = hint.GetComponentInChildren<Text>();
            if (hintText != null) hintText.fontSize = 16;
            hint.onClick.AddListener(() =>
            {
                if (LoopAssistant.Instance != null) LoopAssistant.Instance.RequestHint();
            });
            MakeText(panel, "или кликните по дрону", 13, TextAnchor.UpperLeft,
                new Vector2(20f, -108f), new Vector2(250f, 22f), new Color(0.6f, 0.63f, 0.66f));
        }

        public void SetAssistantText(string text)
        {
            if (assistantLabel != null) assistantLabel.text = text;
        }

        private RectTransform MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = Panel;
            img.raycastTarget = false;
            return rt;
        }

        private Text MakeText(Transform parent, string text, int size, TextAnchor anchor, Vector2 pos, Vector2 size2, Color color)
        {
            var go = new GameObject("T_" + text, typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size2;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public void Tick(ShipState s, GameSession sess)
        {
            UpdateObjective(sess, s);
            UpdateHover();
            if (indicators != null) indicators.Tick(sess, s);

            if (tutorialPanel != null && (s.elapsed > 24f || sess.DigitsCollected > 0))
                HideTutorial();

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                if (keypadRect != null)
                    keypadRect.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 70f) * 9f, keypadRect.anchoredPosition.y);
                if (shakeTimer <= 0f && keypadRect != null) keypadRect.anchoredPosition = Vector2.zero;
            }
            if (clickCooldown > 0f) clickCooldown -= Time.deltaTime;

            HandleClicks();
        }

        private string CurrentObjective(GameSession sess, ShipState s)
        {
            if (s.breachOpen) return "Закрыть пробоину.";
            if (sess.ExitOpened) return "Вы выбрались.";
            if (sess.SafeOpened) return s.reactorOn ? "Открыть шлюз." : "Запустить реактор.";
            if (sess.DigitsCollected < sess.DocumentsTotal)
                return "Найти документы: " + sess.DigitsCollected + " из " + sess.DocumentsTotal + ".";
            return "Ввести код в сейф.";
        }

        private void UpdateObjective(GameSession sess, ShipState s)
        {
            string next = CurrentObjective(sess, s);
            if (next == shownObjective) return;
            shownObjective = next;
            if (objectiveFade != null) StopCoroutine(objectiveFade);
            objectiveFade = StartCoroutine(FadeObjective(next));
        }

        private IEnumerator FadeObjective(string text)
        {
            objectiveGroup.alpha = 0f;
            objectiveLabel.text = text;
            float elapsed = 0f;
            while (elapsed < 0.22f)
            {
                elapsed += Time.unscaledDeltaTime;
                objectiveGroup.alpha = Mathf.SmoothStep(0f, 1f, elapsed / 0.22f);
                yield return null;
            }
            objectiveGroup.alpha = 1f;
            objectiveFade = null;
        }

        private void UpdateHover()
        {
            if (hoverLabel == null || keypadPanel != null || endingPanel != null || tutorialPanel != null ||
                (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                if (hoverLabel != null) hoverLabel.gameObject.SetActive(false);
                return;
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            Camera cam = Camera.main;
            if (mouse == null || cam == null)
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }

            var dev = hit.collider.GetComponentInParent<Device>();
            if (dev == null || dev.Config == null || string.IsNullOrEmpty(dev.Config.title))
            {
                hoverLabel.gameObject.SetActive(false);
                return;
            }

            hoverLabel.text = dev.Config.title;
            hoverLabel.gameObject.SetActive(true);
        }

        private void HandleClicks()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (keypadPanel != null || endingPanel != null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (clickCooldown > 0f) return;
            clickCooldown = 0.05f;

            if (tutorialPanel != null)
            {
                HideTutorial();
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 200f)) return;

            var assistant = hit.collider.GetComponentInParent<LoopAssistant>();
            if (assistant != null)
            {
                assistant.RequestHint();
                return;
            }

            var dev = hit.collider.GetComponentInParent<Device>();
            if (dev == null || dev.Config == null) return;
            session.Interact(dev.Config.id);
        }

        public void ShowTutorial()
        {
            if (tutorialPanel != null) return;
            var panel = MakePanel(canvas.transform, "Tutorial", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 320f), new Vector2(0.5f, 0.5f));
            panel.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.06f, 0.95f);
            MakeText(panel, "КАК ИГРАТЬ", 26, TextAnchor.UpperLeft, new Vector2(28f, -20f), new Vector2(500f, 32f), Accent);
            var body = MakeText(panel,
                "Мышь — единственный инструмент.\n\n" +
                "· Ведите курсор к краю экрана, чтобы осмотреться.\n" +
                "· Кликайте по предметам: вентиль, кнопки, сейф, ящик.\n" +
                "· Кислород падает всегда. Вентиль даёт воздух, но снижает давление.\n" +
                "· Реактор включается только при достаточном давлении.\n" +
                "· Документы содержат цифры кода от сейфа.\n\n" +
                "Соберите документы, откройте сейф и уйдите через шлюз.",
                20, TextAnchor.UpperLeft, new Vector2(28f, -58f), new Vector2(804f, 210f), Dim);
            body.lineSpacing = 1.12f;
            MakeText(panel, "щелчок в любом месте — начать", 17, TextAnchor.LowerCenter,
                new Vector2(28f, 14f), new Vector2(804f, 24f), new Color(0.6f, 0.63f, 0.66f));
            tutorialPanel = panel.gameObject;
            panel.SetAsLastSibling();
        }

        private void HideTutorial()
        {
            if (tutorialPanel == null) return;
            Destroy(tutorialPanel);
            tutorialPanel = null;
        }

        public void DismissTutorial() => HideTutorial();
        public bool TutorialVisible => tutorialPanel != null;
        public Canvas Canvas => canvas;

        public void Log(string text) => AddLine(text, Dim);
        public void LogWarning(string text) => AddLine("!  " + text, Warn);
        public void LogError(string text) => AddLine("!!  " + text, Bad);

        private void AddLine(string text, Color color)
        {
            if (logRoot == null) return;
            var t = MakeText(logRoot, text, 19, TextAnchor.UpperLeft, new Vector2(14f, -10f), new Vector2(712f, 24f), color);
            logLines.Add(t);

            float y = -10f;
            for (int i = logLines.Count - 1; i >= 0; i--)
            {
                var l = logLines[i];
                float h = Mathf.Max(22f, l.preferredHeight + 2f);
                l.rectTransform.anchoredPosition = new Vector2(14f, y);
                int age = logLines.Count - 1 - i;
                var c = l.color;
                c.a = Mathf.Clamp01(1f - age * 0.13f);
                l.color = c;
                y -= h;
            }
            while (logLines.Count > 7)
            {
                Destroy(logLines[0].gameObject);
                logLines.RemoveAt(0);
            }
        }

        public void Pulse(Device d)
        {
            if (d != null) StartCoroutine(Blink(d));
        }

        private IEnumerator Blink(Device d)
        {
            d.SetHighlight(true);
            yield return new WaitForSeconds(0.3f);
            if (d != null) d.SetHighlight(false);
        }

        public void FlashScreen(Color color, float seconds)
        {
            var go = new GameObject("Flash", typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Destroy(go, seconds);
        }

        // ---------- Кодовый замок ----------
        public void OpenKeypad(GameSession sess, Device safe)
        {
            if (keypadPanel != null) return;
            HiddenUi.SetCursor(true);
            keypadBuffer = "";

            var panel = MakePanel(canvas.transform, "Keypad", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 540f), new Vector2(0.5f, 0.5f));
            panel.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.06f, 0.97f);
            panel.GetComponent<Image>().raycastTarget = true;
            keypadRect = panel;

            MakeText(panel, "КОДОВЫЙ ЗАМОК", 21, TextAnchor.UpperCenter, new Vector2(0f, -16f), new Vector2(390f, 28f), Dim);
            keypadDisplay = MakeText(panel, "_ _ _", 52, TextAnchor.UpperCenter, new Vector2(0f, -56f), new Vector2(390f, 64f), Accent);
            MakeText(panel, "Цифры кода — в найденных документах", 16, TextAnchor.UpperCenter,
                new Vector2(0f, -126f), new Vector2(390f, 22f), new Color(0.6f, 0.63f, 0.66f));

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            for (int i = 0; i < keys.Length; i++)
            {
                int col = i % 3, row = i / 3;
                string k = keys[i];
                var btn = MakeKeyButton(panel, k, new Vector2(-130f + col * 130f, -170f - row * 80f));
                btn.onClick.AddListener(() => OnKey(k));
            }

            var close = MakeKeyButton(panel, "Закрыть", new Vector2(0f, -170f - 4 * 80f), new Vector2(300f, 58f));
            close.onClick.AddListener(CloseKeypad);

            keypadPanel = panel.gameObject;
            panel.SetAsLastSibling();
        }

        private Button MakeKeyButton(Transform parent, string label, Vector2 pos, Vector2? size = null)
        {
            var go = new GameObject("Key_" + label, typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size ?? new Vector2(112f, 66f);

            var img = go.GetComponent<Image>();
            img.color = new Color(0.16f, 0.18f, 0.2f, 1f);

            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(0.55f, 0.7f, 0.5f);
            colors.pressedColor = new Color(0.35f, 0.5f, 0.3f);
            b.colors = colors;

            var t = MakeText(go.transform, label, 28, TextAnchor.MiddleCenter, Vector2.zero, rt.sizeDelta, Color.white);
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = Vector2.zero;
            return b;
        }

        private void OnKey(string k)
        {
            if (k == "C") keypadBuffer = "";
            else if (k == "OK")
            {
                if (session != null) session.SubmitCode(keypadBuffer, session.GetDevice("documentSafe"));
                return;
            }
            else if (keypadBuffer.Length < 6) keypadBuffer += k;

            if (keypadDisplay != null)
                keypadDisplay.text = keypadBuffer.Length == 0
                    ? "_ _ _"
                    : string.Join(" ", keypadBuffer.ToCharArray());
        }

        public void ShakeKeypad() => shakeTimer = 0.36f;

        private Text demoCaption;
        public void SetDemoCaption(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                if (demoCaption != null) { Destroy(demoCaption.gameObject); demoCaption = null; }
                return;
            }
            if (demoCaption == null)
            {
                demoCaption = MakeText(canvas.transform, text, 26, TextAnchor.LowerCenter,
                    new Vector2(0f, 96f), new Vector2(1200f, 40f), new Color(1f, 0.94f, 0.7f));
                demoCaption.rectTransform.anchorMin = new Vector2(0f, 0f);
                demoCaption.rectTransform.anchorMax = new Vector2(1f, 0f);
                demoCaption.rectTransform.pivot = new Vector2(0.5f, 0f);
                demoCaption.rectTransform.anchoredPosition = new Vector2(0f, 96f);
                demoCaption.alignment = TextAnchor.LowerCenter;
            }
            demoCaption.text = text;
        }

        public void CloseKeypad()
        {
            if (keypadPanel == null) return;
            Destroy(keypadPanel);
            keypadPanel = null;
            keypadRect = null;
            HiddenUi.SetCursor(false);
        }

        // ---------- Финал ----------
        public void ShowEnding(string title, string text, GameSession sess)
        {
            HiddenUi.SetCursor(true);
            var panel = MakePanel(canvas.transform, "Ending", new Vector2(0f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.04f, 0.92f);

            var box = MakePanel(panel, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(780f, 380f), new Vector2(0.5f, 0.5f));
            box.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.08f, 1f);

            var t1 = MakeText(box, title, 42, TextAnchor.UpperCenter, new Vector2(0f, -32f), new Vector2(720f, 54f), Accent);
            t1.rectTransform.anchorMin = new Vector2(0f, 1f);
            t1.rectTransform.anchorMax = new Vector2(1f, 1f);
            t1.rectTransform.pivot = new Vector2(0.5f, 1f);
            t1.rectTransform.anchoredPosition = new Vector2(0f, -32f);

            var t2 = MakeText(box, text, 21, TextAnchor.UpperCenter, new Vector2(0f, -100f), new Vector2(700f, 130f), Dim);
            t2.rectTransform.anchorMin = new Vector2(0f, 1f);
            t2.rectTransform.anchorMax = new Vector2(1f, 1f);
            t2.rectTransform.pivot = new Vector2(0.5f, 1f);
            t2.rectTransform.anchoredPosition = new Vector2(0f, -100f);

            var again = MakeKeyButton(box, "Начать заново", new Vector2(0f, -270f), new Vector2(320f, 62f));
            again.onClick.AddListener(() => sess.Restart());

            endingPanel = panel.gameObject;
            panel.SetAsLastSibling();
        }
    }

    /// <summary>Курсор для оверлейного интерфейса.</summary>
    public static class HiddenUi
    {
        public static void SetCursor(bool free)
        {
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Confined;
            Cursor.visible = free;
        }
    }
}
