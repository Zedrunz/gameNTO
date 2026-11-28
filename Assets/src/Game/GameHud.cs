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
        private GameObject keypadShade;
        private Text keypadDisplay;
        private int codeLength = 3;
        private string keypadBuffer = "";
        private float shakeTimer;
        private RectTransform keypadRect;
        private RectTransform assistantRoot;

        private GameObject endingPanel;
        private float clickCooldown;
        private bool hoverHiddenByClick;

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
            // Ширина и перенос: длинные подсказки приборов раньше обрезались на 600 px.
            hoverLabel = MakeText(canvas.transform, "", 18, TextAnchor.LowerCenter,
                new Vector2(0f, 26f), new Vector2(980f, 54f), Dim);
            hoverLabel.rectTransform.anchorMin = hoverLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hoverLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
            hoverLabel.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            hoverLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            hoverLabel.verticalOverflow = VerticalWrapMode.Overflow;
            hoverLabel.gameObject.SetActive(false);
        }

        private void BuildLog()
        {
            var panel = MakePanel(canvas.transform, "Log", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 24f), new Vector2(520f, 220f), new Vector2(0f, 0f));
            logRoot = panel;
            // Фон лога убираем: строки должны читаться на сцене, без чёрной плашки в углу.
            var bg = panel.GetComponent<Image>();
            if (bg != null) bg.enabled = false;
        }

        private void BuildAssistant()
        {
            // Та же графика, что у строки задачи: без чёрной карточки, только тонкая линия сверху.
            var root = new GameObject("LoopAssistant", typeof(RectTransform));
            var rt = root.GetComponent<RectTransform>();
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-24f, 26f);
            rt.sizeDelta = new Vector2(520f, 132f);

            var divider = new GameObject("Divider", typeof(Image));
            var line = divider.GetComponent<RectTransform>();
            line.SetParent(rt, false);
            line.anchorMin = line.anchorMax = new Vector2(0f, 1f);
            line.pivot = new Vector2(0f, 1f);
            line.anchoredPosition = new Vector2(0f, 0f);
            line.sizeDelta = new Vector2(520f, 1f);
            var lineColor = Accent;
            lineColor.a = 0.55f;
            var dividerImage = divider.GetComponent<Image>();
            dividerImage.color = lineColor;
            dividerImage.raycastTarget = false;

            MakeText(rt, "БОРТ-БОТ · КОНТРОЛЬ ЦИКЛА", 15, TextAnchor.UpperLeft,
                new Vector2(0f, -12f), new Vector2(520f, 20f), Accent);
            assistantLabel = MakeText(rt, "Проверяю системы отсека...", 18, TextAnchor.UpperLeft,
                new Vector2(0f, -38f), new Vector2(520f, 58f), Dim);

            var hint = MakeFlatButton(rt, "Подсказать", new Vector2(0f, -104f), new Vector2(150f, 24f));
            hint.onClick.AddListener(() =>
            {
                if (LoopAssistant.Instance != null) LoopAssistant.Instance.RequestHint();
            });

            assistantRoot = rt;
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
            // Клики первыми: закрытие подсказок не должно зависеть от обновления приборов и наведения.
            HandleClicks(sess);

            UpdateObjective(sess, s);
            UpdateHover();
            if (indicators != null) indicators.Tick(sess, s);

            if (tutorialPanel != null && sess.DigitsCollected > 0)
                HideTutorial();

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                if (keypadRect != null)
                    keypadRect.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 70f) * 9f, keypadRect.anchoredPosition.y);
                if (shakeTimer <= 0f && keypadRect != null) keypadRect.anchoredPosition = Vector2.zero;
            }
            if (clickCooldown > 0f) clickCooldown -= Time.deltaTime;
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
            var pointer = UnityEngine.InputSystem.Mouse.current;
            // После клика подсказка не должна висеть на приборе: она вернётся, только когда мышь сдвинут.
            if (hoverHiddenByClick)
            {
                if (pointer != null && pointer.delta.ReadValue().sqrMagnitude > 4f) hoverHiddenByClick = false;
                else
                {
                    if (hoverLabel != null) hoverLabel.gameObject.SetActive(false);
                    return;
                }
            }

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

            hoverLabel.text = dev.Config.title + "  ·  " + HintFor(dev.Config.id);
            hoverLabel.gameObject.SetActive(true);
        }

        /// <summary>
        /// Что прибор делает и к чему приведёт. Требование задания: объяснять цель,
        /// состояние системы и последствия через интерфейс и объекты, а не только окном на старте.
        /// </summary>
        private static string HintFor(string id)
        {
            switch (id)
            {
                case "airValve": return "даёт кислород, сажает давление";
                case "compressor": return "поднимает давление, тратит кислород";
                case "reactorSwitch": return "включается при достаточном давлении";
                case "documentSafe": return "нужен код из документов";
                case "exitDoor": return "выход, когда всё собрано";
                case "supplyCrate": return "запас для отсека";
                case "breachPatch": return "закрывает пробоину, держит давление";
                default: return "";
            }
        }

        private Button MakeFlatButton(Transform parent, string label, Vector2 pos, Vector2 size2)
        {
            // Кнопка-текст: без плашки, только подчёркивание тонкой линией.
            var go = new GameObject("Flat_" + label, typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size2;

            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;

            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.06f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.12f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0f);
            colors.fadeDuration = 0.08f;
            b.colors = colors;

            var underline = new GameObject("Underline", typeof(Image));
            var urt = underline.GetComponent<RectTransform>();
            urt.SetParent(rt, false);
            urt.anchorMin = new Vector2(0f, 0f);
            urt.anchorMax = new Vector2(1f, 0f);
            urt.pivot = new Vector2(0.5f, 0f);
            urt.offsetMin = new Vector2(0f, 0f);
            urt.offsetMax = new Vector2(0f, 1f);
            var uimg = underline.GetComponent<Image>();
            uimg.color = new Color(Accent.r, Accent.g, Accent.b, 0.5f);
            uimg.raycastTarget = false;

            var t = MakeText(rt, label, 16, TextAnchor.MiddleLeft, Vector2.zero, size2, Accent);
            var trt = t.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.offsetMin = new Vector2(0f, 2f);
            trt.offsetMax = Vector2.zero;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return b;
        }

        private void HandleClicks(GameSession sess)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            // Модальные экраны сами обрабатывают мышь через кнопки.
            if (keypadPanel != null || endingPanel != null) return;

            // Обучение закрывается ЛЮБЫМ кликом — в том числе по самой панели.
            // Раньше здесь стояла проверка IsPointerOverGameObject, и панель съедала клик:
            // игрок щёлкал по тексту, курсор считался «над UI», обработчик выходил, обучение висело.
            if (tutorialPanel != null)
            {
                HideTutorial();
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (clickCooldown > 0f) return;
            clickCooldown = 0.05f;
            hoverHiddenByClick = true;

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
            var panelBg = panel.GetComponent<Image>();
            panelBg.color = new Color(0.04f, 0.05f, 0.06f, 0.95f);
            // Панель ловит клик сама: иначе щелчок по тексту уходил в мир под ней.
            panelBg.raycastTarget = true;

            var title = MakeText(panel, "КАК ИГРАТЬ", 26, TextAnchor.UpperLeft, new Vector2(28f, -20f), new Vector2(500f, 32f), Accent);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0f, 1f);

            var body = MakeText(panel,
                "Мышь. Край экрана — осмотреться, клик по предмету — действие.\n\n" +
                "Кислород уходит всегда. Вентиль даёт воздух, но сажает давление.\n" +
                "Реактор не запустится, пока давление мало.\n" +
                "Документы — цифры кода. Сейф, шлюз, выход.\n" +
                "На щитке лампы: горят все — запас полный, гаснут по одной — кончается.",
                20, TextAnchor.UpperLeft, new Vector2(28f, -58f), new Vector2(804f, 210f), Dim);
            body.lineSpacing = 1.12f;
            body.rectTransform.anchorMin = new Vector2(0f, 1f);
            body.rectTransform.anchorMax = new Vector2(0f, 1f);

            // Подпись прижата к низу панели: раньше анкор оставался верхним и текст уезжал наверх.
            var footer = MakeText(panel, "Щелчок — начать. Подсказку даст помощник в отсеке.", 17, TextAnchor.MiddleCenter,
                new Vector2(0f, 16f), new Vector2(804f, 24f), new Color(0.6f, 0.63f, 0.66f));
            var frt = footer.rectTransform;
            frt.anchorMin = new Vector2(0.5f, 0f);
            frt.anchorMax = new Vector2(0.5f, 0f);
            frt.pivot = new Vector2(0.5f, 0f);
            frt.anchoredPosition = new Vector2(0f, 14f);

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
            var t = MakeText(logRoot, text, 19, TextAnchor.UpperLeft, new Vector2(8f, -10f), new Vector2(492f, 24f), color);
            logLines.Add(t);

            float y = -10f;
            for (int i = logLines.Count - 1; i >= 0; i--)
            {
                var l = logLines[i];
                float h = Mathf.Max(22f, l.preferredHeight + 2f);
                l.rectTransform.anchoredPosition = new Vector2(8f, y);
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
            // Раньше здесь включалась эмиссия на приборе — в тёмном отсеке это читалось
            // как «свет из ниоткуда». Подтверждение приходит строкой в логе, без свечения.
        }

        public void FlashScreen(Color color, float seconds)
        {
            // Полноэкранная цветная вспышка тоже выглядела как посторонний источник света.
            // Оставляем только едва заметное затемнение краёв, без ярких заливок.
            var go = new GameObject("Flash", typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(color.r, color.g, color.b, Mathf.Min(color.a, 0.08f));
            img.raycastTarget = false;
            Destroy(go, Mathf.Min(seconds, 0.25f));
        }

        // ---------- Кодовый замок ----------
        public void OpenKeypad(GameSession sess, Device safe)
        {
            if (keypadPanel != null) return;
            HiddenUi.SetCursor(true);
            keypadBuffer = "";
            codeLength = string.IsNullOrEmpty(sess != null ? sess.Code : null) ? 3 : sess.Code.Length;

            // Полупрозрачный затемняющий слой: он и ловит клики, чтобы они не уходили в мир.
            var shade = new GameObject("KeypadShade", typeof(Image));
            var shadeRt = shade.GetComponent<RectTransform>();
            shadeRt.SetParent(canvas.transform, false);
            shadeRt.anchorMin = Vector2.zero;
            shadeRt.anchorMax = Vector2.one;
            shadeRt.offsetMin = Vector2.zero;
            shadeRt.offsetMax = Vector2.zero;
            var shadeImg = shade.GetComponent<Image>();
            shadeImg.color = new Color(0.02f, 0.03f, 0.04f, 0.62f);
            shadeImg.raycastTarget = true;
            keypadShade = shade;

            // Карточки нет: только тонкая линия сверху и воздух вокруг цифр.
            var panel = new GameObject("Keypad", typeof(RectTransform));
            var panelRt = panel.GetComponent<RectTransform>();
            panelRt.SetParent(canvas.transform, false);
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(420f, 560f);
            keypadRect = panelRt;

            var divider = new GameObject("Divider", typeof(Image));
            var line = divider.GetComponent<RectTransform>();
            line.SetParent(panelRt, false);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 1f);
            line.pivot = new Vector2(0.5f, 1f);
            line.anchoredPosition = new Vector2(0f, 0f);
            line.sizeDelta = new Vector2(300f, 1f);
            var lineImg = divider.GetComponent<Image>();
            lineImg.color = new Color(Accent.r, Accent.g, Accent.b, 0.5f);
            lineImg.raycastTarget = false;

            MakeText(panelRt, "Кодовый замок", 19, TextAnchor.UpperCenter, new Vector2(0f, -14f), new Vector2(390f, 26f), Dim);
            keypadDisplay = MakeText(panelRt, "_ _ _", 56, TextAnchor.UpperCenter, new Vector2(0f, -52f), new Vector2(390f, 70f), Accent);
            MakeText(panelRt, "Цифры — в найденных документах", 15, TextAnchor.UpperCenter,
                new Vector2(0f, -126f), new Vector2(390f, 22f), new Color(0.6f, 0.63f, 0.66f));

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            for (int i = 0; i < keys.Length; i++)
            {
                int col = i % 3, row = i / 3;
                string k = keys[i];
                var btn = MakeKeyButton(panelRt, k, new Vector2(-130f + col * 130f, -168f - row * 82f));
                btn.onClick.AddListener(() => OnKey(k));
            }

            var close = MakeFlatButton(panelRt, "Закрыть", new Vector2(130f, -470f), new Vector2(160f, 26f));
            close.onClick.AddListener(CloseKeypad);

            keypadPanel = panel;
            panel.transform.SetAsLastSibling();
        }

        private Button MakeKeyButton(Transform parent, string label, Vector2 pos, Vector2? size = null)
        {
            // Цифра — крупный текст на тонкой рамке-линии, без залитой плитки.
            var go = new GameObject("Key_" + label, typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size ?? new Vector2(112f, 68f);

            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.03f);
            img.raycastTarget = true;

            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 1f);
            colors.highlightedColor = new Color(0.78f, 0.92f, 0.7f);
            colors.pressedColor = new Color(0.62f, 0.8f, 0.55f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            b.colors = colors;

            // Тонкая рамка: четыре линии по краям плитки.
            AddEdge(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            AddEdge(rt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            AddEdge(rt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f));
            AddEdge(rt, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f));

            var t = MakeText(go.transform, label, label.Length > 1 ? 20 : 34, TextAnchor.MiddleCenter, Vector2.zero, rt.sizeDelta,
                label.Length > 1 ? Dim : Color.white);
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = Vector2.zero;
            return b;
        }

        private static void AddEdge(RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject("Edge", typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = new Color(0.75f, 0.79f, 0.8f, 0.28f);
            img.raycastTarget = false;
        }

        private void OnKey(string k)
        {
            if (k == "C") keypadBuffer = "";
            else if (k == "OK")
            {
                if (session != null) session.SubmitCode(keypadBuffer, session.GetDevice("documentSafe"));
                return;
            }
            else if (keypadBuffer.Length < codeLength) keypadBuffer += k;

            if (keypadDisplay != null)
                keypadDisplay.text = keypadBuffer.Length == 0
                    ? "_ _ _"
                    : string.Join(" ", keypadBuffer.ToCharArray());

            // После последней цифры ввод завершается сам: жать «OK» отдельно не нужно.
            if (keypadBuffer.Length == codeLength && session != null)
                session.SubmitCode(keypadBuffer, session.GetDevice("documentSafe"));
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
            if (keypadShade != null) { Destroy(keypadShade); keypadShade = null; }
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
            panel.GetComponent<Image>().raycastTarget = true;

            var box = new GameObject("Box", typeof(RectTransform));
            var boxRt = box.GetComponent<RectTransform>();
            boxRt.SetParent(panel, false);
            boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.anchoredPosition = Vector2.zero;
            boxRt.sizeDelta = new Vector2(800f, 400f);

            var divider = new GameObject("Divider", typeof(Image));
            var line = divider.GetComponent<RectTransform>();
            line.SetParent(boxRt, false);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 1f);
            line.pivot = new Vector2(0.5f, 1f);
            line.anchoredPosition = new Vector2(0f, 0f);
            line.sizeDelta = new Vector2(320f, 1f);
            var lineImg = divider.GetComponent<Image>();
            lineImg.color = new Color(Accent.r, Accent.g, Accent.b, 0.55f);
            lineImg.raycastTarget = false;

            var t1 = MakeText(boxRt, title, 40, TextAnchor.UpperCenter, new Vector2(0f, -36f), new Vector2(740f, 54f), Accent);
            t1.rectTransform.anchorMin = new Vector2(0f, 1f);
            t1.rectTransform.anchorMax = new Vector2(1f, 1f);
            t1.rectTransform.pivot = new Vector2(0.5f, 1f);
            t1.rectTransform.anchoredPosition = new Vector2(0f, -36f);

            var t2 = MakeText(boxRt, text, 21, TextAnchor.UpperCenter, new Vector2(0f, -104f), new Vector2(720f, 150f), Dim);
            t2.rectTransform.anchorMin = new Vector2(0f, 1f);
            t2.rectTransform.anchorMax = new Vector2(1f, 1f);
            t2.rectTransform.pivot = new Vector2(0.5f, 1f);
            t2.rectTransform.anchoredPosition = new Vector2(0f, -104f);
            t2.lineSpacing = 1.15f;

            var again = MakeFlatButton(boxRt, "Начать заново", new Vector2(310f, -288f), new Vector2(180f, 28f));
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
